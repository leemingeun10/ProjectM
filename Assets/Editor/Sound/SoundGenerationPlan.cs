using Game.Client.Audio;

namespace Game.Editor.Sound
{
    // The generation plan (Docs/Sound/SoundList.md shows the same table): 18 takes of
    // ElevenLabs Sound Effects V3 (1-10 s each through the generator tool), most of them a batch of
    // short sounds with silence between, cut into pieces afterwards. A piece can fill several IDs
    // (shared clip, varied in pitch and volume on every play). Order = priority: battle, UI,
    // the map, workshop / 단련 / 비무, ambience, cuts.
    public static class SoundGenerationPlan
    {
        public const string ModelId = "elevenlabs-sound-effects-v3";
        public const int Budget = 20;
        public const string GeneratedFolder = "Assets/Audio/Generated";

        // The generator takes prompts of at most 450 characters, so the common endings are short.
        public const int MaxPrompt = 450;
        public const string Steel = " Real steel swords, no electronic or sci-fi sounds. Mid-range, dry; blade ring cut short.";
        public const string Natural = " Real acoustic sounds, no electronic sounds. Mid-range, dry, close.";

        public readonly struct Piece
        {
            // Which sounding stretch of the take (0 = first); -1 = the whole take, ends trimmed.
            public readonly int Index;
            public readonly string[] Ids;
            public readonly float Volume;
            public readonly float PitchJitter;
            // 0 = as generated; else the top end is softened above this (UI sounds).
            public readonly float LowPassHz;
            // Optional: the piece is one hit played again at these times (seconds) with these
            // gains (the generator gives one drum hit when asked for two or three).
            public readonly float[] RepeatAt;
            public readonly float[] RepeatGains;
            // Optional (> 0): only this window around the loudest moment is kept (seconds).
            public readonly float PeakBefore;
            public readonly float PeakAfter;

            public Piece(int index, float volume, float pitchJitter, params string[] ids)
                : this(index, volume, pitchJitter, 0f, ids)
            {
            }

            public Piece(int index, float volume, float pitchJitter, float lowPassHz, params string[] ids)
            {
                Index = index;
                Volume = volume;
                PitchJitter = pitchJitter;
                LowPassHz = lowPassHz;
                Ids = ids;
                RepeatAt = null;
                RepeatGains = null;
                PeakBefore = 0f;
                PeakAfter = 0f;
            }

            private Piece(Piece p, float[] at, float[] gains, float peakBefore, float peakAfter)
            {
                Index = p.Index;
                Volume = p.Volume;
                PitchJitter = p.PitchJitter;
                LowPassHz = p.LowPassHz;
                Ids = p.Ids;
                RepeatAt = at;
                RepeatGains = gains;
                PeakBefore = peakBefore;
                PeakAfter = peakAfter;
            }

            public Piece Repeated(float[] at, float[] gains) => new Piece(this, at, gains, PeakBefore, PeakAfter);

            public Piece AroundPeak(float before, float after) => new Piece(this, RepeatAt, RepeatGains, before, after);
        }

        public readonly struct Take
        {
            public readonly int Number;
            public readonly string Prompt;
            public readonly float Seconds;
            public readonly bool Loop;
            // How many sounding pieces the prompt asks for (checked after cutting).
            public readonly int Expected;
            public readonly Piece[] Pieces;

            public Take(int number, string prompt, float seconds, bool loop, int expected, params Piece[] pieces)
            {
                Number = number;
                Prompt = prompt;
                Seconds = seconds;
                Loop = loop;
                Expected = expected;
                Pieces = pieces;
            }

            public string FileName => $"take{Number:00}";
        }

