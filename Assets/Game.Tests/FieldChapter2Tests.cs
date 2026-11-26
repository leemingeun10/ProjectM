using System.Collections.Generic;
using Game.Client.Field;
using Game.Client.Story;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    // The 2장 (야곡) map: where each stage waits, the jail kept apart from the valley floor and
    // reached through its door, and that every stage and a set of places behind props can be
    // walked to on the navigation mesh baked from the map.
    public class FieldChapter2Tests
    {
        private const float Frame = 1f / 60f;
        private static readonly Matrix4x4 TestOrigin = Matrix4x4.Translate(new Vector3(-3000f, 0f, 3000f));
        private FieldNavigation nav;

        [TearDown]
        public void TearDown()
        {
            nav?.Dispose();
            nav = null;
        }

        private static FieldMap Map() => FieldMaps.ForChapter("2장");

        private FieldMap Bake(int cleared)
        {
            FieldMap map = Map();
            nav?.Dispose();
            nav = new FieldNavigation(map, TestOrigin);
            nav.Build(cleared);
            return map;
        }

        private static FieldZone Zone(FieldMap map, string id)
        {
            foreach (FieldZone z in map.Zones)
            {
                if (z.Id == id)
                    return z;
            }
            return null;
        }

        private static string ZoneOf(FieldMap map, Vector2 p)
        {
            foreach (FieldZone z in map.Zones)
            {
                if (z.Contains(p.x, p.y))
                    return z.Id;
            }
            return null;
        }

        // --- data ---

        [Test]
        public void Chapter2_IsSoundAndMatchesTheStory()
        {
            StoryBook book = StoryDataTests.LoadBook();
            FieldMap map = Map();
            Assert.IsNotNull(map);
            int ch = FieldRules.ChapterOf(book, map);
            Assert.AreEqual("2장", book.Chapter(ch).label);
            List<string> problems = FieldRules.Problems(map, book.StageIndicesOf(ch).Count);
            Assert.IsEmpty(problems, string.Join("\n", problems));
            Assert.AreEqual(7, map.StageCount);
            Assert.AreEqual(FieldSetting.Valley, map.Setting);
        }

        // 2-1 at the mouth, 2-3 in the barracks yard, 2-4 in the jail, the rest in the training yard.
        [TestCase(1, "A")]
        [TestCase(2, "C")]
        [TestCase(3, "B")]
        [TestCase(4, "D")]
        [TestCase(5, "C")]
        [TestCase(6, "C")]
        [TestCase(7, "C")]
        public void Chapter2_EachStageWaitsInItsPlace(int stage, string zone)
            => Assert.AreEqual(zone, ZoneOf(Map(), Map().TargetOf(stage).Position));

        [Test]
        public void Chapter2_OpensTheYardsAfter2_1AndTheJailAfter2_3()
        {
            FieldMap map = Map();
            Assert.AreEqual(0, Zone(map, "A").OpenAfter);
            Assert.AreEqual(1, Zone(map, "B").OpenAfter);
            Assert.AreEqual(1, Zone(map, "C").OpenAfter);
            Assert.AreEqual(3, Zone(map, "D").OpenAfter);
            Assert.AreEqual(1, map.Portals.Length);
            Assert.AreEqual(3, map.Portals[0].OpenAfter);
            // The jail's door is in the barracks yard; its other end in the jail.
            Assert.AreEqual("B", ZoneOf(map, map.Portals[0].OutsideTrigger));
            Assert.AreEqual("D", ZoneOf(map, map.Portals[0].InsideTrigger));
        }

        // The jail is a floor of its own: no floor of the valley touches it, and none lies over another.
        [Test]
        public void Chapter2_FloorsNeitherOverlapNorTouchTheJail()
        {
            FieldMap map = Map();
            FieldRect jail = Zone(map, "D").Rects[0];
            foreach (FieldZone zone in map.Zones)
            {
                foreach (FieldRect r in zone.Rects)
                {
                    Assert.AreEqual(0f, r.Y0, 1e-4f);
                    Assert.AreEqual(0f, r.Y1, 1e-4f);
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
                    if (zone.Id != "D")
                        Assert.Greater(r.ZMin - jail.ZMax, 20f, $"Zone {zone.Id} is close to the jail.");
                }
            }
        }

        [Test]
        public void Chapter2_SpawnIsInTheRightPlaceForEverySave()
        {
            FieldMap map = Map();
            string[] expected = { "A", "A", "C", "B", "D", "C", "C", "C" };
            for (int cleared = 0; cleared <= 7; cleared++)
            {
                Vector2 spawn = FieldRules.Spawn(map, cleared);
                Assert.AreEqual(expected[cleared], ZoneOf(map, spawn), $"cleared {cleared}");
                Assert.IsTrue(FieldRules.IsFree(map, spawn, cleared, FieldTuning.BodyRadius), $"cleared {cleared}: {spawn}");
            }
        }

        [Test]
        public void Portal_TakesOneInAndOutOnlyOnceOpen()
        {
            FieldMap map = Map();
            FieldPortal door = map.Portals[0];
            Assert.IsNull(FieldRules.PortalAt(map, door.OutsideTrigger, 2, out _));
            Assert.AreSame(door, FieldRules.PortalAt(map, door.OutsideTrigger + new Vector2(0.3f, 0f), 3, out bool inward));
            Assert.IsTrue(inward);
            Assert.AreSame(door, FieldRules.PortalAt(map, door.InsideTrigger, 5, out inward));
            Assert.IsFalse(inward);
            // Arriving does not take one straight back.
            Assert.IsNull(FieldRules.PortalAt(map, FieldRules.ArrivalOf(door, true, out _), 3, out _));
            Assert.IsNull(FieldRules.PortalAt(map, FieldRules.ArrivalOf(door, false, out _), 3, out _));
        }

        [Test]
        public void Occlusion_NoBuildingHidesAWay()
        {
            FieldMap map = Map();
            var hiding = new List<int>();
            foreach (FieldZone zone in map.Zones)
            {
                foreach (FieldRect r in zone.Rects)
                {
                    for (float x = r.XMin + 0.5f; x <= r.XMax - 0.5f; x += 0.5f)
                    {
                        for (float z = r.ZMin + 0.5f; z <= r.ZMax - 0.5f; z += 0.5f)
                        {
                            var at = new Vector3(x, 0f, z);
                            FieldOcclusion.Hiding(map, FieldOcclusion.CameraPosition(at), at, hiding);
                            Assert.IsEmpty(hiding, $"A building hides ({x}, {z}).");
                        }
                    }
                }
            }
        }

        // The cliff faces' x at a given z (they run south to north).
        private static float CliffX(Vector2[] face, float z)
        {
            for (int i = 0; i + 1 < face.Length; i++)
            {
                if (z >= face[i].y && z <= face[i + 1].y)
                    return Mathf.Lerp(face[i].x, face[i + 1].x, Mathf.InverseLerp(face[i].y, face[i + 1].y, z));
            }
            return z < face[0].y ? face[0].x : face[face.Length - 1].x;
        }

        // The cliffs never stand between the camera and anyone on the valley's floors.
        [Test]
        public void Occlusion_TheCliffsNeverHideAWay()
        {
            FieldMap map = Map();
            foreach (FieldZone zone in map.Zones)
            {
                if (zone.Id == "D")
                    continue;
                foreach (FieldRect r in zone.Rects)
                {
                    for (float x = r.XMin + 0.4f; x <= r.XMax - 0.4f; x += 0.5f)
                    {
                        for (float z = r.ZMin + 0.4f; z <= r.ZMax - 0.4f; z += 0.5f)
                        {
                            Vector3 cam = FieldOcclusion.CameraPosition(new Vector3(x, 0f, z));
                            for (float t = 0f; t <= 1f; t += 0.05f)
                            {
                                float lx = Mathf.Lerp(cam.x, x, t), lz = Mathf.Lerp(cam.z, z, t);
                                Assert.Greater(lx, CliffX(map.WestCliff, lz) + 0.5f, $"The west cliff hides ({x}, {z}).");
                                Assert.Less(lx, CliffX(map.EastCliff, lz) - 0.5f, $"The east cliff hides ({x}, {z}).");
                            }
                        }
                    }
                }
            }
        }

        // --- navigation ---

        private static void Run(FieldWalker walker, float seconds, Vector2 input)
        {
            for (float t = 0f; t < seconds; t += Frame)
                walker.Step(Frame, input);
        }

        // Walks to a place by tap, through the jail's door when the place is on the other floor.
        private float WalkTo(FieldWalker walker, FieldMap map, Vector2 destination, int cleared)
        {
            float length = 0f;
            bool inJail = ZoneOf(map, walker.Position) == "D";
            bool goalInJail = ZoneOf(map, destination) == "D" || (nav.Nearest(destination, out Vector2 n) && ZoneOf(map, n) == "D");
            if (inJail != goalInJail)
            {
                FieldPortal door = map.Portals[0];
                length += Walk(walker, map, inJail ? door.InsideTrigger : door.OutsideTrigger, cleared);
                Assert.AreSame(door, FieldRules.PortalAt(map, walker.Position, cleared, out bool inward), $"Did not reach the door from {walker.Position}.");
                Assert.AreEqual(!inJail, inward);
                walker.Teleport(FieldRules.ArrivalOf(door, inward, out float facing), facing);
            }
            return length + Walk(walker, map, destination, cleared);
        }

        private float Walk(FieldWalker walker, FieldMap map, Vector2 destination, int cleared)
        {
            Assert.IsTrue(walker.GoTo(destination), $"No way to {destination}.");
            float length = 0f;
            for (int i = 0; i < 60 * 60 && walker.HasPath; i++)
            {
                Vector2 before = walker.Position;
                walker.Step(Frame, Vector2.zero);
                length += Vector2.Distance(before, walker.Position);
                Assert.IsTrue(FieldRules.IsFree(map, walker.Position, cleared, 0.2f), $"Walked into something at {walker.Position}.");
            }
            Assert.IsFalse(walker.HasPath, $"Still walking to {destination}.");
            return length;
        }

        [Test]
        public void Nav_EveryStageIsWalkedUpToInOrder()
        {
            FieldMap map = Map();
            for (int cleared = 0; cleared < map.StageCount; cleared++)
            {
                Bake(cleared);
                FieldTarget target = map.TargetOf(cleared + 1);
                var walker = new FieldWalker(nav, FieldRules.Spawn(map, cleared));
                Vector2 goal = FieldRules.TapDestination(map, target.Position, walker.Position, cleared, out FieldTarget snapped);
                Assert.AreSame(target, snapped);
                WalkTo(walker, map, goal, cleared);
                Assert.AreSame(target, FieldRules.InReach(map, walker.Position, cleared), $"Stage {target.Stage} is out of reach from {walker.Position}.");
            }
        }

        [Test]
        public void Nav_TheJailIsShutUntil2_3AndHasNoWayInButItsDoor()
        {
            FieldMap map = Bake(2);
            // Shut: nothing of the jail is floor; its door is not a way through.
            Assert.IsTrue(nav.Nearest(new Vector2(0f, -38.7f), out Vector2 near));
            Assert.AreNotEqual("D", ZoneOf(map, near));
            Assert.IsNull(FieldRules.PortalAt(map, map.Portals[0].OutsideTrigger, 2, out _));

            Bake(3);
            // Open: the jail is floor, but no path joins it to the valley.
            var corners = new List<Vector2>();
            var walker = new FieldWalker(nav, new Vector2(-8.7f, 15.8f));
            nav.FindPath(walker.Position, new Vector2(0f, -38.7f), corners);
            Assert.IsTrue(corners.Count == 0 || ZoneOf(map, corners[corners.Count - 1]) != "D");
        }

        [Test]
        public void Nav_ThroughTheJailDoorAndBack()
        {
            FieldMap map = Bake(4);
            var walker = new FieldWalker(nav, new Vector2(0f, 20f));
            WalkTo(walker, map, new Vector2(5.6f, -38.7f), 4);
            Assert.AreEqual("D", ZoneOf(map, walker.Position));
            WalkTo(walker, map, new Vector2(-4f, 16f), 4);
            Assert.AreEqual("B", ZoneOf(map, walker.Position));
            Assert.AreEqual(0f, Vector2.Distance(walker.Position, new Vector2(-4f, 16f)), 0.15f);
        }

        // Places behind something, each reached from the far side of what hides it.
        [Test]
        public void Nav_PlacesBehindPropsAreAllReached()
        {
            FieldMap map = Bake(7);
            (Vector2 from, Vector2 to)[] trips =
            {
                (new Vector2(0f, 1.2f), new Vector2(-4f, 6.4f)),       // behind the west row of kneelers
                (new Vector2(-4f, 4f), new Vector2(4f, 8.2f)),         // across both rows
                (new Vector2(-1f, 14f), new Vector2(-3.4f, 20.6f)),    // behind the well
                (new Vector2(0f, 14f), new Vector2(-6.2f, 13.1f)),     // behind the woodpile
                (new Vector2(-8.7f, 15.8f), new Vector2(5.8f, 18f)),   // across the yard to the barracks
                (new Vector2(3f, 36f), new Vector2(-4.6f, 41.5f)),     // round the platform, by the plaque board
                (new Vector2(0f, 30f), new Vector2(-7.2f, 40.7f)),     // under the plaque board
                (new Vector2(0f, 30f), new Vector2(9.3f, 33.3f)),      // between the weapon racks
                (new Vector2(2f, 26f), new Vector2(-7.6f, 36.6f)),     // behind the dummy
                (new Vector2(-5.6f, -38.7f), new Vector2(7.4f, -38.3f)), // past the brazier in the jail
            };
            foreach ((Vector2 from, Vector2 to) in trips)
            {
                var walker = new FieldWalker(nav, from);
                Assert.IsTrue(nav.Nearest(to, out Vector2 goal));
                Assert.Less(Vector2.Distance(goal, to), 0.6f, $"{to} is not a place one can stand.");
                WalkTo(walker, map, to, 7);
                Assert.AreEqual(0f, Vector2.Distance(goal, walker.Position), 0.1f, $"Did not arrive at {to}.");
            }
        }

        [Test]
        public void Nav_MouthToTheHeadOfTheYardTakesAboutHalfAMinute()
        {
            FieldMap map = Bake(7);
            var walker = new FieldWalker(nav, map.Start);
            float length = WalkTo(walker, map, new Vector2(-9f, 41f), 7);
            float seconds = length / FieldTuning.MoveSpeed;
            TestContext.WriteLine($"end to end: {length:F1} m, {seconds:F1} s at {FieldTuning.MoveSpeed} m/s");
            // Twice the 3.6 m/s range (10-16.5 s): the walking pace is 1.8 m/s.
            Assert.That(seconds, Is.InRange(20f, 33f), $"{length:F1} m, {seconds:F1} s");
        }
    }
}
