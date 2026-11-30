using System.Text.RegularExpressions;
using Game.Sim;
using Game.Sim.Battle;
using Game.Sim.Pvp;
using Game.Sim.Stroke;
using Game.Sim.Technique;
using ProjectM.Training;

namespace ProjectMTraining.Tests;

// In-memory pool and records for several players, with Cloud Save's write lock on the pool.
internal sealed class FakePvpWorld
{
    public PvpPool Pool = new PvpPool();
    public string PoolLock = "p0";
    private int poolVersion;
    public readonly Dictionary<string, (PvpRecord record, string last)> Records = new();
    public readonly Dictionary<string, int> InternalPower = new();
    public int PoolSaves;
    public int RecordSaves;
    public Action BeforePoolSave;

    public IPvpStore For(string playerId) => new Store(this, playerId);

    private sealed class Store : IPvpStore
    {
        private readonly FakePvpWorld w;
        private readonly string player;
        public Store(FakePvpWorld world, string playerId) { w = world; player = playerId; }

        public Task<StoredPool> LoadPoolAsync()
            => Task.FromResult(new StoredPool { Pool = PvpService.PoolFromJson(PvpService.PoolToJson(w.Pool)), WriteLock = w.PoolLock });

        public Task SavePoolAsync(PvpPool pool, string writeLock)
        {
            Action hook = w.BeforePoolSave;
            w.BeforePoolSave = null;
            hook?.Invoke();
            if (writeLock != w.PoolLock)
                throw new WriteConflictException("pool changed");
            w.Pool = pool;
            w.PoolLock = "p" + (++w.poolVersion);
            w.PoolSaves++;
            return Task.CompletedTask;
        }

        public Task<StoredRecord> LoadRecordAsync()
        {
            w.Records.TryGetValue(player, out var r);
            return Task.FromResult(new StoredRecord { Record = r.record, LastOpponent = r.last });
        }

        public Task SaveRecordAsync(PvpRecord record, string lastOpponent)
        {
            w.Records[player] = (record, lastOpponent);
            w.RecordSaves++;
            return Task.CompletedTask;
        }

        public Task<int> LoadInternalPowerAsync() => Task.FromResult(w.InternalPower.TryGetValue(player, out int p) ? p : 0);
    }
}

// Techniques drawn the way the workshop saves them: 24 points in frame centimetres (raw = cm * 1000).
internal static class Draw
{
    public const int Points = 24;

    public static List<StrokePoint> Line(double x0, double y0, double x1, double y1)
    {
        var pts = new List<StrokePoint>();
        for (int i = 0; i < Points; i++)
        {
            double t = i / (double)(Points - 1);
            pts.Add(new StrokePoint((long)Math.Round((x0 + (x1 - x0) * t) * 1000), (long)Math.Round((y0 + (y1 - y0) * t) * 1000)));
        }
        return pts;
    }

    // A closed loop (a 찌르기): a circle of this radius.
    public static List<StrokePoint> Loop(double radius)
    {
        var pts = new List<StrokePoint>();
        for (int i = 0; i < Points; i++)
        {
            double a = 2 * Math.PI * i / (Points - 1);
            pts.Add(new StrokePoint((long)Math.Round(Math.Cos(a) * radius * 1000), (long)Math.Round(Math.Sin(a) * radius * 1000)));
        }
        return pts;
    }

    // An equilateral triangle, apex up, drawn from the apex anticlockwise (the 삼재검법 shape).
    public static List<StrokePoint> Triangle(double side)
    {
        double h = side * Math.Sqrt(3) / 2;
        var corners = new[] { (0.0, h * 2 / 3), (-side / 2, -h / 3), (side / 2, -h / 3), (0.0, h * 2 / 3) };
        var pts = new List<StrokePoint>();
        for (int i = 0; i < Points; i++)
        {
            double t = i / (double)(Points - 1) * 3;
            int seg = Math.Min(2, (int)t);
            double f = t - seg;
            var (ax, ay) = corners[seg];
            var (bx, by) = corners[seg + 1];
            pts.Add(new StrokePoint((long)Math.Round((ax + (bx - ax) * f) * 1000), (long)Math.Round((ay + (by - ay) * f) * 1000)));
        }
        return pts;
    }

