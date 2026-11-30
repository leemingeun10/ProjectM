using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Apis.Extensions;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace ProjectM.Training
{
    // Cloud Code module "ProjectMTraining": the once-a-day training (단련) judged by the server.
    public class TrainingModule
    {
        // Device stats from before training moved to the server could be brought in once. Turned
        // off on 2026-11-30 after the real account's move succeeded (130/140 imported); a player
        // with no server record now starts from 0.
        public const bool ImportDeviceStatsEnabled = false;

        private readonly IGameApiClient api;
        private readonly ILogger<TrainingModule> logger;

        public TrainingModule(IGameApiClient api, ILogger<TrainingModule> logger)
        {
            this.api = api;
            this.logger = logger;
        }

        // power: "external" (외공) or "internal" (내공).
        [CloudCodeFunction("Train")]
        public async Task<TrainingResult> Train(IExecutionContext context, string power)
        {
            TrainingResult result = await Service(context).TrainAsync(power);
            logger.LogInformation("Train {Power} for {Player}: {Reason} (today {Today})", power, context.PlayerId, result.reason, result.today);
            return result;
        }

        // One-time import of the stats a device earned before training moved to the server.
        [CloudCodeFunction("ImportDeviceCultivation")]
        public async Task<TrainingResult> ImportDeviceCultivation(IExecutionContext context, string cultivation)
        {
            TrainingResult result = await Service(context).ImportAsync(cultivation);
            logger.LogInformation("Import for {Player}: {Reason}", context.PlayerId, result.reason);
            return result;
        }

        // The stored stats and the server's today, without training.
        [CloudCodeFunction("GetTrainingStatus")]
        public Task<TrainingResult> GetTrainingStatus(IExecutionContext context)
            => Service(context).GetStatusAsync();

        private TrainingService Service(IExecutionContext context)
        {
            if (string.IsNullOrEmpty(context.PlayerId))
                throw new InvalidOperationException("A signed-in player is required.");
            return new TrainingService(new CloudSaveCultivationRepository(api, context), () => DateTime.UtcNow, ImportDeviceStatsEnabled);
        }
    }

    // The player's Cloud Save "cultivation" key in the Protected access class: the game client
    // can read it but only the server (this module) can write it. Read and written with the
    // service token: the server acting for this player.
    internal sealed class CloudSaveCultivationRepository : ICultivationRepository
    {
        public const string Key = "cultivation";

        private readonly IGameApiClient api;
        private readonly IExecutionContext context;

        public CloudSaveCultivationRepository(IGameApiClient api, IExecutionContext context)
        {
            this.api = api;
            this.context = context;
        }

        public async Task<StoredCultivation> LoadAsync()
        {
            ApiResponse<GetItemsResponse> response = await api.CloudSaveData.GetProtectedItemsAsync(
                context, context.ServiceToken, context.ProjectId, context.PlayerId, new List<string> { Key });
            List<Item> items = response.Data?.Results;
            if (items == null || items.Count == 0)
                return new StoredCultivation();
            Item item = items[0];
            return new StoredCultivation { Json = item.Value as string ?? item.Value?.ToString(), WriteLock = item.WriteLock };
        }

        public async Task SaveAsync(string json, string writeLock)
        {
            try
            {
                await api.CloudSaveData.SetProtectedItemAsync(context, context.ServiceToken, context.ProjectId, context.PlayerId,
                    new SetItemBody(Key, json, writeLock));
            }
            catch (ApiException e) when (e.Response is ApiResponse r && r.StatusCode == HttpStatusCode.Conflict)
            {
                throw new WriteConflictException(e.Message);
            }
        }
    }

    public class ModuleConfig : ICloudCodeSetup
    {
        public void Setup(ICloudCodeConfig config)
        {
            config.AddGameApiClient();
        }
    }
}
