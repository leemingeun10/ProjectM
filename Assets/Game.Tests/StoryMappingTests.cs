using System.Collections.Generic;
using Game.Client.Battle;
using Game.Client.Scenery;
using Game.Client.Story;
using Game.Sim.Battle;
using Game.Sim.Progress;
using Game.Sim.Ai;
using NUnit.Framework;

namespace Game.Tests
{
    // How story battles map onto the existing battle: opponent name and technique (StageCatalog),
    // model and set; plus the starter technique of 1-1 and 1-4.
    public class StoryMappingTests
    {
        private static StoryBook book;

        [OneTimeSetUp]
        public void LoadBook() => book = StoryDataTests.LoadBook();

        // Chapter 1 fights the 낭인 model except 1-7's 흑의인, who is the 흑의검객 like chapter 2
        // and 칠호 in 3-6; the rest of chapter 3 the 매화검수. The set is the chapter's.
        [TestCase("1-1", 0, "낭인", 1, EnemyLook.Ronin, ArenaTheme.Street)]
        [TestCase("1-4", 0, "흑사방 졸개", 2, EnemyLook.Ronin, ArenaTheme.Street)]
        [TestCase("1-5", 0, "노팔", 4, EnemyLook.Ronin, ArenaTheme.Street)]
        [TestCase("1-6", 0, "마충", 7, EnemyLook.Ronin, ArenaTheme.Street)]
        [TestCase("1-7", 0, "흑의인", 10, EnemyLook.BlackSwordsman, ArenaTheme.Street)]
        [TestCase("2-2", 0, "칠호", 8, EnemyLook.BlackSwordsman, ArenaTheme.TrainingHall)]
        [TestCase("2-5", 0, "십이호", 4, EnemyLook.BlackSwordsman, ArenaTheme.TrainingHall)]
        [TestCase("2-5", 1, "구호", 6, EnemyLook.BlackSwordsman, ArenaTheme.TrainingHall)]
        [TestCase("2-5", 2, "사호", 9, EnemyLook.BlackSwordsman, ArenaTheme.TrainingHall)]
        [TestCase("2-6", 0, "칠호", 8, EnemyLook.BlackSwordsman, ArenaTheme.TrainingHall)]
        [TestCase("2-7", 0, "교두", 10, EnemyLook.BlackSwordsman, ArenaTheme.TrainingHall)]
        [TestCase("3-1", 0, "매화검수", 9, EnemyLook.PlumSwordsman, ArenaTheme.MountHua)]
        [TestCase("3-2", 0, "매화검수", 7, EnemyLook.PlumSwordsman, ArenaTheme.MountHua)]
        [TestCase("3-5", 0, "매화검수", 6, EnemyLook.PlumSwordsman, ArenaTheme.MountHua)]
        [TestCase("3-6", 0, "칠호", 8, EnemyLook.BlackSwordsman, ArenaTheme.MountHua)]
        [TestCase("3-7", 0, "육소", 10, EnemyLook.PlumSwordsman, ArenaTheme.MountHua)]
        public void Battle_HasItsOpponentTechniqueModelAndSet(string id, int battle, string enemy, int aiStage, EnemyLook look, ArenaTheme theme)
        {
            StoryStage stage = StoryDataTests.Stage(book, id);
            Assert.IsTrue(stage.HasBattle);
            Assert.AreEqual(enemy, stage.battles[battle].enemy);
            Assert.AreEqual(aiStage, stage.battles[battle].aiStage);
            Assert.AreEqual(look, stage.Look);
            Assert.AreEqual(theme, stage.Theme);
        }

        [Test]
        public void FourteenStagesHaveABattle_AndOnlyTwoFiveHasMoreThanOne()
        {
            int stages = 0;
            int battles = 0;
            foreach (StoryStage s in book.stages)
            {
                if (!s.HasBattle)
                    continue;
                stages++;
                battles += s.BattleCount;
                Assert.AreEqual(s.id == "2-5" ? 3 : 1, s.BattleCount, s.id);
            }
            Assert.AreEqual(14, stages);
            Assert.AreEqual(16, battles);
        }