    // 10 turns: slashes in several directions, a loop, and two counters, built like the workshop.
    public static string Technique(int variant = 0, int counters = 2, int internalPower = 0, bool hiddenTriangle = false)
    {
        var b = new TechniqueBuilder { InternalPower = internalPower };
        for (int turn = 0; turn < TechniqueBuilder.MaxTurns; turn++)
        {
            List<StrokePoint> pts;
            if (hiddenTriangle && turn == 3)
                pts = Triangle(3.0);
            else if ((turn + variant) % 4 == 1)
                pts = Loop(0.6 + 0.1 * ((turn + variant) % 3));
            else
            {
                double ang = (turn * 37 + variant * 53) % 360 * Math.PI / 180;
                double len = 1.5 + (turn + variant) % 5 * 0.7;
                pts = Line(-Math.Cos(ang) * len / 2, -Math.Sin(ang) * len / 2, Math.Cos(ang) * len / 2, Math.Sin(ang) * len / 2);
            }
            bool counter = turn >= TechniqueBuilder.MaxTurns - counters;
            TechniqueAddResult added = hiddenTriangle && turn == 3
                ? b.TryAddStep(false, StrokeAnalyzer.Analyze(pts), pts, "triangle", HiddenTechniqueMove.Thrust)
                : b.TryAddStep(counter, StrokeAnalyzer.Analyze(pts), pts);
            if (added != TechniqueAddResult.Success)
                throw new InvalidOperationException(added.ToString());
        }
        return TechniqueJsonSerializer.Serialize(b);
    }
}

public class PvpEntryValidatorTests
{
    [Test]
    public void AWorkshopTechnique_IsAccepted()
    {
        EntryCheck c = PvpEntryValidator.Check(Draw.Technique(), 0);
        Assert.That(c.Accepted, Is.True, c.Detail);
        Assert.That(c.Recalculated, Is.EqualTo(0));
        Assert.That(c.Steps.Count, Is.EqualTo(10));
    }

    [Test]
    public void ABigThrustAreaWrittenIntoTheFile_IsMeasuredAgainFromThePoints()
    {
        string json = Draw.Technique();
        string tampered = Regex.Replace(json, "\"area\": \\d+", "\"area\": 999999999");
        Assert.That(tampered, Is.Not.EqualTo(json));

        EntryCheck c = PvpEntryValidator.Check(tampered, 0);

        Assert.That(c.Accepted, Is.True);
        Assert.That(c.Recalculated, Is.GreaterThan(0));
        foreach (TechniqueStep s in c.Steps)
        {
            if (s.Stroke.Type == StrokeType.Thrust)
                Assert.That(s.Stroke.Area.Raw, Is.EqualTo(StrokeAnalyzer.Analyze(s.RawPoints).Area.Raw));
        }
        Assert.That(c.Json, Does.Not.Contain("999999999"));
    }

    [Test]
    public void ASavedJudgementThatDisagreesWithThePoints_IsReplacedByThePoints()
    {
        string json = Draw.Technique();
        // A straight slash saved as much longer than its points.
        string tampered = new Regex("\"length\": \\d+").Replace(json, "\"length\": 11000", 1);
        EntryCheck c = PvpEntryValidator.Check(tampered, 0);

        Assert.That(c.Accepted, Is.True);
        Assert.That(c.Recalculated, Is.EqualTo(1));
        TechniqueStep first = c.Steps.First(s => s.Stroke.Type == StrokeType.Slash);
        Assert.That(first.Stroke.Length.Raw, Is.EqualTo(StrokeAnalyzer.Analyze(first.RawPoints).Length.Raw));
    }

    [Test]
    public void AStrokeLongerThan12cm_IsRefused()
    {
        var b = new TechniqueBuilder();
        for (int i = 0; i < 10; i++)
        {
            // The builder itself does not measure; a 13 cm line (beyond the frame, as an edited file would have).
            List<StrokePoint> pts = i == 5 ? Draw.Line(-6.5, 0, 6.5, 0) : Draw.Line(-1, 0, 1, 0);
            b.TryAddStep(false, StrokeAnalyzer.Analyze(pts), pts);
        }
        EntryCheck c = PvpEntryValidator.Check(TechniqueJsonSerializer.Serialize(b), 0);
        Assert.That(c.Accepted, Is.False);
        Assert.That(c.Reason, Is.EqualTo("too_long"));
        Assert.That(c.Detail, Does.Contain("turn 5"));
    }

