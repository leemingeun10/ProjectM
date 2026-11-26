using System.Collections.Generic;

namespace Game.Client.Audio
{
    public enum SoundChannel
    {
        // 배경음
        Music,
        // 환경음
        Ambience,
        // 효과음
        Effects,
        Ui,
    }

    // What one sound ID is. Priority: 1 battle effects, 2 battle music, 3 lobby music, 4 the rest
    // (the order to make them in).
    public readonly struct SoundDef
    {
        public readonly string Id;
        public readonly SoundChannel Channel;
        public readonly bool Loop;
        public readonly float Seconds;
        public readonly int Priority;
        // At most this many copies at once; a further Play while that many still sound is dropped.
        public readonly int MaxVoices;
        public readonly string Where;

        public SoundDef(string id, SoundChannel channel, bool loop, float seconds, int priority, string where, int maxVoices = 2)
        {
            Id = id;
            Channel = channel;
            Loop = loop;
            Seconds = seconds;
            Priority = priority;
            Where = where;
            MaxVoices = maxVoices;
        }
    }

    public static class SoundCatalog
    {
        private const SoundChannel M = SoundChannel.Music, A = SoundChannel.Ambience, E = SoundChannel.Effects, U = SoundChannel.Ui;

        public static readonly SoundDef[] All =
        {
            new SoundDef(SoundIds.MusicLobby, M, true, 90f, 3, "타이틀, 로비, 탭 화면, 걷는 맵이 없는 장의 지도"),
            new SoundDef(SoundIds.MusicField1, M, true, 90f, 4, "스토리 맵 1장"),
            new SoundDef(SoundIds.MusicField2, M, true, 90f, 4, "스토리 맵 2장"),
            new SoundDef(SoundIds.MusicField3, M, true, 90f, 4, "스토리 맵 3장"),
            new SoundDef(SoundIds.MusicBattle, M, true, 60f, 2, "일반 전투, 비무"),
            new SoundDef(SoundIds.MusicBattleBoss, M, true, 60f, 2, "보스·연전 전투 (1-6, 2-5, 2-7, 3-2, 3-7)"),

            new SoundDef(SoundIds.AmbRiver, A, true, 30f, 4, "1장 맵: 강물"),
            new SoundDef(SoundIds.AmbValleyWind, A, true, 30f, 4, "2장 맵: 골짜기 바람"),
            new SoundDef(SoundIds.AmbMountain, A, true, 30f, 4, "3장 맵: 산바람과 솔숲"),
            new SoundDef(SoundIds.AmbJail, A, true, 30f, 4, "2장 맵: 지하 뇌옥 안"),

            new SoundDef(SoundIds.BattleTurnStart, E, false, 0.6f, 1, "전투: 턴 시작"),
            new SoundDef(SoundIds.BattleStrokeDrawn, E, false, 0.5f, 1, "전투: 두 획이 그려짐"),
            new SoundDef(SoundIds.BattleLinesTouch, E, false, 0.4f, 1, "전투: 두 선이 닿음"),
            new SoundDef(SoundIds.BattleHitSlash, E, false, 0.5f, 1, "전투: 베기 적중"),
            new SoundDef(SoundIds.BattleHitThrust, E, false, 0.5f, 1, "전투: 찌르기 적중"),
            new SoundDef(SoundIds.BattleGuard, E, false, 0.5f, 1, "전투: 막기 (닿았지만 피해 없음)"),
            new SoundDef(SoundIds.BattleCounter, E, false, 0.7f, 1, "전투: 카운터 성공"),
            new SoundDef(SoundIds.BattleVerdict, E, false, 0.5f, 1, "전투: 판정 글자"),
            new SoundDef(SoundIds.BattleWin, E, false, 3f, 1, "전투: 승리", 1),
            new SoundDef(SoundIds.BattleLose, E, false, 3f, 1, "전투: 패배·무승부", 1),

            new SoundDef(SoundIds.WorkshopDrawing, E, true, 2f, 4, "무공 제작: 획을 그리는 동안", 1),
            new SoundDef(SoundIds.WorkshopStrokeDone, E, false, 0.5f, 4, "무공 제작: 획 완성"),
            new SoundDef(SoundIds.WorkshopTurnDelete, E, false, 0.5f, 4, "무공 제작: 턴 삭제"),
            new SoundDef(SoundIds.WorkshopSave, E, false, 1f, 4, "무공 제작: 슬롯 저장"),

            new SoundDef(SoundIds.CultivationInternal, E, false, 3f, 4, "단련: 내공 단련", 1),
            new SoundDef(SoundIds.CultivationExternal, E, false, 3f, 4, "단련: 외공 단련", 1),
            new SoundDef(SoundIds.CultivationStatUp, E, false, 1.5f, 4, "단련: 수치 상승·단계 상승"),

            new SoundDef(SoundIds.StepEarth, E, false, 0.3f, 4, "걷는 맵: 흙·모래 발소리", 3),
            new SoundDef(SoundIds.StepStone, E, false, 0.3f, 4, "걷는 맵: 돌바닥·바위·돌계단 발소리", 3),
            new SoundDef(SoundIds.StepWood, E, false, 0.3f, 4, "걷는 맵: 나무 다리 발소리", 3),
            new SoundDef(SoundIds.FieldMarkerNear, E, false, 0.8f, 4, "걷는 맵: 표식에 다가감 (시작 버튼이 뜸)", 1),
            new SoundDef(SoundIds.FieldStageStart, E, false, 1.2f, 4, "걷는 맵: 스테이지 시작", 1),
            new SoundDef(SoundIds.FieldJailDoor, E, false, 1.5f, 4, "걷는 맵: 뇌옥 문 출입", 1),
            new SoundDef(SoundIds.FieldChapterClear, E, false, 3f, 4, "걷는 맵: 장 클리어", 1),

            new SoundDef(SoundIds.UiButton, U, false, 0.15f, 4, "UI: 버튼", 3),
            new SoundDef(SoundIds.UiTab, U, false, 0.2f, 4, "UI: 아래 탭 전환"),
            new SoundDef(SoundIds.UiPopup, U, false, 0.3f, 4, "UI: 팝업 열림"),
            new SoundDef(SoundIds.UiBrushWipe, U, false, 0.5f, 4, "UI: 붓 획 전환", 1),
            new SoundDef(SoundIds.UiLocked, U, false, 0.2f, 4, "UI: 잠긴 버튼을 누름"),

            new SoundDef(SoundIds.PvpSearching, E, true, 4f, 4, "비무: 상대 찾는 중", 1),
            new SoundDef(SoundIds.PvpMatched, E, false, 1.2f, 4, "비무: 매칭 완료", 1),

            new SoundDef(SoundIds.CueSnowSteps, E, false, 3f, 4, "컷 0-0: 눈 밟는 여럿의 발소리"),
            new SoundDef(SoundIds.CueCough, E, false, 1.5f, 4, "컷 0-0: 사내의 기침"),
            new SoundDef(SoundIds.CueSwordDrop, E, false, 1.2f, 4, "컷 0-0, E-2: 검이 바닥에 떨어짐"),
            new SoundDef(SoundIds.CueClap, E, false, 1.5f, 4, "컷 1-1, 2-7: 손뼉"),
            new SoundDef(SoundIds.CueDullThud, E, false, 1f, 4, "컷 1-1, 1-7: [암전, 둔탁한 소리]"),
            new SoundDef(SoundIds.CueWhistle, E, false, 1.5f, 4, "컷 1-6: 뱃사람의 휘파람"),
            new SoundDef(SoundIds.CueCoin, E, false, 0.8f, 4, "컷 1-6: 날아와 떨어지는 동전"),
            new SoundDef(SoundIds.CueWindowShut, E, false, 0.8f, 4, "컷 1-5: 객점 이층 창이 조용히 닫힘"),
            new SoundDef(SoundIds.CueWaterDrip, E, false, 3f, 4, "컷 2-4: 뇌옥의 물 떨어지는 소리"),
            new SoundDef(SoundIds.CueBell, E, false, 4f, 4, "컷 2-7, E-1: 멀리서 울리는 종"),
            new SoundDef(SoundIds.CuePaperRustle, E, false, 1f, 4, "컷 3-3: 옷 밑의 종이 소리"),
            new SoundDef(SoundIds.CueRunningSteps, E, false, 1.5f, 4, "컷 E-2: 작은 발소리가 달아남"),
            new SoundDef(SoundIds.CueLimpingSteps, E, false, 3f, 4, "컷 E-3: 절뚝이며 올라오는 발소리"),
        };

        private static Dictionary<string, SoundDef> byId;

        public static bool TryGet(string id, out SoundDef def)
        {
            if (byId == null)
            {
                byId = new Dictionary<string, SoundDef>();
                foreach (SoundDef d in All)
                    byId[d.Id] = d;
            }
            if (id != null && byId.TryGetValue(id, out def))
                return true;
            def = default;
            return false;
        }
    }
}
