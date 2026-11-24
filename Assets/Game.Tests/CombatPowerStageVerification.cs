using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using Game.Client.Stage;
using Game.Client.Story;
using Game.Sim.Ai;
using Game.Sim.Battle;
using Game.Sim.Progress;
using Game.Sim.Technique;
using NUnit.Framework;

namespace Game.Tests
{
    // Checks the shipped combat-power numbers with the real BattleSimulator: 2,000 random player
    // techniques (the generator and seeds of CombatPowerFormulaSimulation) against every 수련 stage
    // and story battle, with the player at the recommended power, 1.5x and 0.5x of it.
    // [Explicit]: never part of "Run All"; run it by name. Writes Temp/CombatPowerStageVerification.txt.
    [TestFixture]
    [Explicit("Balance verification; run by name.")]
    public class CombatPowerStageVerification
    {
        private const int Games = 2000;
        private const ulong PlayerSeedBase = 0xC0FFEE0100000000UL;
        private const ulong RivalSeedBase = 0xC0FFEE0200000000UL;
        private const int MinSlashCm = 1500;

        private struct Tally
        {
            public int Win, Draw, Loss, Early;
            public long Turns;
            public int N => Win + Draw + Loss;
            public double WinPct => 100.0 * Win / N;
            public double DrawPct => 100.0 * Draw / N;
            public double LossPct => 100.0 * Loss / N;
            public double AvgTurns => (double)Turns / N;
            public double EarlyPct => 100.0 * Early / N;

            public void Add(BattleResult r)
            {
                if (r.Outcome == BattleOutcome.WinA) Win++;
                else if (r.Outcome == BattleOutcome.WinB) Loss++;
                else Draw++;
                Turns += r.Events.Count;
                // Ended by a knockout before the last turn.
                if (r.Events.Count < BattleSimulator.TurnsPerBattle)
                    Early++;
            }

            public void Add(Tally t)
            {
                Win += t.Win; Draw += t.Draw; Loss += t.Loss; Early += t.Early; Turns += t.Turns;
            }
        }

        private static List<TechniqueStep>[] Pool(ulong seedBase)
        {
            int fallbacks = 0;
            var pool = new List<TechniqueStep>[Games];
            for (int i = 0; i < Games; i++)
            {
                List<TechniqueStep> cm = CombatPowerFormulaSimulation.RandomTechniqueCm(seedBase + (ulong)i, MinSlashCm,
                    (int)Game.Sim.Stroke.StrokeUnits.MaxStrokeLengthCmRaw, ref fallbacks);
                pool[i] = StageSelectController.PlayerStepsForBattle(cm);
            }
            Assert.AreEqual(0, fallbacks, "random techniques that fell back to the spiral");
            return pool;
        }

        private static Tally Run(List<TechniqueStep>[] players, CombatStats playerStats, IReadOnlyList<TechniqueStep> enemy, CombatStats enemyStats)
        {
            var tally = new Tally();
            foreach (List<TechniqueStep> player in players)
                tally.Add(BattleSimulator.Simulate(player, enemy, playerStats, enemyStats));
            return tally;
        }

        private static string F(double v) => v.ToString("F1").PadLeft(5);
        private static string P(int permille) => (permille / 1000.0).ToString("F2");

        // One row: the player at 1.0x / 1.5x / 0.5x of the recommended power.
        private static string StageRow(string label, AiDifficulty difficulty, int recommended, CombatStats enemy,
            List<TechniqueStep>[] players, IReadOnlyList<TechniqueStep> ai, ref Tally total)
        {
            Tally at = Run(players, CombatPowerRules.StatsForPower(recommended), ai, enemy);
            Tally high = Run(players, CombatPowerRules.StatsForPower(recommended * 3 / 2), ai, enemy);
            Tally low = Run(players, CombatPowerRules.StatsForPower(recommended / 2), ai, enemy);
            // A player who never trained: 100 / 100, combat power 1.
            Tally untrained = Run(players, CombatStats.Default, ai, enemy);
            total.Add(at);
            string flag = at.WinPct < 70 ? "  LOW" : at.WinPct > 88 ? "  HIGH" : "";
            return $"{label,-6} {difficulty,-6} rec {P(recommended)}  enemy {enemy.InternalPower,3}/{enemy.ExternalPower,-3} (power {P(CombatPowerRules.PowerPermille(enemy))})  "
                + $"player {CombatPowerRules.StatsForPower(recommended).InternalPower,3}  "
                + $"win@rec {F(at.WinPct)} (draw {F(at.DrawPct)})  @1.5x {F(high.WinPct)}  @0.5x {F(low.WinPct)}  "
                + $"untrained {F(untrained.WinPct)}  turns {at.AvgTurns:F2}  early {F(at.EarlyPct)}%{flag}";
        }

