using Game.Client.Battle;
using Game.Client.Battle.Ink;
using Game.Sim.Battle;
using NUnit.Framework;

namespace Game.Tests
{
    // How each of the turn table's matchups is shown by the ink duel (InkDuelPlan), and the turn's
    // order and lengths (InkTurnTiming).
    public class InkDuelPlanTests
    {
        private const BattleStepType S = BattleStepType.Slash;
        private const BattleStepType T = BattleStepType.Thrust;
        private const BattleStepType C = BattleStepType.Counter;
        private const TurnReason Hit = TurnReason.CrossContact;
        private const TurnReason Miss = TurnReason.Miss;
        private const TurnReason None = TurnReason.Unconditional;

        private static TurnEvent Turn(BattleStepType a, BattleStepType b, TurnReason reason, int damageToA, int damageToB)
            => new TurnEvent(3, a, b, damageToA, damageToB, reason, 100 - damageToA, 100 - damageToB);

        // The 14 directed matchups BattleSimulator can produce, with the damage its table gives.
        // typeA, typeB, reason, damage to A, damage to B -> kind, fate A, fate B, splash, stamp A, stamp B
        private static readonly object[] Matchups =
        {
            new object[] { S, S, Hit, 0, 0, InkDuelKind.Parry, InkStrokeFate.StopAndFade, InkStrokeFate.StopAndFade, InkSplashSize.Small, false, false },
            new object[] { S, S, Miss, 10, 10, InkDuelKind.Crossed, InkStrokeFate.Stay, InkStrokeFate.Stay, InkSplashSize.None, false, false },
            new object[] { C, S, Hit, 0, 20, InkDuelKind.Counter, InkStrokeFate.Stay, InkStrokeFate.Break, InkSplashSize.Large, false, false },
            new object[] { S, C, Hit, 20, 0, InkDuelKind.Counter, InkStrokeFate.Break, InkStrokeFate.Stay, InkSplashSize.Large, false, false },
            new object[] { C, S, Miss, 10, 0, InkDuelKind.OneSidedHit, InkStrokeFate.Bleed, InkStrokeFate.Stay, InkSplashSize.None, false, false },
            new object[] { S, C, Miss, 0, 10, InkDuelKind.OneSidedHit, InkStrokeFate.Stay, InkStrokeFate.Bleed, InkSplashSize.None, false, false },
            new object[] { T, S, Hit, 10, 0, InkDuelKind.Cut, InkStrokeFate.Break, InkStrokeFate.Stay, InkSplashSize.Medium, false, false },
            new object[] { S, T, Hit, 0, 10, InkDuelKind.Cut, InkStrokeFate.Stay, InkStrokeFate.Break, InkSplashSize.Medium, false, false },
            new object[] { T, S, Miss, 0, 12, InkDuelKind.OneSidedHit, InkStrokeFate.Stay, InkStrokeFate.Bleed, InkSplashSize.None, true, false },
            new object[] { S, T, Miss, 12, 0, InkDuelKind.OneSidedHit, InkStrokeFate.Bleed, InkStrokeFate.Stay, InkSplashSize.None, false, true },
            new object[] { T, T, None, 9, 12, InkDuelKind.MutualHit, InkStrokeFate.Stay, InkStrokeFate.Stay, InkSplashSize.None, true, true },
            new object[] { T, C, None, 0, 12, InkDuelKind.OneSidedHit, InkStrokeFate.Stay, InkStrokeFate.Bleed, InkSplashSize.None, true, false },
            new object[] { C, T, None, 12, 0, InkDuelKind.OneSidedHit, InkStrokeFate.Bleed, InkStrokeFate.Stay, InkSplashSize.None, false, true },
            new object[] { C, C, None, 0, 0, InkDuelKind.Nothing, InkStrokeFate.Fade, InkStrokeFate.Fade, InkSplashSize.None, false, false },
        };

        [TestCaseSource(nameof(Matchups))]
        public void EveryMatchup_HasItsKindFatesAndSplash(BattleStepType a, BattleStepType b, TurnReason reason, int damageToA, int damageToB,
            InkDuelKind kind, InkStrokeFate fateA, InkStrokeFate fateB, InkSplashSize splash, bool stampA, bool stampB)
        {
            InkDuelPlan plan = InkDuelPlan.For(Turn(a, b, reason, damageToA, damageToB));
            Assert.AreEqual(kind, plan.Kind);
            Assert.AreEqual(fateA, plan.FateA, "fate A");
            Assert.AreEqual(fateB, plan.FateB, "fate B");
            Assert.AreEqual(splash, plan.Splash);
            Assert.AreEqual(stampA, plan.StampA, "stamp A");
            Assert.AreEqual(stampB, plan.StampB, "stamp B");
        }

