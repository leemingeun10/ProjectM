using System;
using System.Collections.Generic;
using Game.Client.Battle;
using Game.Client.Scenery;
using Game.Sim.Ai;
using Game.Sim.Battle;
using Game.Sim.Progress;
using UnityEngine;

namespace Game.Client.Story
{
    public enum StoryStageKind
    {
        Battle,
        Story,
        Boss,
        // A fight the story says is lost: it clears whatever the outcome.
        Loss,
    }

    public enum StoryClearRule
    {
        Win,
        Always,
    }

    // One thing a stage shows, in the order the script lists them.
    public enum StoryEntryKind
    {
        // "지문:" narration.
        Narration,
        // "이름:" a spoken line.
        Line,
        // "[암전 ...]"
        Blackout,
        // "[튜토리얼: ...]": a notice card only.
        Tutorial,
        // "[전투: ...]" / "[보스전: ...]": the stage's battles, fought one after another.
        Battle,
        // "[선택 Qn: ...]"
        Choice,
        // "[마지막 선택: ...]"
        FinalChoice,
    }

    // Thrown by StoryBook.Parse for malformed JSON, schema violations or an unknown version.
    public class StoryDataException : Exception
    {
        public StoryDataException(string message) : base(message)
        {
        }
    }

    // Part 1 of the story, read from a JSON TextAsset (Story/Data/story_part1.json). The file is
    // generated from the script (Docs/Story/part1script.md) by the story script converter
    // (Tools > Story > Convert Part 1 Script): every line of narration and dialogue is the
    // script's, never written in code or edited by hand. Field names match the JSON keys
    // (JsonUtility).
    [Serializable]
    public class StoryBook
    {
        public const int CurrentVersion = 2;

        public int version;
        // The script file this was converted from.
        public string source;
        public StoryChapter[] chapters;
        // The main line in play order (0-0, 1-1 ... 3-7), then the endings (E-1 ... E-3).
        public StoryStage[] stages;

        public int StageCount => stages.Length;

        // Stages of the main line; the endings follow them.
        public int MainCount
        {
            get
            {
                int count = 0;
                foreach (StoryStage s in stages)
                {
                    if (!s.IsEnding)
                        count++;
                }
                return count;
            }
        }

        // What one play-through goes through: the main line and one ending.
        public int PlayCount => MainCount + (MainCount < StageCount ? 1 : 0);

        public static StoryBook Parse(string json)
        {
            if (string.IsNullOrEmpty(json))
                throw new StoryDataException("Story JSON is empty.");

            StoryBook book;
            try
            {
                book = JsonUtility.FromJson<StoryBook>(json);
            }
            catch (ArgumentException e)
            {
                throw new StoryDataException("Invalid story JSON: " + e.Message);
            }

            if (book == null)
                throw new StoryDataException("Invalid story JSON: no root object.");
            book.Validate();
            return book;
        }

        public int IndexOf(string stageId)
        {
            for (int i = 0; i < stages.Length; i++)
            {
                if (stages[i].id == stageId)
                    return i;
            }
            return -1;
        }

        // The ending stage a final answer leads to; -1 if there is none.
        public int EndingIndex(StoryAnswer finalAnswer)
        {
            if (finalAnswer == StoryAnswer.None)
                return -1;
            for (int i = 0; i < stages.Length; i++)
            {
                if (stages[i].IsEnding && stages[i].EndingAnswer == finalAnswer)
                    return i;
            }
            return -1;
        }

        public StoryChapter Chapter(int ch) => chapters[ch - 1];

        // Indices (into stages) of one chapter's stages, in order.
        public List<int> StageIndicesOf(int ch)
        {
            var list = new List<int>();
            for (int i = 0; i < stages.Length; i++)
            {
                if (stages[i].ch == ch)
                    list.Add(i);
            }
            return list;
        }

        public static bool TryParseKind(string value, out StoryStageKind kind)
        {
            switch (value)
            {
                case "battle": kind = StoryStageKind.Battle; return true;
                case "story": kind = StoryStageKind.Story; return true;
                case "boss": kind = StoryStageKind.Boss; return true;
                case "loss": kind = StoryStageKind.Loss; return true;
                default: kind = default; return false;
            }
        }

        public static string KindKey(StoryStageKind kind)
        {
            switch (kind)
            {
                case StoryStageKind.Story: return "story";
                case StoryStageKind.Boss: return "boss";
                case StoryStageKind.Loss: return "loss";
                default: return "battle";
            }
        }