        [Test]
        public void OpponentNames_AreTheOnesTheScriptUses()
        {
            var allowed = new List<string> { "낭인", "흑사방 졸개", "노팔", "마충", "흑의인", "칠호", "십이호", "구호", "사호", "교두", "매화검수", "육소" };
            var used = new List<string>();
            foreach (StoryStage s in book.stages)
            {
                if (!s.HasBattle)
                    continue;
                foreach (StoryBattle battle in s.battles)
                {
                    CollectionAssert.Contains(allowed, battle.enemy, s.id);
                    if (!used.Contains(battle.enemy))
                        used.Add(battle.enemy);
                }
            }
            CollectionAssert.AreEquivalent(allowed, used);
        }

        [Test]
        public void OnlyTheForcedLosses_RelabelTheOutcome()
        {
            foreach (StoryStage s in book.stages)
            {
                string expected = s.id == "1-7" ? "기절" : s.id == "2-2" ? "패배" : string.Empty;
                Assert.AreEqual(expected, s.outcomeLabel ?? string.Empty, s.id);
                Assert.AreEqual(expected.Length > 0, s.Kind == StoryStageKind.Loss, s.id);
            }
        }

        [Test]
        public void OnlyTheBattlesBeforeTechniqueMakingIsTaught_OfferTheStarterTechnique()
        {
            foreach (StoryStage s in book.stages)
                Assert.AreEqual(s.id == "1-1" || s.id == "1-4", s.starter, s.id);

            // 1-5 teaches 무공 제작: every battle before it hands out the starter, none after.
            int taught = book.IndexOf("1-5");
            bool teaches = false;
            foreach (StoryEntry e in book.stages[taught].steps)
                teaches |= e.Kind == StoryEntryKind.Tutorial && e.text.StartsWith("무공 제작 튜토리얼", System.StringComparison.Ordinal);
            Assert.IsTrue(teaches, "1-5 teaches making a technique");
            for (int i = 0; i < book.stages.Length; i++)
            {
                StoryStage s = book.stages[i];
                if (s.HasBattle)
                    Assert.AreEqual(i < taught, s.starter, s.id);
            }
        }

        [Test]
        public void InChapterOne_OnlyTheBlackRobedManIsNotTheRonin()
        {
            foreach (StoryStage s in book.stages)
            {
                if (!s.HasBattle || s.id[0] != '1')
                    continue;
                Assert.AreEqual(s.id == "1-7" ? EnemyLook.BlackSwordsman : EnemyLook.Ronin, s.Look, s.id);
            }
        }

        // A new player (no slot, nothing trained) must be able to win every stage that hands out
        // the starter technique, or the story would stop there.
        [TestCase("1-1")]
        [TestCase("1-4")]
        public void StarterTechnique_IsAFullSequenceThatBeatsTheOpponent(string id)
        {
            StoryStage stage = StoryDataTests.Stage(book, id);
            Assert.IsTrue(stage.starter);
            var starter = StarterTechnique.Create();
            Assert.AreEqual(BattleSimulator.TurnsPerBattle, starter.Count);
            StageDefinition opponent = StageCatalog.Get(stage.battles[0].aiStage);
            var ai = AiTechniqueGenerator.Generate(opponent.Difficulty, opponent.Seed);
            // The fight as the story stages it: 100 / 100 against the stage's enemy stats.
            Assert.AreEqual(BattleOutcome.WinA, BattleSimulator.Simulate(starter, ai, CombatStats.Default, stage.EnemyStats(0)).Outcome);
            // The seed was picked against the 1-1 opponent on even terms as well.
            if (id == "1-1")
                Assert.AreEqual(BattleOutcome.WinA, BattleSimulator.Simulate(starter, ai).Outcome);
        }

        [Test]
        public void StarterTechnique_IsTheSameEveryTime()
        {
            var a = StarterTechnique.Create();
            var b = StarterTechnique.Create();
            for (int i = 0; i < a.Count; i++)
                CollectionAssert.AreEqual(a[i].RawPoints, b[i].RawPoints);
        }

        [TestCase("Ronin", true)]
        [TestCase("Default", false)]
        [TestCase("ronin", false)]
        [TestCase("1", false)]
        [TestCase("", false)]
        public void LookNames_AreParsedStrictly(string value, bool ok) => Assert.AreEqual(ok, StoryBook.TryParseLook(value, out _));

        [TestCase("MountHua", true)]
        [TestCase("3", false)]
        [TestCase("Mountain", false)]
        public void ThemeNames_AreParsedStrictly(string value, bool ok) => Assert.AreEqual(ok, StoryBook.TryParseTheme(value, out _));
    }
}
