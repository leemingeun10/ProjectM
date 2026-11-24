using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Game.Client.Story;
using NUnit.Framework;
using StoryScript;

namespace Game.Tests
{
    // The script (Docs/Story/part1script.md) against the shipped story data: the data must be
    // what the converter makes of the script today, and must say what the script says, line for
    // line. The line checks read the script on their own, without the converter's parser.
    public class StoryScriptTests
    {
        private static readonly Regex StageHeading = new Regex(@"^## (\d-\d|E-\d) ");
        private static readonly Regex TableRow = new Regex(@"^\| (\d-\d|E-\d) \| ([^|]*) \| ([^|]*) \| ([^|]*) \|([^|]*)\|$");
        private static readonly Regex Route = new Regex(@"^(복수|힘|삶)> E-\d(으)?로$");

        private static string script;
        private static StoryBook book;

        [OneTimeSetUp]
        public void Load()
        {
            Assert.IsTrue(File.Exists(StoryPart1Setup.ScriptPath), StoryPart1Setup.ScriptPath + " is missing.");
            script = File.ReadAllText(StoryPart1Setup.ScriptPath, Encoding.UTF8);
            book = StoryDataTests.LoadBook();
        }

        // The lines of each "## id" section as written, without blank lines and rules.
        private static Dictionary<string, List<string>> Sections()
        {
            var sections = new Dictionary<string, List<string>>();
            List<string> current = null;
            foreach (string raw in script.Replace("\r\n", "\n").Split('\n'))
            {
                Match heading = StageHeading.Match(raw);
                if (heading.Success)
                {
                    current = new List<string>();
                    sections.Add(heading.Groups[1].Value, current);
                    continue;
                }
                if (raw.StartsWith("#"))
                {
                    current = null;
                    continue;
                }
                if (current != null && raw.Length > 0 && raw != "---")
                    current.Add(raw);
            }
            return sections;
        }

        // An entry written back the way the script writes it.
        private static string Written(StoryEntry entry)
        {
            string mark = entry.Branch == StoryAnswer.None ? string.Empty : StoryChoiceRules.Name(entry.Branch) + "> ";
            switch (entry.Kind)
            {
                case StoryEntryKind.Narration:
                    return $"{mark}지문: {entry.text}";
                case StoryEntryKind.Line:
                    return string.IsNullOrEmpty(entry.who)
                        ? $"{mark}{entry.speaker}: {entry.text}"
                        : $"{mark}{entry.speaker}({entry.who}): {entry.text}";
                default:
                    return $"[{entry.text}]";
            }
        }

        [Test]
        public void ShippedData_IsWhatTheConverterMakesOfTheScript()
        {
            string converted = StoryScriptMenu.Convert(script);
            Assert.AreEqual(converted, StoryDataTests.LoadJson().Replace("\r\n", "\n"),
                "story_part1.json is out of date: run Tools > Story > Convert Part 1 Script.");
        }

        [Test]
        public void Stages_AreTheTablesInNumberIdKindTitleAndPlace()
        {
            var kindWords = new Dictionary<string, string>
            {
                { "전투", "battle" }, { "이야기 전용", "story" }, { "보스", "boss" }, { "패배 전용", "loss" },
            };

            int row = 0;
            foreach (string raw in script.Replace("\r\n", "\n").Split('\n'))
            {
                Match m = TableRow.Match(raw);
                if (!m.Success)
                    continue;
                Assert.Less(row, book.StageCount, "the table has more rows than the data has stages");
                StoryStage stage = book.stages[row];
                Assert.AreEqual(m.Groups[1].Value, stage.id, $"row {row + 1}");
                Assert.AreEqual(m.Groups[2].Value, stage.name, stage.id);
                Assert.AreEqual(m.Groups[4].Value, stage.place, stage.id);

                // "전투, 튜토리얼" / "보스 (마충)": the kind is the first word group.
                string kind = m.Groups[3].Value.Split(new[] { ", " }, StringSplitOptions.None)[0];
                int paren = kind.IndexOf(" (", StringComparison.Ordinal);
                if (paren >= 0)
                    kind = kind.Substring(0, paren);
                Assert.AreEqual(kindWords[kind], stage.kind, stage.id);

                string choice = m.Groups[5].Value.Trim();
                Assert.AreEqual(stage.question == 0 ? string.Empty : "Q" + stage.question,
                    choice.Split(new[] { ", " }, StringSplitOptions.None)[0], stage.id);
                Assert.AreEqual(choice.Contains("마지막 선택"), stage.HasFinalChoice, stage.id);
                row++;
            }
            Assert.AreEqual(25, row);
            Assert.AreEqual(book.StageCount, row);
        }