        public static bool TryParseClear(string value, out StoryClearRule rule)
        {
            switch (value)
            {
                case "win": rule = StoryClearRule.Win; return true;
                case "always": rule = StoryClearRule.Always; return true;
                default: rule = default; return false;
            }
        }

        public static bool TryParseEntryKind(string value, out StoryEntryKind kind)
        {
            switch (value)
            {
                case "narration": kind = StoryEntryKind.Narration; return true;
                case "line": kind = StoryEntryKind.Line; return true;
                case "blackout": kind = StoryEntryKind.Blackout; return true;
                case "tutorial": kind = StoryEntryKind.Tutorial; return true;
                case "battle": kind = StoryEntryKind.Battle; return true;
                case "choice": kind = StoryEntryKind.Choice; return true;
                case "final": kind = StoryEntryKind.FinalChoice; return true;
                default: kind = default; return false;
            }
        }

        public static string EntryKindKey(StoryEntryKind kind)
        {
            switch (kind)
            {
                case StoryEntryKind.Narration: return "narration";
                case StoryEntryKind.Line: return "line";
                case StoryEntryKind.Blackout: return "blackout";
                case StoryEntryKind.Tutorial: return "tutorial";
                case StoryEntryKind.Battle: return "battle";
                case StoryEntryKind.Choice: return "choice";
                default: return "final";
            }
        }

        // Names of EnemyLook members other than Default ("Ronin", "BlackSwordsman", ...).
        public static bool TryParseLook(string value, out EnemyLook look)
        {
            if (!string.IsNullOrEmpty(value) && Enum.TryParse(value, false, out look)
                && Enum.IsDefined(typeof(EnemyLook), look) && look != EnemyLook.Default && look.ToString() == value)
                return true;
            look = default;
            return false;
        }

        // Names of ArenaTheme members ("Street", "TrainingHall", "MountHua").
        public static bool TryParseTheme(string value, out ArenaTheme theme)
        {
            if (!string.IsNullOrEmpty(value) && Enum.TryParse(value, false, out theme)
                && Enum.IsDefined(typeof(ArenaTheme), theme) && theme.ToString() == value)
                return true;
            theme = default;
            return false;
        }

