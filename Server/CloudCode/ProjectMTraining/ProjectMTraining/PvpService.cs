using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Game.Sim.Ai;
using Game.Sim.Battle;
using Game.Sim.Pvp;
using Game.Sim.Stroke;
using Game.Sim.Technique;

namespace ProjectM.Training
{
    // One player's 출전 무공 in the pool. Key is an opaque hash of the player id (the id itself
    // is never stored here nor sent to other players); Name is generated from the key.
    public sealed class PvpPoolEntry
    {
        public string key { get; set; }
        public string name { get; set; }
        public string technique { get; set; }
        public long updated { get; set; }
    }

    public sealed class PvpPool
    {
        public int version { get; set; } = 1;
        public List<PvpPoolEntry> entries { get; set; } = new List<PvpPoolEntry>();
    }

    public sealed class StoredPool
    {
        public PvpPool Pool { get; init; } = new PvpPool();
        public string WriteLock { get; init; }
    }

    public sealed class StoredRecord
    {
        public PvpRecord Record { get; init; }
        // Key of the last opponent ("ai:N" for an AI), or null.
        public string LastOpponent { get; init; }
    }

    // Where 비무 data lives. The pool is game data only the server reads and writes; the record is
    // the player's own data that the player can read but only the server writes.
    public interface IPvpStore
    {
        Task<StoredPool> LoadPoolAsync();
        // Throws WriteConflictException when the pool changed since it was read.
        Task SavePoolAsync(PvpPool pool, string writeLock);
        Task<StoredRecord> LoadRecordAsync();
        Task SaveRecordAsync(PvpRecord record, string lastOpponent);
        // The player's trained 내공 (budget for hidden turns), 0 without a training record.
        Task<int> LoadInternalPowerAsync();
    }

    public sealed class EntryResult
    {
        public bool accepted { get; set; }
        public string reason { get; set; }
        public string detail { get; set; }
        public int recalculated { get; set; }
        public string name { get; set; }
    }

    public sealed class SparResult
    {
        public bool ok { get; set; }
        // "ok", "no_entry", "busy"
        public string reason { get; set; }
        // "WinA" (the player won), "WinB", "Draw"
        public string outcome { get; set; }
        public int finalHpA { get; set; }
        public int finalHpB { get; set; }
        // Both techniques in battle (canvas) units, as technique JSON: what the client replays.
        public string myTechnique { get; set; }
        public string opponentTechnique { get; set; }
        public string opponentName { get; set; }
        // "player" or "ai"
        public string opponentKind { get; set; }
        public int wins { get; set; }
        public int losses { get; set; }
        public int draws { get; set; }
    }

    public sealed class PvpStatusResult
    {
        public bool hasEntry { get; set; }
        public string name { get; set; }
        public int wins { get; set; }
        public int losses { get; set; }
        public int draws { get; set; }
    }

    // 비무 judged by the server: the entry is checked and kept, the opponent is picked here, the
    // battle is Game.Sim's BattleSimulator (100/100 on both sides) and the record is written here.
    public sealed class PvpService
    {
        // Oldest entries drop out beyond this, so the pool stays one small item.
        public const int MaxPoolEntries = 200;

        // The stand-in opponents when no other player has an entry: the same seeded AI
        // techniques the game used before (LocalFakePvpBackend), difficulty spread 3/4/3.
        public static readonly (AiDifficulty difficulty, ulong seed)[] AiPool =
        {
            (AiDifficulty.Easy, 0x3C6EF372FE94F82BUL),
            (AiDifficulty.Easy, 0xA54FF53A5F1D36F1UL),
            (AiDifficulty.Easy, 0x510E527FADE682D1UL),
            (AiDifficulty.Normal, 0x9B05688C2B3E6C1FUL),
            (AiDifficulty.Normal, 0x1F83D9ABFB41BD6BUL),
            (AiDifficulty.Normal, 0x5BE0CD19137E2179UL),
            (AiDifficulty.Normal, 0xCBBB9D5DC1059ED8UL),
            (AiDifficulty.Hard, 0x629A292A367CD507UL),
            (AiDifficulty.Hard, 0x9159015A3070DD17UL),
            (AiDifficulty.Hard, 0x152FECD8F70E5939UL),
        };

