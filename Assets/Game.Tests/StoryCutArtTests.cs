using System.Collections.Generic;
using Game.Client.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    // How a cut finds its illustration (StoryCutArt, StoryArtCatalog), how the picture sits in the
    // cut screen's square, and the common finish laid over it (CutFinish).
    public class StoryCutArtTests
    {
        private const string CatalogPath = "Assets/Game.Client/Story/Data/StoryArtCatalog.asset";

        [Test]
        public void Key_IsStageIdAndCutNumberFromOne()
        {
            Assert.AreEqual("0-0/1", StoryCutArt.Key("0-0", 0));
            Assert.AreEqual("1-2/2", StoryCutArt.Key("1-2", 1));
            Assert.AreEqual("E-3/3", StoryCutArt.Key("E-3", 2));
        }

        [Test]
        public void TryParseKey_ReadsBackWhatKeyMade()
        {
            foreach (string id in StoryDataTests.Ids)
            {
                for (int cut = 0; cut < 3; cut++)
                {
                    Assert.IsTrue(StoryCutArt.TryParseKey(StoryCutArt.Key(id, cut), out string stageId, out int cutIndex));
                    Assert.AreEqual(id, stageId);
                    Assert.AreEqual(cut, cutIndex);
                }
            }
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Cut_1-1a_B1")]
        [TestCase("0-0")]
        [TestCase("0-0/")]
        [TestCase("/1")]
        [TestCase("0-0/0")]
        [TestCase("0-0/x")]
        public void TryParseKey_RejectsOtherKeys(string key)
        {
            Assert.IsFalse(StoryCutArt.TryParseKey(key, out _, out _));
        }

        [Test]
        public void CoverUv_SameShape_ShowsTheWholeTexture()
        {
            AssertRect(new Rect(0f, 0f, 1f, 1f), StoryCutArt.CoverUv(1024f, 1024f, 1080f, 1080f));
            AssertRect(new Rect(0f, 0f, 1f, 1f), StoryCutArt.CoverUv(1024f, 576f, 1920f, 1080f));
        }

        [Test]
        public void CoverUv_WideTextureInSquare_CutsBothSidesEvenly()
        {
            Rect uv = StoryCutArt.CoverUv(1024f, 576f, 1080f, 1080f);
            AssertRect(new Rect((1f - 0.5625f) * 0.5f, 0f, 0.5625f, 1f), uv);
            // What is shown has the box's shape: nothing is stretched.
            Assert.AreEqual(1f, uv.width * 1024f / (uv.height * 576f), 1e-4f);
        }

        [Test]
        public void CoverUv_TallTextureInSquare_CutsTopAndBottomEvenly()
        {
            Rect uv = StoryCutArt.CoverUv(576f, 1024f, 1080f, 1080f);
            AssertRect(new Rect(0f, (1f - 0.5625f) * 0.5f, 1f, 0.5625f), uv);
            Assert.AreEqual(1f, uv.width * 576f / (uv.height * 1024f), 1e-4f);
        }

        [Test]
        public void CoverUv_NoSize_ShowsTheWholeTexture()
        {
            AssertRect(new Rect(0f, 0f, 1f, 1f), StoryCutArt.CoverUv(0f, 1024f, 1080f, 1080f));
            AssertRect(new Rect(0f, 0f, 1f, 1f), StoryCutArt.CoverUv(1024f, 1024f, 0f, 0f));
        }

        // The shipped catalog: every key of the cut form names a cut the story has, once, with a
        // picture, and never the cut that is a black frame.
        [Test]
        public void Catalog_CutKeysNameRealCuts()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<StoryArtCatalog>(CatalogPath);
            Assert.IsNotNull(catalog, CatalogPath + " is missing.");
            StoryBook book = StoryBook.Parse(StoryDataTests.LoadJson());

            var seen = new List<string>();
            foreach (StoryArtCatalog.Entry entry in catalog.Entries)
            {
                Assert.IsFalse(seen.Contains(entry.key), $"Key \"{entry.key}\" is listed twice.");
                seen.Add(entry.key);
                Assert.IsNotNull(entry.image, $"Key \"{entry.key}\" has no picture.");
                if (!StoryCutArt.TryParseKey(entry.key, out string stageId, out int cutIndex))
                    continue;

                StoryStage stage = null;
                foreach (StoryStage s in book.stages)
                {
                    if (s.id == stageId)
                        stage = s;
                }
                Assert.IsNotNull(stage, $"Key \"{entry.key}\": the story has no stage {stageId}.");
                Assert.Less(cutIndex, stage.cuts.Length, $"Key \"{entry.key}\": stage {stageId} has {stage.cuts.Length} cuts.");
                Assert.AreNotEqual("암전", stage.cuts[cutIndex], $"Key \"{entry.key}\" is a black frame, not a picture.");
                Assert.AreSame(entry.image, catalog.FindCut(stageId, cutIndex));
            }
        }

        [Test]
        public void Catalog_FindCut_UnknownCutIsNull()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<StoryArtCatalog>(CatalogPath);
            Assert.IsNull(catalog.FindCut("9-9", 0));
            Assert.IsNull(catalog.FindCut("E-2", 0));
            Assert.IsNull(catalog.Find(null));
        }

        [Test]
        public void Finish_IsTheSameEveryTime_AndTiles()
        {
            for (int y = 0; y < CutFinish.Size; y += 37)
            {
                for (int x = 0; x < CutFinish.Size; x += 41)
                {
                    Color32 a = CutFinish.Sample(x, y);
                    Assert.AreEqual(a, CutFinish.Sample(x, y));
                    Assert.AreEqual(a, CutFinish.Sample(x + CutFinish.Size, y - CutFinish.Size));
                }
            }
        }

        // A weak layer: paper-coloured almost everywhere, never heavy, with only a few flecks.
        [Test]
        public void Finish_IsAWeakPaperWashWithFewFlecks()
        {
            int flecks = 0;
            int count = 0;
            double alphaSum = 0;
            byte strongest = 0;
            for (int y = 0; y < CutFinish.Size; y += 3)
            {
                for (int x = 0; x < CutFinish.Size; x += 3)
                {
                    Color32 c = CutFinish.Sample(x, y);
                    count++;
                    alphaSum += c.a / 255.0;
                    bool paper = c.r == CutFinish.Paper.r && c.g == CutFinish.Paper.g && c.b == CutFinish.Paper.b;
                    bool fleck = c.r == CutFinish.Fleck.r && c.g == CutFinish.Fleck.g && c.b == CutFinish.Fleck.b;
                    Assert.IsTrue(paper || fleck, $"Unexpected colour at {x},{y}.");
                    if (fleck)
                    {
                        flecks++;
                        Assert.AreEqual(CutFinish.FleckAlpha, c.a / 255f, 0.005f);
                    }
                    else if (c.a > strongest)
                    {
                        strongest = c.a;
                    }
                }
            }
            double mean = alphaSum / count;
            Assert.That(mean, Is.InRange(0.07, 0.16), "mean alpha");
            Assert.LessOrEqual(strongest / 255f, CutFinish.MaxAlpha + 0.005f);
            Assert.Greater(flecks, 0);
            Assert.Less(flecks / (double)count, 0.005);
        }

        [Test]
        public void Finish_TextureMatchesThePattern()
        {
            Texture2D texture = CutFinish.Texture;
            Assert.AreEqual(CutFinish.Size, texture.width);
            Assert.AreEqual(CutFinish.Size, texture.height);
            Assert.AreEqual(TextureWrapMode.Repeat, texture.wrapMode);
            Assert.AreSame(texture, CutFinish.Texture);
        }

        private static void AssertRect(Rect expected, Rect actual)
        {
            Assert.AreEqual(expected.x, actual.x, 1e-4f, "x");
            Assert.AreEqual(expected.y, actual.y, 1e-4f, "y");
            Assert.AreEqual(expected.width, actual.width, 1e-4f, "width");
            Assert.AreEqual(expected.height, actual.height, 1e-4f, "height");
        }
    }
}
