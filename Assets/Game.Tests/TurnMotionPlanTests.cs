using Game.Client.Battle;
using Game.Sim.Battle;
using NUnit.Framework;

namespace Game.Tests
{
    // Which motion each fighter plays for every result of a turn (TurnMotionPlan), and where a
    // hit turns from light to heavy.
    public class TurnMotionPlanTests
    {
        private const BattleStepType S = BattleStepType.Slash;
        private const BattleStepType T = BattleStepType.Thrust;
        private const BattleStepType C = BattleStepType.Counter;
        private const TurnReason Hit = TurnReason.CrossContact;
        private const TurnReason Miss = TurnReason.Miss;
        private const TurnReason None = TurnReason.Unconditional;

        private const FighterMotion Attack = FighterMotion.Attack;
        private const FighterMotion Stance = FighterMotion.Stance;
        private const FighterMotion StanceThenHit = FighterMotion.StanceThenHit;
        private const FighterMotion AttackThenHit = FighterMotion.AttackThenHit;

        private static TurnEvent Turn(BattleStepType a, BattleStepType b, TurnReason reason, int damageToA, int damageToB)
            => new TurnEvent(3, a, b, damageToA, damageToB, reason, 100 - damageToA, 100 - damageToB);

        // typeA, typeB, reason, damage to A, damage to B -> A's motion and reaction, B's motion and reaction
        private static readonly object[] Cases =
        {
            // The 14 directed matchups with the damage the turn table gives.
            new object[] { S, S, Hit, 0, 0, Attack, ImpactReaction.Bounce, Attack, ImpactReaction.Bounce },
            new object[] { S, S, Miss, 10, 10, Attack, ImpactReaction.Flinch, Attack, ImpactReaction.Flinch },
            new object[] { C, S, Hit, 0, 20, Attack, ImpactReaction.None, AttackThenHit, ImpactReaction.Hit },
            new object[] { S, C, Hit, 20, 0, AttackThenHit, ImpactReaction.Hit, Attack, ImpactReaction.None },
            new object[] { C, S, Miss, 10, 0, StanceThenHit, ImpactReaction.Hit, Attack, ImpactReaction.None },
            new object[] { S, C, Miss, 0, 10, Attack, ImpactReaction.None, StanceThenHit, ImpactReaction.Hit },
            new object[] { T, S, Hit, 10, 0, StanceThenHit, ImpactReaction.Hit, Attack, ImpactReaction.None },
            new object[] { S, T, Hit, 0, 10, Attack, ImpactReaction.None, StanceThenHit, ImpactReaction.Hit },
            new object[] { T, S, Miss, 0, 12, Attack, ImpactReaction.None, StanceThenHit, ImpactReaction.Hit },
            new object[] { S, T, Miss, 12, 0, StanceThenHit, ImpactReaction.Hit, Attack, ImpactReaction.None },
            new object[] { T, T, None, 9, 12, Attack, ImpactReaction.Flinch, Attack, ImpactReaction.Flinch },
            new object[] { T, C, None, 0, 12, Attack, ImpactReaction.None, StanceThenHit, ImpactReaction.Hit },
            new object[] { C, T, None, 12, 0, StanceThenHit, ImpactReaction.Hit, Attack, ImpactReaction.None },
            new object[] { C, C, None, 0, 0, Stance, ImpactReaction.None, Stance, ImpactReaction.None },
            // A thrust too small to hurt: the thruster attacks, the other side plays its own move unhit.
            new object[] { T, S, Miss, 0, 0, Attack, ImpactReaction.None, Attack, ImpactReaction.None },
            new object[] { S, T, Miss, 0, 0, Attack, ImpactReaction.None, Attack, ImpactReaction.None },
            new object[] { T, C, None, 0, 0, Attack, ImpactReaction.None, Attack, ImpactReaction.None },
            new object[] { C, T, None, 0, 0, Attack, ImpactReaction.None, Attack, ImpactReaction.None },
            new object[] { T, T, None, 0, 0, Attack, ImpactReaction.None, Attack, ImpactReaction.None },
            // Thrust against thrust where only one loop was large enough.
            new object[] { T, T, None, 0, 12, Attack, ImpactReaction.None, StanceThenHit, ImpactReaction.Hit },
            new object[] { T, T, None, 9, 0, StanceThenHit, ImpactReaction.Hit, Attack, ImpactReaction.None },
            // Only one side of a crossed slash did damage.
            new object[] { S, S, Miss, 10, 0, StanceThenHit, ImpactReaction.Hit, Attack, ImpactReaction.None },
        };

