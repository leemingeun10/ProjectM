using Game.Client.Field;
using Game.Client.Story;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    // Changing chapter on the walkable map (1-7 cleared, "2장으로" pressed) built the 2장 map
    // while the 1장 map was showing, and left it hidden with no camera drawing the screen; and
    // putting the map away after Play mode had destroyed its camera threw. FieldPresenter is
    // where both are now handled. Also: every save, including ones made before a chapter had its
    // map, opens that chapter's map on free floor.
    public class FieldPresenterTests
    {
        private FieldWorld first, second;
        private FieldCameraRig firstRig, secondRig;

        [SetUp]
        public void SetUp()
        {
            Shader lit = Shader.Find("Game/FieldLit"), glow = Shader.Find("Game/FieldGlow");
            first = new FieldWorld(FieldMaps.ForChapter("1장"), lit, glow);
            firstRig = new FieldCameraRig(first.Transform);
            second = new FieldWorld(FieldMaps.ForChapter("2장"), lit, glow);
            secondRig = new FieldCameraRig(second.Transform);
            // As StoryFieldController builds them: off until shown.
            first.SetActive(false);
            second.SetActive(false);
        }

        [TearDown]
        public void TearDown()
        {
            first?.Dispose();
            second?.Dispose();
        }

        [Test]
        public void Showing_PutsTheMapAndItsCameraOnScreen_AndHidingTakesThemOff()
        {
            var presenter = new FieldPresenter();
            Assert.IsTrue(presenter.Apply(true, first, firstRig.Camera));
            Assert.IsTrue(presenter.Shown);
            Assert.IsTrue(first.Root.activeSelf);
            Assert.IsTrue(firstRig.Camera.enabled);
            // Nothing to do the next frame.
            Assert.IsFalse(presenter.Apply(true, first, firstRig.Camera));

            Assert.IsTrue(presenter.Apply(false, first, firstRig.Camera));
            Assert.IsFalse(first.Root.activeSelf);
            Assert.IsFalse(firstRig.Camera.enabled);
            Assert.IsFalse(presenter.Apply(false, first, firstRig.Camera));
        }

        // The reported freeze: the 2장 map replaced the 1장 map while it was on screen.
        [Test]
        public void AMapBuiltWhileAnotherShows_TakesItsPlaceOnScreen()
        {
            var presenter = new FieldPresenter();
            presenter.Apply(true, first, firstRig.Camera);

            // Not a hand-over of the screen (the map stays on screen), but the new map shows.
            Assert.IsFalse(presenter.Apply(true, second, secondRig.Camera));
            Assert.IsTrue(presenter.Shown);
            Assert.IsTrue(second.Root.activeSelf, "The new chapter's map stayed hidden.");
            Assert.IsTrue(secondRig.Camera.enabled, "No camera draws the new chapter's map.");
            Assert.IsFalse(first.Root.activeSelf);
            Assert.IsFalse(firstRig.Camera.enabled);
        }

        // "3장으로" after 2-7: the 3장 map takes the 2장 map's place, the old one already destroyed.
        [Test]
        public void Chapter2ToChapter3_TheNewMapShows()
        {
            var presenter = new FieldPresenter();
            presenter.Apply(true, second, secondRig.Camera);
            var third = new FieldWorld(FieldMaps.ForChapter("3장"), Shader.Find("Game/FieldLit"), Shader.Find("Game/FieldGlow"));
            var thirdRig = new FieldCameraRig(third.Transform);
            third.SetActive(false);
            try
            {
                second.Dispose();
                second = null;
                Assert.IsFalse(presenter.Apply(true, third, thirdRig.Camera));
                Assert.IsTrue(presenter.Shown);
                Assert.IsTrue(third.Root.activeSelf, "The 3장 map stayed hidden.");
                Assert.IsTrue(thirdRig.Camera.enabled, "No camera draws the 3장 map.");
            }
            finally
            {
                third.Dispose();
            }
        }

        // The old map is usually already destroyed when the new one is shown.
        [Test]
        public void AMapBuiltAfterTheShownOneWasDestroyed_StillShows()
        {
            var presenter = new FieldPresenter();
            presenter.Apply(true, first, firstRig.Camera);
            Object.DestroyImmediate(first.Root);
            Assert.DoesNotThrow(() => presenter.Apply(true, second, secondRig.Camera));
            Assert.IsTrue(second.Root.activeSelf);
            Assert.IsTrue(secondRig.Camera.enabled);
        }

        // The error on leaving Play mode: the camera went before the controller's OnDisable.
        [Test]
        public void HidingAMapWhoseCameraIsDestroyed_DoesNotThrow()
        {
            var presenter = new FieldPresenter();
            presenter.Apply(true, first, firstRig.Camera);
            Object.DestroyImmediate(firstRig.Camera.gameObject);
            Assert.DoesNotThrow(() => presenter.Apply(false, first, firstRig.Camera));
            Assert.IsFalse(presenter.Shown);
            Object.DestroyImmediate(first.Root);
            Assert.DoesNotThrow(() => presenter.Apply(false, first, firstRig.Camera));
            Assert.DoesNotThrow(() => presenter.Apply(true, first, firstRig.Camera));
        }

        // Saves made before 2장 and 3장 had maps (a chapter finished or half played on the node
        // map) open that chapter's map, and every save opens its chapter's map on free floor.
        [Test]
        public void EverySave_OpensItsChaptersMapOnFreeFloor()
        {
            StoryBook book = StoryDataTests.LoadBook();
            int walkable = 0;
            for (int cleared = 1; cleared < book.MainCount; cleared++)
            {
                var progress = new StoryProgress(cleared);
                int ch = StoryProgressRules.CurrentChapter(book, progress);
                FieldMap map = FieldMaps.ForChapter(book.Chapter(ch).label);
                string next = cleared < book.MainCount ? book.stages[cleared].id : "end";
                if (next.StartsWith("2-") || next.StartsWith("3-"))
                    Assert.IsNotNull(map, $"Save with {next} to play has no map.");
                if (map == null)
                    continue;
                walkable++;
                int inChapter = FieldRules.ClearedInChapter(book, progress, ch);
                Vector2 spawn = FieldRules.Spawn(map, inChapter);
                Assert.IsTrue(FieldRules.IsFree(map, spawn, inChapter, FieldTuning.BodyRadius), $"Save with {next} to play starts at {spawn}, not on free floor.");
                FieldTarget target = map.TargetOf(inChapter + 1);
                Assert.IsNotNull(target, $"Save with {next} to play has no place for it.");
                Assert.AreEqual(next, book.stages[book.StageIndicesOf(ch)[target.Stage - 1]].id);
            }
            Assert.AreEqual(21, walkable);
        }
    }
}
