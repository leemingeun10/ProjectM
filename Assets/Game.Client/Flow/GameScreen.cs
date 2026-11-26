namespace Game.Client.Flow
{
    // Top-level screens. Exactly one is shown at a time; GameFlowController owns the switching.
    public enum GameScreen
    {
        Title,
        Home,
        // 무공 제작: the only place techniques are drawn and saved to slots.
        Workshop,
        // Retired (수련 moved into the story): no screen any more. Kept so the numbers stored
        // in buttons and scenes stay the same.
        Training,
        // 비무: PvP lobby.
        Sparring,
        // Battle replay, entered from Training, Sparring or the story.
        Battle,
        // 캐릭터: the character screen (stats, appearance and the once-a-day 외공/내공 training).
        Cultivation,
        // 스토리: the story map and its stages (new values go at the end only; buttons store the number).
        Story,
        // 스토리 tab: the chapter list with progress; a chapter opens its map on the Story screen.
        StoryChapters,
    }
}
