using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Game.Client.Cultivation;
using Game.Sim.Cultivation;
using Unity.Services.CloudCode;
using UnityEngine;

namespace Game.Client.Online
{
    // The server's answer from the ProjectMTraining Cloud Code module (field names = its JSON).
    [Serializable]
    public class TrainingResponse
    {
        public bool accepted;
        public string reason;
        public int externalPower;
        public int internalPower;
        public int lastTrainingDate;
        public int today;
        public bool trainedToday;
        public bool hasRecord;

        public CultivationStats Stats => new CultivationStats(externalPower, internalPower, lastTrainingDate);
    }

    // The Cloud Code calls for the daily training. Each method is one server call. Faked in tests.
    public interface ITrainingBackend
    {
        Task<TrainingResponse> TrainAsync(bool external);

        Task<TrainingResponse> GetStatusAsync();

        // One time, when the server has no record: the stats this device earned before.
        Task<TrainingResponse> ImportAsync(string cultivationJson);
    }

    public sealed class UgsTrainingBackend : ITrainingBackend
    {
        public const string Module = "ProjectMTraining";

        public Task<TrainingResponse> TrainAsync(bool external)
            => CloudCodeService.Instance.CallModuleEndpointAsync<TrainingResponse>(Module, "Train",
                new Dictionary<string, object> { { "power", external ? "external" : "internal" } });

        public Task<TrainingResponse> GetStatusAsync()
            => CloudCodeService.Instance.CallModuleEndpointAsync<TrainingResponse>(Module, "GetTrainingStatus", new Dictionary<string, object>());

        public Task<TrainingResponse> ImportAsync(string cultivationJson)
            => CloudCodeService.Instance.CallModuleEndpointAsync<TrainingResponse>(Module, "ImportDeviceCultivation",
                new Dictionary<string, object> { { "cultivation", cultivationJson } });
    }

    public enum TrainingAvailability
    {
        Available,
        TrainedToday,
        NeedsOnline,
    }

    public enum TrainingOutcomeKind
    {
        Trained,
        AlreadyTrained,
        NeedsOnline,
        Failed,
    }

    public readonly struct TrainingOutcome
    {
        public readonly TrainingOutcomeKind Kind;
        public readonly CultivationStats Before;
        public readonly CultivationStats After;

        public TrainingOutcome(TrainingOutcomeKind kind, CultivationStats before, CultivationStats after)
        {
            Kind = kind;
            Before = before;
            After = after;
        }
    }

    // The daily training as the game sees it: only the server can train (Cloud Code judges the
    // day in Korea time), so offline the buttons are locked, and the device clock never decides.
    public static class TrainingGate
    {
        public const string NeedsOnlineText = "온라인 필요";

        private static ITrainingBackend backend;

        public static ITrainingBackend Backend
        {
            get => backend ??= new UgsTrainingBackend();
            set => backend = value;
        }

        // The server's today (YYYYMMDD, Korea time) from its last answer; 0 = not heard yet.
        public static int ServerToday { get; private set; }

        // For "trained today?" on screen: the server's day when known, else the device's.
        public static int Today => ServerToday != 0 ? ServerToday : CultivationStore.Today();

        public static TrainingAvailability Availability(bool online, CultivationStats stats, int today)
        {
            if (!online)
                return TrainingAvailability.NeedsOnline;
            return CultivationRules.HasTrainedToday(stats, today) ? TrainingAvailability.TrainedToday : TrainingAvailability.Available;
        }

        public static TrainingAvailability Current(CultivationStats stats) => Availability(OnlineService.CanUseCloud, stats, Today);

        // Once per session after the sync: the server's day and stats, which replace the device's.
        // The stats live in Cloud Save's Protected data, which only the server can write; the
        // device copy is only a cache of them. A player with no server record yet brings the
        // device's stats in once (ImportDeviceCultivation; the server checks them).
        public static async Task RefreshStatusAsync()
        {
            if (!OnlineService.CanUseCloud)
                return;
            TrainingResponse r = await OnlineRetry.RunAsync(() =>
            {
                OnlineCallCounter.CountCloudCode("GetTrainingStatus");
                return Backend.GetStatusAsync();
            }, "단련 상태 확인");
            if (r == null)
                return;

            CultivationStats local = CultivationStore.Load();
            bool deviceHasStats = local.ExternalPower != 0 || local.InternalPower != 0 || local.LastTrainingDate != 0;
            if (!r.hasRecord && deviceHasStats)
            {
                string json = CultivationJsonSerializer.Serialize(local);
                TrainingResponse imported = await OnlineRetry.RunAsync(() =>
                {
                    OnlineCallCounter.CountCloudCode("ImportDeviceCultivation");
                    return Backend.ImportAsync(json);
                }, "단련 기록 옮기기");
                if (imported != null)
                {
                    Debug.Log($"[Training] 기기 단련 기록을 서버로 옮기기: {imported.reason} (외공 {imported.externalPower}, 내공 {imported.internalPower})");
                    if (imported.reason == "invalid_import")
                        Debug.LogWarning("[Training] 서버가 기기의 단련 수치를 받지 않았습니다. 서버 값(0)을 따릅니다.");
                    r = imported;
                }
            }
            Apply(r);
        }

        public static async Task<TrainingOutcome> TrainAsync(bool external)
        {
            CultivationStats before = CultivationStore.Load();
            if (!OnlineService.CanUseCloud)
                return new TrainingOutcome(TrainingOutcomeKind.NeedsOnline, before, before);

            TrainingResponse r;
            try
            {
                // Not retried: a training that reached the server but whose answer was lost must
                // not be sent twice. The server would refuse the second anyway.
                OnlineCallCounter.CountCloudCode("Train " + (external ? "external" : "internal"));
                r = await Backend.TrainAsync(external);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Training] 서버에 단련을 요청하지 못했습니다: {e.Message}");
                return new TrainingOutcome(TrainingOutcomeKind.Failed, before, before);
            }

            if (r == null)
                return new TrainingOutcome(TrainingOutcomeKind.Failed, before, before);
            Debug.Log($"[Training] 서버 응답: {r.reason} (외공 {r.externalPower}, 내공 {r.internalPower}, 서버 오늘 {r.today})");
            if (r.accepted)
            {
                Apply(r);
                return new TrainingOutcome(TrainingOutcomeKind.Trained, before, r.Stats);
            }
            if (r.reason == "already_trained_today")
            {
                Apply(r);
                return new TrainingOutcome(TrainingOutcomeKind.AlreadyTrained, before, r.Stats);
            }
            return new TrainingOutcome(TrainingOutcomeKind.Failed, before, before);
        }

        // The server's stats replace the device copy (never uploaded: only the server writes them).
        private static void Apply(TrainingResponse r)
        {
            if (r.today != 0)
                ServerToday = r.today;
            if (r.reason == "corrupt_save" || r.reason == "busy")
                return;
            CultivationStats local = CultivationStore.Load();
            CultivationStats server = r.Stats;
            if (local.ExternalPower == server.ExternalPower && local.InternalPower == server.InternalPower && local.LastTrainingDate == server.LastTrainingDate)
                return;
            CultivationStore.Save(server);
        }

        public static void Reset()
        {
            backend = null;
            ServerToday = 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Reset();
    }
}
