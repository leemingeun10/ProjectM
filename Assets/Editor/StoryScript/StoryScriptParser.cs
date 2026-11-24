using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Game.Client.Story;

namespace StoryScript
{
    public class StoryScriptException : Exception
    {
        public StoryScriptException(string message) : base(message)
        {
        }
    }

    public enum ScriptLineKind
    {
        // "지문: ..."
        Narration,
        // "이름: ..."
        Line,
        // "[...]"
        Directive,
        // "복수> E-1로" after the final choice: where an answer leads, not a line to show.
        Route,
    }

    public class ScriptLine
    {
        public ScriptLineKind Kind;
        // Line only. "???" for "???(노팔)".
        public string Speaker;
        // Line only: the name in parentheses after the speaker, if any.
        public string Who;
        // The text as written: after "지문: " / "이름: ", or between the brackets.
        public string Text;
        // The "복수>" / "힘>" / "삶>" mark in front of the line; None if there is none.
        public StoryAnswer Branch;
        // 1-based line in the script file.
        public int LineNumber;
    }

    public class ScriptStage
    {
        public string Id;
        // The "## id ..." heading after the id, split at " · ".
        public string[] Heading;
        // The "# ..." heading the stage stands under ("제1장 양양의 다리 밑").
        public string ChapterHeading;
        // The "컷:" line, split at " / ".
        public List<string> Cuts = new List<string>();
        public List<ScriptLine> Lines = new List<ScriptLine>();
        public int LineNumber;
    }

    // One row of the script's stage table (section 2).
    public class ScriptRow
    {
        public string Id;
        public string Title;
        public string Kind;
        public string Place;
        public string Choice;
    }

    public class ScriptDocument
    {
        public List<ScriptRow> Rows = new List<ScriptRow>();
        public List<ScriptStage> Stages = new List<ScriptStage>();
    }

    // Reads the part 1 script (Docs/Story/part1script.md) as written: the stage table and, for
    // each "## id" section, its cuts and its lines in order. Nothing is reworded, trimmed inside
    // or dropped; a line the format does not explain is an error, so nothing is skipped silently.
    public static class StoryScriptParser
    {
        private const string IdPattern = @"(?:\d-\d|E-\d)";
        private static readonly Regex RowRegex = new Regex(@"^\|\s*(" + IdPattern + @")\s*\|(.*)\|\s*$");
        private static readonly Regex StageRegex = new Regex(@"^## (" + IdPattern + @") (.+)$");
        private static readonly Regex BranchRegex = new Regex(@"^(복수|힘|삶)> (.+)$");
        private static readonly Regex DirectiveRegex = new Regex(@"^\[(.+)\]$");
        // The speaker ends at the first colon; a name in parentheses may follow it.
        private static readonly Regex SpeechRegex = new Regex(@"^(?<speaker>[^:()\[\]>]{1,12}?)(?:\((?<who>[^()]+)\))?: (?<text>.+)$");
        private const string NarrationSpeaker = "지문";
        private const string CutPrefix = "컷: ";

        public static ScriptDocument Parse(string markdown)
        {
            if (string.IsNullOrEmpty(markdown))
                throw new StoryScriptException("The script is empty.");

            var doc = new ScriptDocument();
            string[] lines = markdown.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            ScriptStage stage = null;
            string chapterHeading = null;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                int number = i + 1;

                Match stageMatch = StageRegex.Match(line);
                if (stageMatch.Success)
                {
                    stage = new ScriptStage
                    {
                        Id = stageMatch.Groups[1].Value,
                        Heading = stageMatch.Groups[2].Value.Split(new[] { " · " }, StringSplitOptions.None),
                        ChapterHeading = chapterHeading,
                        LineNumber = number,
                    };
                    doc.Stages.Add(stage);
                    continue;
                }
                if (line.StartsWith("## ", StringComparison.Ordinal))
                {
                    // A numbered section of the document, not a stage.
                    stage = null;
                    continue;
                }
                if (line.StartsWith("# ", StringComparison.Ordinal))
                {
                    stage = null;
                    chapterHeading = line.Substring(2).Trim();
                    continue;
                }

                if (stage == null)
                {
                    Match row = RowRegex.Match(line);
                    if (row.Success)
                        doc.Rows.Add(ParseRow(row, number));
                    continue;
                }

                if (line.Length == 0 || line == "---")
                    continue;
                if (line != line.Trim())
                    throw new StoryScriptException($"Line {number}: leading or trailing space in stage {stage.Id}.");

                if (line.StartsWith(CutPrefix, StringComparison.Ordinal))
                {
                    if (stage.Cuts.Count > 0 || stage.Lines.Count > 0)
                        throw new StoryScriptException($"Line {number}: stage {stage.Id} has a second or late \"컷:\" line.");
                    stage.Cuts.AddRange(line.Substring(CutPrefix.Length).Split(new[] { " / " }, StringSplitOptions.None));
                    continue;
                }

                stage.Lines.Add(ParseLine(line, number, stage.Id));
            }

            if (doc.Rows.Count == 0)
                throw new StoryScriptException("The script has no stage table.");
            if (doc.Stages.Count == 0)
                throw new StoryScriptException("The script has no stages.");
            return doc;
        }

        private static ScriptRow ParseRow(Match row, int number)
        {
            string[] cells = row.Groups[2].Value.Split('|');
            if (cells.Length != 4)
                throw new StoryScriptException($"Line {number}: a stage table row has 5 cells (ID, 제목, 종류, 장소, 선택).");
            return new ScriptRow
            {
                Id = row.Groups[1].Value,
                Title = cells[0].Trim(),
                Kind = cells[1].Trim(),
                Place = cells[2].Trim(),
                Choice = cells[3].Trim(),
            };
        }

        private static ScriptLine ParseLine(string line, int number, string stageId)
        {
            var parsed = new ScriptLine { LineNumber = number };
            string body = line;

            Match branch = BranchRegex.Match(line);
            if (branch.Success)
            {
                StoryChoiceRules.TryParseName(branch.Groups[1].Value, out parsed.Branch);
                body = branch.Groups[2].Value;
            }

            Match directive = DirectiveRegex.Match(body);
            if (directive.Success)
            {
                if (parsed.Branch != StoryAnswer.None)
                    throw new StoryScriptException($"Line {number}: a directive cannot belong to an answer.");
                parsed.Kind = ScriptLineKind.Directive;
                parsed.Text = directive.Groups[1].Value;
                return parsed;
            }

            Match speech = SpeechRegex.Match(body);
            if (speech.Success)
            {
                string speaker = speech.Groups["speaker"].Value;
                parsed.Text = speech.Groups["text"].Value;
                if (speaker == NarrationSpeaker)
                {
                    if (speech.Groups["who"].Success)
                        throw new StoryScriptException($"Line {number}: narration has no speaker note.");
                    parsed.Kind = ScriptLineKind.Narration;
                }
                else
                {
                    parsed.Kind = ScriptLineKind.Line;
                    parsed.Speaker = speaker;
                    parsed.Who = speech.Groups["who"].Success ? speech.Groups["who"].Value : string.Empty;
                }
                return parsed;
            }

            if (parsed.Branch != StoryAnswer.None)
            {
                parsed.Kind = ScriptLineKind.Route;
                parsed.Text = body;
                return parsed;
            }

            throw new StoryScriptException($"Line {number}: cannot read this line of stage {stageId}: \"{line}\"");
        }
    }
}
