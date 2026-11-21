using Game.Sim.Battle;

namespace Game.Client.Battle
{
    // What one fighter does with its body during the motion part of a turn.
    public enum FighterMotion
    {
        Attack,         // plays its own move's clip to the end (CombatClipSelector; a counter that did not land is its guard)
        Stance,         // takes its stance and does not attack
        StanceThenHit,  // waits in its stance, then is hit when the strike lands
        AttackThenHit,  // starts its attack, then is hit when the strike lands
    }

    // What happens to that fighter at the moment of impact.
    public enum ImpactReaction
    {
        None,
        Flinch,  // a short jolt in the middle of its own attack (both sides were hurt)
        Bounce,  // knocked back a little as the blades meet (a parry)
        Hit,     // the hit clip (light or heavy, see HitWeight)
    }

    public enum HitWeight
    {
        None,
        Light,
        Heavy,
    }

    public readonly struct FighterMotionPlan
    {
        public readonly FighterMotion Motion;
        public readonly ImpactReaction Reaction;

        public FighterMotionPlan(FighterMotion motion, ImpactReaction reaction)
        {
            Motion = motion;
            Reaction = reaction;
        }

        // The fighter swings: its move's clip is started when the motion begins.
        public bool Attacks => Motion == FighterMotion.Attack || Motion == FighterMotion.AttackThenHit;
    }

    // Picks both fighters' motions from the turn's result, by one rule applied to each side. No
    // Unity types, and nothing is judged again: only the TurnEvent's step types, whether the
    // strokes met, and the damage each side took are read.
    //
    //   hurt, and hurt the other   -> attacks, flinches at the impact
    //   hurt, did no damage        -> does not attack: stance, then the hit clip at the impact
    //                                 (a slash caught by a counter starts its swing first)
    //   not hurt, did damage       -> attacks to the end
    //   nobody hurt, strokes met   -> both attack and bounce off each other (a parry)
    //   nobody hurt, no contact    -> each plays its own move (a thrust too small to hurt)
    //   counter against counter    -> both only take their stance
    public readonly struct TurnMotionPlan
    {
        // A hit that takes at least this share of the fighter's maximum HP is a heavy one.
        public const int HeavyHitPercent = 15;

        public readonly FighterMotionPlan A;
        public readonly FighterMotionPlan B;

        public TurnMotionPlan(FighterMotionPlan a, FighterMotionPlan b)
        {
            A = a;
            B = b;
        }

        public static TurnMotionPlan For(TurnEvent e)
        {
            bool contact = e.Reason == TurnReason.CrossContact;
            return new TurnMotionPlan(
                Side(e.TypeA, e.TypeB, contact, e.DamageToA, e.DamageToB),
                Side(e.TypeB, e.TypeA, contact, e.DamageToB, e.DamageToA));
        }

        private static FighterMotionPlan Side(BattleStepType own, BattleStepType other, bool contact, int taken, int dealt)
        {
            if (own == BattleStepType.Counter && other == BattleStepType.Counter)
                return new FighterMotionPlan(FighterMotion.Stance, ImpactReaction.None);

            if (taken > 0 && dealt > 0)
                return new FighterMotionPlan(FighterMotion.Attack, ImpactReaction.Flinch);

            if (taken > 0)
            {
                bool countered = own == BattleStepType.Slash && other == BattleStepType.Counter && contact;
                return new FighterMotionPlan(countered ? FighterMotion.AttackThenHit : FighterMotion.StanceThenHit, ImpactReaction.Hit);
            }

            if (dealt == 0 && contact)
                return new FighterMotionPlan(FighterMotion.Attack, ImpactReaction.Bounce);

            return new FighterMotionPlan(FighterMotion.Attack, ImpactReaction.None);
        }

        // Light or heavy by the share of the fighter's maximum HP the hit took; None for no damage.
        public static HitWeight WeightOf(int damage, int maxHp)
        {
            if (damage <= 0)
                return HitWeight.None;
            if (maxHp <= 0)
                return HitWeight.Heavy;
            return (long)damage * 100 >= (long)maxHp * HeavyHitPercent ? HitWeight.Heavy : HitWeight.Light;
        }
    }
}
