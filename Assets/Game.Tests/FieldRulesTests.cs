using System.Collections.Generic;
using Game.Client.Field;
using Game.Client.Story;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    // The walkable map's rules (which zones are open, how a stage's place is shown, when its
    // button shows, where the protagonist starts) and the shipped map data.
    public class FieldRulesTests
    {
        // A small map: a yard (always open) and a lane north of it that opens after stage 1.
        private static FieldMap Small()
        {
            return new FieldMap
            {
                ChapterLabel = "1장",
                Start = new Vector2(0f, 1f),
                Zones = new[]
                {
                    new FieldZone("yard", "마당", 0, new FieldRect(-5f, 5f, 0f, 10f, FieldGround.Earth)),
                    new FieldZone("lane", "골목", 1, new FieldRect(-2f, 2f, 10f, 20f, FieldGround.Earth, 0f, 2f)),
                },
                Gates = new[] { new FieldGate(1, -2f, 10f, 2f, 10f) },
                Targets = new[]
                {
                    new FieldTarget(1, 0f, 6f, FieldActorModel.Ronin, Color.gray),
                    new FieldTarget(2, 0f, 15f, FieldActorModel.Ronin, Color.gray).MovesTo(3f, 3f),
                    new FieldTarget(3, -3f, 3f, FieldActorModel.Ronin, Color.gray),
                },
                Props = new[] { new FieldProp(FieldPropKind.Barrel, 3f, 8f) },
            };
        }

        [Test]
        public void Zones_OpenOnceEnoughStagesAreCleared()
        {
            FieldMap map = Small();
            Assert.IsTrue(FieldRules.IsOpen(map.Zones[0], 0));
            Assert.IsFalse(FieldRules.IsOpen(map.Zones[1], 0));
            Assert.IsTrue(FieldRules.IsOpen(map.Zones[1], 1));
            Assert.IsTrue(FieldRules.IsOpen(map.Zones[1], 3));
            Assert.IsFalse(FieldRules.IsOpen(map.Gates[0], 0));
            Assert.IsTrue(FieldRules.IsOpen(map.Gates[0], 1));
        }

        [Test]
        public void Targets_AreHiddenThenCurrentThenCleared()
        {
            FieldMap map = Small();
            Assert.AreEqual(FieldTargetState.Current, FieldRules.StateOf(map.Targets[0], 0));
            Assert.AreEqual(FieldTargetState.Hidden, FieldRules.StateOf(map.Targets[1], 0));
            Assert.AreEqual(FieldTargetState.Cleared, FieldRules.StateOf(map.Targets[0], 1));
            Assert.AreEqual(FieldTargetState.Current, FieldRules.StateOf(map.Targets[1], 1));
            Assert.AreEqual(FieldTargetState.Hidden, FieldRules.StateOf(map.Targets[2], 1));
            Assert.AreEqual(FieldTargetState.Cleared, FieldRules.StateOf(map.Targets[2], 3));
            // Only the person standing there takes room.
            Assert.IsTrue(FieldRules.Blocks(map.Targets[0], 0));
            Assert.IsFalse(FieldRules.Blocks(map.Targets[0], 1));
            Assert.IsFalse(FieldRules.Blocks(map.Targets[2], 1));
            Assert.IsFalse(FieldRules.AllCleared(map, 2));
            Assert.IsTrue(FieldRules.AllCleared(map, 3));
        }

        [Test]
        public void InReach_IsTheNearestShownTargetWithinReach()
        {
            FieldMap map = Small();
            // Stage 1 is current: within 2.4 m its button shows, beyond it nothing does.
            Assert.AreSame(map.Targets[0], FieldRules.InReach(map, new Vector2(0f, 4f), 0));
            Assert.IsNull(FieldRules.InReach(map, new Vector2(0f, 3.5f), 0));
            // A hidden target never answers, however near.
            Assert.IsNull(FieldRules.InReach(map, new Vector2(0f, 15f), 0));
            Assert.IsNull(FieldRules.InReach(map, new Vector2(-3f, 3f), 1));
            // Cleared ones can be seen again.
            Assert.AreSame(map.Targets[0], FieldRules.InReach(map, new Vector2(0.5f, 6f), 2));
            // Between two shown targets the nearer one answers.
            Assert.AreSame(map.Targets[2], FieldRules.InReach(map, new Vector2(-2f, 4f), 2));
            Assert.AreSame(map.Targets[0], FieldRules.InReach(map, new Vector2(-1f, 5f), 2));
        }

        [Test]
        public void Tap_OnATargetStopsInFrontOfItOnTheSideOneComesFrom()
        {
            FieldMap map = Small();
            Vector2 d = FieldRules.TapDestination(map, new Vector2(0.4f, 6.3f), new Vector2(0f, 1f), 0, out FieldTarget snapped);
            Assert.AreSame(map.Targets[0], snapped);
            Assert.AreEqual(0f, d.x, 1e-4f);
            Assert.AreEqual(6f - FieldTuning.StopDistance, d.y, 1e-4f);
            // Coming from the east, it stops east of the target.
            d = FieldRules.TapDestination(map, new Vector2(0f, 6f), new Vector2(4f, 6f), 0, out snapped);
            Assert.AreEqual(FieldTuning.StopDistance, d.x, 1e-4f);
            Assert.AreEqual(6f, d.y, 1e-4f);
        }

        [Test]
        public void Tap_ElsewhereGoesWhereItPoints()
        {
            FieldMap map = Small();
            var tap = new Vector2(3f, 2f);
            Assert.AreEqual(tap, FieldRules.TapDestination(map, tap, new Vector2(0f, 1f), 0, out FieldTarget snapped));
            Assert.IsNull(snapped);
            // A hidden target is not walked up to.
            tap = new Vector2(0f, 15f);
            Assert.AreEqual(tap, FieldRules.TapDestination(map, tap, new Vector2(0f, 1f), 0, out snapped));
            Assert.IsNull(snapped);
        }

        // A played stage's mark only catches taps right on it, so the ground around it can be walked to.
        [Test]
        public void Tap_NearAClearedMarkGoesWhereItPoints()
        {
            FieldMap map = Small();
            var tap = new Vector2(1.5f, 6f);
            // Stage 1 is the one to play: a tap 1.5 m off walks up to it.
            FieldRules.TapDestination(map, tap, new Vector2(0f, 1f), 0, out FieldTarget snapped);
            Assert.AreSame(map.Targets[0], snapped);
            // Cleared, the same tap is just a place to go ...
            Assert.AreEqual(tap, FieldRules.TapDestination(map, tap, new Vector2(0f, 1f), 1, out snapped));
            Assert.IsNull(snapped);
            // ... and a tap on the mark itself still walks up to it.
            Vector2 d = FieldRules.TapDestination(map, new Vector2(0.3f, 6.2f), new Vector2(0f, 1f), 1, out snapped);
            Assert.AreSame(map.Targets[0], snapped);
            Assert.AreEqual(6f - FieldTuning.StopDistance, d.y, 1e-4f);
        }

        [Test]
        public void Spawn_IsWorkedOutFromProgress()
        {
            FieldMap map = Small();
            Assert.AreEqual(map.Start, FieldRules.Spawn(map, 0));
            // In front of the last cleared stage ...
            Assert.AreEqual(new Vector2(0f, 6f - FieldTuning.StopDistance), FieldRules.Spawn(map, 1));
            // ... or where that stage leaves the protagonist.
            Assert.AreEqual(new Vector2(3f, 3f), FieldRules.Spawn(map, 2));
            Assert.AreEqual(new Vector2(-3f, 3f - FieldTuning.StopDistance), FieldRules.Spawn(map, 3));
            Assert.AreEqual(FieldRules.Spawn(map, 3), FieldRules.Spawn(map, 9));
        }

        [Test]
        public void Height_FollowsTheSlopeOfTheFloor()
        {
            FieldMap map = Small();
            Assert.AreEqual(0f, FieldRules.HeightAt(map, 0f, 5f), 1e-4f);
            Assert.AreEqual(1f, FieldRules.HeightAt(map, 0f, 15f), 1e-4f);
            Assert.AreEqual(2f, FieldRules.HeightAt(map, 1f, 20f), 1e-4f);
            // Off every floor: the nearest floor's height.
            Assert.AreEqual(2f, FieldRules.HeightAt(map, 0f, 25f), 1e-4f);
            Assert.AreEqual(1f, FieldRules.HeightAt(map, 4f, 15f), 1e-4f);
        }

        [Test]
        public void IsFree_NeedsOpenFloorAndRoom()
        {
            FieldMap map = Small();
            Assert.IsTrue(FieldRules.IsFree(map, new Vector2(0f, 1f), 0, 0.4f));
            // The lane is shut with nothing cleared.
            Assert.IsFalse(FieldRules.IsFree(map, new Vector2(0f, 12f), 0, 0.4f));
            Assert.IsTrue(FieldRules.IsFree(map, new Vector2(0f, 12f), 1, 0.4f));
            // Too close to the wall, the barrel, the standing person.
            Assert.IsFalse(FieldRules.IsFree(map, new Vector2(4.8f, 1f), 0, 0.4f));
            Assert.IsFalse(FieldRules.IsFree(map, new Vector2(3.6f, 8f), 0, 0.4f));
            Assert.IsFalse(FieldRules.IsFree(map, new Vector2(0.5f, 6f), 0, 0.4f));
            // A cleared stage leaves its place free.
            Assert.IsTrue(FieldRules.IsFree(map, new Vector2(0.5f, 6f), 1, 0.4f));
            // Crossing from the yard into the open lane is all floor.
            Assert.IsTrue(FieldRules.IsFree(map, new Vector2(0f, 10f), 1, 0.4f));
        }

        [Test]
        public void Shapes_MeasureDistanceToCirclesAndTurnedBoxes()
        {
            FieldShape circle = FieldShape.Circle(1f, 1f, 0.5f, 1f);
            Assert.AreEqual(0.5f, circle.Distance(2f, 1f), 1e-4f);
            Assert.Less(circle.Distance(1.2f, 1f), 0f);

            FieldShape box = FieldShape.Box(0f, 0f, 2f, 0.5f, 0f, 1f);
            Assert.AreEqual(1f, box.Distance(3f, 0f), 1e-4f);
            Assert.AreEqual(0.5f, box.Distance(0f, 1f), 1e-4f);
            Assert.Less(box.Distance(1.9f, 0.4f), 0f);
            // Turned a quarter: long along z now.
            FieldShape turned = FieldShape.Box(0f, 0f, 2f, 0.5f, 90f, 1f);
            Assert.AreEqual(1f, turned.Distance(0f, 3f), 1e-4f);
            Assert.AreEqual(0.5f, turned.Distance(1f, 0f), 1e-4f);
        }

        [Test]
        public void Problems_AreFoundInBrokenMaps()
        {
            Assert.IsEmpty(FieldRules.Problems(Small(), 3));

            // A stage without a place.
            Assert.IsNotEmpty(FieldRules.Problems(Small(), 4));

            // A target in a zone that is still shut when its turn comes.
            FieldMap map = Small();
            map.Targets[0] = new FieldTarget(1, 0f, 15f, FieldActorModel.Ronin, Color.gray);
            Assert.IsNotEmpty(FieldRules.Problems(map, 3));

            // A target inside a prop.
            map = Small();
            map.Props = new[] { new FieldProp(FieldPropKind.Barrel, 0.2f, 6f) };
            Assert.IsNotEmpty(FieldRules.Problems(map, 3));

            // A zone nothing leads to.
            map = Small();
            map.Zones = new[] { map.Zones[0], new FieldZone("lane", "골목", 1, new FieldRect(-2f, 2f, 11f, 20f, FieldGround.Earth)) };
            Assert.IsNotEmpty(FieldRules.Problems(map, 3));

            // Two targets whose buttons would fight.
            map = Small();
            map.Targets[2] = new FieldTarget(3, 1f, 6f, FieldActorModel.Ronin, Color.gray);
            Assert.IsNotEmpty(FieldRules.Problems(map, 3));
        }

        // --- the shipped maps against the story ---

        [Test]
        public void EveryMap_IsSoundAndMatchesItsChapter()
        {
            StoryBook book = StoryDataTests.LoadBook();
            Assert.IsNotEmpty(FieldMaps.All);
            foreach (FieldMap map in FieldMaps.All)
            {
                int ch = FieldRules.ChapterOf(book, map);
                Assert.Greater(ch, 0, $"The story has no chapter \"{map.ChapterLabel}\".");
                int stages = book.StageIndicesOf(ch).Count;
                List<string> problems = FieldRules.Problems(map, stages);
                Assert.IsEmpty(problems, string.Join("\n", problems));
                Assert.AreSame(map, FieldMaps.ForChapter(map.ChapterLabel));
            }
            Assert.IsNotNull(FieldMaps.ForChapter("3장"));
            Assert.IsNull(FieldMaps.ForChapter("종장"));
            Assert.IsNull(FieldMaps.ForChapter("서장"));
        }

        [Test]
        public void Chapter1_OpensItsZonesAsTheBriefSays()
        {
            FieldMap map = FieldMaps.ForChapter("1장");
            Assert.AreEqual(7, map.StageCount);
            FieldZone Zone(string id) { foreach (FieldZone z in map.Zones) { if (z.Id == id) return z; } return null; }
            // A from the start, B after 1-1, C after 1-2, the bridge after 1-5.
            Assert.AreEqual(0, Zone("A").OpenAfter);
            Assert.AreEqual(1, Zone("B").OpenAfter);
            Assert.AreEqual(2, Zone("C").OpenAfter);
            Assert.AreEqual(5, Zone("D").OpenAfter);
            // Where each stage waits.
            string ZoneOf(int stage) { Vector2 p = map.TargetOf(stage).Position; foreach (FieldZone z in map.Zones) { if (z.Contains(p.x, p.y)) return z.Id; } return null; }
            Assert.AreEqual("A", ZoneOf(1));
            Assert.AreEqual("B", ZoneOf(2));
            Assert.AreEqual("C", ZoneOf(3));
            Assert.AreEqual("A", ZoneOf(4));
            Assert.AreEqual("A", ZoneOf(5));
            Assert.AreEqual("D", ZoneOf(6));
            Assert.AreEqual("D", ZoneOf(7));
            // 1-2 starts in the street and leaves the protagonist in the lane behind the inn.
            Vector2 left = FieldRules.LeftAt(map.TargetOf(2));
            Assert.IsTrue(Zone("C").Contains(left.x, left.y));
            Assert.AreEqual(left, FieldRules.Spawn(map, 2));
            // Only the bridge is raised, and nothing walkable lies under it.
            Assert.AreEqual(FieldMaps.BridgeHeight, FieldRules.HeightAt(map, 0f, 25f), 1e-4f);
            Assert.AreEqual(0f, FieldRules.HeightAt(map, 8f, 15f), 1e-4f);
            foreach (FieldZone zone in map.Zones)
            {
                foreach (FieldRect r in zone.Rects)
                {
                    foreach (FieldZone other in map.Zones)
                    {
                        foreach (FieldRect o in other.Rects)
                        {
                            if (r == o)
                                continue;
                            bool overlap = Mathf.Min(r.XMax, o.XMax) - Mathf.Max(r.XMin, o.XMin) > 0.01f
                                && Mathf.Min(r.ZMax, o.ZMax) - Mathf.Max(r.ZMin, o.ZMin) > 0.01f;
                            Assert.IsFalse(overlap, $"Floors of {zone.Id} and {other.Id} lie over each other.");
                        }
                    }
                }
            }
        }

        [Test]
        public void Chapter1_ClearedCountFollowsTheStorySave()
        {
            StoryBook book = StoryDataTests.LoadBook();
            FieldMap map = FieldMaps.ForChapter("1장");
            int ch = FieldRules.ChapterOf(book, map);
            int first = book.IndexOf("1-1");
            Assert.AreEqual(0, FieldRules.ClearedInChapter(book, new StoryProgress(0), ch));
            Assert.AreEqual(0, FieldRules.ClearedInChapter(book, new StoryProgress(first), ch));
            Assert.AreEqual(3, FieldRules.ClearedInChapter(book, new StoryProgress(first + 3), ch));
            Assert.AreEqual(7, FieldRules.ClearedInChapter(book, new StoryProgress(first + 7), ch));
            Assert.AreEqual(7, FieldRules.ClearedInChapter(book, new StoryProgress(first + 12), ch));
        }

        // Nothing tall stands close south of a place one walks, except the inn in front of its own yard.
        [Test]
        public void Chapter1_KeepsTheSouthSideOfTheWaysLow()
        {
            FieldMap map = FieldMaps.ForChapter("1장");
            int hiding = 0;
            foreach (FieldBuilding b in map.Buildings)
            {
                bool hides = false;
                foreach (FieldZone zone in map.Zones)
                {
                    foreach (FieldRect r in zone.Rects)
                    {
                        bool besideInX = Mathf.Min(r.XMax, b.X + b.W * 0.5f) - Mathf.Max(r.XMin, b.X - b.W * 0.5f) > 0.5f;
                        float gap = r.ZMin - (b.Z + b.D * 0.5f);
                        hides |= besideInX && gap >= -0.01f && gap < 2f;
                    }
                }
                if (hides)
                {
                    hiding++;
                    Assert.AreEqual(FieldBuildingKind.Inn, b.Kind, "Only the inn may stand south of a way.");
                }
            }
            Assert.AreEqual(1, hiding);
        }
    }
}