    [Test]
    public void ExactlyTheLengthLimit_IsAccepted()
    {
        var b = new TechniqueBuilder();
        for (int i = 0; i < 10; i++)
        {
            List<StrokePoint> pts = Draw.Line(-6, 0, 6, 0);
            b.TryAddStep(false, StrokeAnalyzer.Analyze(pts), pts);
        }
        Assert.That(PvpEntryValidator.Check(TechniqueJsonSerializer.Serialize(b), 0).Accepted, Is.True);
    }

    [Test]
    public void AThirdCounter_IsRefused()
    {
        string json = Draw.Technique(counters: 2);
        // Turn the first ordinary turn into a counter as well.
        string tampered = new Regex("\"isCounter\": false").Replace(json, "\"isCounter\": true", 1);
        EntryCheck c = PvpEntryValidator.Check(tampered, 0);
        Assert.That(c.Accepted, Is.False);
        Assert.That(c.Reason, Is.EqualTo("counter_limit"));
    }

    [Test]
    public void TooFewTurns_IsRefused()
    {
        var b = new TechniqueBuilder();
        List<StrokePoint> pts = Draw.Line(-1, 0, 1, 0);
        b.TryAddStep(false, StrokeAnalyzer.Analyze(pts), pts);
        EntryCheck c = PvpEntryValidator.Check(TechniqueJsonSerializer.Serialize(b), 0);
        Assert.That(c.Reason, Is.EqualTo("turn_count"));
    }

    [Test]
    public void PointsFarOutsideTheFrame_AreRefused()
    {
        string json = Draw.Technique();
        string tampered = new Regex("\"x\": -?\\d+").Replace(json, "\"x\": 90000", 1);
        Assert.That(PvpEntryValidator.Check(tampered, 0).Reason, Is.EqualTo("out_of_frame"));
    }

    [Test]
    public void Garbage_IsRefused()
    {
        Assert.That(PvpEntryValidator.Check("{not json", 0).Reason, Is.EqualTo("unreadable"));
        Assert.That(PvpEntryValidator.Check(null, 0).Reason, Is.EqualTo("unreadable"));
    }

    [Test]
    public void AHiddenTurn_NeedsTheServersInternalPower()
    {
        string json = Draw.Technique(internalPower: HiddenTechniques.SamjaeCost, hiddenTriangle: true);
        Assert.That(PvpEntryValidator.Check(json, HiddenTechniques.SamjaeCost).Accepted, Is.True);

        EntryCheck poor = PvpEntryValidator.Check(json, 0);
        Assert.That(poor.Accepted, Is.False);
        Assert.That(poor.Reason, Is.EqualTo("hidden_cost"));
    }

    [Test]
    public void AHiddenTurnNotDrawnAsItsShape_IsRefused()
    {
        string json = Draw.Technique(internalPower: 100, hiddenTriangle: true);
        // Swap the triangle's points for a straight line's.
        var steps = TechniqueJsonSerializer.Deserialize(json).steps;
        var b = new TechniqueBuilder { InternalPower = 100 };
        foreach (TechniqueStep s in steps)
        {
            IReadOnlyList<StrokePoint> pts = s.IsHidden ? Draw.Line(-1, -1, 1, 1) : s.RawPoints;
            b.TryAddStep(s.IsCounter, StrokeAnalyzer.Analyze(pts), pts, s.HiddenTechniqueId, s.HiddenMove);
        }
        EntryCheck c = PvpEntryValidator.Check(TechniqueJsonSerializer.Serialize(b), 100);
        Assert.That(c.Accepted, Is.False);
        Assert.That(c.Reason, Is.EqualTo("hidden_shape"));
    }

    [Test]
    public void AHiddenCounter_IsRefused()
    {
        string json = Draw.Technique(internalPower: 100, hiddenTriangle: true, counters: 0);
        string tampered = Regex.Replace(json, "\"isCounter\": false,(\\s*)\"hiddenTechnique\"", "\"isCounter\": true,$1\"hiddenTechnique\"");
        Assert.That(tampered, Is.Not.EqualTo(json));
        EntryCheck c = PvpEntryValidator.Check(tampered, 100);
        Assert.That(c.Accepted, Is.False);
    }
}

