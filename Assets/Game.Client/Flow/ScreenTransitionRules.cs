namespace Game.Client.Flow
{
    public enum ScreenTransition
    {
        // Pick from the two screens (ScreenTransitionRules.Pick).
        Auto,
        // The old full-screen ink fade.
        Ink,
        // Between tab screens: a quick fade with a short sideways slide.
        Tab,
        // The weighty brush-stroke wipe.
        Brush,
        // The loading screen, for a first entry that takes a while.
        Loading,
    }

    // Which transition goes between two screens, and the tab order. Pure, so it is tested.
    public static class ScreenTransitionRules
    {
        public const float TabSeconds = 0.18f;
        public const float TabSlide = 70f;
        // A screen whose first entry took longer than this gets the loading screen then.
        public const float LoadingThresholdSeconds = 0.3f;

        // First entries measured over the threshold. The 2026-11-25 survey had 단련 1.7 s and
        // 비무 0.34 s; in the new layout (bundled Korean faces, rebuilt 단련 screen) they measured
        // 단련 0.59 s and 비무 0.013 s on 2026-11-26, so only 단련 stays.
        // Later entries take a few milliseconds and get the usual transition.
        public static bool IsSlowFirstEntry(GameScreen screen) => screen == GameScreen.Cultivation;

        // The screens with the tab bar: the lobby and the five tabs' screens.
        public static bool HasTabBar(GameScreen screen)
        {
            switch (screen)
            {
                case GameScreen.Home:
                case GameScreen.StoryChapters:
                case GameScreen.Cultivation:
                case GameScreen.Workshop:
                case GameScreen.Sparring:
                    return true;
                default:
                    return false;
            }
        }

        // Whether the tab screen's top bar has a sub-tab row: only with two or more sub-tabs.
        // Every tab has a single page now (비무 lost 수련), so none has the row.
        public static bool HasSubTabRow(GameScreen screen) => SubTabCount(screen) > 1;

        public static int SubTabCount(GameScreen screen) => HasTabBar(screen) && screen != GameScreen.Home ? 1 : 0;

        // Position in the tab bar: 스토리 · 단련 · 로비 · 무공 · 비무.
        public static int TabIndex(GameScreen screen)
        {
            switch (screen)
            {
                case GameScreen.StoryChapters: return 0;
                case GameScreen.Cultivation: return 1;
                case GameScreen.Home: return 2;
                case GameScreen.Workshop: return 3;
                case GameScreen.Sparring: return 4;
                default: return -1;
            }
        }

        public static ScreenTransition Pick(GameScreen from, GameScreen to, bool firstVisit)
        {
            if (firstVisit && IsSlowFirstEntry(to))
                return ScreenTransition.Loading;
            if (HasTabBar(from) && HasTabBar(to) && from != GameScreen.Title)
                return ScreenTransition.Tab;
            return ScreenTransition.Brush;
        }

        // Which side the new screen slides in from: +1 from the right (moving to a tab further
        // right), -1 from the left, 0 no slide.
        public static int SlideDirection(GameScreen from, GameScreen to)
        {
            int a = TabIndex(from), b = TabIndex(to);
            if (a < 0 || b < 0 || a == b)
                return 0;
            return b > a ? 1 : -1;
        }
    }
}
