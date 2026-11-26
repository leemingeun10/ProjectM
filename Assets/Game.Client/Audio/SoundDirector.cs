using Game.Client.Flow;

namespace Game.Client.Audio
{
    // The music a screen opens with (GameFlowController calls this after a screen's own
    // ScreenEntered handlers). The story screen leaves it to the map (chapter music and air, or
    // the lobby music on the node map); a battle takes the music it was started with.
    public static class SoundDirector
    {
        public static void ScreenEntered(GameScreen screen)
        {
            if (screen == GameScreen.Story)
                return;
            if (screen == GameScreen.Battle)
                Sound.Music(Sound.TakeBattleMusic());
            else
                Sound.Music(SoundRules.MusicForScreen(screen));
            Sound.Ambience(null);
            Sound.Duck(false);
        }
    }
}