        [Test]
        public void EveryStage_HasTheScriptsLinesInTheScriptsOrder_WordForWord()
        {
            Dictionary<string, List<string>> sections = Sections();
            Assert.AreEqual(book.StageCount, sections.Count);
            foreach (StoryStage stage in book.stages)
            {
                Assert.IsTrue(sections.TryGetValue(stage.id, out List<string> lines), stage.id);

                Assert.AreEqual("컷: " + string.Join(" / ", stage.cuts), lines[0], stage.id);

                var expected = new List<string>();
                for (int i = 1; i < lines.Count; i++)
                {
                    // "복수> E-1로" says where the final choice leads; it is not a line to show.
                    if (!Route.IsMatch(lines[i]))
                        expected.Add(lines[i]);
                }
                var actual = new List<string>();
                foreach (StoryEntry entry in stage.steps)
                    actual.Add(Written(entry));
                CollectionAssert.AreEqual(expected, actual, stage.id);
            }
        }

        [Test]
        public void EveryStage_HasAsManyNarrationAndDialogueLinesAsTheScript()
        {
            int totalNarration = 0;
            int totalDialogue = 0;
            foreach (KeyValuePair<string, List<string>> section in Sections())
            {
                int narration = 0;
                int dialogue = 0;
                foreach (string raw in section.Value)
                {
                    string line = Regex.Replace(raw, @"^(복수|힘|삶)> ", string.Empty);
                    if (line.StartsWith("컷: ") || line.StartsWith("[") || !line.Contains(": "))
                        continue;
                    if (line.StartsWith("지문: "))
                        narration++;
                    else
                        dialogue++;
                }

                StoryStage stage = StoryDataTests.Stage(book, section.Key);
                int dataNarration = 0;
                int dataDialogue = 0;
                foreach (StoryEntry entry in stage.steps)
                {
                    if (entry.Kind == StoryEntryKind.Narration)
                        dataNarration++;
                    else if (entry.Kind == StoryEntryKind.Line)
                        dataDialogue++;
                }
                Assert.AreEqual(narration, dataNarration, $"{stage.id}: 지문");
                Assert.AreEqual(dialogue, dataDialogue, $"{stage.id}: 대사");
                Assert.Greater(narration + dialogue, 0, stage.id);
                totalNarration += narration;
                totalDialogue += dialogue;
            }
            TestContext.WriteLine($"지문 {totalNarration}줄, 대사 {totalDialogue}줄");
        }

        [Test]
        public void Directives_BecomeTheRightKindOfStep()
        {
            foreach (StoryStage stage in book.stages)
            {
                foreach (StoryEntry entry in stage.steps)
                {
                    StoryEntryKind kind = entry.Kind;
                    if (kind == StoryEntryKind.Narration || kind == StoryEntryKind.Line)
                        continue;
                    StoryEntryKind expected = entry.text.StartsWith("암전") ? StoryEntryKind.Blackout
                        : entry.text.Contains("튜토리얼: ") ? StoryEntryKind.Tutorial
                        : entry.text.StartsWith("전투: ") || entry.text.StartsWith("보스전: ") ? StoryEntryKind.Battle
                        : entry.text.StartsWith("마지막 선택: ") ? StoryEntryKind.FinalChoice
                        : StoryEntryKind.Choice;
                    Assert.AreEqual(expected, kind, $"{stage.id}: [{entry.text}]");
                    if (kind == StoryEntryKind.Choice)
                        Assert.AreEqual($"선택 Q{stage.question}: 복수 / 힘 / 삶", entry.text, stage.id);
                }
            }
        }