        // Volumes in the bank (the files themselves are levelled to one loudness): effects 0.8,
        // UI 0.45 (heard often), ambience 0.35, battle hits 0.9.
        public static readonly Take[] Takes =
        {
            new Take(1, "Five separate sword sounds, 0.6 s of silence between each: 1) a steel blade slicing through the air and cutting into cloth, 2) a short sharp sword thrust piercing in, 3) two steel blades clashing head-on with a short ring, 4) a parry that deflects a blade then a quick return slash, two beats, 5) one steel blade grazing and scraping along another." + Steel,
                10f, false, 5,
                new Piece(0, 0.9f, 0.06f, SoundIds.BattleHitSlash),
                new Piece(1, 0.9f, 0.06f, SoundIds.BattleHitThrust),
                new Piece(2, 0.85f, 0.05f, SoundIds.BattleGuard),
                new Piece(3, 0.9f, 0.04f, SoundIds.BattleCounter),
                new Piece(4, 0.75f, 0.06f, SoundIds.BattleLinesTouch)),
            new Take(2, "Three separate sounds with 0.6 seconds of silence between each: 1) a swordsman shifting his grip on a sword hilt, leather creak and a low single drum hit, 2) a fast ink brush swept across hanji paper, 3) a heavy wooden seal stamped onto paper." + Natural,
                5f, false, 3,
                new Piece(0, 0.8f, 0.04f, SoundIds.BattleTurnStart),
                new Piece(1, 0.7f, 0.08f, SoundIds.BattleStrokeDrawn),
                new Piece(2, 0.85f, 0.03f, SoundIds.BattleVerdict)),
            new Take(3, "Two separate sounds with one second of silence between: 1) a sword slid firmly into its wooden scabbard, then a bright gong ring, triumphant, 2) a sword slid slowly into its scabbard, then a low dark gong, defeated." + Steel,
                8f, false, 2,
                new Piece(0, 0.85f, 0f, SoundIds.BattleWin),
                new Piece(1, 0.85f, 0f, SoundIds.BattleLose)),

            new Take(4, "Five very short quiet separate sounds with 0.5 seconds of silence between each: 1) a sword guard clicking into its scabbard, 2) a sword half drawn and pushed back in, 3) a sheet of hanji paper unfolding, 4) a big sword swing whooshing through the air, 5) a scabbard stuck, a dull blocked thud." + Steel,
                6f, false, 5,
                new Piece(0, 0.45f, 0.06f, SoundIds.UiButton),
                new Piece(1, 0.45f, 0.05f, SoundIds.UiTab),
                new Piece(2, 0.45f, 0.08f, SoundIds.UiPopup, SoundIds.CuePaperRustle),
                new Piece(3, 0.5f, 0.05f, SoundIds.UiBrushWipe),
                new Piece(4, 0.45f, 0.04f, SoundIds.UiLocked)),

            new Take(5, "Six separate single footsteps of cloth shoes with 0.5 seconds of silence between each: two on packed earth, then two on stone steps, then two on old wooden bridge planks." + Natural,
                6f, false, 6,
                new Piece(0, 0.55f, 0.08f, SoundIds.StepEarth),
                new Piece(2, 0.55f, 0.08f, SoundIds.StepStone),
                new Piece(4, 0.55f, 0.08f, SoundIds.StepWood)),
            new Take(6, "Four separate sounds with 0.6 seconds of silence between each: 1) a soft gayageum harmonic, 2) a single janggu stroke then a quick brush sweep, 3) a heavy wooden door with iron bars dragged open over stone, 4) a short resolved phrase of daegeum and gayageum ending on a soft gong." + Natural,
                10f, false, 4,
                new Piece(0, 0.6f, 0f, SoundIds.FieldMarkerNear),
                new Piece(1, 0.75f, 0f, SoundIds.FieldStageStart),
                new Piece(2, 0.75f, 0f, SoundIds.FieldJailDoor),
                new Piece(3, 0.8f, 0f, SoundIds.FieldChapterClear)),

            new Take(7, "A continuous soft ink brush moving on hanji paper, a steady faint scratch with no rhythm, seamless loop." + Natural,
                3f, true, 1,
                new Piece(-1, 0.5f, 0f, SoundIds.WorkshopDrawing)),
            new Take(8, "Four separate sounds with 0.6 seconds of silence between each: 1) a brush lifting off paper with a light ink flick, 2) a sheet of hanji paper torn once, 3) a wooden seal pressed onto paper then a soft gayageum pluck, 4) two sharp barrel drum hits and a short gong." + Natural,
                7f, false, 4,
                new Piece(0, 0.7f, 0.05f, SoundIds.WorkshopStrokeDone),
                new Piece(1, 0.7f, 0.05f, SoundIds.WorkshopTurnDelete),
                new Piece(2, 0.8f, 0f, SoundIds.WorkshopSave),
                new Piece(3, 0.8f, 0f, SoundIds.PvpMatched)),
            new Take(9, "Three separate sounds with 0.6 seconds of silence between each: 1) deep calm meditative breathing with a low sustained daegeum tone swelling, 2) three solid strikes on a wooden training dummy, 3) a bright gayageum glissando ending on a soft gong shimmer." + Natural,
                10f, false, 3,
                new Piece(0, 0.75f, 0f, SoundIds.CultivationInternal),
                new Piece(1, 0.8f, 0f, SoundIds.CultivationExternal),
                new Piece(2, 0.75f, 0f, SoundIds.CultivationStatUp)),
            new Take(10, "A slow patient janggu pulse under a soft haegeum drone, waiting, seamless loop." + Natural,
                4f, true, 1,
                new Piece(-1, 0.5f, 0f, SoundIds.PvpSearching)),

            new Take(11, "A wide slow river flowing past wooden piers, gentle lapping water, faint distant voices of a market, winter air, seamless loop." + Natural,
                10f, true, 1, new Piece(-1, 0.35f, 0f, SoundIds.AmbRiver)),
            new Take(12, "Wind moving through a narrow rocky valley, low hollow gusts, an occasional loose pebble, cold and empty, seamless loop." + Natural,
                10f, true, 1, new Piece(-1, 0.35f, 0f, SoundIds.AmbValleyWind)),
            new Take(13, "High mountain wind through a pine forest, soft needle rustle, distant birds, thin clean air, seamless loop." + Natural,
                10f, true, 1, new Piece(-1, 0.35f, 0f, SoundIds.AmbMountain)),
            new Take(14, "An underground stone cell, damp silence, slow water drops echoing, a faint draft, seamless loop." + Natural,
                10f, true, 1, new Piece(-1, 0.35f, 0f, SoundIds.AmbJail, SoundIds.CueWaterDrip)),

            new Take(15, "Three separate sounds with 0.6 seconds of silence between each: 1) several people walking slowly through deep snow at night, crunching, 2) a grown man's short weak cough, 3) a sword falling onto a wooden floor, one dull clatter." + Natural,
                8f, false, 3,
                new Piece(0, 0.7f, 0f, SoundIds.CueSnowSteps),
                new Piece(1, 0.7f, 0f, SoundIds.CueCough),
                new Piece(2, 0.75f, 0.04f, SoundIds.CueSwordDrop)),
            new Take(16, "Four separate sounds with 0.6 seconds of silence between each: 1) one person slowly clapping a few times outdoors, 2) a dull heavy blow of a wooden club, muffled, 3) a short two-note whistle across water, 4) one old brass coin landing and rolling on wooden planks." + Natural,
                8f, false, 4,
                new Piece(0, 0.7f, 0.04f, SoundIds.CueClap),
                new Piece(1, 0.75f, 0f, SoundIds.CueDullThud),
                new Piece(2, 0.65f, 0f, SoundIds.CueWhistle),
                new Piece(3, 0.65f, 0f, SoundIds.CueCoin)),
            new Take(17, "Three separate sounds with 0.6 seconds of silence between each: 1) a paper and wood lattice window sliding shut quietly, 2) a large temple bell struck once far away, long low decay, 3) a small child's quick footsteps running away over stone." + Natural,
                9f, false, 3,
                new Piece(0, 0.6f, 0f, SoundIds.CueWindowShut),
                new Piece(1, 0.7f, 0f, SoundIds.CueBell),
                new Piece(2, 0.65f, 0f, SoundIds.CueRunningSteps)),
            new Take(18, "Uneven limping footsteps of one man climbing stone steps, one foot dragging." + Natural,
                4f, false, 1, new Piece(-1, 0.65f, 0f, SoundIds.CueLimpingSteps)),
        };
            // ---- Round 2 (2026-11-27): no metal ----
        // One sound per generation (batches with silence between came back short of pieces), in
        // the order asked: UI, battle, workshop, the slots left empty last time. Clips are written
        // next to the first round's as "<id>.r2.wav"; the first round's files stay as they were.
        public const int Round2Budget = 24;
        public const int MusicBudget = 2;
        public const string Round2Suffix = ".r2";
        public const string Wood = " Wood, leather, brush and paper only; no metal, no blade ring, no gong or bell, no electronic sounds. Mid-range, dry, close.";
        // UI sounds: quieter than before (0.45) and softened above 3.5 kHz.
        public const float UiLowPass = 3500f;