        private static readonly string[] NameHeads = { "청풍", "백운", "흑월", "적염", "설산", "유수", "금강", "비연", "청룡", "현무", "낙엽", "단심" };
        private static readonly string[] NameTails = { "검객", "도객", "낭인", "협객", "무사", "은자", "선객", "검수" };

        private readonly IPvpStore store;
        private readonly string playerKey;
        private readonly Func<int, int> pick;
        private readonly Func<long> now;

        // playerId is only hashed; pick(n) returns 0..n-1.
        public PvpService(IPvpStore store, string playerId, Func<int, int> pick, Func<long> now)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            if (string.IsNullOrEmpty(playerId))
                throw new ArgumentException("A player is required.", nameof(playerId));
            playerKey = KeyOf(playerId);
            this.pick = pick ?? throw new ArgumentNullException(nameof(pick));
            this.now = now ?? throw new ArgumentNullException(nameof(now));
        }

        public static string KeyOf(string playerId)
        {
            using var sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes("projectm-pvp:" + playerId));
            return Convert.ToHexString(hash, 0, 8).ToLowerInvariant();
        }

        public static string NameOf(string key)
        {
            ulong v = Convert.ToUInt64(key.Substring(0, 12), 16);
            string head = NameHeads[(int)(v % (ulong)NameHeads.Length)];
            string tail = NameTails[(int)(v / 16 % (ulong)NameTails.Length)];
            int number = (int)(v / 256 % 90) + 10;
            return $"{head} {tail} {number}";
        }

        // ---- 출전 무공 ----------------------------------------------------------------------------

        public async Task<EntryResult> SetEntryAsync(string techniqueJson)
        {
            int internalPower = await store.LoadInternalPowerAsync();
            EntryCheck check = PvpEntryValidator.Check(techniqueJson, internalPower);
            if (!check.Accepted)
                return new EntryResult { accepted = false, reason = check.Reason, detail = check.Detail };

            // One more try if another player's upload changed the pool in between.
            for (int attempt = 0; ; attempt++)
            {
                StoredPool stored = await store.LoadPoolAsync();
                PvpPool pool = stored.Pool ?? new PvpPool();
                pool.entries.RemoveAll(e => e.key == playerKey);
                pool.entries.Insert(0, new PvpPoolEntry { key = playerKey, name = NameOf(playerKey), technique = check.Json, updated = now() });
                if (pool.entries.Count > MaxPoolEntries)
                    pool.entries.RemoveRange(MaxPoolEntries, pool.entries.Count - MaxPoolEntries);
                try
                {
                    await store.SavePoolAsync(pool, stored.WriteLock);
                    break;
                }
                catch (WriteConflictException) when (attempt == 0)
                {
                }
                catch (WriteConflictException)
                {
                    return new EntryResult { accepted = false, reason = "busy", detail = "pool changed twice" };
                }
            }
            return new EntryResult { accepted = true, reason = "ok", recalculated = check.Recalculated, name = NameOf(playerKey) };
        }

        public async Task<PvpStatusResult> GetStatusAsync()
        {
            StoredRecord record = await store.LoadRecordAsync();
            StoredPool stored = await store.LoadPoolAsync();
            PvpPoolEntry mine = stored.Pool?.entries.Find(e => e.key == playerKey);
            return new PvpStatusResult
            {
                hasEntry = mine != null,
                name = NameOf(playerKey),
                wins = record.Record.Wins,
                losses = record.Record.Losses,
                draws = record.Record.Draws,
            };
        }

        // ---- 비무 -----------------------------------------------------------------------------------

        public async Task<SparResult> SparAsync()
        {
            StoredPool stored = await store.LoadPoolAsync();
            List<PvpPoolEntry> entries = stored.Pool?.entries ?? new List<PvpPoolEntry>();
            PvpPoolEntry mine = entries.Find(e => e.key == playerKey);
            StoredRecord record = await store.LoadRecordAsync();
            if (mine == null)
                return new SparResult { ok = false, reason = "no_entry", wins = record.Record.Wins, losses = record.Record.Losses, draws = record.Record.Draws };

            (string opponentKey, string opponentName, string kind, List<TechniqueStep> opponentSteps) = PickOpponent(entries, record.LastOpponent);
            List<TechniqueStep> mySteps = StrokeUnits.CmToCanvas(TechniqueJsonSerializer.Deserialize(mine.technique).steps);

            // What is sent is what is judged: both sides go through the JSON round trip first.
            string myJson = SerializeForBattle(mySteps);
            string opponentJson = SerializeForBattle(opponentSteps);
            BattleResult result = Judge(myJson, opponentJson);

            PvpRecord updated = result.Outcome == BattleOutcome.WinA ? PvpRules.RecordWin(record.Record)
                : result.Outcome == BattleOutcome.WinB ? PvpRules.RecordLoss(record.Record)
                : PvpRules.RecordDraw(record.Record);
            await store.SaveRecordAsync(updated, opponentKey);

            return new SparResult
            {
                ok = true,
                reason = "ok",
                outcome = result.Outcome.ToString(),
                finalHpA = result.FinalHpA,
                finalHpB = result.FinalHpB,
                myTechnique = myJson,
                opponentTechnique = opponentJson,
                opponentName = opponentName,
                opponentKind = kind,
                wins = updated.Wins,
                losses = updated.Losses,
                draws = updated.Draws,
            };
        }

        // Another player's entry, never the player's own nor the last opponent; an AI from the
        // fixed pool (not the last one either) when there is none.
        public (string key, string name, string kind, List<TechniqueStep> steps) PickOpponent(List<PvpPoolEntry> entries, string lastOpponent)
        {
            var candidates = entries.FindAll(e => e.key != playerKey && e.key != lastOpponent);
            if (candidates.Count > 0)
            {
                PvpPoolEntry e = candidates[pick(candidates.Count)];
                List<TechniqueStep> steps = StrokeUnits.CmToCanvas(TechniqueJsonSerializer.Deserialize(e.technique).steps);
                return (e.key, e.name, "player", steps);
            }

            var aiChoices = new List<int>();
            for (int i = 0; i < AiPool.Length; i++)
            {
                if ("ai:" + i != lastOpponent)
                    aiChoices.Add(i);
            }
            int index = aiChoices[pick(aiChoices.Count)];
            (AiDifficulty difficulty, ulong seed) = AiPool[index];
            return ("ai:" + index, $"무인 {index + 1}호", "ai", AiTechniqueGenerator.Generate(difficulty, seed));
        }

        // Battle-unit steps as technique JSON (the builder takes them as they are; its 내공 budget
        // is unlimited because the entry was already checked against the player's own).
        public static string SerializeForBattle(IReadOnlyList<TechniqueStep> canvasSteps)
        {
            var builder = new TechniqueBuilder { InternalPower = int.MaxValue };
            foreach (TechniqueStep s in canvasSteps)
            {
                TechniqueAddResult added = builder.TryAddStep(s.IsCounter, s.Stroke, s.RawPoints, s.HiddenTechniqueId, s.HiddenMove);
                if (added != TechniqueAddResult.Success)
                    throw new InvalidOperationException($"Battle steps could not be written: {added}");
            }
            return TechniqueJsonSerializer.Serialize(builder);
        }

        // The same call the client makes to replay: both from JSON, 100/100.
        public static BattleResult Judge(string myJson, string opponentJson)
            => BattleSimulator.Simulate(TechniqueJsonSerializer.Deserialize(myJson).steps, TechniqueJsonSerializer.Deserialize(opponentJson).steps,
                CombatStats.Default, CombatStats.Default);

        public static string PoolToJson(PvpPool pool) => JsonSerializer.Serialize(pool);

        public static PvpPool PoolFromJson(string json)
        {
            if (string.IsNullOrEmpty(json))
                return new PvpPool();
            try
            {
                return JsonSerializer.Deserialize<PvpPool>(json) ?? new PvpPool();
            }
            catch (JsonException)
            {
                return new PvpPool();
            }
        }
    }
}