        private void Validate()
        {
            if (version != CurrentVersion)
                throw new StoryDataException($"Unsupported story JSON version {version} (supported: {CurrentVersion}).");
            if (chapters == null || chapters.Length == 0)
                throw new StoryDataException("\"chapters\" must not be empty.");
            if (stages == null || stages.Length == 0)
                throw new StoryDataException("\"stages\" must not be empty.");

            for (int i = 0; i < chapters.Length; i++)
            {
                StoryChapter c = chapters[i];
                if (c == null || c.ch != i + 1)
                    throw new StoryDataException($"chapters[{i}].ch must be {i + 1}.");
                if (string.IsNullOrEmpty(c.label))
                    throw new StoryDataException($"Chapter {c.ch} has no label.");
            }

            var ids = new HashSet<string>();
            var endingAnswers = new List<StoryAnswer>();
            int nextQuestion = 1;
            int finalChoices = 0;
            for (int i = 0; i < stages.Length; i++)
            {
                StoryStage s = stages[i];
                if (s == null || string.IsNullOrEmpty(s.id))
                    throw new StoryDataException($"stages[{i}] has no id.");
                string at = $"Stage {s.id}";
                if (!ids.Add(s.id))
                    throw new StoryDataException($"{at}: duplicate id.");
                if (s.ch < 1 || s.ch > chapters.Length)
                    throw new StoryDataException($"{at}: chapter {s.ch} does not exist.");

                // Stages run in order: chapter by chapter, n = 1, 2, ... within each.
                StoryStage prev = i > 0 ? stages[i - 1] : null;
                int expectedN = prev != null && prev.ch == s.ch ? prev.n + 1 : 1;
                if (prev != null && s.ch < prev.ch)
                    throw new StoryDataException($"{at}: stages must be ordered by chapter.");
                if (prev != null && s.ch > prev.ch + 1)
                    throw new StoryDataException($"{at}: chapter {prev.ch + 1} has no stages.");
                if (prev == null && s.ch != 1)
                    throw new StoryDataException($"{at}: the first stage must be in chapter 1.");
                if (s.n != expectedN)
                    throw new StoryDataException($"{at}: n must be {expectedN}.");
                if (string.IsNullOrEmpty(s.name))
                    throw new StoryDataException($"{at}: name is required.");

                if (!TryParseKind(s.kind, out StoryStageKind kind))
                    throw new StoryDataException($"{at}: unknown kind \"{s.kind}\".");
                if (!TryParseClear(s.clear, out StoryClearRule clear))
                    throw new StoryDataException($"{at}: unknown clear rule \"{s.clear}\".");

                StoryClearRule expectedClear = kind == StoryStageKind.Battle || kind == StoryStageKind.Boss
                    ? StoryClearRule.Win : StoryClearRule.Always;
                if (clear != expectedClear)
                    throw new StoryDataException($"{at}: a {s.kind} stage must clear on \"{(expectedClear == StoryClearRule.Win ? "win" : "always")}\".");

                if (!StoryChoiceRules.TryParseKey(s.endingFor, out StoryAnswer endingAnswer))
                    throw new StoryDataException($"{at}: unknown endingFor \"{s.endingFor}\".");
                if (endingAnswer != StoryAnswer.None)
                {
                    if (kind != StoryStageKind.Story)
                        throw new StoryDataException($"{at}: an ending is a story stage.");
                    if (endingAnswers.Contains(endingAnswer))
                        throw new StoryDataException($"{at}: a second ending for \"{s.endingFor}\".");
                    endingAnswers.Add(endingAnswer);
                }
                else if (endingAnswers.Count > 0)
                    throw new StoryDataException($"{at}: the endings must come after every other stage.");

                int battleCount = s.battles != null ? s.battles.Length : 0;
                if (kind == StoryStageKind.Story)
                {
                    if (battleCount != 0 || s.recommendedPowerPermille != 0 || !string.IsNullOrEmpty(s.look)
                        || !string.IsNullOrEmpty(s.theme) || s.starter || !string.IsNullOrEmpty(s.outcomeLabel))
                        throw new StoryDataException($"{at}: a story stage has no battle fields.");
                }
                else
                {
                    if (battleCount == 0)
                        throw new StoryDataException($"{at}: a {s.kind} stage needs a battle.");
                    if (s.recommendedPowerPermille < 0)
                        throw new StoryDataException($"{at}: combat power must not be negative.");
                    // A fight that has to be won tells the player the power it expects; a forced
                    // loss names the enemy's power outright instead.
                    if (kind == StoryStageKind.Loss)
                    {
                        if (s.recommendedPowerPermille != 0 || battleCount != 1)
                            throw new StoryDataException($"{at}: a loss stage is one battle with no recommendedPowerPermille.");
                    }
                    else if (s.recommendedPowerPermille == 0)
                        throw new StoryDataException($"{at}: a {s.kind} stage needs recommendedPowerPermille.");

                    for (int b = 0; b < battleCount; b++)
                    {
                        StoryBattle battle = s.battles[b];
                        string battleAt = $"{at} battle {b + 1}";
                        if (battle == null || string.IsNullOrEmpty(battle.enemy))
                            throw new StoryDataException($"{battleAt}: enemy is required.");
                        if (!StageCatalog.IsValidStageIndex(battle.aiStage))
                            throw new StoryDataException($"{battleAt}: aiStage {battle.aiStage} is not a stage in StageCatalog (1..{StageCatalog.StageCount}).");
                        if (StageCatalog.Get(battle.aiStage).Difficulty == AiDifficulty.Hard)
                            throw new StoryDataException($"{battleAt}: aiStage {battle.aiStage} is a Hard AI; story opponents use Easy and Normal techniques only.");
                        if (battle.enemyPowerPermille < 0)
                            throw new StoryDataException($"{battleAt}: combat power must not be negative.");
                        if (kind == StoryStageKind.Loss && battle.enemyPowerPermille == 0)
                            throw new StoryDataException($"{battleAt}: a loss stage needs enemyPowerPermille.");
                    }
                    if (!TryParseLook(s.look, out _))
                        throw new StoryDataException($"{at}: unknown look \"{s.look}\".");
                    if (!TryParseTheme(s.theme, out _))
                        throw new StoryDataException($"{at}: unknown theme \"{s.theme}\".");
                }

                if (s.cuts == null || s.cuts.Length == 0 || s.cuts.Length > StoryStage.MaxCuts)
                    throw new StoryDataException($"{at}: a stage has 1 to {StoryStage.MaxCuts} cuts.");
                foreach (string cut in s.cuts)
                {
                    if (string.IsNullOrEmpty(cut))
                        throw new StoryDataException($"{at}: a cut needs a description.");
                }

                if (s.question < 0 || s.question > StoryChoiceRules.QuestionCount)
                    throw new StoryDataException($"{at}: question must be 0..{StoryChoiceRules.QuestionCount}.");
                if (s.question != 0)
                {
                    // Q1, Q2, ... are asked in that order.
                    if (s.question != nextQuestion)
                        throw new StoryDataException($"{at}: question {s.question} is out of order (expected {nextQuestion}).");
                    nextQuestion++;
                }

                if (s.steps == null || s.steps.Length == 0)
                    throw new StoryDataException($"{at}: steps must not be empty.");
                int battleEntries = 0;
                int choiceEntries = 0;
                int finalEntries = 0;
                for (int e = 0; e < s.steps.Length; e++)
                {
                    StoryEntry entry = s.steps[e];
                    string entryAt = $"{at} step {e + 1}";
                    if (entry == null || !TryParseEntryKind(entry.kind, out StoryEntryKind entryKind))
                        throw new StoryDataException($"{entryAt}: unknown kind \"{entry?.kind}\".");
                    if (string.IsNullOrEmpty(entry.text))
                        throw new StoryDataException($"{entryAt}: text is required.");
                    if (!StoryChoiceRules.TryParseKey(entry.branch, out StoryAnswer branch))
                        throw new StoryDataException($"{entryAt}: unknown branch \"{entry.branch}\".");

                    bool spoken = entryKind == StoryEntryKind.Narration || entryKind == StoryEntryKind.Line;
                    if (entryKind == StoryEntryKind.Line && string.IsNullOrEmpty(entry.speaker))
                        throw new StoryDataException($"{entryAt}: a line needs a speaker.");
                    if (spoken && (entry.cut < 0 || entry.cut >= s.cuts.Length))
                        throw new StoryDataException($"{entryAt}: cut {entry.cut} is not one of the stage's {s.cuts.Length}.");
                    if (branch != StoryAnswer.None)
                    {
                        // An answer's own lines follow the question they answer.
                        if (!spoken || choiceEntries == 0)
                            throw new StoryDataException($"{entryAt}: only lines after the stage's choice can belong to an answer.");
                    }

                    if (entryKind == StoryEntryKind.Battle)
                        battleEntries++;
                    else if (entryKind == StoryEntryKind.Choice)
                        choiceEntries++;
                    else if (entryKind == StoryEntryKind.FinalChoice)
                        finalEntries++;
                }

                if (battleEntries != (kind == StoryStageKind.Story ? 0 : 1))
                    throw new StoryDataException($"{at}: a {s.kind} stage has {(kind == StoryStageKind.Story ? "no" : "exactly one")} battle step.");
                if (choiceEntries != (s.question != 0 ? 1 : 0))
                    throw new StoryDataException($"{at}: a stage has a choice step exactly when it asks a question.");
                if (finalEntries > 1 || (finalEntries == 1 && endingAnswer != StoryAnswer.None))
                    throw new StoryDataException($"{at}: at most one final choice, and not in an ending.");
                finalChoices += finalEntries;
            }

            for (int i = 0; i < chapters.Length; i++)
            {
                int count = 0;
                foreach (StoryStage s in stages)
                {
                    if (s.ch == i + 1)
                        count++;
                }
                if (count == 0)
                    throw new StoryDataException($"Chapter {i + 1} has no stages.");
                if (chapters[i].nodes == null || chapters[i].nodes.Length != count)
                    throw new StoryDataException($"Chapter {i + 1} needs one map node per stage ({count}).");
            }

            if (finalChoices > 1)
                throw new StoryDataException("Only one stage can hold the final choice.");
            // The final choice leads to one ending per answer; without it there are none.
            if (endingAnswers.Count != (finalChoices == 1 ? StoryChoiceRules.Options.Count : 0))
                throw new StoryDataException("The final choice needs one ending for each answer, and endings need the final choice.");
            if (finalChoices == 1 && !stages[MainCount - 1].HasFinalChoice)
                throw new StoryDataException("The final choice belongs to the last stage before the endings.");
        }
    }