        [Test]
        public void TutorialMarks_AreNoticeCardsInOneOneAndOneFive()
        {
            var found = new List<string>();
            foreach (StoryStage stage in book.stages)
            {
                foreach (StoryEntry entry in stage.steps)
                {
                    if (entry.Kind == StoryEntryKind.Tutorial)
                        found.Add($"{stage.id}:{entry.text}");
                }
            }
            CollectionAssert.AreEqual(new[] { "1-1:튜토리얼: 한 획 긋기", "1-5:무공 제작 튜토리얼: 세 획을 한 줄로 잇기" }, found);
        }

        [Test]
        public void Parser_ReadsSpeakersNotesAndAnswerMarks()
        {
            ScriptDocument doc = StoryScriptParser.Parse(
                "| 1-1 | 제목 | 전투 | 장소 | |\n\n# 제1장 어딘가\n\n## 1-1 제목 · 전투\n\n컷: 가 / 나\n\n지문: 눈이 내렸다.\n???(노팔): 불어서 먹어라, 이놈아.\n[암전, 둔탁한 소리]\n삶> 꼬리: 살고 싶어. 그냥.\n");
            Assert.AreEqual(1, doc.Rows.Count);
            Assert.AreEqual("장소", doc.Rows[0].Place);
            ScriptStage stage = doc.Stages[0];
            Assert.AreEqual("제1장 어딘가", stage.ChapterHeading);
            CollectionAssert.AreEqual(new[] { "가", "나" }, stage.Cuts);
            Assert.AreEqual(4, stage.Lines.Count);

            Assert.AreEqual(ScriptLineKind.Narration, stage.Lines[0].Kind);
            Assert.AreEqual("눈이 내렸다.", stage.Lines[0].Text);

            Assert.AreEqual(ScriptLineKind.Line, stage.Lines[1].Kind);
            Assert.AreEqual("???", stage.Lines[1].Speaker);
            Assert.AreEqual("노팔", stage.Lines[1].Who);
            Assert.AreEqual("불어서 먹어라, 이놈아.", stage.Lines[1].Text);

            Assert.AreEqual(ScriptLineKind.Directive, stage.Lines[2].Kind);
            Assert.AreEqual("암전, 둔탁한 소리", stage.Lines[2].Text);

            Assert.AreEqual(StoryAnswer.Life, stage.Lines[3].Branch);
            Assert.AreEqual("꼬리", stage.Lines[3].Speaker);
            Assert.AreEqual("살고 싶어. 그냥.", stage.Lines[3].Text);
        }

        [Test]
        public void Parser_RefusesALineItCannotRead()
        {
            Assert.Throws<StoryScriptException>(() => StoryScriptParser.Parse(
                "| 1-1 | 제목 | 전투 | 장소 | |\n\n## 1-1 제목 · 전투\n\n컷: 가\n\n설명 없는 줄\n"));
            Assert.Throws<StoryScriptException>(() => StoryScriptParser.Parse(""));
        }

        [Test]
        public void Converter_RefusesAScriptThatLostALineACutStartsAt()
        {
            // The first line of 1-2's second cut.
            const string line = "지문: 소년은 뛰었다. 골목 셋을 돌아 객점 뒤 장작더미 틈에 몸을 구겨 넣었다.\n";
            Assert.That(script.Replace("\r\n", "\n"), Does.Contain(line));
            Assert.Throws<StoryScriptException>(() => StoryScriptMenu.Convert(script.Replace("\r\n", "\n").Replace(line, string.Empty)));
        }

        [Test]
        public void Converter_RefusesAScriptWhoseTableAndStagesDisagree()
        {
            string edited = script.Replace("## 1-4 동냥 수련 · 전투", "## 1-4 동냥 수련 · 이야기 전용");
            Assert.AreNotEqual(script, edited);
            Assert.Throws<StoryScriptException>(() => StoryScriptMenu.Convert(edited));
        }

        // 1-1 = 1.0, +5% a stage over the 21 stages 1-1 ... 3-7.
        [TestCase(0, 1000)]
        [TestCase(1, 1050)]
        [TestCase(2, 1103)]
        [TestCase(14, 1980)]
        [TestCase(20, 2653)]
        public void RecommendedPower_IsOnePointZeroFiveToTheStep(int step, int permille)
            => Assert.AreEqual(permille, StoryBookBuilder.RecommendedPermille(step));
    }
}