public class PvpServiceTests
{
    private static PvpService Service(FakePvpWorld w, string player, int pickIndex = 0)
        => new PvpService(w.For(player), player, n => Math.Min(pickIndex, n - 1), () => 1000);

    [Test]
    public async Task SetEntry_KeepsOneEntryPerPlayer_NewerReplacesOlder()
    {
        var w = new FakePvpWorld();
        Assert.That((await Service(w, "A").SetEntryAsync(Draw.Technique(0))).accepted, Is.True);
        Assert.That((await Service(w, "B").SetEntryAsync(Draw.Technique(1))).accepted, Is.True);
        Assert.That((await Service(w, "A").SetEntryAsync(Draw.Technique(2))).accepted, Is.True);

        Assert.That(w.Pool.entries.Count, Is.EqualTo(2));
        Assert.That(w.Pool.entries[0].key, Is.EqualTo(PvpService.KeyOf("A")));
        Assert.That(w.Pool.entries[0].technique, Is.EqualTo(PvpEntryValidator.Check(Draw.Technique(2), 0).Json));
    }

    [Test]
    public async Task SetEntry_RefusedEntryChangesNothing()
    {
        var w = new FakePvpWorld();
        EntryResult r = await Service(w, "A").SetEntryAsync("{bad");
        Assert.That(r.accepted, Is.False);
        Assert.That(r.reason, Is.EqualTo("unreadable"));
        Assert.That(w.PoolSaves, Is.EqualTo(0));
    }

    [Test]
    public async Task SetEntry_RetriesOnceWhenThePoolChangedInBetween()
    {
        var w = new FakePvpWorld();
        await Service(w, "B").SetEntryAsync(Draw.Technique(1));
        w.BeforePoolSave = () => w.PoolLock = "changed";
        EntryResult r = await Service(w, "A").SetEntryAsync(Draw.Technique(0));
        Assert.That(r.accepted, Is.True);
        Assert.That(w.Pool.entries.Select(e => e.key), Is.EquivalentTo(new[] { PvpService.KeyOf("A"), PvpService.KeyOf("B") }));
    }

    [Test]
    public async Task Spar_WithoutAnEntry_SaysSo()
    {
        var w = new FakePvpWorld();
        SparResult r = await Service(w, "A").SparAsync();
        Assert.That(r.ok, Is.False);
        Assert.That(r.reason, Is.EqualTo("no_entry"));
        Assert.That(w.RecordSaves, Is.EqualTo(0));
    }

    [Test]
    public async Task Opponent_IsNeverTheSelfNorTheLastOpponent()
    {
        var w = new FakePvpWorld();
        foreach (string p in new[] { "A", "B", "C" })
            await Service(w, p).SetEntryAsync(Draw.Technique(p[0]));
        w.Records["A"] = (default, PvpService.KeyOf("B"));

        for (int pickIndex = 0; pickIndex < 5; pickIndex++)
        {
            var svc = Service(w, "A", pickIndex);
            var (key, name, kind, _) = svc.PickOpponent(w.Pool.entries, PvpService.KeyOf("B"));
            Assert.That(kind, Is.EqualTo("player"));
            Assert.That(key, Is.EqualTo(PvpService.KeyOf("C")));
            Assert.That(name, Is.EqualTo(PvpService.NameOf(PvpService.KeyOf("C"))));
        }
    }

    [Test]
    public async Task NoOtherPlayer_FallsBackToTheFixedAiPool_NotTheLastAi()
    {
        var w = new FakePvpWorld();
        await Service(w, "A").SetEntryAsync(Draw.Technique());
        for (int pickIndex = 0; pickIndex < 10; pickIndex++)
        {
            var (key, name, kind, steps) = Service(w, "A", pickIndex).PickOpponent(w.Pool.entries, "ai:0");
            Assert.That(kind, Is.EqualTo("ai"));
            Assert.That(key, Is.Not.EqualTo("ai:0"));
            Assert.That(name, Does.StartWith("무인 "));
            Assert.That(steps.Count, Is.EqualTo(10));
        }
        // Only the last opponent among the others: AI as well.
        await Service(w, "B").SetEntryAsync(Draw.Technique(1));
        var only = Service(w, "A").PickOpponent(w.Pool.entries, PvpService.KeyOf("B"));
        Assert.That(only.kind, Is.EqualTo("ai"));
    }

