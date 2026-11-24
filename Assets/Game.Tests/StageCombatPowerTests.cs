using System;
using Game.Client.Story;
using Game.Sim.Ai;
using Game.Sim.Battle;
using Game.Sim.Progress;
using NUnit.Framework;

namespace Game.Tests
{
    // Recommended combat power per stage (수련 and story) and the enemy stats derived from it.
    public class StageCombatPowerTests
    {
        // ---- Enemy stats from a recommended power ----

        [Test]
        public void EnemyDivisor_IsOnePointEight()
            => Assert.AreEqual(18, CombatPowerRules.EnemyPowerDivisorTenths);

        // stat = round(100 * sqrt(recommended / 1.8)); the 15 stage values, then round numbers.
        [TestCase(1000, 75)]
        [TestCase(1050, 76)]
        [TestCase(1103, 78)]
        [TestCase(1158, 80)]
        [TestCase(1216, 82)]
        [TestCase(1276, 84)]
        [TestCase(1340, 86)]
        [TestCase(1407, 88)]
        [TestCase(1477, 91)]
        [TestCase(1551, 93)]
        [TestCase(1629, 95)]
        [TestCase(1710, 97)]
        [TestCase(1796, 100)]
        [TestCase(1886, 102)]
        [TestCase(1980, 105)]
        [TestCase(1800, 100)]    // exactly 1
        [TestCase(2600, 120)]    // 1.4444 -> 120.19
        [TestCase(4200, 153)]    // 2.3333 -> 152.75
        public void EnemyStats_AreEqualAndFollowTheRecommendedPower(int recommendedPermille, int expected)
        {
            CombatStats stats = CombatPowerRules.EnemyStats(recommendedPermille);
            Assert.AreEqual(expected, stats.InternalPower);
            Assert.AreEqual(expected, stats.ExternalPower);
        }

        [Test]
        public void EnemyStats_RecommendedOne_IsPowerPointFiveSix()
        {
            CombatStats stats = CombatPowerRules.EnemyStats(1000);
            Assert.AreEqual(75, stats.InternalPower);
            Assert.AreEqual(75, stats.ExternalPower);
            Assert.AreEqual(563, CombatPowerRules.PowerPermille(stats));
        }

        [TestCase(1000, 100)]
        [TestCase(4000, 200)]
        [TestCase(250, 50)]
        [TestCase(563, 75)]      // sqrt(5630) = 75.03
        [TestCase(2000, 141)]    // 141.42
        [TestCase(2250, 150)]
        [TestCase(1, 3)]         // sqrt(10) = 3.16
        public void StatsForPower_IsOneHundredTimesTheSquareRoot(int powerPermille, int expected)
        {
            CombatStats stats = CombatPowerRules.StatsForPower(powerPermille);
            Assert.AreEqual(expected, stats.InternalPower);
            Assert.AreEqual(expected, stats.ExternalPower);
        }

        [Test]
        public void EnemyStats_RoundToTheNearestInteger_ForEveryRecommendedPower()
        {
            int divisor = CombatPowerRules.EnemyPowerDivisorTenths;
            for (int rec = 100; rec <= 10000; rec += 7)
            {
                long s = CombatPowerRules.EnemyStats(rec).InternalPower;
                // s is nearest to sqrt(100 * rec / divisor): (2s - 1)^2 <= 4 * 100 * rec / divisor < (2s + 1)^2
                long four = 400L * rec;
                Assert.LessOrEqual((2 * s - 1) * (2 * s - 1) * divisor, four, $"{rec}");
                Assert.Greater((2 * s + 1) * (2 * s + 1) * divisor, four, $"{rec}");
            }
        }

        [Test]
        public void NonPositivePower_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CombatPowerRules.EnemyStats(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => CombatPowerRules.StatsForPower(0));
        }

        // ---- 수련 stages ----

        [Test]
        public void TrainingStages_StartAtOneAndRiseFivePercentAStage()
        {
            int[] expected = { 1000, 1050, 1103, 1158, 1216, 1276, 1340, 1407, 1477, 1551, 1629, 1710, 1796, 1886, 1980 };
            Assert.AreEqual(StageCatalog.StageCount, expected.Length);
            for (int i = 0; i < expected.Length; i++)
                Assert.AreEqual(expected[i], StageCatalog.Stages[i].RecommendedPowerPermille, $"stage {i + 1}");
        }

        // Each value is the previous one * 1.05, to within the rounding of the approved list.
        [Test]
        public void TrainingStages_EachStepIsFivePercent()
        {
            Assert.AreEqual(1000, StageCatalog.Stages[0].RecommendedPowerPermille);
            for (int i = 1; i < StageCatalog.StageCount; i++)
            {
                int previous = StageCatalog.Stages[i - 1].RecommendedPowerPermille;
                int current = StageCatalog.Stages[i].RecommendedPowerPermille;
                Assert.That(current * 100, Is.InRange(previous * 105 - 100, previous * 105 + 100), $"stage {i + 1}");
            }
        }

