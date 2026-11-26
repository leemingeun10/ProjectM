namespace Game.Client.Audio
{
    // No metal sounds (2026-11-27, after listening): battle is wood on wood, drawing is brush on
    // paper, UI is a wooden scabbard click, music and ritual sounds are drums and moktak.
    // The first round's clips judged metallic are kept on disk (originals are never deleted) but
    // no bank slot may use them; SoundMetalTests checks the bank against this list.
    public static class SoundMetalAudit
    {
        // Steel blades, gong, sword-guard clicks, an iron-barred door, a coin, a falling sword.
        // marker_near and jail_door were cut by position from a take that ended on a gong and
        // carry the same 296 Hz partial as the defeat gong.
        public static readonly string[] MetalClips =
        {
            "Assets/Audio/Clips/sfx.battle.hit_slash.wav",
            "Assets/Audio/Clips/sfx.battle.hit_thrust.wav",
            "Assets/Audio/Clips/sfx.battle.guard.wav",
            "Assets/Audio/Clips/sfx.battle.counter.wav",
            "Assets/Audio/Clips/sfx.battle.lines_touch.wav",
            "Assets/Audio/Clips/sfx.battle.turn_start.wav",
            "Assets/Audio/Clips/sfx.battle.win.wav",
            "Assets/Audio/Clips/sfx.battle.lose.wav",
            "Assets/Audio/Clips/ui.button.wav",
            "Assets/Audio/Clips/ui.locked.wav",
            "Assets/Audio/Clips/sfx.field.jail_door.wav",
            "Assets/Audio/Clips/sfx.field.marker_near.wav",
            "Assets/Audio/Clips/cue.sword_drop.wav",
            "Assets/Audio/Clips/cue.coin.wav",
            "Assets/Audio/Clips/cue.bell.wav",
        };

        // Cut sounds whose script line names a metal thing itself (a bell, a coin, a sword hitting
        // the floor): left empty rather than faked with wood.
        public static readonly string[] MetalSubjectIds =
        {
            SoundIds.CueBell,
            SoundIds.CueCoin,
            SoundIds.CueSwordDrop,
        };
    }
}
