using Game.Client.Character;
using Game.Client.Flow;
using NUnit.Framework;

namespace Game.Tests
{
    // The 단련 tab's training buttons must stay above the bottom tab bar on every screen shape:
    // on a 3:4 screen (the editor's Simulator view, tablets) they used to sit under it, and a tap
    // on 외공 단련 opened the 무공 tab instead (2026-12-02).
    public class CharacterInfoLayoutTests
    {
        // Page height between the bars, in canvas units (the canvas matches width: 1080 units across).
        private static float PageHeight(float screenWidth, float screenHeight)
        {
            float canvasHeight = screenHeight * 1080f / screenWidth;
            return canvasHeight - NavShell.TabBarHeight - NavShell.TopBarHeightFor(GameScreen.Cultivation);
        }

        [TestCase(1080f, 1920f)] // 16:9 phone
        [TestCase(1080f, 2340f)] // 19.5:9 phone
        [TestCase(1440f, 3120f)]
        [TestCase(2048f, 2732f)] // the editor's Simulator view (3:4)
        [TestCase(1536f, 2048f)] // 3:4 tablet
        [TestCase(1600f, 2560f)] // 10:16 tablet
        public void TrainingButtons_StayAboveTheTabBar(float width, float height)
        {
            float page = PageHeight(width, height);
            Assert.GreaterOrEqual(CharacterInfoLayout.ButtonClearance(page), 0f, $"{width}x{height}: page {page:F0}");
        }

        [Test]
        public void WithoutShrinking_TheSimulatorViewWouldHideTheButtons()
        {
            float page = PageHeight(2048f, 2732f);
            float unscaledBottom = -CharacterInfoLayout.ButtonCentreY + CharacterInfoLayout.ButtonHeight * 0.5f;
            Assert.Less(page - unscaledBottom, 0f, "the case the layout fix is for");
            Assert.Less(CharacterInfoLayout.Scale(page), 1f);
        }

        [Test]
        public void TallScreens_AreNotEnlarged()
        {
            Assert.AreEqual(1f, CharacterInfoLayout.Scale(PageHeight(1080f, 2340f)));
            Assert.AreEqual(1f, CharacterInfoLayout.Scale(5000f));
            Assert.AreEqual(1f, CharacterInfoLayout.Scale(0f));
        }
    }
}