    [Test]
    public async Task ServerJudgement_EqualsTheClientsReplay_OverManyBattles()
    {
        var w = new FakePvpWorld();
        for (int v = 0; v < 6; v++)
            await Service(w, "P" + v).SetEntryAsync(Draw.Technique(v * 7, counters: v % 3));

        int battles = 0;
        for (int v = 0; v < 6; v++)
        {
            for (int pickIndex = 0; pickIndex < 6; pickIndex++)
            {
                w.Records.Remove("P" + v);
                SparResult r = await Service(w, "P" + v, pickIndex).SparAsync();
                Assert.That(r.ok, Is.True);
                // What the client does with the response: parse both and simulate, 100/100.
                BattleResult replay = BattleSimulator.Simulate(TechniqueJsonSerializer.Deserialize(r.myTechnique).steps,
                    TechniqueJsonSerializer.Deserialize(r.opponentTechnique).steps, CombatStats.Default, CombatStats.Default);
                Assert.That(replay.Outcome.ToString(), Is.EqualTo(r.outcome));
                Assert.That(replay.FinalHpA, Is.EqualTo(r.finalHpA));
                Assert.That(replay.FinalHpB, Is.EqualTo(r.finalHpB));
                battles++;
            }
        }
        // AI opponents too.
        var lone = new FakePvpWorld();
        await Service(lone, "L").SetEntryAsync(Draw.Technique(3));
        for (int pickIndex = 0; pickIndex < 9; pickIndex++)
        {
            lone.Records.Remove("L");
            SparResult r = await Service(lone, "L", pickIndex).SparAsync();
            Assert.That(r.opponentKind, Is.EqualTo("ai"));
            BattleResult replay = PvpService.Judge(r.myTechnique, r.opponentTechnique);
            Assert.That(replay.Outcome.ToString(), Is.EqualTo(r.outcome));
            Assert.That(replay.FinalHpB, Is.EqualTo(r.finalHpB));
            battles++;
        }
        Assert.That(battles, Is.EqualTo(45));
    }

    [Test]
    public async Task TheJudgedTechnique_IsTheCheckedOne_InBattleUnits()
    {
        var w = new FakePvpWorld();
        string tampered = Regex.Replace(Draw.Technique(), "\"area\": \\d+", "\"area\": 999999999");
        await Service(w, "A").SetEntryAsync(tampered);
        SparResult r = await Service(w, "A").SparAsync();
        var sent = TechniqueJsonSerializer.Deserialize(r.myTechnique).steps;
        var expected = StrokeUnits.CmToCanvas(PvpEntryValidator.Check(tampered, 0).Steps);
        for (int i = 0; i < 10; i++)
            Assert.That(sent[i].Stroke.Area.Raw, Is.EqualTo(expected[i].Stroke.Area.Raw));
    }

    [Test]
    public async Task Record_IsWrittenByTheServerAfterEveryBattle()
    {
        var w = new FakePvpWorld();
        await Service(w, "A").SetEntryAsync(Draw.Technique(0));
        await Service(w, "B").SetEntryAsync(Draw.Technique(5));
        int expectedTotal = 0;
        for (int i = 0; i < 3; i++)
        {
            w.Records.TryGetValue("A", out var before);
            if (before.last == PvpService.KeyOf("B"))
                w.Records["A"] = (before.record, null);
            SparResult r = await Service(w, "A").SparAsync();
            expectedTotal++;
            PvpRecord rec = w.Records["A"].record;
            Assert.That(rec.Wins + rec.Losses + rec.Draws, Is.EqualTo(expectedTotal));
            Assert.That((r.wins, r.losses, r.draws), Is.EqualTo((rec.Wins, rec.Losses, rec.Draws)));
        }
        Assert.That(w.Records.ContainsKey("B"), Is.False, "only the requester's record changes");
    }

    [Test]
    public async Task Record_StartsFromZero()
    {
        var w = new FakePvpWorld();
        PvpStatusResult s = await Service(w, "A").GetStatusAsync();
        Assert.That(s.hasEntry, Is.False);
        Assert.That(s.wins + s.losses + s.draws, Is.EqualTo(0));
    }