        public static readonly Take[] Round2 =
        {
            new Take(21, "A wooden sword pushed all the way home into a wooden scabbard: one soft, low, short click as it seats. Small and muted." + Wood,
                1f, false, 1,
                // Came back as a slide into the scabbard and the seating click: only the click is kept.
                new Piece(-1, 0.3f, 0.05f, UiLowPass, SoundIds.UiButton, SoundIds.UiTab, SoundIds.UiBrushWipe).AroundPeak(0.03f, 0.15f)),
            new Take(22, "A wooden sword in a wooden scabbard that catches and will not go further in: one dull, blocked, muffled knock. Small and quiet." + Wood,
                1f, false, 1,
                new Piece(-1, 0.3f, 0.04f, UiLowPass, SoundIds.UiLocked)),

            new Take(23, "A thick ink brush swept across hanji paper in one quick confident stroke: a soft papery whoosh with bristle texture." + Wood,
                1f, false, 1, new Piece(-1, 0.65f, 0.06f, SoundIds.BattleStrokeDrawn)),
            new Take(24, "A wooden practice sword swung hard and striking a wooden staff: a short swish, then one solid wooden crack." + Wood,
                1f, false, 1, new Piece(-1, 0.85f, 0.06f, SoundIds.BattleHitSlash)),
            new Take(25, "A quick short jab of a wooden staff tip into a wooden target: one tight, hard wooden tock." + Wood,
                1f, false, 1, new Piece(-1, 0.85f, 0.06f, SoundIds.BattleHitThrust)),
            new Take(26, "Two heavy wooden practice swords meeting head-on in a block: one hard, dense wooden clack." + Wood,
                1f, false, 1, new Piece(-1, 0.85f, 0.05f, SoundIds.BattleGuard)),
            // 27 and its retake 27b both came back as one hit: 27b (the crisper) is played twice.
            new Take(27, "Wooden sword sparring: a hard wooden block, then immediately a quicker, sharper wooden strike back. Two beats close together." + Wood,
                1.5f, false, 1, new Piece(-1, 0.9f, 0.04f, SoundIds.BattleCounter).Repeated(new[] { 0f, 0.18f }, new[] { 0.75f, 1f })),
            new Take(28, "Two wooden staffs grazing and sliding along each other: one short, dry wooden scrape." + Wood,
                1f, false, 1, new Piece(-1, 0.7f, 0.06f, SoundIds.BattleLinesTouch)),
            new Take(29, "One low barrel drum (Korean buk) struck once with a soft mallet: deep, round and short." + Wood,
                1.5f, false, 1, new Piece(-1, 0.75f, 0.03f, SoundIds.BattleTurnStart)),
            // Came back as one hit: played twice, the second stronger.
            new Take(30, "Two bright Korean buk drum hits, the second a little stronger, open and triumphant, natural room decay." + Wood,
                3f, false, 1, new Piece(-1, 0.85f, 0f, SoundIds.BattleWin).Repeated(new[] { 0f, 0.42f }, new[] { 0.8f, 1f })),
            new Take(31, "One low Korean buk drum hit with a long slow decay, heavy and somber, a defeat." + Wood,
                4f, false, 1, new Piece(-1, 0.85f, 0f, SoundIds.BattleLose)),

            new Take(32, "A thin ink brush moving steadily over hanji paper: quiet, continuous, even soft bristle scratch with no stroke starts or stops, seamless loop." + Wood,
                3f, true, 1, new Piece(-1, 0.4f, 0f, SoundIds.WorkshopDrawing)),
            new Take(33, "A thin ink brush lifted off hanji paper at the end of a stroke: one tiny, soft papery flick." + Wood,
                1f, false, 1, new Piece(-1, 0.6f, 0.05f, SoundIds.WorkshopStrokeDone)),
            new Take(34, "A sheet of hanji paper lightly crumpled once in one hand: a short, soft crinkle." + Wood,
                1f, false, 1, new Piece(-1, 0.65f, 0.05f, SoundIds.WorkshopTurnDelete)),
            // Came back as two thumps: the louder one is kept.
            new Take(35, "A carved wooden seal stamp pressed firmly onto paper on a wooden desk: one solid, muted wooden thump." + Wood,
                1f, false, 1, new Piece(-1, 0.75f, 0.03f, SoundIds.WorkshopSave).AroundPeak(0.02f, 0.3f)),

            new Take(36, "Martial arts training on a wooden practice dummy: three solid wooden knocks of forearms and palms striking its arms, steady rhythm." + Wood,
                3f, false, 1, new Piece(-1, 0.8f, 0f, SoundIds.CultivationExternal)),
            new Take(37, "A Korean moktak wooden temple block struck once: one clear, bright, hollow wooden tok with a short natural decay." + Wood,
                1.5f, false, 1, new Piece(-1, 0.7f, 0.03f, SoundIds.CultivationStatUp)),
            new Take(38, "One firm, resonant Korean buk drum hit, a scene beginning." + Wood,
                1.5f, false, 1, new Piece(-1, 0.75f, 0f, SoundIds.FieldStageStart)),
            // 39, 40 came back as one hit each: played three times / twice.
            new Take(39, "Three Korean buk drum hits in a steady, slow rhythm, the last one strongest, a chapter ending." + Wood,
                3f, false, 1, new Piece(-1, 0.8f, 0f, SoundIds.FieldChapterClear).Repeated(new[] { 0f, 0.65f, 1.3f }, new[] { 0.7f, 0.8f, 1f })),
            new Take(40, "Two heavy, deep Korean buk drum hits close together, weighty and serious, an opponent has been found." + Wood,
                2f, false, 1, new Piece(-1, 0.8f, 0f, SoundIds.PvpMatched).Repeated(new[] { 0f, 0.3f }, new[] { 0.9f, 1f })),
        };

