namespace Game.Client.Audio
{
    // Every sound the game asks for, by ID. Code never names a file: Sound.Play(SoundIds.X)
    // looks the ID up in the SoundBank, whose slot may still be empty (then nothing plays).
    // SoundCatalog says what each ID is (channel, loop, length, priority, where it is used);
    // Docs/Sound/SoundList.md has the same list with the generator prompts.
    public static class SoundIds
    {
        // ---- Music (배경음) ----
        public const string MusicLobby = "bgm.lobby";
        public const string MusicField1 = "bgm.field.ch1";
        public const string MusicField2 = "bgm.field.ch2";
        public const string MusicField3 = "bgm.field.ch3";
        public const string MusicBattle = "bgm.battle";
        public const string MusicBattleBoss = "bgm.battle.boss";

        // ---- Ambience (환경음) ----
        public const string AmbRiver = "amb.ch1.river";
        public const string AmbValleyWind = "amb.ch2.wind";
        public const string AmbMountain = "amb.ch3.mountain";
        public const string AmbJail = "amb.jail";

        // ---- Battle ----
        public const string BattleTurnStart = "sfx.battle.turn_start";
        public const string BattleStrokeDrawn = "sfx.battle.stroke_drawn";
        public const string BattleLinesTouch = "sfx.battle.lines_touch";
        public const string BattleHitSlash = "sfx.battle.hit_slash";
        public const string BattleHitThrust = "sfx.battle.hit_thrust";
        public const string BattleGuard = "sfx.battle.guard";
        public const string BattleCounter = "sfx.battle.counter";
        public const string BattleVerdict = "sfx.battle.verdict";
        public const string BattleWin = "sfx.battle.win";
        public const string BattleLose = "sfx.battle.lose";

        // ---- 무공 제작 ----
        public const string WorkshopDrawing = "sfx.workshop.drawing";
        public const string WorkshopStrokeDone = "sfx.workshop.stroke_done";
        public const string WorkshopTurnDelete = "sfx.workshop.turn_delete";
        public const string WorkshopSave = "sfx.workshop.save";

        // ---- 단련 ----
        public const string CultivationInternal = "sfx.cultivation.internal";
        public const string CultivationExternal = "sfx.cultivation.external";
        public const string CultivationStatUp = "sfx.cultivation.stat_up";

        // ---- 걷는 맵 ----
        public const string StepEarth = "sfx.field.step.earth";
        public const string StepStone = "sfx.field.step.stone";
        public const string StepWood = "sfx.field.step.wood";
        public const string FieldMarkerNear = "sfx.field.marker_near";
        public const string FieldStageStart = "sfx.field.stage_start";
        public const string FieldJailDoor = "sfx.field.jail_door";
        public const string FieldChapterClear = "sfx.field.chapter_clear";

        // ---- UI ----
        public const string UiButton = "ui.button";
        public const string UiTab = "ui.tab";
        public const string UiPopup = "ui.popup";
        public const string UiBrushWipe = "ui.brush_wipe";
        public const string UiLocked = "ui.locked";

        // ---- 비무 ----
        public const string PvpSearching = "sfx.pvp.searching";
        public const string PvpMatched = "sfx.pvp.matched";

        // ---- 컷 화면 (part1script.md 지문의 소리) ----
        public const string CueSnowSteps = "cue.snow_steps";
        public const string CueCough = "cue.cough";
        public const string CueSwordDrop = "cue.sword_drop";
        public const string CueClap = "cue.clap";
        public const string CueDullThud = "cue.dull_thud";
        public const string CueWhistle = "cue.whistle";
        public const string CueCoin = "cue.coin";
        public const string CueWindowShut = "cue.window_shut";
        public const string CueWaterDrip = "cue.water_drip";
        public const string CueBell = "cue.bell";
        public const string CuePaperRustle = "cue.paper_rustle";
        public const string CueRunningSteps = "cue.running_steps";
        public const string CueLimpingSteps = "cue.limping_steps";
    }
}
