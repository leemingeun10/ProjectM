using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Game.Client.Online;
using Game.Sim.Cultivation;

namespace Game.Tests.Online
{
    // Stands in for the ProjectMTraining Cloud Code module: one Protected "cultivation" record
    // per player (only this fake "server" writes it), judged with CultivationRules on a server
    // day the test sets.
    internal sealed class FakeTrainingBackend : ITrainingBackend
    {
        private readonly Dictionary<string, CultivationStats> records = new Dictionary<string, CultivationStats>();
        public Func<string> Player = () => "player";
        public int ServerToday = 20261130;
        public int TrainCalls;
        public int StatusCalls;
        public int ImportCalls;
        public bool Throw;

        public bool HasRecord(string player) => records.ContainsKey(player);

        public CultivationStats RecordOf(string player) => records.TryGetValue(player, out CultivationStats s) ? s : default;

        public void SetRecord(string player, CultivationStats stats) => records[player] = stats;

        // The signed-in player's record.
        public CultivationStats Server
        {
            get => RecordOf(Player());
            set => records[Player()] = value;
        }

        public Task<TrainingResponse> TrainAsync(bool external)
        {
            TrainCalls++;
            if (Throw)
                return Task.FromException<TrainingResponse>(new TransientOnlineException("down"));
            CultivationStats s = Server;
            if (CultivationRules.HasTrainedToday(s, ServerToday))
                return Task.FromResult(Response(false, "already_trained_today"));
            Server = external ? CultivationRules.AddExternalPower(s, ServerToday) : CultivationRules.AddInternalPower(s, ServerToday);
            return Task.FromResult(Response(true, "trained"));
        }

        public Task<TrainingResponse> GetStatusAsync()
        {
            StatusCalls++;
            return Task.FromResult(Response(false, "status"));
        }

        public Task<TrainingResponse> ImportAsync(string cultivationJson)
        {
            ImportCalls++;
            if (HasRecord(Player()))
                return Task.FromResult(Response(false, "record_exists"));
            CultivationStats device = CultivationJsonSerializer.Deserialize(cultivationJson).stats;
            if (device.ExternalPower % CultivationRules.DailyGain != 0 || device.InternalPower % CultivationRules.DailyGain != 0)
                return Task.FromResult(Response(false, "invalid_import"));
            Server = new CultivationStats(device.ExternalPower, device.InternalPower, Math.Min(device.LastTrainingDate, ServerToday));
            return Task.FromResult(Response(true, "imported"));
        }

        private TrainingResponse Response(bool accepted, string reason)
        {
            CultivationStats s = Server;
            return new TrainingResponse
            {
                accepted = accepted,
                reason = reason,
                externalPower = s.ExternalPower,
                internalPower = s.InternalPower,
                lastTrainingDate = s.LastTrainingDate,
                today = ServerToday,
                trainedToday = CultivationRules.HasTrainedToday(s, ServerToday),
                hasRecord = HasRecord(Player()),
            };
        }
    }
}
