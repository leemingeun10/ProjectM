namespace Game.Client.Battle
{
    // How the damage number floated over a hit fighter is sized and timed. No Unity types.
    public static class DamageNumberRules
    {
        public const int MinFontSize = 56;
        public const int MaxFontSize = 128;
        // A hit that takes this share of the fighter's maximum HP (or more) is written at MaxFontSize.
        public const float FullSizeFraction = 0.4f;
        // Seconds (1x) the number takes to rise and fade; cut to what is left of the turn if shorter.
        public const float Seconds = 0.7f;

        // No number for a hit that did nothing.
        public static bool IsShown(int damage) => damage > 0;

        // Grows with the share of the fighter's maximum HP the hit took.
        public static int FontSize(int damage, int maxHp)
        {
            if (damage <= 0)
                return 0;
            float fraction = maxHp > 0 ? (float)damage / maxHp : 1f;
            float t = fraction / FullSizeFraction;
            if (t > 1f) t = 1f;
            return (int)(MinFontSize + (MaxFontSize - MinFontSize) * t + 0.5f);
        }

        // How long the number is shown when the impact is at `impact` in a motion of `interval` seconds.
        public static float Duration(float impact, float interval)
        {
            float left = interval - impact;
            return left < Seconds ? (left > 0f ? left : 0f) : Seconds;
        }
    }
}