        [Test]
        public void TrainingStages_RecommendedPowerNeverDecreases()
        {
            for (int i = 0; i < StageCatalog.StageCount; i++)
            {
                Assert.Greater(StageCatalog.Stages[i].RecommendedPowerPermille, 0, $"stage {i + 1}");
                if (i > 0)
                    Assert.GreaterOrEqual(StageCatalog.Stages[i].RecommendedPowerPermille, StageCatalog.Stages[i - 1].RecommendedPowerPermille, $"stage {i + 1}");
            }
        }

        [Test]
        public void TrainingStage_EnemyStatsComeFromItsRecommendedPower_WhateverTheDifficulty()
        {
            foreach (StageDefinition stage in StageCatalog.Stages)
            {
                CombatStats expected = CombatPowerRules.EnemyStats(stage.RecommendedPowerPermille);
                Assert.AreEqual(expected.InternalPower, stage.EnemyStats.InternalPower, $"stage {stage.StageIndex}");
                Assert.AreEqual(expected.ExternalPower, stage.EnemyStats.ExternalPower, $"stage {stage.StageIndex}");
            }
            Assert.AreEqual(75, StageCatalog.Get(1).EnemyStats.InternalPower);
            Assert.AreEqual(93, StageCatalog.Get(10).EnemyStats.InternalPower);
            // Hard stages use the same 1.8 as the rest: 1.629 / 1.8 = 0.905 -> 95.
            Assert.AreEqual(AiDifficulty.Hard, StageCatalog.Get(11).Difficulty);
            Assert.AreEqual(95, StageCatalog.Get(11).EnemyStats.InternalPower);
            Assert.AreEqual(105, StageCatalog.Get(15).EnemyStats.InternalPower);
        }

        // ---- Story battles ----

        // The 21 stages 1-1 ... 3-7 in order, story-only ones included: 1-1 is 1.0 and every
        // stage after it 5% more, rounded to the permille.
        private static readonly int[] StoryTable =
        {
            1000, 1050, 1103, 1158, 1216, 1276, 1340,
            1407, 1477, 1551, 1629, 1710, 1796, 1886,
            1980, 2079, 2183, 2292, 2407, 2527, 2653,
        };

        [Test]
        public void StoryTable_IsOnePointZeroFiveToTheStep()
        {
            for (int i = 0; i < StoryTable.Length; i++)
            {
                Assert.AreEqual((int)Math.Round(1000 * Math.Pow(1.05, i), MidpointRounding.AwayFromZero), StoryTable[i], 1, $"step {i}");
                Assert.AreEqual(StoryTable[i], StoryScript.StoryBookBuilder.RecommendedPermille(i), $"step {i}");
            }
            // The first 15 values are the 수련 stages' own.
            for (int i = 0; i < StageCatalog.StageCount; i++)
                Assert.AreEqual(StageCatalog.Stages[i].RecommendedPowerPermille, StoryTable[i], $"step {i}");
        }

        // A battle takes the value of its place among the 21 main stages; the prologue and the
        // endings are outside the count, and story-only stages take a step without showing one.
        [Test]
        public void StoryBattle_TakesTheValueOfItsPositionAmongTheMainStages()
        {
            StoryBook book = StoryDataTests.LoadBook();
            int first = book.IndexOf("1-1");
            int last = book.IndexOf("3-7");
            Assert.AreEqual(StoryTable.Length, last - first + 1);
            for (int i = 0; i < book.StageCount; i++)
            {
                StoryStage s = book.stages[i];
                StoryStageKind kind = s.Kind;
                if (kind == StoryStageKind.Battle || kind == StoryStageKind.Boss)
                    Assert.AreEqual(StoryTable[i - first], s.recommendedPowerPermille, s.id);
                else
                    Assert.AreEqual(0, s.recommendedPowerPermille, s.id);
            }
        }

        [TestCase("1-1", 1000)]
        [TestCase("1-4", 1158)]
        [TestCase("1-5", 1216)]
        [TestCase("1-6", 1276)]
        [TestCase("2-6", 1796)]
        [TestCase("2-7", 1886)]
        [TestCase("3-1", 1980)]
        [TestCase("3-2", 2079)]
        [TestCase("3-5", 2407)]
        [TestCase("3-6", 2527)]
        [TestCase("3-7", 2653)]
        public void StoryBattle_EnemyIsTheRecommendedPowerOverOnePointEight(string id, int recommendedPermille)
        {
            StoryStage stage = StoryDataTests.Stage(StoryDataTests.LoadBook(), id);
            Assert.AreEqual(recommendedPermille, stage.recommendedPowerPermille);
            Assert.AreEqual(1, stage.BattleCount);
            Assert.AreEqual(0, stage.battles[0].enemyPowerPermille);
            CombatStats expected = CombatPowerRules.EnemyStats(recommendedPermille);
            Assert.AreEqual(expected.InternalPower, stage.EnemyStats(0).InternalPower);
            Assert.AreEqual(expected.ExternalPower, stage.EnemyStats(0).ExternalPower);
        }

