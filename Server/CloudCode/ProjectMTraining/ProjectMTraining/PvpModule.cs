using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using Game.Sim.Cultivation;
using Game.Sim.Pvp;
using Microsoft.Extensions.Logging;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace ProjectM.Training
{
    // 비무 (asynchronous PvP) judged by the server. Functions:
    //   SetPvpEntry(technique)  - checks a technique slot and keeps it as the player's 출전 무공
    //   Spar()                  - picks an opponent, judges the battle, records the result
    //   GetPvpStatus()          - the player's record and whether an entry is kept
    public class PvpModule
    {
        private readonly IGameApiClient api;
        private readonly ILogger<PvpModule> logger;

        public PvpModule(IGameApiClient api, ILogger<PvpModule> logger)
        {
            this.api = api;
            this.logger = logger;
        }

        [CloudCodeFunction("SetPvpEntry")]
        public async Task<EntryResult> SetPvpEntry(IExecutionContext context, string technique)
        {
            EntryResult result = await Service(context).SetEntryAsync(technique);
            logger.LogInformation("SetPvpEntry: {Reason} {Detail} (recalculated {Recalculated})", result.reason, result.detail, result.recalculated);
            return result;
        }

        [CloudCodeFunction("Spar")]
        public async Task<SparResult> Spar(IExecutionContext context)
        {
            SparResult result = await Service(context).SparAsync();
            logger.LogInformation("Spar: {Reason} {Outcome} vs {Kind}", result.reason, result.outcome, result.opponentKind);
            return result;
        }

        [CloudCodeFunction("GetPvpStatus")]
        public Task<PvpStatusResult> GetPvpStatus(IExecutionContext context) => Service(context).GetStatusAsync();

        private PvpService Service(IExecutionContext context)
        {
            if (string.IsNullOrEmpty(context.PlayerId))
                throw new InvalidOperationException("A signed-in player is required.");
            return new PvpService(new CloudSavePvpStore(api, context), context.PlayerId, n => Random.Shared.Next(n),
                () => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }
    }

    // Pool: Cloud Save custom data "pvp", key "pool", Private access class (only the server can
    // read or write it; game clients can't see it at all).
    // Record: the player's "pvp_record" and "pvp_last" in the Protected access class (the player
    // can read them, only the server writes them).
    internal sealed class CloudSavePvpStore : IPvpStore
    {
        public const string CustomId = "pvp";
        public const string PoolKey = "pool";
        public const string RecordKey = "pvp_record";
        public const string LastKey = "pvp_last";

        private readonly IGameApiClient api;
        private readonly IExecutionContext context;

        public CloudSavePvpStore(IGameApiClient api, IExecutionContext context)
        {
            this.api = api;
            this.context = context;
        }

        public async Task<StoredPool> LoadPoolAsync()
        {
            ApiResponse<GetItemsResponse> response = await api.CloudSaveData.GetPrivateCustomItemsAsync(
                context, context.ServiceToken, context.ProjectId, CustomId, new List<string> { PoolKey });
            Item item = response.Data?.Results?.Count > 0 ? response.Data.Results[0] : null;
            if (item == null)
                return new StoredPool();
            return new StoredPool { Pool = PvpService.PoolFromJson(item.Value as string ?? item.Value?.ToString()), WriteLock = item.WriteLock };
        }

        public async Task SavePoolAsync(PvpPool pool, string writeLock)
        {
            try
            {
                await api.CloudSaveData.SetPrivateCustomItemAsync(context, context.ServiceToken, context.ProjectId, CustomId,
                    new SetItemBody(PoolKey, PvpService.PoolToJson(pool), writeLock));
            }
            catch (ApiException e) when (e.Response is ApiResponse r && r.StatusCode == HttpStatusCode.Conflict)
            {
                throw new WriteConflictException(e.Message);
            }
        }

        public async Task<StoredRecord> LoadRecordAsync()
        {
            ApiResponse<GetItemsResponse> response = await api.CloudSaveData.GetProtectedItemsAsync(
                context, context.ServiceToken, context.ProjectId, context.PlayerId, new List<string> { RecordKey, LastKey });
            PvpRecord record = default;
            string last = null;
            foreach (Item item in response.Data?.Results ?? new List<Item>())
            {
                string text = item.Value as string ?? item.Value?.ToString();
                if (item.Key == RecordKey)
                {
                    try
                    {
                        record = PvpJsonSerializer.Deserialize(text).record;
                    }
                    catch (PvpJsonException)
                    {
                        record = default;
                    }
                }
                else if (item.Key == LastKey)
                {
                    last = text;
                }
            }
            return new StoredRecord { Record = record, LastOpponent = last };
        }

        public async Task SaveRecordAsync(PvpRecord record, string lastOpponent)
        {
            var items = new List<SetItemBody>
            {
                new SetItemBody(RecordKey, PvpJsonSerializer.Serialize(record)),
                new SetItemBody(LastKey, lastOpponent ?? ""),
            };
            await api.CloudSaveData.SetProtectedItemBatchAsync(context, context.ServiceToken, context.ProjectId, context.PlayerId,
                new SetItemBatchBody(items));
        }

        public async Task<int> LoadInternalPowerAsync()
        {
            StoredCultivation stored = await new CloudSaveCultivationRepository(api, context).LoadAsync();
            if (stored.Json == null)
                return 0;
            try
            {
                return CultivationJsonSerializer.Deserialize(stored.Json).stats.InternalPower;
            }
            catch (CultivationJsonException)
            {
                return 0;
            }
        }
    }
}
