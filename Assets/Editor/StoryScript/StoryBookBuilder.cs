using System;
using System.Collections.Generic;
using System.Numerics;
using Game.Client.Battle;
using Game.Client.Story;
using UnityEngine;

namespace StoryScript
{
    // Turns the parsed script and StoryPart1Setup into the game's story data. Texts are copied
    // as they are; the builder only decides what kind of entry each line is.
    public static class StoryBookBuilder
    {
        // Map nodes are laid out in the 360x600 viewBox the map draws in: bottom to top,
        // alternating left and right. The node map is a stopgap until the walkable map.
        private const int NodeBottom = 540;
        private const int NodeTop = 90;
        private const int NodeLeft = 105;
        private const int NodeRight = 250;

        private const string Prologue = "서장";
        private const string Epilogue = "종장";
        private const string FinalChoiceMark = "마지막 선택";

        public static StoryBook Build(ScriptDocument doc)
        {
            if (doc.Rows.Count != doc.Stages.Count)
                throw new StoryScriptException($"The table lists {doc.Rows.Count} stages, but the script has {doc.Stages.Count}.");

            var chapters = new List<StoryChapter>();
            var chapterKeys = new List<char>();
            var stages = new List<StoryStage>();
            int mainIndex = 0;

            for (int i = 0; i < doc.Rows.Count; i++)
            {
                ScriptRow row = doc.Rows[i];
                ScriptStage script = doc.Stages[i];
                if (script.Id != row.Id)
                    throw new StoryScriptException($"Stage {i + 1} is {row.Id} in the table but {script.Id} in the script.");
                if (!StoryPart1Setup.Stages.TryGetValue(row.Id, out StoryPart1Setup.StageSetup setup))
                    throw new StoryScriptException($"Stage {row.Id} has no entry in StoryPart1Setup.");

                char key = row.Id[0];
                if (chapterKeys.Count == 0 || chapterKeys[chapterKeys.Count - 1] != key)
                {
                    if (chapterKeys.Contains(key))
                        throw new StoryScriptException($"Stage {row.Id}: its chapter's stages are not together.");
                    chapterKeys.Add(key);
                    chapters.Add(BuildChapter(chapters.Count + 1, key, script.ChapterHeading, row.Id));
                }

                StoryStageKind kind = ParseKind(row, out string[] tags);
                CheckHeading(row, script, kind);

                bool ending = key == 'E';
                bool main = !ending && key != '0';
                var stage = new StoryStage
                {
                    id = row.Id,
                    ch = chapters.Count,
                    n = CountInChapter(stages, chapters.Count) + 1,
                    name = row.Title,
                    kind = StoryBook.KindKey(kind),
                    clear = kind == StoryStageKind.Battle || kind == StoryStageKind.Boss ? "win" : "always",
                    place = row.Place,
                    tags = tags,
                    question = ParseQuestion(row),
                    endingFor = ending ? StoryChoiceRules.Key(EndingAnswer(row, script)) : string.Empty,
                    look = string.Empty,
                    theme = string.Empty,
                    starter = setup.Starter,
                    outcomeLabel = setup.OutcomeLabel,
                    cuts = script.Cuts.ToArray(),
                };

                if (kind == StoryStageKind.Story)
                {
                    if (setup.Opponents.Count > 0)
                        throw new StoryScriptException($"Stage {row.Id} is story only, but StoryPart1Setup gives it an opponent.");
                    stage.battles = new StoryBattle[0];
                }
                else
                {
                    if (setup.Opponents.Count == 0)
                        throw new StoryScriptException($"Stage {row.Id} has a battle, but StoryPart1Setup names no opponent.");
                    stage.battles = new StoryBattle[setup.Opponents.Count];
                    for (int b = 0; b < stage.battles.Length; b++)
                    {
                        StoryPart1Setup.Opponent o = setup.Opponents[b];
                        stage.battles[b] = new StoryBattle { enemy = o.Name, aiStage = o.AiStage, enemyPowerPermille = o.EnemyPowerPermille };
                    }
                    EnemyLook look = setup.Look ?? StoryPart1Setup.LookOfChapter[key];
                    stage.look = look.ToString();
                    stage.theme = StoryPart1Setup.ThemeOfChapter[key].ToString();
                    if (kind != StoryStageKind.Loss)
                        stage.recommendedPowerPermille = RecommendedPermille(mainIndex);
                }
                // Story-only stages take a step of the power table too.
                if (main)
                    mainIndex++;

                stage.steps = BuildEntries(row, script, setup, stage);
                stages.Add(stage);
            }

            CheckRoutes(doc, stages);

            for (int c = 0; c < chapters.Count; c++)
                chapters[c].nodes = Nodes(CountInChapter(stages, c + 1));

            return new StoryBook
            {
                version = StoryBook.CurrentVersion,
                source = StoryPart1Setup.ScriptPath,
                chapters = chapters.ToArray(),
                stages = stages.ToArray(),
            };
        }

