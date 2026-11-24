using Game.Client.Character;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    // Story progress -> appearance (AppearanceRules) and the shipped table asset.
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

        [Test]
        public void ShippedTable_IsValid_AndEveryRowHasANameAndAModel()
        {
            CharacterAppearanceTable table = LoadTable();
            Assert.DoesNotThrow(() => AppearanceRules.Validate(table.Thresholds()));
            for (int i = 0; i < table.Count; i++)
            {
                Assert.IsFalse(string.IsNullOrEmpty(table[i].displayName), $"row {i}");
                Assert.IsNotNull(table[i].prefab, $"row {i}");
                Assert.IsNotNull(table[i].prefab.GetComponent<Animator>(), $"row {i}: the model needs an Animator");
                Assert.AreEqual(1f, table[i].tint.a, 1e-4f, $"row {i}: tint alpha");
            }
        }

        [TestCase(0, "1장 길바닥")]
        [TestCase(4, "1장 길바닥")]
        [TestCase(5, "2장 암살단")]
        [TestCase(9, "2장 암살단")]
        [TestCase(10, "3장 화산")]
        [TestCase(15, "3장 화산")]
        public void ShippedTable_NamesTheAppearanceForStoryProgress(int cleared, string expected)
        {
            CharacterAppearanceTable table = LoadTable();
            Assert.AreEqual(expected, table[table.IndexFor(cleared)].displayName);
        }

        // One model for now: the appearances are told apart by colour only.
        [Test]
        public void ShippedTable_RowsDifferInTint()
        {
            CharacterAppearanceTable table = LoadTable();
            Assert.AreEqual(3, table.Count);
            for (int i = 0; i < table.Count; i++)
            {
                for (int j = i + 1; j < table.Count; j++)
                    Assert.AreNotEqual(table[i].tint, table[j].tint, $"rows {i} and {j}");
            }
        }

        [Test]
        public void Table_HandsItsThresholdsToTheRules()
        {
            var table = ScriptableObject.CreateInstance<CharacterAppearanceTable>();
            try
            {
                Assert.Throws<AppearanceTableException>(() => table.IndexFor(0), "empty table");
                table.SetRows(new[]
                {
                    new CharacterAppearanceTable.Row { fromClearedStages = 0, displayName = "a" },
                    new CharacterAppearanceTable.Row { fromClearedStages = 2, displayName = "b" },
                });
                CollectionAssert.AreEqual(new[] { 0, 2 }, table.Thresholds());
                Assert.AreEqual(0, table.IndexFor(1));
                Assert.AreEqual(1, table.IndexFor(2));
                table.SetRows(new[]
                {
                    new CharacterAppearanceTable.Row { fromClearedStages = 4 },
                    new CharacterAppearanceTable.Row { fromClearedStages = 0 },
                });
                Assert.Throws<AppearanceTableException>(() => table.IndexFor(1), "out of order");
            }
            finally
            {
                Object.DestroyImmediate(table);
            }
        }
    }
}
