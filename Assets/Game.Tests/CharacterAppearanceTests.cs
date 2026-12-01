using Game.Client.Character;
using Game.Client.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    // Story progress -> appearance (AppearanceRules), where the story puts each chapter's first
    // stage, and the shipped table asset.
    public class CharacterAppearanceTests
    {
        private const string TablePath = "Assets/Game.Client/Character/Data/CharacterAppearances.asset";

        private static readonly int[] Shipped = { 0, 5, 10 };

        [TestCase(0, 0)]
        [TestCase(4, 0)]
        [TestCase(5, 1)]
        [TestCase(9, 1)]
        [TestCase(10, 2)]
        [TestCase(15, 2)]
        public void IndexFor_PicksTheLastRowWhoseThresholdIsReached(int cleared, int expected)
            => Assert.AreEqual(expected, AppearanceRules.IndexFor(Shipped, cleared));

        [Test]
        public void IndexFor_NegativeProgressIsTheFirstRow()
            => Assert.AreEqual(0, AppearanceRules.IndexFor(Shipped, -3));

        [Test]
        public void IndexFor_ProgressFarPastTheLastRowKeepsTheLastRow()
            => Assert.AreEqual(2, AppearanceRules.IndexFor(Shipped, 1000));

        [Test]
        public void IndexFor_ASingleRowCoversEverything()
        {
            Assert.AreEqual(0, AppearanceRules.IndexFor(new[] { 0 }, 0));
            Assert.AreEqual(0, AppearanceRules.IndexFor(new[] { 0 }, 15));
        }

        // A row can be added at any stage, not only at chapter boundaries.
        [Test]
        public void IndexFor_RowsCanBeAddedPerStage()
        {
            int[] table = { 0, 3, 5, 7, 10 };
            Assert.AreEqual(0, AppearanceRules.IndexFor(table, 2));
            Assert.AreEqual(1, AppearanceRules.IndexFor(table, 3));
            Assert.AreEqual(1, AppearanceRules.IndexFor(table, 4));
            Assert.AreEqual(3, AppearanceRules.IndexFor(table, 9));
            Assert.AreEqual(4, AppearanceRules.IndexFor(table, 10));
        }

        [Test]
        public void EmptyOrMissingTable_IsRejected()
        {
            Assert.Throws<AppearanceTableException>(() => AppearanceRules.Validate(new int[0]));
            Assert.Throws<AppearanceTableException>(() => AppearanceRules.Validate(null));
            Assert.Throws<AppearanceTableException>(() => AppearanceRules.IndexFor(new int[0], 0));
            Assert.Throws<AppearanceTableException>(() => AppearanceRules.IndexFor(null, 0));
        }

        [Test]
        public void TableOutOfOrder_IsRejected()
        {
            Assert.Throws<AppearanceTableException>(() => AppearanceRules.Validate(new[] { 0, 10, 5 }));
            Assert.Throws<AppearanceTableException>(() => AppearanceRules.IndexFor(new[] { 0, 10, 5 }, 7));
        }

        [Test]
        public void RepeatedThreshold_IsRejected()
            => Assert.Throws<AppearanceTableException>(() => AppearanceRules.Validate(new[] { 0, 5, 5 }));

        // Progress 0 must have an appearance.
        [Test]
        public void TableThatDoesNotStartAtZero_IsRejected()
        {
            Assert.Throws<AppearanceTableException>(() => AppearanceRules.Validate(new[] { 1, 5 }));
            Assert.Throws<AppearanceTableException>(() => AppearanceRules.Validate(new[] { -1, 5 }));
        }

        [Test]
        public void ValidTable_IsAccepted()
            => Assert.DoesNotThrow(() => AppearanceRules.Validate(Shipped));

        // ---- The shipped table ----

        private static CharacterAppearanceTable LoadTable()
        {
            var table = AssetDatabase.LoadAssetAtPath<CharacterAppearanceTable>(TablePath);
            Assert.IsNotNull(table, TablePath + " is missing.");
            return table;
        }

        // ---- Thresholds from the story ----

        // A story of chapters with the given labels and stage counts, in order.
        private static StoryBook Story(params (string label, int stages)[] chapters)
        {
            var book = new StoryBook { chapters = new StoryChapter[chapters.Length] };
            var stages = new System.Collections.Generic.List<StoryStage>();
            for (int c = 0; c < chapters.Length; c++)
            {
                book.chapters[c] = new StoryChapter { ch = c + 1, label = chapters[c].label };
                for (int n = 1; n <= chapters[c].stages; n++)
                    stages.Add(new StoryStage { ch = c + 1, n = n });
            }
            book.stages = stages.ToArray();
            return book;
        }

        [Test]
        public void ThresholdOfChapter_IsWhereItsFirstStageStands()
        {
            StoryBook book = Story(("서장", 1), ("1장", 7), ("2장", 7), ("3장", 7), ("종장", 3));
            Assert.AreEqual(0, AppearanceRules.ThresholdOfChapter(book, "서장"));
            Assert.AreEqual(1, AppearanceRules.ThresholdOfChapter(book, "1장"));
            Assert.AreEqual(8, AppearanceRules.ThresholdOfChapter(book, "2장"));
            Assert.AreEqual(15, AppearanceRules.ThresholdOfChapter(book, "3장"));
            Assert.AreEqual(22, AppearanceRules.ThresholdOfChapter(book, "종장"));
        }

        [Test]
        public void ThresholdOfChapter_AnEmptyLabelIsTheVeryStart()
        {
            Assert.AreEqual(0, AppearanceRules.ThresholdOfChapter(Story(("서장", 1), ("1장", 2)), ""));
            Assert.AreEqual(0, AppearanceRules.ThresholdOfChapter(Story(("서장", 1), ("1장", 2)), null));
        }

        // The point of reading the story: the thresholds move with the number of stages.
        [Test]
        public void Thresholds_FollowTheStoryWhenItsStagesChange()
        {
            var labels = new[] { "", "2장", "3장" };
            CollectionAssert.AreEqual(new[] { 0, 8, 15 }, AppearanceRules.Thresholds(Story(("서장", 1), ("1장", 7), ("2장", 7), ("3장", 7)), labels));
            CollectionAssert.AreEqual(new[] { 0, 6, 11 }, AppearanceRules.Thresholds(Story(("서장", 1), ("1장", 5), ("2장", 5), ("3장", 5)), labels));
            CollectionAssert.AreEqual(new[] { 0, 9, 13 }, AppearanceRules.Thresholds(Story(("1장", 9), ("2장", 4), ("3장", 2)), labels));
        }

        [Test]
        public void AChapterTheStoryDoesNotHave_IsRejected()
        {
            StoryBook book = Story(("서장", 1), ("1장", 7));
            Assert.Throws<AppearanceTableException>(() => AppearanceRules.ThresholdOfChapter(book, "2장"));
            Assert.Throws<AppearanceTableException>(() => AppearanceRules.ThresholdOfChapter(null, "1장"));
            Assert.Throws<AppearanceTableException>(() => AppearanceRules.Thresholds(book, null));
            // A chapter that is listed but has no stage cannot place an appearance either.
            book.chapters = new[] { book.chapters[0], book.chapters[1], new StoryChapter { ch = 3, label = "2장" } };
            Assert.Throws<AppearanceTableException>(() => AppearanceRules.ThresholdOfChapter(book, "2장"));
        }

        // ---- The shipped table against the shipped story ----

        // Progress with everything before this stage cleared: the stage is the one to play.
        private static int Before(StoryBook book, string stageId)
        {
            int index = book.IndexOf(stageId);
            Assert.GreaterOrEqual(index, 0, stageId);
            return index;
        }

        [Test]
        public void ShippedTable_IsValid_AndEveryRowHasANameAndAModel()
        {
            CharacterAppearanceTable table = LoadTable();
            Assert.DoesNotThrow(() => AppearanceRules.Validate(table.Thresholds(StoryDataTests.LoadBook())));
            for (int i = 0; i < table.Count; i++)
            {
                Assert.IsFalse(string.IsNullOrEmpty(table[i].displayName), $"row {i}");
                Assert.IsNotNull(table[i].prefab, $"row {i}");
                Assert.IsNotNull(table[i].prefab.GetComponent<Animator>(), $"row {i}: the model needs an Animator");
                Assert.AreEqual(1f, table[i].tint.a, 1e-4f, $"row {i}: tint alpha");
            }
        }

        [Test]
        public void ShippedTable_ChangesAppearanceWhereChaptersTwoAndThreeBegin()
        {
            StoryBook book = StoryDataTests.LoadBook();
            CollectionAssert.AreEqual(new[] { 0, book.IndexOf("2-1"), book.IndexOf("3-1") }, LoadTable().Thresholds(book));
        }

        // The stage named is the one to play next (everything before it is cleared).
        [TestCase("0-0", "1장 길바닥")] // a fresh save
        [TestCase("1-1", "1장 길바닥")] // only the prologue cleared
        [TestCase("1-4", "1장 길바닥")]
        [TestCase("1-7", "1장 길바닥")] // chapter 1's last stage still to play
        [TestCase("2-1", "2장 암살단")] // right after clearing 1-7
        [TestCase("2-5", "2장 암살단")]
        [TestCase("2-7", "2장 암살단")]
        [TestCase("3-1", "3장 화산")]   // right after clearing 2-7
        [TestCase("3-7", "3장 화산")]
        public void ShippedTable_NamesTheAppearanceForTheStageToPlay(string nextStage, string expected)
        {
            StoryBook book = StoryDataTests.LoadBook();
            CharacterAppearanceTable table = LoadTable();
            Assert.AreEqual(expected, table[table.IndexFor(book, Before(book, nextStage))].displayName);
        }

        [Test]
        public void ShippedTable_KeepsTheLastAppearanceOnceTheMainLineIsCleared()
        {
            StoryBook book = StoryDataTests.LoadBook();
            CharacterAppearanceTable table = LoadTable();
            Assert.AreEqual("3장 화산", table[table.IndexFor(book, book.MainCount)].displayName);
            Assert.AreEqual("1장 길바닥", table[table.IndexFor(book, -1)].displayName);
        }

        // The appearances must look different: by model (the textured player model has one
        // recoloured variant per chapter) or by tint.
        [Test]
        public void ShippedTable_RowsDifferInModelOrTint()
        {
            CharacterAppearanceTable table = LoadTable();
            Assert.AreEqual(3, table.Count);
            for (int i = 0; i < table.Count; i++)
            {
                for (int j = i + 1; j < table.Count; j++)
                    Assert.IsTrue(table[i].prefab != table[j].prefab || table[i].tint != table[j].tint, $"rows {i} and {j}");
            }
        }

        // One body for every chapter (the looks are texture variants of the same mesh), and
        // chapter 1 shows the texture as it is: no tint on top of it.
        [Test]
        public void ShippedTable_AllRowsShareOneMesh_AndChapterOneIsUntinted()
        {
            CharacterAppearanceTable table = LoadTable();
            Mesh first = table[0].prefab.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh;
            Assert.IsNotNull(first);
            for (int i = 1; i < table.Count; i++)
                Assert.AreSame(first, table[i].prefab.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh, $"row {i}");
            Assert.AreEqual(Color.white, table[0].tint);
        }

        [Test]
        public void Table_HandsItsThresholdsToTheRules()
        {
            var table = ScriptableObject.CreateInstance<CharacterAppearanceTable>();
            try
            {
                StoryBook book = Story(("서장", 1), ("1장", 1), ("2장", 3));
                Assert.Throws<AppearanceTableException>(() => table.IndexFor(book, 0), "empty table");
                table.SetRows(new[]
                {
                    new CharacterAppearanceTable.Row { fromChapter = "", displayName = "a" },
                    new CharacterAppearanceTable.Row { fromChapter = "2장", displayName = "b" },
                });
                CollectionAssert.AreEqual(new[] { 0, 2 }, table.Thresholds(book));
                Assert.AreEqual(0, table.IndexFor(book, 1));
                Assert.AreEqual(1, table.IndexFor(book, 2));
                table.SetRows(new[]
                {
                    new CharacterAppearanceTable.Row { fromChapter = "2장" },
                    new CharacterAppearanceTable.Row { fromChapter = "" },
                });
                Assert.Throws<AppearanceTableException>(() => table.IndexFor(book, 1), "out of story order");
                table.SetRows(new[]
                {
                    new CharacterAppearanceTable.Row { fromChapter = "" },
                    new CharacterAppearanceTable.Row { fromChapter = "4장" },
                });
                Assert.Throws<AppearanceTableException>(() => table.IndexFor(book, 1), "a chapter the story lacks");
            }
            finally
            {
                Object.DestroyImmediate(table);
            }
        }
    }
}