        // 1-7: enemy power 4.0. 2-2: enemy power 3.0. Neither names a recommended power.
        [TestCase("1-7", 4000, 200)]
        [TestCase("2-2", 3000, 173)]
        public void ForcedLoss_NamesTheEnemyPowerDirectly(string id, int enemyPermille, int stat)
        {
            StoryStage stage = StoryDataTests.Stage(StoryDataTests.LoadBook(), id);
            Assert.AreEqual(StoryStageKind.Loss, stage.Kind);
            Assert.AreEqual(0, stage.recommendedPowerPermille);
            Assert.AreEqual(enemyPermille, stage.battles[0].enemyPowerPermille);
            Assert.AreEqual(stat, stage.EnemyStats(0).InternalPower);
            Assert.AreEqual(stat, stage.EnemyStats(0).ExternalPower);
        }

        // 2-5: the stage shows its place's recommended power; the three opponents have powers of
        // their own (tuned by StorySeriesTuning), each weaker than a lone opponent of the stage
        // would be and none weaker than the one before.
        [Test]
        public void Series_ShowsTheStagesPower_AndGivesEachOpponentItsOwn()
        {
            StoryStage stage = StoryDataTests.Stage(StoryDataTests.LoadBook(), "2-5");
            Assert.AreEqual(1710, stage.recommendedPowerPermille);
            Assert.AreEqual(3, stage.BattleCount);
            int lone = CombatPowerRules.PowerPermille(CombatPowerRules.EnemyStats(stage.recommendedPowerPermille));
            int previous = 0;
            for (int round = 0; round < 3; round++)
            {
                int power = stage.battles[round].enemyPowerPermille;
                Assert.Greater(power, 0, $"round {round + 1}");
                Assert.Less(power, lone, $"round {round + 1}");
                Assert.GreaterOrEqual(power, previous, $"round {round + 1}");
                previous = power;
                CombatStats expected = CombatPowerRules.StatsForPower(power);
                Assert.AreEqual(expected.InternalPower, stage.EnemyStats(round).InternalPower, $"round {round + 1}");
            }
        }

        [Test]
        public void EveryStoryBattle_HasAPower_AndStoryStagesHaveNone()
        {
            int battles = 0;
            foreach (StoryStage s in StoryDataTests.LoadBook().stages)
            {
                if (!s.HasBattle)
                {
                    Assert.AreEqual(0, s.recommendedPowerPermille, s.id);
                    Assert.AreEqual(0, s.BattleCount, s.id);
                    continue;
                }
                foreach (StoryBattle battle in s.battles)
                {
                    Assert.IsTrue(s.recommendedPowerPermille > 0 || battle.enemyPowerPermille > 0, $"{s.id}: no power at all");
                    if (s.Kind == StoryStageKind.Loss)
                        Assert.Greater(battle.enemyPowerPermille, 0, s.id);
                    battles++;
                }
                Assert.AreEqual(s.Kind == StoryStageKind.Loss, s.recommendedPowerPermille == 0, s.id);
            }
            Assert.AreEqual(16, battles);
        }

        [Test]
        public void StoryBattles_RecommendedPowerNeverDecreases()
        {
            int previous = 0;
            foreach (StoryStage s in StoryDataTests.LoadBook().stages)
            {
                if (s.recommendedPowerPermille == 0)
                    continue;
                Assert.GreaterOrEqual(s.recommendedPowerPermille, previous, s.id);
                previous = s.recommendedPowerPermille;
            }
        }

        [Test]
        public void StoryBattles_UseEasyAndNormalTechniquesOnly()
        {
            foreach (StoryStage s in StoryDataTests.LoadBook().stages)
            {
                if (!s.HasBattle)
                    continue;
                foreach (StoryBattle battle in s.battles)
                    Assert.AreNotEqual(AiDifficulty.Hard, StageCatalog.Get(battle.aiStage).Difficulty, s.id);
            }
        }

        [Test]
        public void Parse_RejectsAHardAiInTheStory()
            => StoryDataTests.AssertRejected(b => StoryDataTests.Stage(b, "1-1").battles[0].aiStage = 11);

        [Test]
        public void Parse_RejectsABattleWithoutARecommendedPower()
            => StoryDataTests.AssertRejected(b => StoryDataTests.Stage(b, "1-1").recommendedPowerPermille = 0);

        [Test]
        public void Parse_RejectsALossStageWithoutAnEnemyPower()
            => StoryDataTests.AssertRejected(b => StoryDataTests.Stage(b, "1-7").battles[0].enemyPowerPermille = 0);

        [Test]
        public void Parse_RejectsALossStageThatNamesARecommendedPower()
            => StoryDataTests.AssertRejected(b => StoryDataTests.Stage(b, "2-2").recommendedPowerPermille = 1477);

        [Test]
        public void Parse_RejectsAStoryStageWithAPower()
            => StoryDataTests.AssertRejected(b => StoryDataTests.Stage(b, "1-2").recommendedPowerPermille = 1000);
    }
}