    [Test]
    public async Task Responses_NeverCarryAPlayerId()
    {
        var w = new FakePvpWorld();
        await Service(w, "player-id-AAAA").SetEntryAsync(Draw.Technique(0));
        await Service(w, "player-id-BBBB").SetEntryAsync(Draw.Technique(1));
        SparResult r = await Service(w, "player-id-AAAA").SparAsync();
        string all = System.Text.Json.JsonSerializer.Serialize(r) + PvpService.PoolToJson(w.Pool);
        Assert.That(all, Does.Not.Contain("player-id"));
        Assert.That(r.opponentName, Is.EqualTo(PvpService.NameOf(PvpService.KeyOf("player-id-BBBB"))));
    }
}

public class ImportSwitchTests
{
    [Test]
    public async Task WithImportOff_ANewPlayerStartsFromZero()
    {
        var repo = new FakeRepository();
        var service = new TrainingService(repo, () => new DateTime(2026, 11, 30, 3, 0, 0, DateTimeKind.Utc), importEnabled: false);

        TrainingResult r = await service.ImportAsync(Game.Sim.Cultivation.CultivationJsonSerializer.Serialize(new Game.Sim.Cultivation.CultivationStats(40, 100, 20261127)));

        Assert.That(r.accepted, Is.False);
        Assert.That(r.reason, Is.EqualTo("import_disabled"));
        Assert.That(r.internalPower + r.externalPower, Is.EqualTo(0));
        Assert.That(repo.Saves, Is.EqualTo(0));
        TrainingResult status = await service.GetStatusAsync();
        Assert.That(status.hasRecord, Is.False);
        Assert.That(status.internalPower, Is.EqualTo(0));
    }
}

// The workshop and the server judge hidden shapes with the same rule on the same saved points
// (Game.Shared.HiddenShapeRule), so whatever the workshop offers as a hidden turn, the server
// accepts. Shapes modelled on a real slot (not the slot file itself): five 삼재검법 turns with
// three different moves, ordinary slashes and an ordinary loop.
public class WorkshopServerAgreementTests
{
    // A hand-drawn triangle: corners nudged and the sides wobbling, 24 saved points.
    private static List<StrokePoint> WobblyTriangle(double side, int seed, double wobble)
    {
        var rng = new Random(seed);
        double h = side * Math.Sqrt(3) / 2;
        var corners = new[] { (0.0, h * 2 / 3), (-side / 2, -h / 3), (side / 2, -h / 3) };
        for (int i = 0; i < 3; i++)
            corners[i] = (corners[i].Item1 + (rng.NextDouble() - 0.5) * wobble, corners[i].Item2 + (rng.NextDouble() - 0.5) * wobble);
        var loop = new[] { corners[0], corners[1], corners[2], corners[0] };
        var pts = new List<StrokePoint>();
        for (int i = 0; i < Draw.Points; i++)
        {
            double t = i / (double)(Draw.Points - 1) * 3;
            int seg = Math.Min(2, (int)t);
            double f = t - seg;
            double x = loop[seg].Item1 + (loop[seg + 1].Item1 - loop[seg].Item1) * f + (rng.NextDouble() - 0.5) * wobble * 0.3;
            double y = loop[seg].Item2 + (loop[seg + 1].Item2 - loop[seg].Item2) * f + (rng.NextDouble() - 0.5) * wobble * 0.3;
            pts.Add(new StrokePoint((long)Math.Round(x * 1000), (long)Math.Round(y * 1000)));
        }
        return pts;
    }

