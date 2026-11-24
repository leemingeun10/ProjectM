using System.Collections.Generic;
using Game.Client.Battle;
using Game.Client.Scenery;

namespace StoryScript
{
    // Everything about part 1 that the script does not say: who the player fights and with which
    // AI technique and model, the enemy powers that are given outright, and which illustration
    // stands behind which lines. The script's words appear here only to point at a line (cut
    // anchors); every text the game shows is taken from the script file by the converter.
    public static class StoryPart1Setup
    {
        public const string ScriptPath = "Docs/Story/part1script.md";
        public const string JsonPath = "Assets/Game.Client/Story/Data/story_part1.json";

        // Recommended combat power of the first main stage (1-1) in permille, and the rise per
        // stage in percent. Story-only stages take a step too.
        public const int FirstRecommendedPermille = 1000;
        public const int RecommendedStepPercent = 5;

        public class Opponent
        {
            public readonly string Name;
            // StageCatalog index of the AI technique (1..10: Easy and Normal only).
            public readonly int AiStage;
            // 0 = from the stage's recommended power.
            public readonly int EnemyPowerPermille;

            public Opponent(string name, int aiStage, int enemyPowerPermille = 0)
            {
                Name = name;
                AiStage = aiStage;
                EnemyPowerPermille = enemyPowerPermille;
            }
        }

        // From this line on, the stage shows this cut (0-based). The line is named by how its
        // text begins; lines before the first anchor show cut 0.
        public class CutAnchor
        {
            public readonly string TextStart;
            public readonly int Cut;

            public CutAnchor(string textStart, int cut)
            {
                TextStart = textStart;
                Cut = cut;
            }
        }

        public class StageSetup
        {
            public readonly List<Opponent> Opponents = new List<Opponent>();
            public readonly List<CutAnchor> Cuts = new List<CutAnchor>();
            public bool Starter;
            public string OutcomeLabel = string.Empty;
            public EnemyLook? Look;

            public StageSetup Fight(string name, int aiStage, int enemyPowerPermille = 0)
            {
                Opponents.Add(new Opponent(name, aiStage, enemyPowerPermille));
                return this;
            }

            public StageSetup Cut(int cut, string textStart)
            {
                Cuts.Add(new CutAnchor(textStart, cut));
                return this;
            }

            public StageSetup WithStarter()
            {
                Starter = true;
                return this;
            }

            public StageSetup Outcome(string label)
            {
                OutcomeLabel = label;
                return this;
            }

            public StageSetup LooksLike(EnemyLook look)
            {
                Look = look;
                return this;
            }
        }

        // Speakers that are the protagonist (shown in jade): by name anywhere, and by name in one
        // stage only ("아이" is the protagonist in 0-0 but 설아 in 3-4). An unexplained "???" is
        // the protagonist too; "???(노팔)" is not.
        public static readonly string[] HeroNames = { "꼬리", "로" };
        public static readonly Dictionary<string, string> HeroNameInStage = new Dictionary<string, string> { { "0-0", "아이" } };
        public const string UnknownSpeaker = "???";

        // Model and set by chapter key (the stage id's first character). 1-7 (흑의인) and 3-6 (칠호)
        // override the model with the 흑의검객.
        public static readonly Dictionary<char, EnemyLook> LookOfChapter = new Dictionary<char, EnemyLook>
        {
            { '1', EnemyLook.Ronin },
            { '2', EnemyLook.BlackSwordsman },
            { '3', EnemyLook.PlumSwordsman },
        };

        public static readonly Dictionary<char, ArenaTheme> ThemeOfChapter = new Dictionary<char, ArenaTheme>
        {
            { '1', ArenaTheme.Street },
            { '2', ArenaTheme.TrainingHall },
            { '3', ArenaTheme.MountHua },
        };

        // Enemy powers given outright (permille).
        private const int BlackRobedPower = 4000;   // 1-7: a fight the player is meant to lose
        private const int SeventhPowerAtLast = 3000; // 2-2: 칠호 while the protagonist is last
        // 2-5 series (십이호, 구호, 사호), in the ratio 9 : 10 : 11: found by
        // CombatPowerStageVerification.TuneSeriesEnemyPowers so that a random technique at the
        // stage's recommended power (1.71) wins all three about 80% of the time (80.7% of 2,000).
        private const int TwelfthPower = 574;
        private const int NinthPower = 638;
        private const int FourthPower = 701;