        [TestCaseSource(nameof(Cases))]
        public void EveryResult_GivesBothSidesTheirMotion(BattleStepType a, BattleStepType b, TurnReason reason, int damageToA, int damageToB,
            FighterMotion motionA, ImpactReaction reactionA, FighterMotion motionB, ImpactReaction reactionB)
        {
            TurnMotionPlan plan = TurnMotionPlan.For(Turn(a, b, reason, damageToA, damageToB));
            Assert.AreEqual(motionA, plan.A.Motion, "A motion");
            Assert.AreEqual(reactionA, plan.A.Reaction, "A reaction");
            Assert.AreEqual(motionB, plan.B.Motion, "B motion");
            Assert.AreEqual(reactionB, plan.B.Reaction, "B reaction");
        }

        // The same rule is applied to both sides: swapping them swaps what they do.
        [TestCaseSource(nameof(Cases))]
        public void SwappingSides_SwapsTheMotions(BattleStepType a, BattleStepType b, TurnReason reason, int damageToA, int damageToB,
            FighterMotion motionA, ImpactReaction reactionA, FighterMotion motionB, ImpactReaction reactionB)
        {
            TurnMotionPlan mirrored = TurnMotionPlan.For(Turn(b, a, reason, damageToB, damageToA));
            Assert.AreEqual(motionB, mirrored.A.Motion);
            Assert.AreEqual(reactionB, mirrored.A.Reaction);
            Assert.AreEqual(motionA, mirrored.B.Motion);
            Assert.AreEqual(reactionA, mirrored.B.Reaction);
        }

        // Whoever is hit by the hit clip took damage, and nobody else is.
        [TestCaseSource(nameof(Cases))]
        public void OnlyAHurtSide_Reacts(BattleStepType a, BattleStepType b, TurnReason reason, int damageToA, int damageToB,
            FighterMotion motionA, ImpactReaction reactionA, FighterMotion motionB, ImpactReaction reactionB)
        {
            TurnMotionPlan plan = TurnMotionPlan.For(Turn(a, b, reason, damageToA, damageToB));
            Assert.AreEqual(damageToA > 0, plan.A.Reaction == ImpactReaction.Hit || plan.A.Reaction == ImpactReaction.Flinch);
            Assert.AreEqual(damageToB > 0, plan.B.Reaction == ImpactReaction.Hit || plan.B.Reaction == ImpactReaction.Flinch);
            Assert.AreEqual(plan.A.Motion == Attack || plan.A.Motion == AttackThenHit, plan.A.Attacks);
            // A side that does not swing is either hit or in a counter stand-off.
            if (!plan.A.Attacks)
                Assert.IsTrue(plan.A.Reaction == ImpactReaction.Hit || (a == C && b == C));
        }

        [Test]
        public void HitWeight_IsNoneWithoutDamage()
        {
            Assert.AreEqual(HitWeight.None, TurnMotionPlan.WeightOf(0, 100));
            Assert.AreEqual(HitWeight.None, TurnMotionPlan.WeightOf(-5, 100));
        }

        [Test]
        public void HitWeight_TurnsHeavyAtTheShareOfMaxHp()
        {
            Assert.AreEqual(15, TurnMotionPlan.HeavyHitPercent);
            Assert.AreEqual(HitWeight.Light, TurnMotionPlan.WeightOf(1, 100));
            Assert.AreEqual(HitWeight.Light, TurnMotionPlan.WeightOf(14, 100));
            Assert.AreEqual(HitWeight.Heavy, TurnMotionPlan.WeightOf(15, 100));
            Assert.AreEqual(HitWeight.Heavy, TurnMotionPlan.WeightOf(100, 100));
            // The share counts, not the amount: 29/200 is 14.5%, 30/200 is 15%.
            Assert.AreEqual(HitWeight.Light, TurnMotionPlan.WeightOf(29, 200));
            Assert.AreEqual(HitWeight.Heavy, TurnMotionPlan.WeightOf(30, 200));
            Assert.AreEqual(HitWeight.Light, TurnMotionPlan.WeightOf(8, 230));
            Assert.AreEqual(HitWeight.Heavy, TurnMotionPlan.WeightOf(22, 78));
        }

        [Test]
        public void HitWeight_IsHeavyWhenMaxHpIsUnknown()
            => Assert.AreEqual(HitWeight.Heavy, TurnMotionPlan.WeightOf(1, 0));
    }
}
