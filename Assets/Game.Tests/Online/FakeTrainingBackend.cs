using System;
using System.Threading.Tasks;
using Game.Client.Online;
using Game.Sim.Cultivation;

namespace Game.Tests.Online
{
    // Stands in for the ProjectMTraining Cloud Code module: judges with CultivationRules on a
    // server day the test sets, and keeps the server's copy of the stats.
    internal sealed class FakeTrainingBackend : ITrainingBackend
    {
        public int ServerToday = 20261130;
        public CultivationStats Server;
        public int TrainCalls;
        public int StatusCalls;
        public bool Throw;

        public Task<TrainingResponse> TrainAsync(bool external)
        {
            TrainCalls++;
            if (Throw)
                return Task.FromException<TrainingResponse>(new TransientOnlineException("down"));
            if (CultivationRules.HasTrainedToday(Server, ServerToday))
                return Task.FromResult(Response(false, "already_trained_today"));
            Server = external ? CultivationRules.AddExternalPower(Server, ServerToday) : CultivationRules.AddInternalPower(Server, ServerToday);
            return Task.FromResult(Response(true, "trained"));
        }

        public Task<TrainingResponse> GetStatusAsync()
        {
            StatusCalls++;
            return Task.FromResult(Response(false, "status"));
        }

        private TrainingResponse Response(bool accepted, string reason) => new TrainingResponse
        {
            accepted = accepted,
            reason = reason,
            externalPower = Server.ExternalPower,
            internalPower = Server.InternalPower,
            lastTrainingDate = Server.LastTrainingDate,
            today = ServerToday,
            trainedToday = CultivationRules.HasTrainedToday(Server, ServerToday),
        };
    }
}