        public static readonly Dictionary<string, StageSetup> Stages = new Dictionary<string, StageSetup>
        {
            { "0-0", new StageSetup()
                .Cut(1, "아이는 궤짝에 들어갔다.")
                .Cut(2, "열은 세지 못했다.") },

            { "1-1", new StageSetup().Fight("낭인", 1).WithStarter()
                .Cut(1, "소년의 손이 먼저 움직였다.")
                .Cut(2, "셋이 다 엎어졌을 때") },
            { "1-2", new StageSetup()
                .Cut(1, "소년은 뛰었다.") },
            { "1-3", new StageSetup()
                .Cut(1, "그래, 꼬리. 너는 뭘 하고 싶냐.")
                .Cut(2, "그때 골목 어귀에서") },
            { "1-4", new StageSetup().Fight("흑사방 졸개", 2).WithStarter()
                .Cut(1, "셋째. 다리는 난간 위로 건넌다.")
                .Cut(2, "둘이 엎어지고 나서야") },
            { "1-5", new StageSetup().Fight("노팔", 4)
                .Cut(1, "이번에는 손이 멈추지 않았다.")
                .Cut(2, "그날 밤, 꼬리가 잠든 뒤에") },
            { "1-6", new StageSetup().Fight("마충", 7)
                .Cut(1, "칼이 다리 난간에 가서 박혔다.")
                .Cut(2, "왕가 주인이 밀대를 든 채") },
            { "1-7", new StageSetup().Fight("흑의인", 10, BlackRobedPower).Outcome("기절").LooksLike(EnemyLook.BlackSwordsman)
                .Cut(1, "노팔이 꼬리를 등 뒤로 밀었다.")
                .Cut(2, "노팔이 센 것은 여섯까지였다.") },

            { "2-1", new StageSetup()
                .Cut(1, "검은 옷을 입은 자들이")
                .Cut(2, "묵야가 다가와 쪼그려 앉았다.") },
            { "2-2", new StageSetup().Fight("칠호", 8, SeventhPowerAtLast).Outcome("패배")
                .Cut(1, "꼬리는 한 줄을 그었다.")
                .Cut(2, "칠호의 목검이 올 길이 보였다.") },
            { "2-3", new StageSetup()
                .Cut(1, "교두의 쇠장갑이")
                .Cut(2, "그 밤, 꼬리가 잠든 머리맡에") },
            { "2-4", new StageSetup()
                .Cut(1, "꼬리는 창살에 얼굴을 붙였다.")
                .Cut(2, "그 얘기는 됐고, 앉아라.") },
            { "2-5", new StageSetup().Fight("십이호", 4, TwelfthPower).Fight("구호", 6, NinthPower).Fight("사호", 9, FourthPower)
                .Cut(1, "마지막 대련이 끝난 밤")
                .Cut(2, "칠호가 품에서 그릇 하나를 꺼냈다.") },
            { "2-6", new StageSetup().Fight("칠호", 8)
                .Cut(1, "꼬리는 반걸음 비켜섰다.")
                .Cut(2, "칠호의 검이 눈밭에 떨어졌다.") },
            { "2-7", new StageSetup().Fight("교두", 10)
                .Cut(1, "쇠가면이 둘로 갈라져")
                .Cut(2, "손뼉 소리가 났다.") },

            { "3-1", new StageSetup().Fight("매화검수", 9)
                .Cut(1, "검이 뽑혔다.")
                .Cut(2, "손이 떨렸다.") },
            { "3-2", new StageSetup().Fight("매화검수", 7)
                .Cut(1, "셋이 한꺼번에 움직였다.")
                .Cut(2, "거기에 한 줄을 그었다.") },
            { "3-3", new StageSetup()
                .Cut(1, "글씨가 두 줄이었다.")
                .Cut(2, "칠호가 봉서를 돌려주었다.") },
            { "3-4", new StageSetup()
                .Cut(1, "틈으로 작은 손이 나왔다.")
                .Cut(2, "열 살쯤 된 여자아이였다.") },
            // The script's cut order (다섯 / 설아 / 칼등) is not the order of its lines.
            { "3-5", new StageSetup().Fight("매화검수", 6)
                .Cut(2, "꼬리는 칼을 돌려 쥐었다.")
                .Cut(1, "때리지 마!")
                .Cut(2, "다섯이 다 주저앉았다.") },
            { "3-6", new StageSetup().Fight("칠호", 8).LooksLike(EnemyLook.BlackSwordsman)
                .Cut(1, "그래도 칠호는 검을 뽑았다.")
                .Cut(2, "칠호의 검이 떨어졌다.") },
            { "3-7", new StageSetup().Fight("육소", 10)
                .Cut(1, "육소가 무릎을 꿇었다.")
                .Cut(2, "담 틈으로 설아가 보고 있었다.") },

            { "E-1", new StageSetup()
                .Cut(1, "설아가 뒤뜰 문을 밀치고")
                .Cut(2, "꼬리는 아버지의 검을 집어 들고") },
            { "E-2", new StageSetup()
                .Cut(1, "다시 밝아졌을 때")
                .Cut(2, "산문에 노팔이 서 있었다.") },
            { "E-3", new StageSetup()
                .Cut(1, "산문 쪽에서 절뚝이는 발소리가")
                .Cut(2, "육소가 목검 두 자루를 가져왔다.") },
        };
    }
}
