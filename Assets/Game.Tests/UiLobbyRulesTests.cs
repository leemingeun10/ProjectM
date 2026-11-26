using Game.Client.Flow;
using Game.Client.Lobby;
using Game.Client.Story;
using Game.Client.Ui;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    // The pure parts of the lobby UI: safe-area anchors, which transition goes between screens,
    // the tab order, the lobby's next-stage line and the loading tips.
    public class UiLobbyRulesTests
    {
        // ---- Safe area ----

        [Test]
        public void SafeArea_FullScreen_IsTheWholeRect()
        {
            (Vector2 min, Vector2 max) = SafeAreaMath.Anchors(new Rect(0, 0, 1080, 1920), new Vector2(1080, 1920));
            Assert.AreEqual(Vector2.zero, min);
            Assert.AreEqual(Vector2.one, max);
        }

        [Test]
        public void SafeArea_Notch_ShrinksTopAndBottom()
        {
            // 1080x2400 with a 110 px notch and a 60 px home indicator.
            (Vector2 min, Vector2 max) = SafeAreaMath.Anchors(new Rect(0, 60, 1080, 2230), new Vector2(1080, 2400));
            Assert.AreEqual(60f / 2400f, min.y, 1e-6f);
            Assert.AreEqual(2290f / 2400f, max.y, 1e-6f);
            Assert.AreEqual(0f, min.x);
            Assert.AreEqual(1f, max.x);
        }

        [Test]
        public void SafeArea_Degenerate_FallsBackToWholeRect()
        {
            Assert.AreEqual((Vector2.zero, Vector2.one), SafeAreaMath.Anchors(new Rect(0, 0, 0, 0), new Vector2(1080, 1920)));
            Assert.AreEqual((Vector2.zero, Vector2.one), SafeAreaMath.Anchors(new Rect(0, 0, 100, 100), Vector2.zero));
        }

        [Test]
        public void SafeArea_OutsideTheScreen_IsClamped()
        {
            (Vector2 min, Vector2 max) = SafeAreaMath.Anchors(new Rect(-10, -10, 2000, 3000), new Vector2(1080, 1920));
            Assert.AreEqual(Vector2.zero, min);
            Assert.AreEqual(Vector2.one, max);
        }

        // ---- Transitions ----

        [Test]
        public void BetweenTabs_IsTheQuickTabTransition()
        {
            Assert.AreEqual(ScreenTransition.Tab, ScreenTransitionRules.Pick(GameScreen.Home, GameScreen.Workshop, false));
            Assert.AreEqual(ScreenTransition.Tab, ScreenTransitionRules.Pick(GameScreen.Sparring, GameScreen.Home, false));
            Assert.AreEqual(ScreenTransition.Tab, ScreenTransitionRules.Pick(GameScreen.StoryChapters, GameScreen.Home, false));
        }

        [Test]
        public void StoryAndBattle_AreTheBrushWipe()
        {
            Assert.AreEqual(ScreenTransition.Brush, ScreenTransitionRules.Pick(GameScreen.Home, GameScreen.Story, false));
            Assert.AreEqual(ScreenTransition.Brush, ScreenTransitionRules.Pick(GameScreen.StoryChapters, GameScreen.Story, true));
            Assert.AreEqual(ScreenTransition.Brush, ScreenTransitionRules.Pick(GameScreen.Sparring, GameScreen.Battle, true));
            Assert.AreEqual(ScreenTransition.Brush, ScreenTransitionRules.Pick(GameScreen.Battle, GameScreen.Home, false));
            Assert.AreEqual(ScreenTransition.Brush, ScreenTransitionRules.Pick(GameScreen.Title, GameScreen.Home, true));
        }

        [Test]
        public void SlowScreens_GetTheLoadingScreenOnlyOnTheirFirstEntry()
        {
            Assert.AreEqual(ScreenTransition.Loading, ScreenTransitionRules.Pick(GameScreen.Home, GameScreen.Cultivation, true));
            Assert.AreEqual(ScreenTransition.Tab, ScreenTransitionRules.Pick(GameScreen.Home, GameScreen.Sparring, true));
            Assert.AreEqual(ScreenTransition.Tab, ScreenTransitionRules.Pick(GameScreen.Home, GameScreen.Cultivation, false));
            Assert.AreEqual(ScreenTransition.Tab, ScreenTransitionRules.Pick(GameScreen.Home, GameScreen.Workshop, true));
        }

        [Test]
        public void TabBar_ShowsOnLobbyAndTabs_NotOnBattleStoryOrTitle()
        {
            foreach (GameScreen s in new[] { GameScreen.Home, GameScreen.StoryChapters, GameScreen.Cultivation, GameScreen.Workshop, GameScreen.Sparring })
                Assert.IsTrue(ScreenTransitionRules.HasTabBar(s), s.ToString());
            // Training is the retired 수련 screen.
            foreach (GameScreen s in new[] { GameScreen.Title, GameScreen.Battle, GameScreen.Story, GameScreen.Training })
                Assert.IsFalse(ScreenTransitionRules.HasTabBar(s), s.ToString());
        }

        [Test]
        public void SubTabRow_OnlyWithTwoOrMoreSubTabs()
        {
            // Every tab has a single page now, 비무 included, so no tab screen shows the row.
            foreach (GameScreen s in new[] { GameScreen.StoryChapters, GameScreen.Cultivation, GameScreen.Workshop, GameScreen.Sparring })
            {
                Assert.AreEqual(1, ScreenTransitionRules.SubTabCount(s), s.ToString());
                Assert.IsFalse(ScreenTransitionRules.HasSubTabRow(s), s.ToString());
                Assert.AreEqual(NavShell.TitleRowHeight, NavShell.TopBarHeightFor(s), s.ToString());
            }
            Assert.AreEqual(0, ScreenTransitionRules.SubTabCount(GameScreen.Home));
        }

        [Test]
        public void TabOrder_LobbyInTheMiddle()
        {
            Assert.AreEqual(0, ScreenTransitionRules.TabIndex(GameScreen.StoryChapters));
            Assert.AreEqual(1, ScreenTransitionRules.TabIndex(GameScreen.Cultivation));
            Assert.AreEqual(2, ScreenTransitionRules.TabIndex(GameScreen.Home));
            Assert.AreEqual(3, ScreenTransitionRules.TabIndex(GameScreen.Workshop));
            Assert.AreEqual(4, ScreenTransitionRules.TabIndex(GameScreen.Sparring));
            Assert.AreEqual(-1, ScreenTransitionRules.TabIndex(GameScreen.Training));
            Assert.AreEqual(-1, ScreenTransitionRules.TabIndex(GameScreen.Battle));
        }

        [Test]
        public void Slide_FollowsTheTabOrder()
        {
            Assert.AreEqual(1, ScreenTransitionRules.SlideDirection(GameScreen.Home, GameScreen.Workshop));
            Assert.AreEqual(-1, ScreenTransitionRules.SlideDirection(GameScreen.Home, GameScreen.StoryChapters));
            Assert.AreEqual(-1, ScreenTransitionRules.SlideDirection(GameScreen.Sparring, GameScreen.Workshop));
            Assert.AreEqual(0, ScreenTransitionRules.SlideDirection(GameScreen.Battle, GameScreen.Home));
        }

        // ---- Lobby words ----

        [Test]
        public void NextStage_FreshSave_IsThePrologue()
        {
            StoryBook book = StoryDataTests.LoadBook();
            Assert.IsTrue(LobbyText.NextStage(book, default, out string number, out string title));
            // Shown as its chapter, not by its stage number (0-0 "서장 설야" -> "서장", "설야").
            Assert.AreEqual(book.Chapter(book.stages[0].ch).label, number);
            Assert.AreEqual("서장 설야", book.stages[0].name);
            Assert.AreEqual("설야", title);
        }

        [Test]
        public void NextStage_MidStory_IsTheFirstUnclearedStage()
        {
            StoryBook book = StoryDataTests.LoadBook();
            int index = book.IndexOf("2-3");
            Assert.IsTrue(LobbyText.NextStage(book, new StoryProgress(index, StoryAnswer.Revenge, StoryAnswer.Revenge), out string number, out _));
            Assert.AreEqual("2-3", number);
        }

        [Test]
        public void ChapterLine_NamesTheChapterTheStoryIsIn()
        {
            StoryBook book = StoryDataTests.LoadBook();
            int index = book.IndexOf("2-3");
            string line = LobbyText.ChapterLine(book, new StoryProgress(index, StoryAnswer.Revenge, StoryAnswer.Revenge));
            StringAssert.StartsWith("2장", line);
        }

        // ---- Loading tips ----

        [Test]
        public void LoadingTips_AboutTenShortLines_AndPickCycles()
        {
            Assert.That(LoadingTips.All.Length, Is.InRange(8, 14));
            foreach (string tip in LoadingTips.All)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(tip));
                Assert.LessOrEqual(tip.Length, 60, tip);
            }
            Assert.AreEqual(LoadingTips.All[0], LoadingTips.Pick(LoadingTips.All.Length));
            Assert.AreEqual(LoadingTips.All[LoadingTips.All.Length - 1], LoadingTips.Pick(-1));
        }
    }
}
