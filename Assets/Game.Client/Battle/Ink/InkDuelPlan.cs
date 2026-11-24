using Game.Sim.Battle;

namespace Game.Client.Battle.Ink
{
    // How one resolved turn is shown as two brush strokes meeting. No Unity types: everything is
    // derived from the TurnEvent, which is trusted as it stands (nothing is judged again here).
    public enum InkDuelKind
    {
        Parry,        // 막힘: slash vs slash, contact. No damage.
        Counter,      // 카운터: counter vs slash, contact. The counter wins.
        Cut,          // 끊김: slash vs thrust, contact. The slash cuts the loop.
        Crossed,      // 엇갈림: slash vs slash, no contact. Both are hit.
        OneSidedHit,  // 일방 적중: one side lands (failed counter, missed slash vs thrust, thrust vs counter).
        MutualHit,    // 서로 적중: thrust vs thrust.
        Nothing,      // 무위: counter vs counter.
    }

    // What becomes of one side's stroke once the turn is decided.
    public enum InkStrokeFate
    {
        Stay,         // drawn to its end and darkened
        StopAndFade,  // stopped where the strokes met and pales; past that point only a trace (a parry)
        Break,        // cut where the strokes met; what is left bleeds away
        Bleed,        // drawn to its end, then spreads and disappears
        Fade,         // drawn to its end, then pales
    }

    public enum InkSplashSize
    {
        None,
        Small,
        Medium,
        Large,
    }

    public readonly struct InkDuelPlan
    {
        public readonly InkDuelKind Kind;
        public readonly InkStrokeFate FateA;
        public readonly InkStrokeFate FateB;
        // Ink thrown where the strokes met; None when the turn had no contact.
        public readonly InkSplashSize Splash;
        // A landed thrust that did damage is stamped at the centre of its loop.
        public readonly bool StampA;
        public readonly bool StampB;

        public InkDuelPlan(InkDuelKind kind, InkStrokeFate fateA, InkStrokeFate fateB, InkSplashSize splash, bool stampA, bool stampB)
        {
            Kind = kind;
            FateA = fateA;
            FateB = fateB;
            Splash = splash;
            StampA = stampA;
            StampB = stampB;
        }

        // The strokes met this turn (TurnReason.CrossContact), so there is a contact point to show.
        public bool HasContact => Splash != InkSplashSize.None;

        // On a contact turn: the side whose stroke goes on through the contact point (the counter
        // or the cutting slash). False for A and B alike on a parry, where both stop.
        public bool WinnerIsA => HasContact && FateA == InkStrokeFate.Stay;
        public bool WinnerIsB => HasContact && FateB == InkStrokeFate.Stay;

        public static InkDuelPlan For(TurnEvent e)
        {
            bool contact = e.Reason == TurnReason.CrossContact;
            switch (e.TypeA, e.TypeB)
            {
                case (BattleStepType.Slash, BattleStepType.Slash):
                    return contact
                        ? new InkDuelPlan(InkDuelKind.Parry, InkStrokeFate.StopAndFade, InkStrokeFate.StopAndFade, InkSplashSize.Small, false, false)
                        : new InkDuelPlan(InkDuelKind.Crossed, InkStrokeFate.Stay, InkStrokeFate.Stay, InkSplashSize.None, false, false);

                case (BattleStepType.Counter, BattleStepType.Slash):
                    return contact
                        ? new InkDuelPlan(InkDuelKind.Counter, InkStrokeFate.Stay, InkStrokeFate.Break, InkSplashSize.Large, false, false)
                        : new InkDuelPlan(InkDuelKind.OneSidedHit, InkStrokeFate.Bleed, InkStrokeFate.Stay, InkSplashSize.None, false, false);

                case (BattleStepType.Thrust, BattleStepType.Slash):
                    return contact
                        ? new InkDuelPlan(InkDuelKind.Cut, InkStrokeFate.Break, InkStrokeFate.Stay, InkSplashSize.Medium, false, false)
                        : new InkDuelPlan(InkDuelKind.OneSidedHit, InkStrokeFate.Stay, InkStrokeFate.Bleed, InkSplashSize.None, e.DamageToB > 0, false);

                case (BattleStepType.Thrust, BattleStepType.Thrust):
                    return new InkDuelPlan(InkDuelKind.MutualHit, InkStrokeFate.Stay, InkStrokeFate.Stay, InkSplashSize.None, e.DamageToB > 0, e.DamageToA > 0);

                case (BattleStepType.Thrust, BattleStepType.Counter):
                    return new InkDuelPlan(InkDuelKind.OneSidedHit, InkStrokeFate.Stay, InkStrokeFate.Bleed, InkSplashSize.None, e.DamageToB > 0, false);

                case (BattleStepType.Counter, BattleStepType.Counter):
                    return new InkDuelPlan(InkDuelKind.Nothing, InkStrokeFate.Fade, InkStrokeFate.Fade, InkSplashSize.None, false, false);

                default:
                    // The mirrored matchups: plan it from B's side and swap the sides back.
                    InkDuelPlan m = For(new TurnEvent(e.TurnIndex, e.TypeB, e.TypeA, e.DamageToB, e.DamageToA, e.Reason, e.HpBAfter, e.HpAAfter));
                    return new InkDuelPlan(m.Kind, m.FateB, m.FateA, m.Splash, m.StampB, m.StampA);
            }
        }
    }
}