        // The JSON the game ships, exactly as the converter writes it.
        public static string ToJson(StoryBook book) => JsonUtility.ToJson(book, true).Replace("\r\n", "\n") + "\n";

        // round(1000 * 1.05^step), half up, in exact integer arithmetic.
        public static int RecommendedPermille(int step)
        {
            BigInteger numerator = StoryPart1Setup.FirstRecommendedPermille * BigInteger.Pow(100 + StoryPart1Setup.RecommendedStepPercent, step);
            BigInteger denominator = BigInteger.Pow(100, step);
            return (int)((2 * numerator + denominator) / (2 * denominator));
        }

        private static StoryChapter BuildChapter(int ch, char key, string heading, string stageId)
        {
            if (string.IsNullOrEmpty(heading))
                throw new StoryScriptException($"Stage {stageId} stands under no chapter heading.");

            string label;
            string title;
            if (key == '0' || key == 'E')
            {
                label = key == '0' ? Prologue : Epilogue;
                if (heading != label)
                    throw new StoryScriptException($"Stage {stageId} should stand under \"# {label}\", not \"# {heading}\".");
                title = string.Empty;
            }
            else
            {
                // "제1장 양양의 다리 밑" -> "1장", "양양의 다리 밑"
                string prefix = $"제{key}장 ";
                if (!heading.StartsWith(prefix, StringComparison.Ordinal))
                    throw new StoryScriptException($"Stage {stageId} should stand under \"# {prefix}...\", not \"# {heading}\".");
                label = $"{key}장";
                title = heading.Substring(prefix.Length);
            }
            return new StoryChapter { ch = ch, label = label, title = title };
        }

        private static int CountInChapter(List<StoryStage> stages, int ch)
        {
            int count = 0;
            foreach (StoryStage s in stages)
            {
                if (s.ch == ch)
                    count++;
            }
            return count;
        }

        // "전투, 튜토리얼" -> Battle + ["튜토리얼"]; "보스 (마충)" -> Boss; "패배 전용" -> Loss.
        private static StoryStageKind ParseKind(ScriptRow row, out string[] tags)
        {
            string[] parts = row.Kind.Split(new[] { ", " }, StringSplitOptions.None);
            string first = parts[0];
            int paren = first.IndexOf(" (", StringComparison.Ordinal);
            if (paren >= 0)
                first = first.Substring(0, paren);

            StoryStageKind kind;
            switch (first)
            {
                case "전투": kind = StoryStageKind.Battle; break;
                case "이야기 전용": kind = StoryStageKind.Story; break;
                case "보스": kind = StoryStageKind.Boss; break;
                case "패배 전용": kind = StoryStageKind.Loss; break;
                default: throw new StoryScriptException($"Stage {row.Id}: unknown kind \"{row.Kind}\" in the table.");
            }

            tags = new string[parts.Length - 1];
            Array.Copy(parts, 1, tags, 0, tags.Length);
            return kind;
        }

