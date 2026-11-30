using Game.Sim.Cultivation;
using ProjectM.Training;

namespace ProjectMTraining.Tests;

// In-memory Cloud Save for one player, with Cloud Save's write lock behaviour.
internal sealed class FakeRepository : ICultivationRepository
{
    public string Json;
    public string Lock;
    public int Loads;
    public int Saves;
    private int version;
    // Runs right after the next load, before the save (another request sneaking in).
    public Action AfterLoad;

    public Task<StoredCultivation> LoadAsync()
    {
        Loads++;
        var stored = new StoredCultivation { Json = Json, WriteLock = Lock };
        Action hook = AfterLoad;
        AfterLoad = null;
        hook?.Invoke();
        return Task.FromResult(stored);
    }

    public Task SaveAsync(string json, string writeLock)
    {
        if (writeLock != Lock)
            throw new WriteConflictException("lock mismatch");
        Saves++;
        Json = json;
        Lock = "lock" + (++version);
        return Task.CompletedTask;
    }

    public CultivationStats Stats => Json == null ? default : CultivationJsonSerializer.Deserialize(Json).stats;
}

public class TrainingServiceTests
{
    private static DateTime Utc(int y, int mo, int d, int h, int mi, int s) => new DateTime(y, mo, d, h, mi, s, DateTimeKind.Utc);

    [Test]
    public void KoreaDate_ChangesAt15UtcAndCrossesMonthAndYear()
    {
        Assert.That(TrainingClock.KoreaDate(Utc(2026, 11, 30, 14, 59, 59)), Is.EqualTo(20261130));
        Assert.That(TrainingClock.KoreaDate(Utc(2026, 11, 30, 15, 0, 0)), Is.EqualTo(20261201));
        Assert.That(TrainingClock.KoreaDate(Utc(2026, 12, 31, 15, 0, 0)), Is.EqualTo(20270101));
        Assert.That(TrainingClock.KoreaDate(Utc(2028, 2, 28, 15, 0, 0)), Is.EqualTo(20280229));
        Assert.That(TrainingClock.KoreaDate(Utc(2026, 11, 29, 15, 0, 0)), Is.EqualTo(20261130), "midnight in Korea");
    }

    [Test]
    public async Task FirstTraining_IsAcceptedAndSaved()
    {
        var repo = new FakeRepository();
        var service = new TrainingService(repo, () => Utc(2026, 11, 30, 3, 0, 0));

        TrainingResult r = await service.TrainAsync("external");

        Assert.That(r.accepted, Is.True);
        Assert.That(r.reason, Is.EqualTo("trained"));
        Assert.That(r.externalPower, Is.EqualTo(CultivationRules.DailyGain));
        Assert.That(r.today, Is.EqualTo(20261130));
        Assert.That(r.trainedToday, Is.True);
        Assert.That(repo.Stats.ExternalPower, Is.EqualTo(10));
        Assert.That(repo.Stats.LastTrainingDate, Is.EqualTo(20261130));
    }

    [Test]
    public async Task SecondRequestTheSameDay_IsRejectedAndNothingChanges()
    {
        var repo = new FakeRepository();
        DateTime now = Utc(2026, 11, 30, 1, 0, 0);
        var service = new TrainingService(repo, () => now);
        await service.TrainAsync("internal");

        now = Utc(2026, 11, 30, 14, 59, 59); // 23:59:59 in Korea, same day
        TrainingResult second = await service.TrainAsync("external");

        Assert.That(second.accepted, Is.False);
        Assert.That(second.reason, Is.EqualTo("already_trained_today"));
        Assert.That(second.internalPower, Is.EqualTo(10));
        Assert.That(second.externalPower, Is.EqualTo(0));
        Assert.That(repo.Saves, Is.EqualTo(1));
    }

