using Game.Client.Story;

namespace Game.Client.Pvp
{
    // 비무 opens once part 1 of the story is cleared: one of the endings (E-1, E-2, E-3)
    // finished. The client decides this from the story save (storymap.json); the old 수련
    // record (progress.json, Game.Sim's ProgressRules.IsPvpUnlocked) no longer opens it, so a save
    // with only that record stays locked. Old saves follow the same rule.
    public static class PvpUnlockRules
    {
        public const string LockedLabel = "1부 스토리 클리어 시 해제";

        public static bool IsUnlocked(StoryProgress progress) => progress.EndingCleared;

        // From the save as it is on disk (the verify folder in checks).
        public static bool IsUnlocked(StoryBook book) => book != null && IsUnlocked(StoryProgressStore.Load(book));
    }
}