        // Swapping the two sides swaps what happens to their strokes and nothing else.
        [TestCaseSource(nameof(Matchups))]
        public void SwappingSides_SwapsTheFates(BattleStepType a, BattleStepType b, TurnReason reason, int damageToA, int damageToB,
            InkDuelKind kind, InkStrokeFate fateA, InkStrokeFate fateB, InkSplashSize splash, bool stampA, bool stampB)
        {
            InkDuelPlan mirrored = InkDuelPlan.For(Turn(b, a, reason, damageToB, damageToA));
            Assert.AreEqual(kind, mirrored.Kind);
            Assert.AreEqual(fateB, mirrored.FateA);
            Assert.AreEqual(fateA, mirrored.FateB);
            Assert.AreEqual(splash, mirrored.Splash);
            Assert.AreEqual(stampB, mirrored.StampA);
            Assert.AreEqual(stampA, mirrored.StampB);
        }

        // A contact turn always throws ink at a contact point; a turn without contact never does.
        [TestCaseSource(nameof(Matchups))]
        public void ContactTurns_AndOnlyThose_HaveAContactPoint(BattleStepType a, BattleStepType b, TurnReason reason, int damageToA, int damageToB,
            InkDuelKind kind, InkStrokeFate fateA, InkStrokeFate fateB, InkSplashSize splash, bool stampA, bool stampB)
        {
            InkDuelPlan plan = InkDuelPlan.For(Turn(a, b, reason, damageToA, damageToB));
            Assert.AreEqual(reason == TurnReason.CrossContact, plan.HasContact);
            if (reason == TurnReason.Unconditional)
                Assert.AreEqual(InkSplashSize.None, plan.Splash, "a matchup without a contact check has no contact point");
            // The stroke that goes on through the contact is the one that stays.
            Assert.AreEqual(plan.HasContact && plan.FateA == InkStrokeFate.Stay, plan.WinnerIsA);
            Assert.AreEqual(plan.HasContact && plan.FateB == InkStrokeFate.Stay, plan.WinnerIsB);
            Assert.IsFalse(plan.WinnerIsA && plan.WinnerIsB);
        }

        [Test]
        public void SplashGrows_FromParryToCutToCounter()
        {
            Assert.Less(BattleInkOverlay.SplashRadius(InkSplashSize.None), BattleInkOverlay.SplashRadius(InkSplashSize.Small));
            Assert.Less(BattleInkOverlay.SplashRadius(InkSplashSize.Small), BattleInkOverlay.SplashRadius(InkSplashSize.Medium));
            Assert.Less(BattleInkOverlay.SplashRadius(InkSplashSize.Medium), BattleInkOverlay.SplashRadius(InkSplashSize.Large));
        }

        // A thrust that lands but is too small to hurt (damage 0) leaves no stamp.
        [Test]
        public void LandedThrustWithoutDamage_IsNotStamped()
        {
            Assert.IsFalse(InkDuelPlan.For(Turn(T, S, Miss, 0, 0)).StampA);
            Assert.IsFalse(InkDuelPlan.For(Turn(C, T, None, 0, 0)).StampB);
            InkDuelPlan mutual = InkDuelPlan.For(Turn(T, T, None, 0, 7));
            Assert.IsTrue(mutual.StampA, "A's thrust did damage to B");
            Assert.IsFalse(mutual.StampB, "B's thrust did none to A");
        }

        // ---- The turn's order and lengths ----

        private const float Eps = 1e-4f;

        [Test]
        public void NormalTurn_IsDrawClashVerdictMotion_TwoPointTwoSeconds()
        {
            InkTurnTiming t = InkTurnTiming.For(InkDuelKind.Parry, ReplayTurnTiming.Normal.Interval);
            Assert.AreEqual(0.45f, t.Draw, Eps);
            Assert.AreEqual(0.15f, t.Clash, Eps);
            Assert.AreEqual(0.40f, t.Verdict, Eps);
            Assert.AreEqual(1.2f, t.Motion, Eps);
            Assert.AreEqual(0.45f, t.ClashStart, Eps);
            Assert.AreEqual(0.60f, t.VerdictStart, Eps);
            Assert.AreEqual(1.00f, t.MotionStart, Eps);
            Assert.AreEqual(2.2f, t.Total, Eps);
        }

