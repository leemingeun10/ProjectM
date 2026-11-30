using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Game.Client.Pvp;
using Game.Client.Technique;
using Game.Sim.Battle;
using Game.Sim.Pvp;
using Game.Sim.Technique;
using Unity.Services.CloudCode;
using UnityEngine;

namespace Game.Client.Online
{
    // ProjectMTraining module's 비무 answers (field names = its JSON).
    [Serializable]
    public class PvpEntryResponse
    {
        public bool accepted;
        public string reason;
        public string detail;
        public int recalculated;
        public string name;
    }

    [Serializable]
    public class PvpSparResponse
    {
        public bool ok;
        public string reason;
        public string outcome;
        public int finalHpA;
        public int finalHpB;
        public string myTechnique;
        public string opponentTechnique;
        public string opponentName;
        public string opponentKind;
        public int wins;
        public int losses;
        public int draws;
    }

    [Serializable]
    public class PvpStatusResponse
    {
        public bool hasEntry;
        public string name;
        public int wins;
        public int losses;
        public int draws;
    }

    // The 비무 Cloud Code calls. Each method is one server call. Faked in tests.
    public interface IPvpServer
    {
        Task<PvpEntryResponse> SetEntryAsync(string techniqueJson);
        Task<PvpSparResponse> SparAsync();
        Task<PvpStatusResponse> GetStatusAsync();
    }

    public sealed class UgsPvpServer : IPvpServer
    {
        public Task<PvpEntryResponse> SetEntryAsync(string techniqueJson)
            => CloudCodeService.Instance.CallModuleEndpointAsync<PvpEntryResponse>(UgsTrainingBackend.Module, "SetPvpEntry",
                new Dictionary<string, object> { { "technique", techniqueJson } });

        public Task<PvpSparResponse> SparAsync()
            => CloudCodeService.Instance.CallModuleEndpointAsync<PvpSparResponse>(UgsTrainingBackend.Module, "Spar", new Dictionary<string, object>());

        public Task<PvpStatusResponse> GetStatusAsync()
            => CloudCodeService.Instance.CallModuleEndpointAsync<PvpStatusResponse>(UgsTrainingBackend.Module, "GetPvpStatus", new Dictionary<string, object>());
    }

    // One server-judged battle, ready to replay.
    public sealed class PvpMatch
    {
        public string OpponentName;
        public bool OpponentIsAi;
        // Battle (canvas) units, exactly as the server judged them.
        public List<TechniqueStep> MySteps;
        public List<TechniqueStep> OpponentSteps;
        // The client's own replay of the two techniques.
        public BattleResult Replay;
        public BattleOutcome ServerOutcome;
        public bool ReplayMatchesServer;
        public PvpRecord Record;
    }

    public enum PvpFailure
    {
        None,
        NeedsOnline,
        NoEntry,
        Server,
    }

    // 비무 as the game sees it: the server keeps the entry, picks the opponent, judges and
    // records; the client sends a slot, asks for a battle and replays what it gets back.
    public static class PvpGate
    {
        public const string NeedsOnlineText = "온라인 필요";

        private static IPvpServer server;

        public static IPvpServer Server
        {
            get => server ??= new UgsPvpServer();
            set => server = value;
        }

        // From the last status or entry answer.
        public static bool HasEntry { get; private set; }
        public static string EntryName { get; private set; }
        public static bool StatusKnown { get; private set; }

        public static bool CanSpar => OnlineService.CanUseCloud;

        // The server record, cached on the device (pvp_record.json) for the HUD offline. Never
        // uploaded by the client.
        public static PvpRecord CachedRecord()
        {
            string path = LocalFakePvpBackend.FilePath;
            if (!File.Exists(path))
                return default;
            try
            {
                return PvpJsonSerializer.Deserialize(File.ReadAllText(path, Encoding.UTF8)).record;
            }
            catch (PvpJsonException)
            {
                return default;
            }
        }

        public static event Action Changed;

        private static void CacheRecord(PvpRecord record)
        {
            File.WriteAllText(LocalFakePvpBackend.FilePath, PvpJsonSerializer.Serialize(record), new UTF8Encoding(false));
            Changed?.Invoke();
        }

        // On entering the 비무 screen: the record and whether an entry is kept (one call).
        public static async Task RefreshStatusAsync()
        {
            if (!OnlineService.CanUseCloud)
                return;
            PvpStatusResponse r = await OnlineRetry.RunAsync(() =>
            {
                OnlineCallCounter.CountCloudCode("GetPvpStatus");
                return Server.GetStatusAsync();
            }, "비무 상태 확인");
            if (r == null)
                return;
            HasEntry = r.hasEntry;
            EntryName = r.name;
            StatusKnown = true;
            CacheRecord(new PvpRecord(r.wins, r.losses, r.draws));
        }