        // The stage's own heading must agree with the table.
        private static void CheckHeading(ScriptRow row, ScriptStage script, StoryStageKind kind)
        {
            if (row.Id[0] == 'E')
                return; // "E-1 복수 · 사파의 길": checked by EndingAnswer.
            if (script.Heading.Length < 2)
                throw new StoryScriptException($"Stage {row.Id}: the heading should read \"제목 · 종류\".");
            if (script.Heading[0] != row.Title)
                throw new StoryScriptException($"Stage {row.Id}: titled \"{row.Title}\" in the table but \"{script.Heading[0]}\" in its heading.");

            string tableKind = row.Kind;
            int paren = tableKind.IndexOf(" (", StringComparison.Ordinal);
            if (paren >= 0)
                tableKind = tableKind.Substring(0, paren);
            if (script.Heading[1] != tableKind)
                throw new StoryScriptException($"Stage {row.Id}: \"{row.Kind}\" in the table but \"{script.Heading[1]}\" in its heading.");
        }

        private static int ParseQuestion(ScriptRow row)
        {
            for (int q = 1; q <= StoryChoiceRules.QuestionCount; q++)
            {
                if (row.Choice.Contains("Q" + q))
                    return q;
            }
            return 0;
        }

        // "E-1 복수 · 사파의 길": the answer the ending belongs to, and the path it leads to.
        private static StoryAnswer EndingAnswer(ScriptRow row, ScriptStage script)
        {
            if (script.Heading.Length != 2 || !StoryChoiceRules.TryParseName(script.Heading[0], out StoryAnswer answer))
                throw new StoryScriptException($"Stage {row.Id}: an ending's heading should read \"복수 · 사파의 길\".");
            string path = StoryChoiceRules.PathName(StoryChoiceRules.PathOf(answer));
            if (script.Heading[1] != path + "의 길")
                throw new StoryScriptException($"Stage {row.Id}: {script.Heading[0]} leads to {path}, but the heading says \"{script.Heading[1]}\".");
            if (row.Title != $"{Epilogue} {script.Heading[0]}")
                throw new StoryScriptException($"Stage {row.Id}: titled \"{row.Title}\" in the table, but its heading is for {script.Heading[0]}.");
            return answer;
        }

        private static StoryEntry[] BuildEntries(ScriptRow row, ScriptStage script, StoryPart1Setup.StageSetup setup, StoryStage stage)
        {
            if (script.Cuts.Count == 0 || script.Cuts.Count > StoryStage.MaxCuts)
                throw new StoryScriptException($"Stage {row.Id}: {script.Cuts.Count} cuts (a stage has 1 to {StoryStage.MaxCuts}).");

            var entries = new List<StoryEntry>();
            var anchorUsed = new bool[setup.Cuts.Count];
            int cut = 0;
            foreach (ScriptLine line in script.Lines)
            {
                if (line.Kind == ScriptLineKind.Route)
                    continue; // read by CheckRoutes

                var entry = new StoryEntry
                {
                    speaker = string.Empty,
                    who = string.Empty,
                    text = line.Text,
                    branch = StoryChoiceRules.Key(line.Branch),
                    cut = -1,
                };

                if (line.Kind == ScriptLineKind.Directive)
                {
                    entry.kind = StoryBook.EntryKindKey(DirectiveKind(row, line, stage));
                }
                else
                {
                    for (int a = 0; a < setup.Cuts.Count; a++)
                    {
                        if (!line.Text.StartsWith(setup.Cuts[a].TextStart, StringComparison.Ordinal))
                            continue;
                        if (anchorUsed[a])
                            throw new StoryScriptException($"Stage {row.Id}: the cut anchor \"{setup.Cuts[a].TextStart}\" matches more than one line.");
                        anchorUsed[a] = true;
                        cut = setup.Cuts[a].Cut;
                    }
                    if (cut < 0 || cut >= script.Cuts.Count)
                        throw new StoryScriptException($"Stage {row.Id}: cut {cut + 1} of {script.Cuts.Count}.");
                    entry.cut = cut;

                    if (line.Kind == ScriptLineKind.Narration)
                    {
                        entry.kind = StoryBook.EntryKindKey(StoryEntryKind.Narration);
                    }
                    else
                    {
                        entry.kind = StoryBook.EntryKindKey(StoryEntryKind.Line);
                        entry.speaker = line.Speaker;
                        entry.who = line.Who;
                        entry.hero = IsHero(row.Id, line);
                    }
                }
                entries.Add(entry);
            }

            for (int a = 0; a < anchorUsed.Length; a++)
            {
                if (!anchorUsed[a])
                    throw new StoryScriptException($"Stage {row.Id}: no line begins with the cut anchor \"{setup.Cuts[a].TextStart}\".");
            }
            return entries.ToArray();
        }

