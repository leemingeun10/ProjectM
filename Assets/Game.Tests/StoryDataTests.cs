using System;
using System.Collections.Generic;
using Game.Client.Story;
using Game.Sim.Progress;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    // The shipped story file (Story/Data/story_part1.json) and StoryBook.Parse's schema checks.
    // That the file says what the script says is StoryScriptTests' business.
    public class StoryDataTests
    {
        public const string StoryPath = "Assets/Game.Client/Story/Data/story_part1.json";

        public static readonly string[] Ids =
        {
            "0-0",
            "1-1", "1-2", "1-3", "1-4", "1-5", "1-6", "1-7",
            "2-1", "2-2", "2-3", "2-4", "2-5", "2-6", "2-7",
            "3-1", "3-2", "3-3", "3-4", "3-5", "3-6", "3-7",
            "E-1", "E-2", "E-3",
        };

        // The kinds of the script's table (section 2), in the order of Ids.
        public static readonly string[] Kinds =
        {
            "story",
            "battle", "story", "story", "battle", "battle", "boss", "loss",
            "story", "loss", "story", "story", "battle", "battle", "boss",
            "battle", "battle", "story", "story", "battle", "battle", "boss",
            "story", "story", "story",
        };

        public static string LoadJson()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(StoryPath);
            Assert.IsNotNull(asset, StoryPath + " is missing.");
            return asset.text;
        }

        public static StoryBook LoadBook() => StoryBook.Parse(LoadJson());

        // Changes the shipped data in memory and parses the result.
        public static void AssertRejected(Action<StoryBook> change)
        {
            StoryBook book = JsonUtility.FromJson<StoryBook>(LoadJson());
            change(book);
            Assert.Throws<StoryDataException>(() => StoryBook.Parse(JsonUtility.ToJson(book)));
        }

        public static StoryStage Stage(StoryBook book, string id)
        {
            int index = book.IndexOf(id);
            Assert.GreaterOrEqual(index, 0, id + " is missing.");
            return book.stages[index];
        }

        [Test]
        public void ShippedFile_HasThePrologueThreeChaptersOfSevenAndThreeEndings()
        {
            StoryBook book = LoadBook();
            Assert.AreEqual(StoryBook.CurrentVersion, book.version);
            Assert.AreEqual(25, book.StageCount);
            Assert.AreEqual(22, book.MainCount);
            Assert.AreEqual(23, book.PlayCount, "one play-through: the prologue, 21 stages and one ending");

            string[] labels = { "서장", "1장", "2장", "3장", "종장" };
            int[] counts = { 1, 7, 7, 7, 3 };
            Assert.AreEqual(labels.Length, book.chapters.Length);
            for (int i = 0; i < labels.Length; i++)
            {
                Assert.AreEqual(labels[i], book.chapters[i].label);
                Assert.AreEqual(counts[i], book.StageIndicesOf(i + 1).Count, labels[i]);
            }
        }

        [Test]
        public void ShippedFile_IdsAreTheScriptsAndInOrder()
        {
            StoryBook book = LoadBook();
            Assert.AreEqual(Ids.Length, book.StageCount);
            var seen = new HashSet<string>();
            for (int i = 0; i < Ids.Length; i++)
            {
                Assert.AreEqual(Ids[i], book.stages[i].id);
                Assert.IsTrue(seen.Add(book.stages[i].id));
                Assert.AreEqual(i, book.IndexOf(Ids[i]));
            }
        }

        [Test]
        public void ShippedFile_KindsAndClearRulesMatchTheScriptsTable()
        {
            StoryBook book = LoadBook();
            for (int i = 0; i < Kinds.Length; i++)
            {
                StoryStage s = book.stages[i];
                Assert.AreEqual(Kinds[i], s.kind, s.id);
                Assert.AreEqual(Kinds[i] == "battle" || Kinds[i] == "boss" ? StoryClearRule.Win : StoryClearRule.Always, s.Clear, s.id);
            }
        }

        [Test]
        public void ShippedFile_BattleStagesHaveAnOpponentAndStoryStagesDoNot()
        {
            foreach (StoryStage s in LoadBook().stages)
            {
                int battleSteps = 0;
                foreach (StoryEntry entry in s.steps)
                {
                    if (entry.Kind == StoryEntryKind.Battle)
                        battleSteps++;
                }

                if (s.HasBattle)
                {
                    Assert.AreEqual(1, battleSteps, s.id);
                    Assert.GreaterOrEqual(s.BattleCount, 1, s.id);
                    foreach (StoryBattle battle in s.battles)
                    {
                        Assert.IsTrue(StageCatalog.IsValidStageIndex(battle.aiStage), s.id);
                        Assert.IsNotEmpty(battle.enemy, s.id);
                    }
                }
                else
                {
                    Assert.AreEqual(0, battleSteps, s.id);
                    Assert.AreEqual(0, s.BattleCount, s.id);
                }
            }
        }

        [Test]
        public void ShippedFile_EveryStageHasOneToThreeCuts_AndEveryLineShowsOneOfThem()
        {
            foreach (StoryStage s in LoadBook().stages)
            {
                Assert.That(s.cuts.Length, Is.InRange(1, 3), s.id);
                var used = new bool[s.cuts.Length];
                foreach (StoryEntry entry in s.steps)
                {
                    if (entry.Kind != StoryEntryKind.Narration && entry.Kind != StoryEntryKind.Line)
                        continue;
                    Assert.That(entry.cut, Is.InRange(0, s.cuts.Length - 1), s.id);
                    used[entry.cut] = true;
                    Assert.IsNotEmpty(entry.text, s.id);
                    if (entry.Kind == StoryEntryKind.Line)
                        Assert.IsNotEmpty(entry.speaker, s.id);
                }
                // Every cut of the script stands behind at least one line.
                for (int c = 0; c < used.Length; c++)
                    Assert.IsTrue(used[c], $"{s.id}: cut {c + 1} ({s.cuts[c]}) is never shown");
            }
        }

        [Test]
        public void ShippedFile_TheFourQuestionsAndTheFinalChoiceAreWhereTheScriptPutsThem()
        {
            StoryBook book = LoadBook();
            var asked = new Dictionary<string, int> { { "1-3", 1 }, { "2-1", 2 }, { "2-7", 3 }, { "3-7", 4 } };
            foreach (StoryStage s in book.stages)
            {
                Assert.AreEqual(asked.TryGetValue(s.id, out int q) ? q : 0, s.question, s.id);
                Assert.AreEqual(s.id == "3-7", s.HasFinalChoice, s.id);
            }
        }

        [Test]
        public void ShippedFile_EachAnswerHasItsEnding()
        {
            StoryBook book = LoadBook();
            Assert.AreEqual("E-1", book.stages[book.EndingIndex(StoryAnswer.Revenge)].id);
            Assert.AreEqual("E-2", book.stages[book.EndingIndex(StoryAnswer.Power)].id);
            Assert.AreEqual("E-3", book.stages[book.EndingIndex(StoryAnswer.Life)].id);
            Assert.AreEqual(-1, book.EndingIndex(StoryAnswer.None));
            foreach (StoryStage s in book.stages)
                Assert.AreEqual(s.id.StartsWith("E-"), s.IsEnding, s.id);
        }

        [Test]
        public void ShippedFile_TheProtagonistsLinesAreMarked()
        {
            StoryBook book = LoadBook();
            foreach (StoryStage s in book.stages)
            {
                foreach (StoryEntry entry in s.steps)
                {
                    if (entry.Kind != StoryEntryKind.Line)
                        continue;
                    bool expected = entry.speaker == "꼬리" || entry.speaker == "로"
                        || (entry.speaker == "???" && string.IsNullOrEmpty(entry.who))
                        || (entry.speaker == "아이" && s.id == "0-0");
                    Assert.AreEqual(expected, entry.hero, $"{s.id}: {entry.speaker}: {entry.text}");
                }
            }
            // "???(노팔)" in 1-2 and "???(묵야)" in 1-7 are shown as "???" and are not the protagonist.
            StoryEntry stranger = Array.Find(Stage(book, "1-2").steps, e => e.who == "노팔");
            Assert.IsNotNull(stranger);
            Assert.AreEqual("???", stranger.speaker);
            Assert.IsFalse(stranger.hero);
        }

        [Test]
        public void Parse_RejectsAnotherVersion() => AssertRejected(b => b.version = 1);

        [Test]
        public void Parse_RejectsEmptyOrBrokenJson()
        {
            Assert.Throws<StoryDataException>(() => StoryBook.Parse(null));
            Assert.Throws<StoryDataException>(() => StoryBook.Parse(""));
            Assert.Throws<StoryDataException>(() => StoryBook.Parse("{ not json"));
        }

        [Test]
        public void Parse_RejectsAnUnknownKind() => AssertRejected(b => Stage(b, "1-7").kind = "cutscene");

        [Test]
        public void Parse_RejectsALossStageThatMustBeWon() => AssertRejected(b => Stage(b, "1-7").clear = "win");

        [Test]
        public void Parse_RejectsAnAiStageOutsideTheCatalog() => AssertRejected(b => Stage(b, "1-1").battles[0].aiStage = 16);

        [Test]
        public void Parse_RejectsAStoryStageWithAnOpponent()
            => AssertRejected(b => Stage(b, "1-2").battles = new[] { new StoryBattle { enemy = "누군가", aiStage = 1 } });

        [Test]
        public void Parse_RejectsABattleStageWithoutABattleStep()
            => AssertRejected(b =>
            {
                StoryStage s = Stage(b, "1-4");
                s.steps = Array.FindAll(s.steps, e => e.kind != "battle");
            });

        [Test]
        public void Parse_RejectsADuplicateId() => AssertRejected(b => Stage(b, "1-2").id = "1-1");

        [Test]
        public void Parse_RejectsALineWithoutSpeaker()
            => AssertRejected(b => Array.Find(Stage(b, "1-1").steps, e => e.kind == "line").speaker = "");

        [Test]
        public void Parse_RejectsALineOnACutTheStageDoesNotHave()
            => AssertRejected(b => Stage(b, "1-2").steps[0].cut = 2);

        [Test]
        public void Parse_RejectsAFourthCut()
            => AssertRejected(b => Stage(b, "1-1").cuts = new[] { "a", "b", "c", "d" });

        [Test]
        public void Parse_RejectsQuestionsOutOfOrder()
            => AssertRejected(b => { Stage(b, "1-3").question = 2; Stage(b, "2-1").question = 1; });

        [Test]
        public void Parse_RejectsAMissingEnding()
            => AssertRejected(b =>
            {
                b.stages = Array.FindAll(b.stages, s => s.id != "E-3");
                StoryChapter last = b.chapters[b.chapters.Length - 1];
                last.nodes = new[] { last.nodes[0], last.nodes[1] };
            });

        [Test]
        public void Parse_RejectsAnAnswersLineBeforeTheQuestion()
            => AssertRejected(b => Stage(b, "1-3").steps[0].branch = "life");
    }
}
