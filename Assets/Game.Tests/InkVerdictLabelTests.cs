using Game.Client.Battle;
using Game.Client.Battle.Ink;
using Game.Sim.Battle;
using NUnit.Framework;

namespace Game.Tests
{
    // The word stamped on the ink duel's sheet for every result kind and side (InkVerdictLabel),
    // the damage number's size (DamageNumberRules), and how early the sheet clears.
    public class InkVerdictLabelTests
    {
        private const BattleStepType S = BattleStepType.Slash;
        private const BattleStepType T = BattleStepType.Thrust;
        private const BattleStepType C = BattleStepType.Counter;
        private const TurnReason Hit = TurnReason.CrossContact;
        private const TurnReason Miss = TurnReason.Miss;
        private const TurnReason None = TurnReason.Unconditional;

        private static TurnEvent Turn(BattleStepType a, BattleStepType b, TurnReason reason, int damageToA, int damageToB)
            => new TurnEvent(3, a, b, damageToA, damageToB, reason, 100 - damageToA, 100 - damageToB);

        // typeA (player), typeB, reason, damage to A, damage to B -> word, tone
        private static readonly object[] Cases =
        {
            // The 14 directed matchups with damage.
            new object[] { S, S, Hit, 0, 0, "막힘", InkVerdictTone.Even },
            new object[] { S, S, Miss, 10, 10, "서로 베임", InkVerdictTone.Even },
            new object[] { C, S, Hit, 0, 20, "받아치기", InkVerdictTone.Mine },
            new object[] { S, C, Hit, 20, 0, "받아치기 당함", InkVerdictTone.Theirs },
            new object[] { C, S, Miss, 10, 0, "받아치기 실패", InkVerdictTone.Theirs },
            new object[] { S, C, Miss, 0, 10, "상대 받아치기 실패", InkVerdictTone.Mine },
            new object[] { S, T, Hit, 0, 10, "끊음", InkVerdictTone.Mine },
            new object[] { T, S, Hit, 10, 0, "끊김", InkVerdictTone.Theirs },
            new object[] { T, S, Miss, 0, 12, "찌르기 적중", InkVerdictTone.Mine },
            new object[] { S, T, Miss, 12, 0, "찔림", InkVerdictTone.Theirs },
            new object[] { T, T, None, 9, 12, "서로 찌름", InkVerdictTone.Even },
            new object[] { T, C, None, 0, 12, "찌르기 적중", InkVerdictTone.Mine },
            new object[] { C, T, None, 12, 0, "찔림", InkVerdictTone.Theirs },
            new object[] { C, C, None, 0, 0, "무위", InkVerdictTone.Even },
            // A landed thrust whose loop was too small to hurt.
            new object[] { T, S, Miss, 0, 0, "원이 작아 피해 없음", InkVerdictTone.Even },
            new object[] { S, T, Miss, 0, 0, "상대 원이 작아 피해 없음", InkVerdictTone.Even },
            new object[] { T, C, None, 0, 0, "원이 작아 피해 없음", InkVerdictTone.Even },
            new object[] { C, T, None, 0, 0, "상대 원이 작아 피해 없음", InkVerdictTone.Even },
            new object[] { T, T, None, 0, 0, "서로 원이 작아 피해 없음", InkVerdictTone.Even },
            new object[] { T, T, None, 0, 12, "찌르기 적중", InkVerdictTone.Mine },
            new object[] { T, T, None, 9, 0, "찔림", InkVerdictTone.Theirs },
        };

        [TestCaseSource(nameof(Cases))]
        public void EveryResult_HasItsWordFromThePlayersSide(BattleStepType a, BattleStepType b, TurnReason reason,
            int damageToA, int damageToB, string word, InkVerdictTone tone)
        {
            InkVerdictLabel label = InkVerdictLabel.For(Turn(a, b, reason, damageToA, damageToB));
            Assert.AreEqual(word, label.Text);
            Assert.AreEqual(tone, label.Tone);
        }

        // Swapping the sides turns a result for the player into one against, and leaves an even one even.
        [TestCaseSource(nameof(Cases))]
        public void SwappingSides_SwapsWhomItWentFor(BattleStepType a, BattleStepType b, TurnReason reason,
            int damageToA, int damageToB, string word, InkVerdictTone tone)
        {
            InkVerdictLabel mirrored = InkVerdictLabel.For(Turn(b, a, reason, damageToB, damageToA));
            InkVerdictTone expected = tone == InkVerdictTone.Mine ? InkVerdictTone.Theirs
                : tone == InkVerdictTone.Theirs ? InkVerdictTone.Mine : InkVerdictTone.Even;
            Assert.AreEqual(expected, mirrored.Tone);
            Assert.IsNotEmpty(mirrored.Text);
        }

        [Test]
        public void DamageNumber_IsNotShownForZeroDamage()
        {
            Assert.IsFalse(DamageNumberRules.IsShown(0));
            Assert.IsFalse(DamageNumberRules.IsShown(-3));
            Assert.IsTrue(DamageNumberRules.IsShown(1));
            Assert.AreEqual(0, DamageNumberRules.FontSize(0, 100));
        }

        [Test]
        public void DamageNumber_GrowsWithTheShareOfMaxHp()
        {
            int small = DamageNumberRules.FontSize(5, 100);
            int medium = DamageNumberRules.FontSize(20, 100);
            int large = DamageNumberRules.FontSize(40, 100);
            Assert.Less(small, medium);
            Assert.Less(medium, large);
            Assert.GreaterOrEqual(small, DamageNumberRules.MinFontSize);
            Assert.AreEqual(DamageNumberRules.MaxFontSize, large);
            // Past the full-size share it stops growing.
            Assert.AreEqual(DamageNumberRules.MaxFontSize, DamageNumberRules.FontSize(90, 100));
            Assert.AreEqual(DamageNumberRules.MaxFontSize, DamageNumberRules.FontSize(500, 100));
        }

        // The share is what counts: the same damage is written larger on a fighter with less HP.
        [Test]
        public void DamageNumber_DependsOnTheShareNotTheAmount()
        {
            Assert.Greater(DamageNumberRules.FontSize(20, 100), DamageNumberRules.FontSize(20, 400));
            Assert.AreEqual(DamageNumberRules.FontSize(10, 100), DamageNumberRules.FontSize(100, 1000));
        }

        [Test]
        public void DamageNumber_FitsIntoWhatIsLeftOfTheTurn()
        {
            ReplayTurnTiming normal = ReplayTurnTiming.Normal;
            Assert.AreEqual(DamageNumberRules.Seconds, DamageNumberRules.Duration(normal.Impact, normal.Interval), 1e-5f);
            Assert.AreEqual(0.3f, DamageNumberRules.Duration(0.9f, 1.2f), 1e-5f);
            Assert.AreEqual(0f, DamageNumberRules.Duration(1.2f, 1.2f), 1e-5f);
        }

        // The sheet covers the fighters, so it has cleared before the strike lands.
        [Test]
        public void Sheet_HasClearedBeforeTheStrike()
        {
            float normal = InkTurnTiming.ClearSeconds(ReplayTurnTiming.Normal.Impact);
            Assert.AreEqual(InkTurnTiming.FrameFadeSeconds, normal, 1e-5f);
            Assert.Less(normal, ReplayTurnTiming.Normal.Impact);
            // An early strike shortens the clearing instead of being covered.
            Assert.AreEqual(0.10f, InkTurnTiming.ClearSeconds(0.20f), 1e-5f);
            Assert.AreEqual(0f, InkTurnTiming.ClearSeconds(0.05f), 1e-5f);
        }
    }
}
