namespace Game.Client.Flow
{
    // One line shown under the loading screen. Every tip restates a rule the game already
    // plays by (Game.sim's BattleSimulator, CombatPowerRules, CultivationRules, TechniqueBuilder,
    // BattleMatchups and the story's series battle); none adds to the story's setting.
    public static class LoadingTips
    {
        public static readonly string[] All =
        {
            "전투력은 내공과 외공을 곱해 정해진다. 둘 다 100이면 전투력 1이다.",
            "내공은 최대 체력을, 외공은 상대에게 주는 피해를 정한다.",
            "단련은 하루 한 번. 내공과 외공 중 하나가 10씩 오른다.",
            "한쪽을 50까지 단련하면 2단계, 150까지 단련하면 3단계에 이른다.",
            "베기와 베기가 엇갈리면 서로 막혀 아무도 다치지 않는다.",
            "찌르기가 상대의 베기 선에 걸리면 오히려 베인다. 피해 가면 그린 넓이만큼 찌른다.",
            "카운터는 10턴 중 두 번. 상대의 베기와 엇갈리면 되받아친다.",
            "카운터로는 찌르기를 막을 수 없다.",
            "10턴이 끝나도 둘 다 서 있으면 남은 체력의 비율이 큰 쪽이 이긴다.",
            "같은 턴에 둘 다 쓰러지면 무승부다.",
            "연전에서는 첫 판에 고른 무공으로 끝까지 싸운다.",
            "비무에서는 양쪽 모두 내공 100, 외공 100으로 겨룬다.",
        };

        // Tips come round in order, so consecutive loading screens differ.
        public static string Pick(int index)
        {
            int n = All.Length;
            return All[((index % n) + n) % n];
        }
    }
}
