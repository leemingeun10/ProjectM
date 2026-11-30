using System;
using System.Threading.Tasks;
using Game.Sim.Cultivation;

namespace ProjectM.Training
{
    // The player's stored cultivation save (Cloud Save key "cultivation", the same JSON text as
    // the device's cultivation.json). Json is null when the player has none yet.
    public sealed class StoredCultivation
    {
        public string Json { get; init; }
        public string WriteLock { get; init; }
    }

    public interface ICultivationRepository
    {
        Task<StoredCultivation> LoadAsync();

        // writeLock: the lock read with the value (null for a new key). Throws
        // WriteConflictException when someone wrote in between.
        Task SaveAsync(string json, string writeLock);
    }

    public sealed class WriteConflictException : Exception
    {
        public WriteConflictException(string message) : base(message)
        {
        }
    }

    // What Train and GetTrainingStatus return to the game (lower-case names = the JSON fields).
    public sealed class TrainingResult
    {
        public bool accepted { get; set; }
        // "trained", "already_trained_today", "status", "invalid_power", "corrupt_save", "busy",
        // "imported", "record_exists", "invalid_import"
        public string reason { get; set; }
        public int externalPower { get; set; }
        public int internalPower { get; set; }
        public int lastTrainingDate { get; set; }
        // The server's today in Korea time (UTC+9), as YYYYMMDD.
        public int today { get; set; }
        public bool trainedToday { get; set; }
        // False while the player has no stored training record yet (a new player, or one whose
        // device-only stats have not been imported).
        public bool hasRecord { get; set; }
    }

    public static class TrainingClock
    {
        public static readonly TimeSpan KoreaOffset = TimeSpan.FromHours(9);

        // The calendar date in Korea (UTC+9, no daylight saving) at this UTC instant.
        public static int KoreaDate(DateTime utcNow)
        {
            DateTime korea = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc) + KoreaOffset;
            return korea.Year * 10000 + korea.Month * 100 + korea.Day;
        }
    }

    // The daily training judged on the server: the date comes from the server clock, never the
    // device, and the rules are Game.Sim's CultivationRules (linked source, not a copy).
    public sealed class TrainingService
    {
        public const string External = "external";
        public const string Internal = "internal";

        private readonly ICultivationRepository repository;
        private readonly Func<DateTime> utcNow;
        private readonly bool importEnabled;

        // importEnabled: whether ImportAsync may bring device stats in (off = a player with no
        // record starts from 0).
        public TrainingService(ICultivationRepository repository, Func<DateTime> utcNow, bool importEnabled = true)
        {
            this.importEnabled = importEnabled;
            this.repository = repository ?? throw new ArgumentNullException(nameof(repository));
            this.utcNow = utcNow ?? throw new ArgumentNullException(nameof(utcNow));
        }

        public async Task<TrainingResult> GetStatusAsync()
        {
            int today = TrainingClock.KoreaDate(utcNow());
            StoredCultivation stored = await repository.LoadAsync();
            if (!TryRead(stored, out CultivationStats stats))
                return Result(false, "corrupt_save", default, today);
            return Result(false, "status", stats, today, stored?.Json != null);
        }

        // The most a device save may bring in: about ten years of daily training.
        public const int MaxImportedTrainings = 3650;

        // One time only, for a player who has no server record yet: takes the stats the device
        // earned before training moved to the server. Refused once a record exists, so it cannot
        // be used to overwrite. A value no real play could produce is refused: powers must be
        // whole trainings (multiples of DailyGain) and at most MaxImportedTrainings in total; a
        // training date after the server's today counts as today.
        public async Task<TrainingResult> ImportAsync(string deviceJson)
        {
            int today = TrainingClock.KoreaDate(utcNow());
            if (!importEnabled)
            {
                StoredCultivation current = await repository.LoadAsync();
                TryRead(current, out CultivationStats kept);
                return Result(false, "import_disabled", kept, today, current?.Json != null);
            }
            CultivationStats device;
            try
            {
                device = CultivationJsonSerializer.Deserialize(deviceJson ?? "").stats;
            }
            catch (CultivationJsonException)
            {
                return Result(false, "invalid_import", default, today);
            }
            int gain = CultivationRules.DailyGain;
            long trainings = (long)device.ExternalPower / gain + device.InternalPower / gain;
            if (device.ExternalPower % gain != 0 || device.InternalPower % gain != 0 || trainings > MaxImportedTrainings)
                return Result(false, "invalid_import", default, today);

            StoredCultivation stored = await repository.LoadAsync();
            if (stored?.Json != null)
            {
                TryRead(stored, out CultivationStats existing);
                return Result(false, "record_exists", existing, today, true);
            }
            var imported = new CultivationStats(device.ExternalPower, device.InternalPower, Math.Min(device.LastTrainingDate, today));
            try
            {
                await repository.SaveAsync(CultivationJsonSerializer.Serialize(imported), null);
            }
            catch (WriteConflictException)
            {
                return Result(false, "busy", default, today);
            }
            return Result(true, "imported", imported, today, true);
        }

        public async Task<TrainingResult> TrainAsync(string power)
        {
            int today = TrainingClock.KoreaDate(utcNow());
            if (power != External && power != Internal)
                return Result(false, "invalid_power", default, today);

            // One more try if another request wrote in between; the second read then sees
            // that write (and normally says "already trained today").
            try
            {
                return await TryTrainOnce(power, today);
            }
            catch (WriteConflictException)
            {
                try
                {
                    return await TryTrainOnce(power, today);
                }
                catch (WriteConflictException)
                {
                    return Result(false, "busy", default, today);
                }
            }
        }

        private async Task<TrainingResult> TryTrainOnce(string power, int today)
        {
            StoredCultivation stored = await repository.LoadAsync();
            if (!TryRead(stored, out CultivationStats before))
                return Result(false, "corrupt_save", default, today);
            if (CultivationRules.HasTrainedToday(before, today))
                return Result(false, "already_trained_today", before, today, true);

            CultivationStats after = power == External
                ? CultivationRules.AddExternalPower(before, today)
                : CultivationRules.AddInternalPower(before, today);
            await repository.SaveAsync(CultivationJsonSerializer.Serialize(after), stored?.WriteLock);
            return Result(true, "trained", after, today, true);
        }

        private static bool TryRead(StoredCultivation stored, out CultivationStats stats)
        {
            stats = default;
            if (stored?.Json == null)
                return true; // never trained
            try
            {
                stats = CultivationJsonSerializer.Deserialize(stored.Json).stats;
                return true;
            }
            catch (CultivationJsonException)
            {
                return false;
            }
        }

        private static TrainingResult Result(bool accepted, string reason, CultivationStats stats, int today, bool hasRecord = false) => new TrainingResult
        {
            accepted = accepted,
            reason = reason,
            externalPower = stats.ExternalPower,
            internalPower = stats.InternalPower,
            lastTrainingDate = stats.LastTrainingDate,
            today = today,
            trainedToday = CultivationRules.HasTrainedToday(stats, today),
            hasRecord = hasRecord,
        };
    }
}
