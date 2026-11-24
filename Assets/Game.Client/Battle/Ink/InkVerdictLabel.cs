using Game.Sim.Battle;

namespace Game.Client.Battle.Ink
{
    // Whom the turn went for, seen from the player's side (A). Picks the colour of the verdict word.
    public enum InkVerdictTone
    {
        Even,  // nobody came out ahead (막힘, 서로 베임, 서로 찌름, 무위, a thrust too small to hurt)
        Mine,  // the player's stroke won
        Theirs // the opponent's stroke won
    }

    // The short word stamped on the sheet when the verdict starts, always from the player's (side
    // A's) point of view. No Unity types: it reads only the TurnEvent, which is trusted as it stands.
    public readonly struct InkVerdictLabel
    {
        public const string Parry = "막힘";
        public const string Crossed = "서로 베임";
        public const string CounterMine = "받아치기";
        public const string CounterTheirs = "받아치기 당함";
        public const string CounterFailedMine = "받아치기 실패";
        public const string CounterFailedTheirs = "상대 받아치기 실패";
        public const string CutMine = "끊음";
        public const string CutTheirs = "끊김";
        public const string ThrustMine = "찌르기 적중";
        public const string ThrustTheirs = "찔림";
        public const string MutualThrust = "서로 찌름";
        public const string Nothing = "무위";
        // A landed thrust whose loop was too small to do any damage.
        public const string SmallLoopMine = "원이 작아 피해 없음";
        public const string SmallLoopTheirs = "상대 원이 작아 피해 없음";
        public const string SmallLoopBoth = "서로 원이 작아 피해 없음";

        public readonly string Text;
        public readonly InkVerdictTone Tone;

        public InkVerdictLabel(string text, InkVerdictTone tone)
        {
            Text = text;
            Tone = tone;
        }

        public static InkVerdictLabel For(TurnEvent e)
        {
            bool contact = e.Reason == TurnReason.CrossContact;
            switch (e.TypeA, e.TypeB)
            {
                case (BattleStepType.Slash, BattleStepType.Slash):
                    return contact ? Even(Parry) : Even(Crossed);

                case (BattleStepType.Counter, BattleStepType.Slash):
                    return contact ? Mine(CounterMine) : Theirs(CounterFailedMine);
                case (BattleStepType.Slash, BattleStepType.Counter):
                    return contact ? Theirs(CounterTheirs) : Mine(CounterFailedTheirs);

                case (BattleStepType.Thrust, BattleStepType.Slash):
                    return contact ? Theirs(CutTheirs) : MyThrust(e);
                case (BattleStepType.Slash, BattleStepType.Thrust):
                    return contact ? Mine(CutMine) : TheirThrust(e);

                case (BattleStepType.Thrust, BattleStepType.Counter):
                    return MyThrust(e);
                case (BattleStepType.Counter, BattleStepType.Thrust):
                    return TheirThrust(e);

                case (BattleStepType.Thrust, BattleStepType.Thrust):
                    if (e.DamageToA > 0 && e.DamageToB > 0) return Even(MutualThrust);
                    if (e.DamageToB > 0) return Mine(ThrustMine);
                    if (e.DamageToA > 0) return Theirs(ThrustTheirs);
                    return Even(SmallLoopBoth);

                default:
                    return Even(Nothing);
            }
        }

        private static InkVerdictLabel MyThrust(TurnEvent e)
            => e.DamageToB > 0 ? Mine(ThrustMine) : Even(SmallLoopMine);

        private static InkVerdictLabel TheirThrust(TurnEvent e)
            => e.DamageToA > 0 ? Theirs(ThrustTheirs) : Even(SmallLoopTheirs);

        private static InkVerdictLabel Even(string text) => new InkVerdictLabel(text, InkVerdictTone.Even);
        private static InkVerdictLabel Mine(string text) => new InkVerdictLabel(text, InkVerdictTone.Mine);
        private static InkVerdictLabel Theirs(string text) => new InkVerdictLabel(text, InkVerdictTone.Theirs);
    }
}