        // Each battle of a series on its own, and how many of the random techniques win them all
        // (the same technique fights every round, as a player who keeps one slot would).
        public static double SeriesWinPercent(StoryStage stage, List<TechniqueStep>[] players, CombatStats player, int[] enemyPowers, double[] perRound)
        {
            var ais = new List<TechniqueStep>[stage.BattleCount];
            var enemies = new CombatStats[stage.BattleCount];
            for (int b = 0; b < ais.Length; b++)
            {
                StageDefinition aiStage = StageCatalog.Get(stage.battles[b].aiStage);
                ais[b] = AiTechniqueGenerator.Generate(aiStage.Difficulty, aiStage.Seed);
                enemies[b] = enemyPowers != null ? CombatPowerRules.StatsForPower(enemyPowers[b]) : stage.EnemyStats(b);
            }

            var roundWins = new int[ais.Length];
            int all = 0;
            foreach (List<TechniqueStep> technique in players)
            {
                bool every = true;
                for (int b = 0; b < ais.Length; b++)
                {
                    if (BattleSimulator.Simulate(technique, ais[b], player, enemies[b]).Outcome == BattleOutcome.WinA)
                        roundWins[b]++;
                    else
                        every = false;
                }
                if (every)
                    all++;
            }
            if (perRound != null)
            {
                for (int b = 0; b < ais.Length; b++)
                    perRound[b] = 100.0 * roundWins[b] / players.Length;
            }
            return 100.0 * all / players.Length;
        }

        private static string SeriesLine(StoryStage stage, List<TechniqueStep>[] players, CombatStats player)
        {
            var perRound = new double[stage.BattleCount];
            double all = SeriesWinPercent(stage, players, player, null, perRound);
            var line = new StringBuilder($"all {stage.BattleCount} won {F(all)}%");
            for (int b = 0; b < perRound.Length; b++)
            {
                CombatStats enemy = stage.EnemyStats(b);
                line.Append($"  | {stage.battles[b].enemy} ai{stage.battles[b].aiStage} {enemy.InternalPower}/{enemy.ExternalPower} (power {P(CombatPowerRules.PowerPermille(enemy))}): {F(perRound[b])}");
            }
            return line.ToString();
        }

        public static List<TechniqueStep>[] PlayerPool() => Pool(PlayerSeedBase);

        // Finds the three enemy powers of the 2-5 series: they keep the ratio 9 : 10 : 11 (the
        // later opponent the stronger) and are scaled so that a random technique at the stage's
        // recommended power wins all three as close to 80% of the time as the scale allows.
        // Writes Temp/StorySeriesTuning.txt; the result goes into StoryPart1Setup by hand.
        [Test]
        [Timeout(1800000)]
        public void TuneSeriesEnemyPowers()
        {
            const double target = 80.0;
            var sb = new StringBuilder();
            List<TechniqueStep>[] players = Pool(PlayerSeedBase);
            StoryStage stage = StoryDataTests.Stage(StoryDataTests.LoadBook(), "2-5");
            CombatStats player = CombatPowerRules.StatsForPower(stage.recommendedPowerPermille);
            sb.AppendLine($"2-5 series, player at the recommended power {P(stage.recommendedPowerPermille)} ({player.InternalPower}/{player.ExternalPower}), {Games} random techniques.");
            sb.AppendLine("Enemy powers = middle * 0.9, middle, middle * 1.1. Searching the middle power (permille) for 80% all-three wins.");

            int[] PowersFor(int middle) => new[] { middle * 9 / 10, middle, middle * 11 / 10 };

            // The win rate falls as the enemies grow: bisect, then look at the neighbourhood.
            int low = 100;
            int high = 2000;
            while (high - low > 10)
            {
                int mid = (low + high) / 2;
                double win = SeriesWinPercent(stage, players, player, PowersFor(mid), null);
                sb.AppendLine($"middle {mid,4}: all three {F(win)}%");
                if (win >= target)
                    low = mid;
                else
                    high = mid;
            }

            int best = low;
            double bestGap = double.MaxValue;
            for (int middle = low - 20; middle <= high + 20; middle += 5)
            {
                var perRound = new double[3];
                double win = SeriesWinPercent(stage, players, player, PowersFor(middle), perRound);
                int[] powers = PowersFor(middle);
                sb.AppendLine($"middle {middle,4}: powers {powers[0]} / {powers[1]} / {powers[2]}  all three {F(win)}%  each {F(perRound[0])} / {F(perRound[1])} / {F(perRound[2])}");
                if (Math.Abs(win - target) < bestGap)
                {
                    bestGap = Math.Abs(win - target);
                    best = middle;
                }
            }
            int[] chosen = PowersFor(best);
            sb.AppendLine($"closest to {target}%: middle {best} -> {chosen[0]} / {chosen[1]} / {chosen[2]}");

            File.WriteAllText(Path.Combine("Temp", "StorySeriesTuning.txt"), sb.ToString());
            TestContext.WriteLine(sb.ToString());
        }