        // Retakes (budget 4, used 2): the file a take is processed from, and why.
        // 33: near silence (peak 0.02, all hiss). 27: one hit where two were asked.
        public const string Retake33Prompt = "Close-up foley: an ink brush quickly lifted off paper at the end of a stroke, one light, clearly audible papery flick, very short, then silence." + Wood;
        public const string Retake27Prompt = "Two separate wooden practice sword impacts, a quarter second apart: first a dull, heavy wooden block, then a quicker, sharper wooden counter-strike crack. Two clear hits, nothing else." + Wood;

        public static string SourceFile(Take take)
        {
            switch (take.Number)
            {
                case 27: return "take27b";
                case 33: return "take33b";
                default: return take.FileName;
            }
        }

        // Lobby music (Google Lyria 3 Pro, about a minute). Played as a loop with a crossfaded
        // seam, quieter than the effects.
        public const string MusicModelId = "google-lyria-3-pro";
        public const string LobbyMusicFile = "music01";
        public const float LobbyMusicVolume = 0.3f;
        public const float MusicLoopCrossfade = 1.5f;
        // music01 (59.9 s) ends in a fade from 57 s and swells at 52-56 s; it has a phrase break
        // at 50-51 s near the opening's level, so the loop closes at 51 s (about 49.5 s long).
        public const float LobbyMusicLoopEnd = 51f;
        public const string LobbyMusicPrompt = "Calm martial-arts lobby theme, about 60 seconds, instrumental. Korean daegeum flute melody over gentle gayageum plucks, soft sustained strings and a light, sparse buk drum. Slow, 74 BPM, pentatonic, warm and quietly dignified. Even and steady from start to end: no big climax, no sudden accents, so it can loop for a long time. No gong, cymbal, bell or other metal percussion, no electronic sounds, no vocals.";
    }
}
