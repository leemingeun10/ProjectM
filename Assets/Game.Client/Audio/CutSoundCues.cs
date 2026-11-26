using System.Collections.Generic;
using Game.Client.Story;

namespace Game.Client.Audio
{
    // The sounds the script (Docs/Story/part1script.md) describes in its cuts, tied to the line
    // that describes them: when the story player shows that line, the cue plays. The script and
    // the story data are not changed; a line is found by a piece of its text. Lines that only
    // name a silence ("소리 없이") or a voice are left out.
    public static class CutSoundCues
    {
        public readonly struct Cue
        {
            public readonly string Stage;
            public readonly string Fragment;
            public readonly string Id;
            // Seconds after the line appears (a second sound of the same line follows the first).
            public readonly float Delay;

            public Cue(string stage, string fragment, string id, float delay = 0f)
            {
                Stage = stage;
                Fragment = fragment;
                Id = id;
                Delay = delay;
            }
        }

        public static readonly Cue[] All =
        {
            new Cue("0-0", "눈 밟는 소리가 났다", SoundIds.CueSnowSteps),
            new Cue("0-0", "아버지가 기침을 했다", SoundIds.CueCough),
            new Cue("0-0", "아버지가 기침을 했다", SoundIds.CueSwordDrop, 1.2f),
            new Cue("1-1", "다리 위에서 손뼉 소리가 났다", SoundIds.CueClap),
            new Cue("1-1", "암전, 둔탁한 소리", SoundIds.CueDullThud),
            new Cue("1-5", "창 하나가 조용히 닫혔다", SoundIds.CueWindowShut),
            new Cue("1-6", "휘파람을 불었다", SoundIds.CueWhistle),
            new Cue("1-6", "휘파람을 불었다", SoundIds.CueCoin, 1.0f),
            new Cue("1-7", "암전, 둔탁한 소리", SoundIds.CueDullThud),
            new Cue("2-4", "물 떨어지는 소리가 났다", SoundIds.CueWaterDrip),
            new Cue("2-7", "골짜기 저편에서 종이 울렸다", SoundIds.CueBell),
            new Cue("2-7", "손뼉 소리가 났다", SoundIds.CueClap),
            new Cue("3-3", "옷 밑에서 종이 소리가 났다", SoundIds.CuePaperRustle),
            new Cue("E-1", "산 위에서 종이 울리기 시작했다", SoundIds.CueBell),
            new Cue("E-2", "검이 한 번 떨어지는 소리", SoundIds.CueSwordDrop),
            new Cue("E-2", "작은 발소리가 뒤뜰 안쪽으로 달아났다", SoundIds.CueRunningSteps),
            new Cue("E-3", "절뚝이는 발소리가 올라왔다", SoundIds.CueLimpingSteps),
        };

        // The script lines with a sound in them (one line can hold two cues).
        public const int ScriptLineCount = 15;

        public static List<Cue> For(StoryStage stage, StoryEntry entry)
        {
            var found = new List<Cue>();
            if (stage == null || entry == null || string.IsNullOrEmpty(entry.text))
                return found;
            foreach (Cue cue in All)
            {
                if (cue.Stage == stage.id && entry.text.Contains(cue.Fragment))
                    found.Add(cue);
            }
            return found;
        }
    }
}
