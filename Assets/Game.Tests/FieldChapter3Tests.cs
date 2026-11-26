using System.Collections.Generic;
using Game.Client.Field;
using Game.Client.Story;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    // The 3장 (화산) map: a path climbing north over steps and up a slope. Where each stage waits,
    // that the floors rise and never lie over one another, that nothing (hillside, rock flanks,
    // tall props, buildings) stands between the camera and anyone on a floor, and that every
    // stage, the steps and places behind props can be walked to.
    public class FieldChapter3Tests
    {
        private const float Frame = 1f / 60f;
        private static readonly Matrix4x4 TestOrigin = Matrix4x4.Translate(new Vector3(3000f, 0f, -3000f));
        private FieldNavigation nav;

        [TearDown]
        public void TearDown()
        {
            nav?.Dispose();
            nav = null;
        }

        private static FieldMap Map() => FieldMaps.ForChapter("3장");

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
        public void Chapter3_IsSoundAndMatchesTheStory()
        {
            StoryBook book = StoryDataTests.LoadBook();
            FieldMap map = Map();
            Assert.IsNotNull(map);
            int ch = FieldRules.ChapterOf(book, map);
            Assert.AreEqual("3장", book.Chapter(ch).label);
            List<string> problems = FieldRules.Problems(map, book.StageIndicesOf(ch).Count);
            Assert.IsEmpty(problems, string.Join("\n", problems));
            Assert.AreEqual(7, map.StageCount);
            Assert.AreEqual(FieldSetting.Mountain, map.Setting);
        }

        // 3-1 on the steps, 3-2 on the broad rock, 3-3 to 3-6 on the ridge by the wall, 3-7 in the back yard.
        [TestCase(1, "A")]
        [TestCase(2, "B")]
        [TestCase(3, "C")]
        [TestCase(4, "C")]
        [TestCase(5, "C")]
        [TestCase(6, "C")]
        [TestCase(7, "D")]
        public void Chapter3_EachStageWaitsInItsPlace(int stage, string zone)
            => Assert.AreEqual(zone, ZoneOf(Map(), Map().TargetOf(stage).Position));

        [Test]
        public void Chapter3_OpensThePathStageByStage()
        {
            FieldMap map = Map();
            Assert.AreEqual(0, Zone(map, "A").OpenAfter);
            Assert.AreEqual(1, Zone(map, "B").OpenAfter);
            Assert.AreEqual(2, Zone(map, "C").OpenAfter);
            // The back yard only after 칠호 stands aside at its gate (3-6).
            Assert.AreEqual(6, Zone(map, "D").OpenAfter);
            Assert.AreEqual(3, map.Gates.Length);
        }

        // The path only climbs: each floor is at least as high as everything south of it, the
        // steps rise from 0 to 4 and the slope from 4 to 7, and no floor lies over another.
        [Test]
        public void Chapter3_FloorsRiseNorthAndNeverOverlap()
        {
            FieldMap map = Map();
            var rects = new List<FieldRect>();
            foreach (FieldZone zone in map.Zones)
                rects.AddRange(zone.Rects);
            foreach (FieldRect r in rects)
            {
                Assert.LessOrEqual(r.Y0, r.Y1, "A floor that goes down northward.");
                foreach (FieldRect o in rects)
                {
                    if (r == o)
                        continue;
                    bool overlap = Mathf.Min(r.XMax, o.XMax) - Mathf.Max(r.XMin, o.XMin) > 0.01f
                        && Mathf.Min(r.ZMax, o.ZMax) - Mathf.Max(r.ZMin, o.ZMin) > 0.01f;
                    Assert.IsFalse(overlap, "Two floors lie over each other.");
                    if (o.ZMax <= r.ZMin + 0.01f)
                        Assert.GreaterOrEqual(r.Y0 + 0.01f, o.Y1, "A floor lower than one south of it.");
                }
            }
            Assert.AreEqual(0f, FieldRules.HeightAt(map, 0f, 2f), 1e-3f);
            Assert.AreEqual(2.2f, FieldRules.HeightAt(map, 0f, 11.5f), 1e-3f);
            Assert.AreEqual(4f, FieldRules.HeightAt(map, 0f, 25f), 1e-3f);
            Assert.AreEqual(7f, FieldRules.HeightAt(map, 0f, 60f), 1e-3f);
            // The hillside follows the path and never rises above a floor one walks on.
            foreach (Vector3 at in WalkablePoints(map))
                Assert.LessOrEqual(FieldRules.HillsideHeight(map, at.z), at.y + 0.01f, $"({at.x}, {at.z})");
        }

        [Test]
        public void Chapter3_SpawnIsInTheRightPlaceForEverySave()
        {
            FieldMap map = Map();
            string[] expected = { "A", "A", "B", "C", "C", "C", "C", "D" };
            for (int cleared = 0; cleared <= 7; cleared++)
            {
                Vector2 spawn = FieldRules.Spawn(map, cleared);
                Assert.AreEqual(expected[cleared], ZoneOf(map, spawn), $"cleared {cleared}");
                Assert.IsTrue(FieldRules.IsFree(map, spawn, cleared, FieldTuning.BodyRadius), $"cleared {cleared}: {spawn}");
            }
        }

        // --- what can hide the protagonist ---

        private static float CliffX(Vector2[] face, float z)
        {
            for (int i = 0; i + 1 < face.Length; i++)
            {
                if (z >= face[i].y && z <= face[i + 1].y)
                    return Mathf.Lerp(face[i].x, face[i + 1].x, Mathf.InverseLerp(face[i].y, face[i + 1].y, z));
            }
            return z < face[0].y ? face[0].x : face[face.Length - 1].x;
        }

        private static IEnumerable<Vector3> WalkablePoints(FieldMap map)
        {
            foreach (FieldZone zone in map.Zones)
            {
                foreach (FieldRect r in zone.Rects)
                {
                    for (float x = r.XMin + 0.4f; x <= r.XMax - 0.4f + 1e-3f; x += 0.5f)
                    {
                        for (float z = r.ZMin + 0.4f; z <= r.ZMax - 0.4f + 1e-3f; z += 0.5f)
                            yield return new Vector3(x, FieldRules.HeightAt(map, x, z), z);
                    }
                }
            }
        }

        // The line of sight from the camera to the protagonist's chest stays above the hillside,
        // clear of the rock flanks and over every tall prop.
        [Test]
        public void Occlusion_NoGroundCliffOrPropHidesAWay()
        {
            FieldMap map = Map();
            var tall = new List<(FieldShape shape, float ground)>();
            foreach (FieldProp p in map.Props)
            {
                FieldShape s = p.Shape;
                if (!s.IsEmpty && s.Height > 1.2f)
                    tall.Add((s, FieldRules.GroundAt(map, p.X, p.Z)));
            }
            foreach (Vector3 at in WalkablePoints(map))
            {
                Vector3 cam = FieldOcclusion.CameraPosition(at);
                Vector3 chest = at + Vector3.up * 1.1f;
                for (float t = 0f; t < 0.97f; t += 0.02f)
                {
                    Vector3 q = Vector3.Lerp(cam, chest, t);
                    Assert.Greater(q.y, FieldRules.HillsideHeight(map, q.z) + 0.05f, $"The hillside hides ({at.x}, {at.z}).");
                    Assert.Greater(q.x, CliffX(map.WestCliff, q.z) + 0.5f, $"The west flank hides ({at.x}, {at.z}).");
                    Assert.Less(q.x, CliffX(map.EastCliff, q.z) - 0.5f, $"The east flank hides ({at.x}, {at.z}).");
                    foreach ((FieldShape s, float ground) in tall)
                    {
                        if (s.Distance(q.x, q.z) < 0f)
                            Assert.Greater(q.y, ground + s.Height, $"A prop at ({s.X}, {s.Z}) hides ({at.x}, {at.z}).");
                    }
                }
            }
        }

        [Test]
        public void Occlusion_NoBuildingHidesAWay()
        {
            FieldMap map = Map();
            var hiding = new List<int>();
            foreach (Vector3 at in WalkablePoints(map))
            {
                FieldOcclusion.Hiding(map, FieldOcclusion.CameraPosition(at), at, hiding);
                Assert.IsEmpty(hiding, $"A building hides ({at.x}, {at.z}).");
            }
        }

        // --- navigation ---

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
                Walk(walker, map, goal, cleared);
                Assert.AreSame(target, FieldRules.InReach(map, walker.Position, cleared), $"Stage {target.Stage} is out of reach from {walker.Position}.");
            }
        }

        // Up both flights of steps and the slope, the floor's height under the walker as it goes.
        [Test]
        public void Nav_TheStepsAndTheSlopeAreClimbed()
        {
            FieldMap map = Bake(7);
            var walker = new FieldWalker(nav, map.Start);
            Walk(walker, map, new Vector2(0f, 25f), 7);
            Assert.AreEqual(4f, nav.ToWorld(walker.Position).y - TestOrigin.m13, 1e-3f);
            Walk(walker, map, new Vector2(0f, 60f), 7);
            Assert.AreEqual(7f, nav.ToWorld(walker.Position).y - TestOrigin.m13, 1e-3f);
            Assert.AreEqual(0f, Vector2.Distance(walker.Position, new Vector2(0f, 60f)), 0.15f);
            // And down again.
            Walk(walker, map, map.Start, 7);
            Assert.AreEqual(0f, Vector2.Distance(walker.Position, map.Start), 0.15f);
        }

        [Test]
        public void Nav_ShutPartsOfThePathAreLeftOut()
        {
            FieldMap map = Bake(0);
            // Above the first gate there is no floor yet: a tap on the rock lands below it.
            Assert.IsTrue(nav.Nearest(new Vector2(0f, 25f), out Vector2 near));
            Assert.AreEqual("A", ZoneOf(map, near));
            Bake(5);
            Assert.IsTrue(nav.Nearest(new Vector2(0f, 60f), out near));
            Assert.AreEqual("C", ZoneOf(map, near), "The back yard is open before 3-6.");
            Bake(6);
            Assert.IsTrue(nav.Nearest(new Vector2(0f, 60f), out near));
            Assert.AreEqual("D", ZoneOf(map, near));
        }

        [Test]
        public void Nav_PlacesBehindPropsAreAllReached()
        {
            FieldMap map = Bake(7);
            (Vector2 from, Vector2 to)[] trips =
            {
                (new Vector2(0f, 1.6f), new Vector2(-4.4f, 1.2f)),     // the plaza's west corner, past the rock
                (new Vector2(0f, 11.5f), new Vector2(3f, 12.5f)),      // the landing's east end
                (new Vector2(0f, 20f), new Vector2(-6.9f, 29.4f)),     // behind the boulders on the rock
                (new Vector2(-7f, 20f), new Vector2(6.6f, 29.4f)),     // across the rock to the path up
                (new Vector2(4.8f, 31f), new Vector2(-8.4f, 40.4f)),   // up the slope, round the ridge's rocks
                (new Vector2(-8f, 38f), new Vector2(8.4f, 48.4f)),     // along the wall's foot
                (new Vector2(6f, 40f), new Vector2(0f, 51f)),          // through the back-yard gate
                (new Vector2(0f, 54f), new Vector2(-6.4f, 57.6f)),     // behind the bench
                (new Vector2(-7f, 63f), new Vector2(7.4f, 55.2f)),     // by the jars
                (new Vector2(0f, 63.4f), new Vector2(0f, 1.6f)),       // all the way down
            };
            foreach ((Vector2 from, Vector2 to) in trips)
            {
                var walker = new FieldWalker(nav, from);
                Assert.IsTrue(nav.Nearest(to, out Vector2 goal));
                Assert.Less(Vector2.Distance(goal, to), 0.6f, $"{to} is not a place one can stand.");
                Walk(walker, map, to, 7);
                Assert.AreEqual(0f, Vector2.Distance(goal, walker.Position), 0.1f, $"Did not arrive at {to}.");
            }
        }

        [Test]
        public void Nav_GateToPlumTreeTakesAboutHalfAMinute()
        {
            FieldMap map = Bake(7);
            var walker = new FieldWalker(nav, map.Start);
            float length = Walk(walker, map, map.TargetOf(7).Position + Vector2.down * 1.5f, 7);
            float seconds = length / FieldTuning.MoveSpeed;
            TestContext.WriteLine($"end to end: {length:F1} m, {seconds:F1} s at {FieldTuning.MoveSpeed} m/s");
            // Twice the 3.6 m/s range (14-24 s): the walking pace is 1.8 m/s.
            Assert.That(seconds, Is.InRange(28f, 48f), $"{length:F1} m, {seconds:F1} s");
        }
    }
}