    [Serializable]
    public class StoryChapter
    {
        public int ch;
        // Tab label: "서장", "1장", ..., "종장".
        public string label;
        public string title;
        // One per stage, in a 360x600 viewBox with y growing downward.
        public StoryPoint[] nodes;
    }

    [Serializable]
    public class StoryPoint
    {
        public int x;
        public int y;
    }

    // One opponent of a stage. A stage has one, except the 2-5 series.
    [Serializable]
    public class StoryBattle
    {
        // The opponent's name as the script gives it.
        public string enemy;
        // StageCatalog index whose seeded AI technique the opponent uses. Easy and Normal
        // entries only: the story never fields a Hard AI technique.
        public int aiStage;
        // The enemy's own combat power in permille, given outright: the forced losses (1-7, 2-2)
        // and the 2-5 series. 0 = derived from the stage's recommended power like a 수련 stage's.
        public int enemyPowerPermille;
    }

    [Serializable]
    public class StoryStage
    {
        public const int MaxCuts = 3;

        // "0-0", "1-1" ... "3-7", "E-1" ... "E-3".
        public string id;
        // 1-based position in StoryBook.chapters, and the stage's number within it.
        public int ch;
        public int n;
        public string name;
        public string kind;
        public string clear;
        public string place;
        // What the script's table adds to the kind ("튜토리얼", "중간 보스").
        public string[] tags;
        // 1..4 for the stage that asks Q1..Q4, else 0.
        public int question;
        // For an ending: the final answer that leads to it (StoryChoiceRules.Key). Else "".
        public string endingFor;
        // EnemyLook / ArenaTheme member names (battle kinds only).
        public string look;
        public string theme;
        // Combat power in permille (1000 = 1.0) the battle is tuned for, shown to the player.
        // Battle and boss stages only.
        public int recommendedPowerPermille;
        // With no complete technique slot, fight with StarterTechnique instead of sending the
        // player to 무공 제작: the battles before 1-5 teaches making one (1-1 and 1-4).
        public bool starter;
        // Replaces the outcome word on the result panel ("기절" in 1-7, "패배" in 2-2).
        public string outcomeLabel;
        // Descriptions of the stage's illustrations, from the script's "컷:" line. No art yet:
        // all are shown as placeholders.
        public string[] cuts;
        public StoryBattle[] battles;
        public StoryEntry[] steps;