        [Test]
        [Timeout(1800000)]
        public void VerifyShippedStagePowers()
        {
            var clock = Stopwatch.StartNew();
            var sb = new StringBuilder();
            List<TechniqueStep>[] players = Pool(PlayerSeedBase);
            List<TechniqueStep>[] rivals = Pool(RivalSeedBase);
            sb.AppendLine($"Random player techniques: {Games} per condition, seeds {PlayerSeedBase:X}+i (rivals {RivalSeedBase:X}+i). Real BattleSimulator.");
            sb.AppendLine($"x = {CombatPowerRules.DamageScalePermille} permille; enemy divisor {CombatPowerRules.EnemyPowerDivisorTenths / 10.0}.");
            sb.AppendLine("Player stats: 내공 = 외공 = round(100 * sqrt(power)). Flagged at the recommended power: below 70% (LOW) or above 88% (HIGH). untrained = a 100/100 player.");
            sb.AppendLine();

            sb.AppendLine("== 수련 stages ==");
            var trainingTotal = new Tally();
            foreach (StageDefinition stage in StageCatalog.Stages)
            {
                List<TechniqueStep> ai = AiTechniqueGenerator.Generate(stage.Difficulty, stage.Seed);
                sb.AppendLine(StageRow($"st{stage.StageIndex}", stage.Difficulty, stage.RecommendedPowerPermille, stage.EnemyStats, players, ai, ref trainingTotal));
            }
            sb.AppendLine($"all 15 at the recommended power: win {F(trainingTotal.WinPct)}  turns {trainingTotal.AvgTurns:F2}  ends before turn 10 {F(trainingTotal.EarlyPct)}%");
            sb.AppendLine();

            sb.AppendLine("== Story battles (one row per stage that must be won; the 2-5 series is below) ==");
            StoryBook book = StoryDataTests.LoadBook();
            var storyTotal = new Tally();
            int storyRows = 0;
            foreach (StoryStage s in book.stages)
            {
                if (!s.HasBattle || s.Kind == StoryStageKind.Loss || s.BattleCount != 1)
                    continue;
                StageDefinition aiStage = StageCatalog.Get(s.battles[0].aiStage);
                List<TechniqueStep> ai = AiTechniqueGenerator.Generate(aiStage.Difficulty, aiStage.Seed);
                sb.AppendLine(StageRow($"{s.id}(ai{aiStage.StageIndex})", aiStage.Difficulty, s.recommendedPowerPermille, s.EnemyStats(0), players, ai, ref storyTotal)
                    + $"  {s.battles[0].enemy}");
                storyRows++;
            }
            sb.AppendLine($"all {storyRows} at the recommended power: win {F(storyTotal.WinPct)}  turns {storyTotal.AvgTurns:F2}  ends before turn 10 {F(storyTotal.EarlyPct)}%");
            sb.AppendLine();

            foreach (StoryStage s in book.stages)
            {
                if (s.BattleCount <= 1)
                    continue;
                sb.AppendLine($"== {s.id} series: {s.BattleCount} battles in a row, all must be won (rec {P(s.recommendedPowerPermille)}) ==");
                foreach (int percent in new[] { 100, 150, 50 })
                {
                    CombatStats player = CombatPowerRules.StatsForPower(s.recommendedPowerPermille * percent / 100);
                    sb.AppendLine($"player at {percent / 100.0:F1}x ({player.InternalPower}/{player.ExternalPower}): {SeriesLine(s, players, player)}");
                }
                sb.AppendLine($"untrained player (100/100): {SeriesLine(s, players, CombatStats.Default)}");
                sb.AppendLine();
            }

            foreach (StoryStage s in book.stages)
            {
                if (s.Kind != StoryStageKind.Loss)
                    continue;
                StageDefinition aiStage = StageCatalog.Get(s.battles[0].aiStage);
                List<TechniqueStep> ai = AiTechniqueGenerator.Generate(aiStage.Difficulty, aiStage.Seed);
                CombatStats enemy = s.EnemyStats(0);
                sb.AppendLine($"== {s.id} forced loss: {s.battles[0].enemy} (ai{aiStage.StageIndex} {aiStage.Difficulty}, enemy {enemy.InternalPower}/{enemy.ExternalPower}, power {P(CombatPowerRules.PowerPermille(enemy))}) ==");
                foreach (int power in new[] { 1000, 2000, 3000, 4000, 4410 })
                {
                    Tally t = Run(players, CombatPowerRules.StatsForPower(power), ai, enemy);
                    sb.AppendLine($"player power {P(power)}: win {F(t.WinPct)}  draw {F(t.DrawPct)}  loss {F(t.LossPct)}  turns {t.AvgTurns:F2}");
                }
                // The starter technique a new player would bring if they still had no slot.
                List<TechniqueStep> starter = StarterTechnique.Create();
                sb.AppendLine($"starter technique at power 1.00: {BattleSimulator.Simulate(starter, ai, CombatStats.Default, enemy).Outcome}");
                sb.AppendLine();
            }

            sb.AppendLine("== 1-1 with the starter technique (new player, 100/100) ==");
            {
                StoryStage first = StoryDataTests.Stage(book, "1-1");
                StageDefinition aiStage = StageCatalog.Get(first.battles[0].aiStage);
                BattleResult r = BattleSimulator.Simulate(StarterTechnique.Create(), AiTechniqueGenerator.Generate(aiStage.Difficulty, aiStage.Seed),
                    CombatStats.Default, first.EnemyStats(0));
                sb.AppendLine($"{r.Outcome}: player {r.FinalHpA}/{r.MaxHpA}, enemy {r.FinalHpB}/{r.MaxHpB}, {r.Events.Count} turns");
                sb.AppendLine();
            }

            sb.AppendLine("== Same combat power 1.0, different splits (row = A, column = B; A's win / draw / loss %) ==");
            var splits = new[] { new CombatStats(100, 100), new CombatStats(50, 200), new CombatStats(200, 50) };
            var fair = new Tally();
            foreach (CombatStats a in splits)
            {
                var line = new StringBuilder($"A {a.InternalPower,3}/{a.ExternalPower,-3} ");
                foreach (CombatStats b in splits)
                {
                    var t = new Tally();
                    for (int i = 0; i < Games; i++)
                        t.Add(BattleSimulator.Simulate(players[i], rivals[i], a, b));
                    line.Append($" | vs {b.InternalPower,3}/{b.ExternalPower,-3}: {F(t.WinPct)} / {F(t.DrawPct)} / {F(t.LossPct)}  turns {t.AvgTurns:F2} early {F(t.EarlyPct)}%");
                    if (a.InternalPower == 100 && b.InternalPower == 100)
                        fair = t;
                }
                sb.AppendLine(line.ToString());
            }
            sb.AppendLine($"비무 (100/100 both): turns {fair.AvgTurns:F2}, ends before turn 10 {F(fair.EarlyPct)}%");
            sb.AppendLine();
            sb.AppendLine($"Run time: {clock.Elapsed.TotalSeconds:F1} s");

            string path = Path.Combine("Temp", "CombatPowerStageVerification.txt");
            File.WriteAllText(path, sb.ToString());
            TestContext.WriteLine(sb.ToString());
        }
    }
}