    [Test]
    public async Task NextKoreanDay_StartsAtUtc15()
    {
        var repo = new FakeRepository();
        DateTime now = Utc(2026, 11, 30, 14, 59, 59);
        var service = new TrainingService(repo, () => now);
        Assert.That((await service.TrainAsync("internal")).accepted, Is.True);

        now = Utc(2026, 11, 30, 15, 0, 0); // 00:00 on 12-01 in Korea
        TrainingResult next = await service.TrainAsync("internal");

        Assert.That(next.accepted, Is.True);
        Assert.That(next.internalPower, Is.EqualTo(20));
        Assert.That(next.lastTrainingDate, Is.EqualTo(20261201));
    }

    [Test]
    public async Task DeviceDateInTheSave_DoesNotDecideToday()
    {
        // The device said it trained "tomorrow" (clock moved forward): the server's day is not
        // that day, so training is judged by the server date alone.
        var repo = new FakeRepository { Json = CultivationJsonSerializer.Serialize(new CultivationStats(0, 30, 20261205)) };
        var service = new TrainingService(repo, () => Utc(2026, 11, 30, 3, 0, 0));

        TrainingResult r = await service.TrainAsync("internal");
        Assert.That(r.accepted, Is.True);
        Assert.That(r.lastTrainingDate, Is.EqualTo(20261130));

        TrainingResult again = await service.TrainAsync("internal");
        Assert.That(again.accepted, Is.False);
    }

    [Test]
    public async Task ExistingStats_AreKept()
    {
        var repo = new FakeRepository { Json = CultivationJsonSerializer.Serialize(new CultivationStats(40, 100, 20261127)), Lock = "l0" };
        var service = new TrainingService(repo, () => Utc(2026, 11, 30, 3, 0, 0));

        TrainingResult r = await service.TrainAsync("external");

        Assert.That(r.externalPower, Is.EqualTo(50));
        Assert.That(r.internalPower, Is.EqualTo(100));
    }

    [Test]
    public async Task UnknownPower_IsRejectedWithoutTouchingTheSave()
    {
        var repo = new FakeRepository();
        var service = new TrainingService(repo, () => Utc(2026, 11, 30, 3, 0, 0));

        TrainingResult r = await service.TrainAsync("both");

        Assert.That(r.accepted, Is.False);
        Assert.That(r.reason, Is.EqualTo("invalid_power"));
        Assert.That(repo.Loads, Is.EqualTo(0));
    }

    [Test]
    public async Task CorruptSave_IsNotOverwritten()
    {
        var repo = new FakeRepository { Json = "{broken" };
        var service = new TrainingService(repo, () => Utc(2026, 11, 30, 3, 0, 0));

        TrainingResult r = await service.TrainAsync("external");

        Assert.That(r.reason, Is.EqualTo("corrupt_save"));
        Assert.That(repo.Saves, Is.EqualTo(0));
        Assert.That(repo.Json, Is.EqualTo("{broken"));
    }

    [Test]
    public async Task TwoRequestsAtOnce_OnlyOneTrains()
    {
        var repo = new FakeRepository();
        var service = new TrainingService(repo, () => Utc(2026, 11, 30, 3, 0, 0));
        // Another request trains 내공 between this request's read and write.
        repo.AfterLoad = () => repo.SaveAsync(CultivationJsonSerializer.Serialize(new CultivationStats(0, 10, 20261130)), null).Wait();

        TrainingResult r = await service.TrainAsync("external");

        Assert.That(r.accepted, Is.False);
        Assert.That(r.reason, Is.EqualTo("already_trained_today"));
        Assert.That(repo.Stats.ExternalPower, Is.EqualTo(0));
        Assert.That(repo.Stats.InternalPower, Is.EqualTo(10));
    }

    [Test]
    public async Task Status_ReportsTodayWithoutSaving()
    {
        var repo = new FakeRepository { Json = CultivationJsonSerializer.Serialize(new CultivationStats(10, 0, 20261130)) };
        var service = new TrainingService(repo, () => Utc(2026, 11, 30, 3, 0, 0));

        TrainingResult r = await service.GetStatusAsync();

        Assert.That(r.accepted, Is.False);
        Assert.That(r.reason, Is.EqualTo("status"));
        Assert.That(r.trainedToday, Is.True);
        Assert.That(r.today, Is.EqualTo(20261130));
        Assert.That(repo.Saves, Is.EqualTo(0));
    }