        public StoryStageKind Kind => StoryBook.TryParseKind(kind, out StoryStageKind k) ? k : throw new StoryDataException($"Stage {id}: unknown kind.");
        public StoryClearRule Clear => StoryBook.TryParseClear(clear, out StoryClearRule r) ? r : throw new StoryDataException($"Stage {id}: unknown clear rule.");
        public bool HasBattle => Kind != StoryStageKind.Story;
        public int BattleCount => battles != null ? battles.Length : 0;
        // 0-based index of the question the stage asks; -1 if it asks none.
        public int QuestionIndex => question - 1;
        public StoryAnswer EndingAnswer => StoryChoiceRules.TryParseKey(endingFor, out StoryAnswer a) ? a : StoryAnswer.None;
        public bool IsEnding => EndingAnswer != StoryAnswer.None;
        public bool HasFinalChoice
        {
            get
            {
                foreach (StoryEntry entry in steps)
                {
                    if (entry.Kind == StoryEntryKind.FinalChoice)
                        return true;
                }
                return false;
            }
        }

        // 내공 / 외공 the opponent of one of the stage's battles fights with.
        public CombatStats EnemyStats(int battleIndex)
        {
            StoryBattle battle = battles[battleIndex];
            return battle.enemyPowerPermille > 0
                ? CombatPowerRules.StatsForPower(battle.enemyPowerPermille)
                : CombatPowerRules.EnemyStats(recommendedPowerPermille);
        }

        public EnemyLook Look => StoryBook.TryParseLook(look, out EnemyLook l) ? l : throw new StoryDataException($"Stage {id}: no look.");
        public ArenaTheme Theme => StoryBook.TryParseTheme(theme, out ArenaTheme t) ? t : throw new StoryDataException($"Stage {id}: no theme.");
    }

    [Serializable]
    public class StoryEntry
    {
        public string kind;
        // Lines only: the name shown. "???" while the script hides who is speaking.
        public string speaker;
        // Lines only: who a "???" really is, when the script notes it ("???(노팔)"). Not shown.
        public string who;
        // Narration and lines: the script's text, unchanged. Directives ([암전 ...], [전투: ...],
        // [선택 ...], [튜토리얼: ...]): what stands between the brackets.
        public string text;
        // Narration and lines after a choice: the answer they belong to (StoryChoiceRules.Key).
        // "" = shown whatever the answer.
        public string branch;
        // Narration and lines: index into the stage's cuts of the illustration shown with it.
        public int cut;
        // Lines only: spoken by the protagonist (shown in jade).
        public bool hero;

        public StoryEntryKind Kind => StoryBook.TryParseEntryKind(kind, out StoryEntryKind k) ? k : throw new StoryDataException($"Unknown step kind \"{kind}\".");
        public StoryAnswer Branch => StoryChoiceRules.TryParseKey(branch, out StoryAnswer a) ? a : StoryAnswer.None;
    }
}
