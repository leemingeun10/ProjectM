using Game.Sim.Ai;

namespace Game.Shared
{
    // The stand-in 비무 opponents: seeded AI techniques. Content constants like StageCatalog's
    // seeds (and distinct from them): changing one changes that opponent for every player.
    // Difficulty is spread 3/4/3. Shared by the game (offline fake backend) and the Cloud Code
    // module (when no other player has an entry), so both fight the same ten.
    public static class PvpAiPool
    {
        public static readonly (AiDifficulty difficulty, ulong seed)[] All =
        {
            (AiDifficulty.Easy, 0x3C6EF372FE94F82BUL),
            (AiDifficulty.Easy, 0xA54FF53A5F1D36F1UL),
            (AiDifficulty.Easy, 0x510E527FADE682D1UL),
            (AiDifficulty.Normal, 0x9B05688C2B3E6C1FUL),
            (AiDifficulty.Normal, 0x1F83D9ABFB41BD6BUL),
            (AiDifficulty.Normal, 0x5BE0CD19137E2179UL),
            (AiDifficulty.Normal, 0xCBBB9D5DC1059ED8UL),
            (AiDifficulty.Hard, 0x629A292A367CD507UL),
            (AiDifficulty.Hard, 0x9159015A3070DD17UL),
            (AiDifficulty.Hard, 0x152FECD8F70E5939UL),
        };

        // 1-based, as on the opponent card ("무인 N호").
        public static string NameOf(int index) => $"무인 {index + 1}호";
    }
}
