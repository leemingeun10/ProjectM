namespace Game.Client.Battle.Ink
{
    public enum InkTurnPhase
    {
        Draw,     // both strokes are drawn into the frame
        Clash,    // ink is thrown where they met
        Verdict,  // the winning stroke darkens, the losing one breaks or bleeds away
        Motion,   // the fighters act (the turn's ReplayTurnTiming runs from here)
    }

    // The order and lengths of one replayed turn, in seconds at 1x:
    // 그리기 0.45 -> 충돌 0.15 -> 승부 0.40 (무위 0.20) -> 동작 (ReplayTurnTiming.Interval, 1.2 normally).
    // No Unity types. The replay divides by its speed, like ReplayTurnTiming.
    public readonly struct InkTurnTiming
    {
        public const float DrawSeconds = 0.45f;
        public const float ClashSeconds = 0.15f;
        public const float VerdictSeconds = 0.40f;
        // 무위 (counter vs counter): nothing to decide, so the verdict is cut short.
        public const float NothingVerdictSeconds = 0.20f;
        // The frame and its ink clear away over this long once the fighters start moving.
        public const float FrameFadeSeconds = 0.30f;
        // The sheet covers the fighters, so it is always gone this long before the strike lands.
        public const float ClearBeforeImpact = 0.10f;

        // How long the sheet takes to clear when the strike lands `impact` seconds into the motion:
        // FrameFadeSeconds, or less when the strike comes sooner than that.
        public static float ClearSeconds(float impact)
        {
            float latest = impact - ClearBeforeImpact;
            if (latest < 0f) latest = 0f;
            return latest < FrameFadeSeconds ? latest : FrameFadeSeconds;
        }

        public readonly float Draw;
        public readonly float Clash;
        public readonly float Verdict;
        public readonly float Motion;

        public InkTurnTiming(float draw, float clash, float verdict, float motion)
        {
            Draw = draw;
            Clash = clash;
            Verdict = verdict;
            Motion = motion;
        }

        public float ClashStart => Draw;
        public float VerdictStart => Draw + Clash;
        public float MotionStart => Draw + Clash + Verdict;
        public float Total => MotionStart + Motion;

        // motionSeconds: how long the fighters' part of this turn lasts (ReplayTurnTiming.Interval).
        public static InkTurnTiming For(InkDuelKind kind, float motionSeconds)
            => new InkTurnTiming(DrawSeconds, ClashSeconds,
                kind == InkDuelKind.Nothing ? NothingVerdictSeconds : VerdictSeconds, motionSeconds);

        public InkTurnPhase PhaseAt(float turnTime)
        {
            if (turnTime < ClashStart) return InkTurnPhase.Draw;
            if (turnTime < VerdictStart) return InkTurnPhase.Clash;
            if (turnTime < MotionStart) return InkTurnPhase.Verdict;
            return InkTurnPhase.Motion;
        }

        // 0..1 through the phase the time falls in (1 once it is over).
        public float Progress(InkTurnPhase phase, float turnTime)
        {
            float start, length;
            switch (phase)
            {
                case InkTurnPhase.Draw: start = 0f; length = Draw; break;
                case InkTurnPhase.Clash: start = ClashStart; length = Clash; break;
                case InkTurnPhase.Verdict: start = VerdictStart; length = Verdict; break;
                default: start = MotionStart; length = Motion; break;
            }
            if (length <= 0f)
                return turnTime >= start ? 1f : 0f;
            float p = (turnTime - start) / length;
            return p < 0f ? 0f : p > 1f ? 1f : p;
        }

        // Real seconds the whole turn takes at a replay speed (2x halves it).
        public float SecondsAt(float speed) => Total / speed;
    }
}
