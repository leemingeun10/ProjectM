using Game.Client.Battle.Ink;
using Game.Sim.Battle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tests
{
    // The ink sheet's header: the turn row says what the HUD's turn counter says (the sheet covers
    // it), and never runs into the verdict word stamped under it.
    public class InkSheetHeaderTests
    {
        private static readonly string[] VerdictWords =
        {
            InkVerdictLabel.Parry, InkVerdictLabel.Crossed, InkVerdictLabel.CounterMine, InkVerdictLabel.CounterTheirs,
            InkVerdictLabel.CounterFailedMine, InkVerdictLabel.CounterFailedTheirs, InkVerdictLabel.CutMine,
            InkVerdictLabel.CutTheirs, InkVerdictLabel.ThrustMine, InkVerdictLabel.ThrustTheirs, InkVerdictLabel.MutualThrust,
            InkVerdictLabel.Nothing, InkVerdictLabel.SmallLoopMine, InkVerdictLabel.SmallLoopTheirs, InkVerdictLabel.SmallLoopBoth,
        };

        [TestCase(0, "1턴 / 10")]
        [TestCase(6, "7턴 / 10")]
        [TestCase(9, "10턴 / 10")]
        public void TurnText_IsTheTurnOutOfTheBattlesTurns(int turnIndex, string expected)
        {
            Assert.AreEqual(10, BattleSimulator.TurnsPerBattle);
            Assert.AreEqual(expected, BattleInkOverlay.TurnText(turnIndex));
            Assert.AreEqual(expected, BattleInkOverlay.TurnText(turnIndex, null));
            Assert.AreEqual(expected, BattleInkOverlay.TurnText(turnIndex, ""));
        }

        [TestCase(0, "1/3", "1/3 · 1턴 / 10")]
        [TestCase(3, "2/3", "2/3 · 4턴 / 10")]
        [TestCase(9, "3/3", "3/3 · 10턴 / 10")]
        public void TurnText_PutsTheRoundOfASeriesInFront(int turnIndex, string round, string expected)
            => Assert.AreEqual(expected, BattleInkOverlay.TurnText(turnIndex, round));

        [Test]
        public void Header_IsTheTurnRowAndTheVerdictBand()
        {
            Assert.AreEqual(BattleInkOverlay.TurnRowHeight + BattleInkOverlay.VerdictBandHeight, BattleInkOverlay.HeaderHeight);
            Assert.AreEqual(BattleInkOverlay.SheetMargin + BattleInkOverlay.HeaderHeight + BattleInkOverlay.FrameSide
                + BattleInkOverlay.FooterHeight + BattleInkOverlay.SheetMargin, BattleInkOverlay.SheetHeight);
            // The verdict word sits in the middle of its band, under the turn row.
            Assert.AreEqual(BattleInkOverlay.SheetMargin + BattleInkOverlay.TurnRowHeight + BattleInkOverlay.VerdictBandHeight * 0.5f,
                BattleInkOverlay.VerdictCenterY);
        }

        // Every verdict word, at its size and with its tilt, stays under the turn row's text: its
        // highest corner is lower than the bottom of the turn text.
        [Test]
        public void NoVerdictWord_ReachesUpIntoTheTurnRow()
        {
            // Bottom of the turn text, measured down from the sheet's top (a generous line box).
            float turnBottom = BattleInkOverlay.TurnLabelTop + BattleInkOverlay.LegendFontSize * 1.2f;
            float rise = Mathf.Tan(Mathf.Abs(BattleInkOverlay.VerdictTilt) * Mathf.Deg2Rad);
            foreach (string word in VerdictWords)
            {
                int size = BattleInkOverlay.VerdictFontSizeFor(word);
                // Hangul is as wide as it is tall: the word is at most its length in em.
                float halfWidth = word.Length * size * 0.5f;
                float top = BattleInkOverlay.VerdictCenterY - size * 0.5f - halfWidth * rise;
                Assert.Greater(top, turnBottom, word);
            }
        }

        [Test]
        public void LongVerdictWords_AreWrittenSmaller()
        {
            Assert.AreEqual(BattleInkOverlay.VerdictFontSize, BattleInkOverlay.VerdictFontSizeFor(InkVerdictLabel.CounterTheirs));
            Assert.AreEqual(BattleInkOverlay.LongVerdictFontSize, BattleInkOverlay.VerdictFontSizeFor(InkVerdictLabel.CounterFailedTheirs));
            Assert.Less(BattleInkOverlay.LongVerdictFontSize, BattleInkOverlay.VerdictFontSize);
        }

        // The built sheet: the turn row's text and the verdict word are laid out as the constants say.
        [Test]
        public void BuiltSheet_ShowsTheTurnRowAboveTheVerdict()
        {
            var canvasObject = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                BattleInkOverlay overlay = BattleInkOverlay.Create((RectTransform)canvasObject.transform, font);
                var turn = new TurnEvent(2, BattleStepType.Slash, BattleStepType.Slash, 0, 0, TurnReason.CrossContact, 100, 100);

                overlay.Begin(turn, null, null);
                Assert.AreEqual("3턴 / 10", overlay.TurnLabel.text);
                overlay.Begin(turn, null, null, "2/3");
                Assert.AreEqual("2/3 · 3턴 / 10", overlay.TurnLabel.text);
                Assert.AreEqual(InkVerdictLabel.Parry, overlay.VerdictText.text);

                Assert.AreEqual(new Vector2(BattleInkOverlay.SheetWidth, BattleInkOverlay.SheetHeight), overlay.Sheet.sizeDelta);
                Assert.AreEqual(-BattleInkOverlay.TurnLabelTop, overlay.TurnLabel.rectTransform.anchoredPosition.y, 1e-3f);
                Assert.AreEqual(TextAnchor.UpperLeft, overlay.TurnLabel.alignment);
                Assert.AreEqual(-BattleInkOverlay.VerdictCenterY, overlay.VerdictText.rectTransform.anchoredPosition.y, 1e-3f);
            }
            finally
            {
                Object.DestroyImmediate(canvasObject);
            }
        }
    }
}