        // "출전 무공 정하기": sends the slot as saved; the server checks it again from the points.
        public static async Task<(bool accepted, string message)> SetEntryAsync(int slot)
        {
            if (!OnlineService.CanUseCloud)
                return (false, "온라인일 때만 출전 무공을 정할 수 있습니다.");
            string path = TechniqueSlotStore.GetFilePath(slot);
            if (!File.Exists(path))
                return (false, $"슬롯 {slot}이 비어 있습니다.");
            string json = File.ReadAllText(path, Encoding.UTF8);

            PvpEntryResponse r;
            try
            {
                r = await OnlineRetry.RunAsync(() =>
                {
                    OnlineCallCounter.CountCloudCode("SetPvpEntry");
                    return Server.SetEntryAsync(json);
                }, "출전 무공 올리기");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Pvp] 출전 무공을 올리지 못했습니다: {e.Message}");
                return (false, "서버에 닿지 않았습니다. 잠시 뒤 다시 시도하세요.");
            }
            Debug.Log($"[Pvp] 출전 무공 슬롯 {slot}: {r.reason} {r.detail} (다시 계산한 턴 {r.recalculated})");
            if (!r.accepted)
                return (false, EntryRefusal(r.reason));
            HasEntry = true;
            EntryName = r.name;
            StatusKnown = true;
            Changed?.Invoke();
            return (true, $"슬롯 {slot}의 무공을 출전 무공으로 정했습니다.\n비무에서는 '{r.name}'(으)로 나섭니다.");
        }

        public static string EntryRefusal(string reason)
        {
            switch (reason)
            {
                case "turn_count": return $"{TechniqueBuilder.MaxTurns}턴을 모두 채운 무공만 출전할 수 있습니다.";
                case "counter_limit": return $"카운터는 {TechniqueBuilder.MaxCounters}번까지만 쓸 수 있습니다.";
                case "too_long": return "길이 제한(12cm)을 넘는 획이 있습니다.";
                case "out_of_frame": return "그리기 틀에서 너무 멀리 벗어난 획이 있습니다.";
                case "points": return "획 정보가 올바르지 않습니다.";
                case "hidden_rule":
                case "hidden_shape": return "비전 무공이 규칙에 맞지 않습니다.";
                case "hidden_cost": return "비전 무공에 쓸 내공이 모자랍니다.";
                case "unreadable":
                case "turn_order": return "무공 파일을 읽을 수 없습니다. 무공 제작에서 다시 저장하세요.";
                default: return "서버 문제로 출전 무공을 정하지 못했습니다. 잠시 뒤 다시 시도하세요.";
            }
        }

        // One battle. Not retried: a request that reached the server has already been recorded.
        public static async Task<(PvpMatch match, PvpFailure failure)> SparAsync()
        {
            if (!OnlineService.CanUseCloud)
                return (null, PvpFailure.NeedsOnline);
            PvpSparResponse r;
            try
            {
                OnlineCallCounter.CountCloudCode("Spar");
                r = await Server.SparAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Pvp] 비무를 요청하지 못했습니다: {e.Message}");
                return (null, PvpFailure.Server);
            }
            if (r == null)
                return (null, PvpFailure.Server);
            if (!r.ok)
            {
                if (r.reason == "no_entry")
                {
                    HasEntry = false;
                    StatusKnown = true;
                    return (null, PvpFailure.NoEntry);
                }
                return (null, PvpFailure.Server);
            }
            return (ReadMatch(r), PvpFailure.None);
        }

        // Parses both techniques, replays them with Game.Sim (100/100) and compares with the
        // server. A difference is logged; the server's result is the one that counts.
        public static PvpMatch ReadMatch(PvpSparResponse r)
        {
            List<TechniqueStep> mine = TechniqueJsonSerializer.Deserialize(r.myTechnique).steps;
            List<TechniqueStep> theirs = TechniqueJsonSerializer.Deserialize(r.opponentTechnique).steps;
            BattleResult replay = BattleSimulator.Simulate(mine, theirs, CombatStats.Default, CombatStats.Default);
            Enum.TryParse(r.outcome, out BattleOutcome serverOutcome);
            bool same = replay.Outcome == serverOutcome && replay.FinalHpA == r.finalHpA && replay.FinalHpB == r.finalHpB;
            if (!same)
                Debug.LogError($"[Pvp] 재생 결과가 서버와 다릅니다: 재생 {replay.Outcome} ({replay.FinalHpA}/{replay.FinalHpB}), 서버 {r.outcome} ({r.finalHpA}/{r.finalHpB}). 서버 결과를 씁니다.");
            else
                Debug.Log($"[Pvp] 서버 판정 {r.outcome} ({r.finalHpA}/{r.finalHpB}) = 재생 결과, 상대 {r.opponentName} ({r.opponentKind})");

            var record = new PvpRecord(r.wins, r.losses, r.draws);
            CacheRecord(record);
            return new PvpMatch
            {
                OpponentName = r.opponentName,
                OpponentIsAi = r.opponentKind == "ai",
                MySteps = mine,
                OpponentSteps = theirs,
                Replay = replay,
                ServerOutcome = serverOutcome,
                ReplayMatchesServer = same,
                Record = record,
            };
        }

        public static void Reset()
        {
            server = null;
            HasEntry = false;
            EntryName = null;
            StatusKnown = false;
            Changed = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Reset();
    }
}