        [Test]
        public void EveryKindButNothing_HasTheSameLengths()
        {
            foreach (InkDuelKind kind in System.Enum.GetValues(typeof(InkDuelKind)))
            {
                InkTurnTiming t = InkTurnTiming.For(kind, 1.2f);
                Assert.AreEqual(kind == InkDuelKind.Nothing ? 2.0f : 2.2f, t.Total, Eps, kind.ToString());
                Assert.AreEqual(kind == InkDuelKind.Nothing ? 0.20f : 0.40f, t.Verdict, Eps, kind.ToString());
            }
        }

        [Test]
        public void Phases_ComeInOrder()
        {
            InkTurnTiming t = InkTurnTiming.For(InkDuelKind.Counter, 1.2f);
            Assert.AreEqual(InkTurnPhase.Draw, t.PhaseAt(0f));
            Assert.AreEqual(InkTurnPhase.Draw, t.PhaseAt(0.44f));
            Assert.AreEqual(InkTurnPhase.Clash, t.PhaseAt(0.46f));
            Assert.AreEqual(InkTurnPhase.Clash, t.PhaseAt(0.59f));
            Assert.AreEqual(InkTurnPhase.Verdict, t.PhaseAt(0.61f));
            Assert.AreEqual(InkTurnPhase.Verdict, t.PhaseAt(0.99f));
            Assert.AreEqual(InkTurnPhase.Motion, t.PhaseAt(1.01f));
            Assert.AreEqual(InkTurnPhase.Motion, t.PhaseAt(2.19f));

            InkTurnPhase last = InkTurnPhase.Draw;
            for (float time = 0f; time <= t.Total; time += 0.01f)
            {
                InkTurnPhase phase = t.PhaseAt(time);
                Assert.GreaterOrEqual((int)phase, (int)last, $"at {time}");
                last = phase;
            }
        }

        [Test]
        public void Progress_RunsZeroToOneWithinItsPhase()
        {
            InkTurnTiming t = InkTurnTiming.For(InkDuelKind.Cut, 1.2f);
            Assert.AreEqual(0f, t.Progress(InkTurnPhase.Draw, 0f), Eps);
            Assert.AreEqual(1f, t.Progress(InkTurnPhase.Draw, 0.45f), Eps);
            Assert.AreEqual(1f, t.Progress(InkTurnPhase.Draw, 2f), Eps);
            Assert.AreEqual(0f, t.Progress(InkTurnPhase.Clash, 0.3f), Eps);
            Assert.AreEqual(0.5f, t.Progress(InkTurnPhase.Clash, 0.525f), Eps);
            Assert.AreEqual(0f, t.Progress(InkTurnPhase.Verdict, 0.6f), Eps);
            Assert.AreEqual(0.5f, t.Progress(InkTurnPhase.Verdict, 0.8f), Eps);
            Assert.AreEqual(1f, t.Progress(InkTurnPhase.Verdict, 1.0f), Eps);
            Assert.AreEqual(0.5f, t.Progress(InkTurnPhase.Motion, 1.6f), Eps);
        }

        [Test]
        public void TwoTimesSpeed_HalvesTheTurn()
        {
            InkTurnTiming normal = InkTurnTiming.For(InkDuelKind.Crossed, ReplayTurnTiming.Normal.Interval);
            Assert.AreEqual(2.2f, normal.SecondsAt(1f), Eps);
            Assert.AreEqual(1.1f, normal.SecondsAt(2f), Eps);
            Assert.AreEqual(1.0f, InkTurnTiming.For(InkDuelKind.Nothing, ReplayTurnTiming.Normal.Interval).SecondsAt(2f), Eps);
            // Ten full turns: 22 s at 1x, 11 s at 2x.
            Assert.AreEqual(22f, 10 * normal.SecondsAt(1f), 1e-3f);
            Assert.AreEqual(11f, 10 * normal.SecondsAt(2f), 1e-3f);
        }

        // The fighters' part keeps its strike at 0.48 s and finishes the HP change and the camera's
        // return inside the shortened 1.2 s.
        [Test]
        public void MotionPart_FitsItsStrikeAndCameraReturn()
        {
            ReplayTurnTiming motion = ReplayTurnTiming.Normal;
            Assert.AreEqual(1.2f, motion.Interval, Eps);
            Assert.AreEqual(0.48f, motion.Impact, Eps);
            Assert.AreEqual(0.78f, motion.FocusEnd, Eps);
            Assert.Less(motion.FocusEnd, motion.Interval);
            // A technique turn's own length carries over unchanged.
            Assert.AreEqual(1.0f + 2.6f, InkTurnTiming.For(InkDuelKind.Parry, 2.6f).Total, Eps);
        }
    }
}
