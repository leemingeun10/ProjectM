using Game.Client.Cultivation;
using NUnit.Framework;

namespace Game.Tests
{
    // The tier (단계) texts and show lengths the 캐릭터 screen shares with the old 단련 screen.
    public class CultivationShowTextTests
    {
        [TestCase(0, "1단계 · 다음 단계까지 50")]
        [TestCase(40, "1단계 · 다음 단계까지 10")]
        [TestCase(50, "2단계 · 다음 단계까지 100")]
        [TestCase(140, "2단계 · 다음 단계까지 10")]
        [TestCase(150, "3단계 · 대성")]
        [TestCase(300, "3단계 · 대성")]
        public void TierLabel_ShowsTheTierAndWhatIsLeftToTheNext(int trained, string expected)
            => Assert.AreEqual(expected, CultivationScreenController.TierLabel(trained));

        [Test]
        public void TierUpMessage_NamesThePowerAndTheTier()
        {
            Assert.AreEqual("외공 성취가 2단계에 이르렀습니다", CultivationScreenController.TierUpMessage("외공", 2));
            Assert.AreEqual("내공 성취가 3단계에 이르렀습니다", CultivationScreenController.TierUpMessage("내공", 3));
        }

        // The qi effect runs longer at each tier; out-of-range tiers use the nearest one.
        [Test]
        public void QiDuration_GrowsWithTheTier()
        {
            Assert.AreEqual(3.0f, QiAuraEffect.DurationOf(1));
            Assert.AreEqual(3.5f, QiAuraEffect.DurationOf(2));
            Assert.AreEqual(4.0f, QiAuraEffect.DurationOf(3));
            Assert.AreEqual(QiAuraEffect.DurationOf(1), QiAuraEffect.DurationOf(0));
            Assert.AreEqual(QiAuraEffect.DurationOf(3), QiAuraEffect.DurationOf(9));
        }
    }
}