    // Like the real slot: turns 0,4,6,7,9 are hidden triangles (Vertical, Horizontal, Horizontal,
    // Thrust, Thrust), 1,2,5,8 slashes of ~3 cm, 3 an ordinary ~6.7 cm loop.
    private static string RealLikeSlot(int seed)
    {
        var moves = new Dictionary<int, HiddenTechniqueMove>
        {
            [0] = HiddenTechniqueMove.VerticalSlash, [4] = HiddenTechniqueMove.HorizontalSlash, [6] = HiddenTechniqueMove.HorizontalSlash,
            [7] = HiddenTechniqueMove.Thrust, [9] = HiddenTechniqueMove.Thrust,
        };
        var b = new TechniqueBuilder { InternalPower = 150 };
        for (int turn = 0; turn < 10; turn++)
        {
            List<StrokePoint> pts = moves.ContainsKey(turn) ? WobblyTriangle(1.9, seed * 31 + turn, 0.15)
                : turn == 3 ? Draw.Loop(1.07)
                : Draw.Line(-1.5, -0.2 * turn, 1.5, 0.1 * turn);
            // What the workshop does: recognise on the saved points, offer the hidden turn.
            bool offered = moves.ContainsKey(turn) && Game.Shared.HiddenShapeRule.IsDrawnAs(pts, "triangle");
            TechniqueAddResult added = offered
                ? b.TryAddStep(false, StrokeAnalyzer.Analyze(pts), pts, "triangle", moves[turn])
                : b.TryAddStep(false, StrokeAnalyzer.Analyze(pts), pts);
            Assert.That(added, Is.EqualTo(TechniqueAddResult.Success));
        }
        return TechniqueJsonSerializer.Serialize(b);
    }

    [Test]
    public void ARealLikeSlot_PassesWithTheAccountsInternalPower()
    {
        string json = RealLikeSlot(1);
        int hidden = TechniqueJsonSerializer.Deserialize(json).steps.Count(s => s.IsHidden);
        Assert.That(hidden, Is.EqualTo(5), "all five triangles recognised");

        EntryCheck c = PvpEntryValidator.Check(json, 150);
        Assert.That(c.Accepted, Is.True, c.Detail);
        Assert.That(c.Recalculated, Is.EqualTo(0));

        EntryCheck poor = PvpEntryValidator.Check(json, 20);
        Assert.That(poor.Reason, Is.EqualTo("hidden_cost"), "5 turns x 5 내공 = 25");
    }

    [Test]
    public void EveryHiddenTurnTheWorkshopOffers_TheServerAccepts()
    {
        int offered = 0, notOffered = 0;
        for (int seed = 0; seed < 300; seed++)
        {
            // From clean to badly drawn, so some land near the recognition threshold.
            List<StrokePoint> pts = WobblyTriangle(1.5 + seed % 5 * 0.2, seed, 0.1 + seed % 7 * 0.12);
            var b = new TechniqueBuilder { InternalPower = 5 };
            bool workshopOffers = Game.Shared.HiddenShapeRule.IsDrawnAs(pts, "triangle");
            if (workshopOffers)
            {
                offered++;
                b.TryAddStep(false, StrokeAnalyzer.Analyze(pts), pts, "triangle", HiddenTechniqueMove.Thrust);
            }
            else
            {
                notOffered++;
                b.TryAddStep(false, StrokeAnalyzer.Analyze(pts), pts);
            }
            for (int t = 1; t < 10; t++)
            {
                List<StrokePoint> line = Draw.Line(-1, 0, 1, 0.1 * t);
                b.TryAddStep(false, StrokeAnalyzer.Analyze(line), line);
            }
            EntryCheck c = PvpEntryValidator.Check(TechniqueJsonSerializer.Serialize(b), 5);
            Assert.That(c.Accepted, Is.True, $"seed {seed}: {c.Reason} {c.Detail}");
        }
        Assert.That(offered, Is.GreaterThan(0));
        Assert.That(notOffered, Is.GreaterThan(0), "the set reaches past the threshold");
    }

    [Test]
    public void AHiddenTurnTheWorkshopWouldNotOffer_IsRefused()
    {
        for (int seed = 0; seed < 300; seed++)
        {
            List<StrokePoint> pts = WobblyTriangle(1.5, seed, 0.1 + seed % 7 * 0.12);
            if (Game.Shared.HiddenShapeRule.IsDrawnAs(pts, "triangle"))
                continue;
            var b = new TechniqueBuilder { InternalPower = 5 };
            b.TryAddStep(false, StrokeAnalyzer.Analyze(pts), pts, "triangle", HiddenTechniqueMove.Thrust);
            for (int t = 1; t < 10; t++)
            {
                List<StrokePoint> line = Draw.Line(-1, 0, 1, 0.1 * t);
                b.TryAddStep(false, StrokeAnalyzer.Analyze(line), line);
            }
            Assert.That(PvpEntryValidator.Check(TechniqueJsonSerializer.Serialize(b), 5).Reason, Is.EqualTo("hidden_shape"));
            return;
        }
        Assert.Fail("no shape below the threshold was generated");
    }
}