    [Test]
    public async Task Status_ForANewPlayer_IsAllZero()
    {
        var service = new TrainingService(new FakeRepository(), () => Utc(2026, 11, 30, 3, 0, 0));
        TrainingResult r = await service.GetStatusAsync();
        Assert.That(r.trainedToday, Is.False);
        Assert.That(r.externalPower + r.internalPower + r.lastTrainingDate, Is.EqualTo(0));
    }
    [Test]
    public async Task Status_SaysWhetherARecordExists()
    {
        var empty = new TrainingService(new FakeRepository(), () => Utc(2026, 11, 30, 3, 0, 0));
        Assert.That((await empty.GetStatusAsync()).hasRecord, Is.False);
        var repo = new FakeRepository { Json = CultivationJsonSerializer.Serialize(new CultivationStats(10, 0, 20261129)) };
        Assert.That((await new TrainingService(repo, () => Utc(2026, 11, 30, 3, 0, 0)).GetStatusAsync()).hasRecord, Is.True);
    }

    [Test]
    public async Task Import_TakesTheDeviceStatsOnceWhenThereIsNoRecord()
    {
        var repo = new FakeRepository();
        var service = new TrainingService(repo, () => Utc(2026, 11, 30, 3, 0, 0));

        TrainingResult r = await service.ImportAsync(CultivationJsonSerializer.Serialize(new CultivationStats(40, 100, 20261127)));

        Assert.That(r.accepted, Is.True);
        Assert.That(r.reason, Is.EqualTo("imported"));
        Assert.That(repo.Stats.InternalPower, Is.EqualTo(100));
        Assert.That(repo.Stats.ExternalPower, Is.EqualTo(40));

        TrainingResult again = await service.ImportAsync(CultivationJsonSerializer.Serialize(new CultivationStats(990, 990, 0)));
        Assert.That(again.accepted, Is.False);
        Assert.That(again.reason, Is.EqualTo("record_exists"));
        Assert.That(repo.Stats.InternalPower, Is.EqualTo(100), "an import never overwrites");
        Assert.That(repo.Saves, Is.EqualTo(1));
    }

    [Test]
    public async Task Import_RefusesValuesNoPlayCouldProduce()
    {
        var repo = new FakeRepository();
        var service = new TrainingService(repo, () => Utc(2026, 11, 30, 3, 0, 0));

        Assert.That((await service.ImportAsync(CultivationJsonSerializer.Serialize(new CultivationStats(15, 0, 0)))).reason, Is.EqualTo("invalid_import"), "not whole trainings");
        Assert.That((await service.ImportAsync(CultivationJsonSerializer.Serialize(new CultivationStats(30000, 10000, 0)))).reason, Is.EqualTo("invalid_import"), "too many trainings");
        Assert.That((await service.ImportAsync("{broken")).reason, Is.EqualTo("invalid_import"));
        Assert.That((await service.ImportAsync(null)).reason, Is.EqualTo("invalid_import"));
        Assert.That(repo.Saves, Is.EqualTo(0));
    }

    [Test]
    public async Task Import_ClampsAFutureTrainingDateToToday()
    {
        var repo = new FakeRepository();
        var service = new TrainingService(repo, () => Utc(2026, 11, 30, 3, 0, 0));

        TrainingResult r = await service.ImportAsync(CultivationJsonSerializer.Serialize(new CultivationStats(10, 0, 20261225)));

        Assert.That(r.lastTrainingDate, Is.EqualTo(20261130));
        Assert.That(r.trainedToday, Is.True);
        Assert.That((await service.TrainAsync("internal")).accepted, Is.False);
    }
}