        private static StoryEntryKind DirectiveKind(ScriptRow row, ScriptLine line, StoryStage stage)
        {
            string text = line.Text;
            if (text.StartsWith("암전", StringComparison.Ordinal))
                return StoryEntryKind.Blackout;
            if (text.StartsWith("튜토리얼: ", StringComparison.Ordinal) || text.StartsWith("무공 제작 튜토리얼: ", StringComparison.Ordinal))
                return StoryEntryKind.Tutorial;
            if (text.StartsWith("전투: ", StringComparison.Ordinal) || text.StartsWith("보스전: ", StringComparison.Ordinal))
                return StoryEntryKind.Battle;
            if (text.StartsWith(FinalChoiceMark + ": ", StringComparison.Ordinal))
            {
                if (!row.Choice.Contains(FinalChoiceMark))
                    throw new StoryScriptException($"Line {line.LineNumber}: the table does not give stage {row.Id} the final choice.");
                return StoryEntryKind.FinalChoice;
            }
            if (text.StartsWith("선택 ", StringComparison.Ordinal))
            {
                // "선택 Q1: 복수 / 힘 / 삶"
                var names = new List<string>();
                foreach (StoryAnswer option in StoryChoiceRules.Options)
                    names.Add(StoryChoiceRules.Name(option));
                string expected = $"선택 Q{stage.question}: {string.Join(" / ", names)}";
                if (text != expected)
                    throw new StoryScriptException($"Line {line.LineNumber}: expected \"[{expected}]\" in stage {row.Id}.");
                return StoryEntryKind.Choice;
            }
            throw new StoryScriptException($"Line {line.LineNumber}: unknown directive \"[{text}]\".");
        }

        private static bool IsHero(string stageId, ScriptLine line)
        {
            if (line.Speaker == StoryPart1Setup.UnknownSpeaker)
                return string.IsNullOrEmpty(line.Who);
            if (Array.IndexOf(StoryPart1Setup.HeroNames, line.Speaker) >= 0)
                return true;
            return StoryPart1Setup.HeroNameInStage.TryGetValue(stageId, out string name) && name == line.Speaker;
        }

        // "복수> E-1로" under the final choice must name the ending built for that answer.
        private static void CheckRoutes(ScriptDocument doc, List<StoryStage> stages)
        {
            foreach (ScriptStage script in doc.Stages)
            {
                bool afterFinal = false;
                foreach (ScriptLine line in script.Lines)
                {
                    if (line.Kind == ScriptLineKind.Directive && line.Text.StartsWith(FinalChoiceMark, StringComparison.Ordinal))
                        afterFinal = true;
                    if (line.Kind != ScriptLineKind.Route)
                        continue;
                    if (!afterFinal)
                        throw new StoryScriptException($"Line {line.LineNumber}: cannot read \"{line.Text}\".");

                    StoryStage target = stages.Find(s => s.IsEnding && s.EndingAnswer == line.Branch);
                    if (target == null || (line.Text != target.id + "로" && line.Text != target.id + "으로"))
                        throw new StoryScriptException($"Line {line.LineNumber}: {StoryChoiceRules.Name(line.Branch)} should lead to {target?.id ?? "an ending"}, but the script says \"{line.Text}\".");
                }
            }
        }

        private static StoryPoint[] Nodes(int count)
        {
            var nodes = new StoryPoint[count];
            for (int i = 0; i < count; i++)
            {
                int y = count == 1 ? (NodeBottom + NodeTop) / 2 : NodeBottom - (NodeBottom - NodeTop) * i / (count - 1);
                nodes[i] = new StoryPoint { x = i % 2 == 0 ? NodeLeft : NodeRight, y = y };
            }
            return nodes;
        }
    }
}
