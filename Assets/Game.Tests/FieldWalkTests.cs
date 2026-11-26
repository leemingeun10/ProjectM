using System.Collections.Generic;
using Game.Client.Field;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    // How the protagonist walks (FieldWalker, against a plain room), the navigation mesh baked
    // from the shipped map (FieldNavigation: shut zones, ways around props, the bridge) and
    // which buildings hide the protagonist (FieldOcclusion).
    public class FieldWalkTests
    {
        // A room from (0, 0) to (10, 10) with nothing in it: straight ways, flat walls.
        private sealed class Room : IFieldGround
        {
            public bool NoPath;

            public bool Move(Vector2 from, Vector2 to, out Vector2 reached, out Vector2 wallNormal)
            {
                wallNormal = Vector2.zero;
                reached = to;
                float t = 1f;
                Vector2 d = to - from;
                void Clip(float origin, float delta, float limit, Vector2 normal, ref Vector2 n)
                {
                    if (Mathf.Abs(delta) < 1e-7f)
                        return;
                    float at = (limit - origin) / delta;
                    bool leaving = (limit == 0f && delta < 0f) || (limit == 10f && delta > 0f);
                    if (leaving && at >= 0f && at < t)
                    {
                        t = at;
                        n = normal;
                    }
                }
                Clip(from.x, d.x, 0f, Vector2.right, ref wallNormal);
                Clip(from.x, d.x, 10f, Vector2.left, ref wallNormal);
                Clip(from.y, d.y, 0f, Vector2.up, ref wallNormal);
                Clip(from.y, d.y, 10f, Vector2.down, ref wallNormal);
                if (t >= 1f)
                    return false;
                reached = from + d * t;
                return true;
            }

            public bool Nearest(Vector2 point, out Vector2 nearest)
            {
                nearest = new Vector2(Mathf.Clamp(point.x, 0f, 10f), Mathf.Clamp(point.y, 0f, 10f));
                return true;
            }

            public bool FindPath(Vector2 from, Vector2 to, List<Vector2> corners)
            {
                corners.Clear();
                if (NoPath)
                    return false;
                corners.Add(to);
                return true;
            }
        }

        private const float Frame = 1f / 60f;

        private static void Run(FieldWalker walker, float seconds, Vector2 input)
        {
            for (float t = 0f; t < seconds; t += Frame)
                walker.Step(Frame, input);
        }

        // --- walking rules ---

        [Test]
        public void Drag_WalksAtTheMapSpeedAndTurnsToFaceTheWay()
        {
            var walker = new FieldWalker(new Room(), new Vector2(5f, 1f));
            Run(walker, 1f, Vector2.up);
            Assert.AreEqual(1f + FieldTuning.MoveSpeed, walker.Position.y, 0.08f);
            Assert.AreEqual(5f, walker.Position.x, 1e-3f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, walker.Facing), 1f);
            Assert.AreEqual(1f, walker.Pace, 1e-3f);

            Run(walker, 0.5f, Vector2.right);
            Assert.AreEqual(90f, walker.Facing, 1f);
            // A half-pushed stick walks at half speed.
            float x = walker.Position.x;
            Run(walker, 1f, Vector2.left * 0.5f);
            Assert.AreEqual(x - FieldTuning.MoveSpeed * 0.5f, walker.Position.x, 0.08f);
            Assert.AreEqual(0.5f, walker.Pace, 1e-2f);
        }

        [Test]
        public void Drag_IntoAWallSlidesAlongIt()
        {
            var walker = new FieldWalker(new Room(), new Vector2(5f, 9.5f));
            // North-east into the north wall: z stays at the wall, x keeps growing (3.6 m of drag).
            Run(walker, 3.6f / FieldTuning.MoveSpeed, new Vector2(1f, 1f).normalized);
            Assert.AreEqual(10f, walker.Position.y, 1e-3f);
            Assert.Greater(walker.Position.x, 7f);
            Assert.LessOrEqual(walker.Position.x, 10f);
            // Straight into a wall: it stays put and is not counted as walking.
            walker.Teleport(new Vector2(5f, 10f));
            Run(walker, 0.5f, Vector2.up);
            Assert.AreEqual(new Vector2(5f, 10f), walker.Position);
            Assert.AreEqual(0f, walker.Pace, 1e-3f);
        }

        [Test]
        public void Tap_WalksToThePlaceAndStops()
        {
            var walker = new FieldWalker(new Room(), new Vector2(1f, 1f));
            Assert.IsTrue(walker.GoTo(new Vector2(4f, 5f)));
            Assert.IsTrue(walker.HasPath);
            // 5 m: still on the way after 3.6 m, there after 5.76 m worth of time.
            Run(walker, 3.6f / FieldTuning.MoveSpeed, Vector2.zero);
            Assert.IsTrue(walker.HasPath);
            Run(walker, 2.16f / FieldTuning.MoveSpeed, Vector2.zero);
            Assert.IsFalse(walker.HasPath);
            Assert.AreEqual(4f, walker.Position.x, 1e-3f);
            Assert.AreEqual(5f, walker.Position.y, 1e-3f);
            Assert.AreEqual(0f, walker.Pace, 1e-3f);
        }

        [Test]
        public void Tap_OutsideGoesToTheNearestPlaceOneCanStand()
        {
            var walker = new FieldWalker(new Room(), new Vector2(5f, 5f));
            Assert.IsTrue(walker.GoTo(new Vector2(14f, 5f)));
            Run(walker, 3f, Vector2.zero);
            Assert.AreEqual(new Vector2(10f, 5f), walker.Position);
        }

        [Test]
        public void Tap_WithNoWayStays()
        {
            var walker = new FieldWalker(new Room { NoPath = true }, new Vector2(5f, 5f));
            Assert.IsFalse(walker.GoTo(new Vector2(8f, 5f)));
            Assert.IsFalse(walker.HasPath);
            Run(walker, 1f, Vector2.zero);
            Assert.AreEqual(new Vector2(5f, 5f), walker.Position);
        }

        [Test]
        public void Drag_TakesOverFromATap()
        {
            var walker = new FieldWalker(new Room(), new Vector2(1f, 1f));
            walker.GoTo(new Vector2(9f, 1f));
            Run(walker, 0.5f, Vector2.zero);
            Run(walker, 0.5f, Vector2.up);
            Assert.IsFalse(walker.HasPath);
            float x = walker.Position.x;
            Run(walker, 0.5f, Vector2.zero);
            Assert.AreEqual(x, walker.Position.x, 1e-4f);
        }

        // --- the navigation mesh of the shipped map ---

        private static readonly Matrix4x4 TestOrigin = Matrix4x4.Translate(new Vector3(3000f, 0f, 3000f));
        private FieldNavigation nav;

        [TearDown]
        public void TearDown()
        {
            nav?.Dispose();
            nav = null;
        }

        private FieldMap Bake(int cleared)
        {
            FieldMap map = FieldMaps.ForChapter("1장");
            nav?.Dispose();
            nav = new FieldNavigation(map, TestOrigin);
            nav.Build(cleared);
            return map;
        }

        // Walks to a place by tap; returns the length walked.
        private float WalkTo(FieldWalker walker, FieldMap map, Vector2 destination, int cleared, float clearance = 0.2f)
        {
            Assert.IsTrue(walker.GoTo(destination), $"No way to {destination}.");
            float length = 0f;
            for (int i = 0; i < 60 * 60 && walker.HasPath; i++)
            {
                Vector2 before = walker.Position;
                walker.Step(Frame, Vector2.zero);
                length += Vector2.Distance(before, walker.Position);
                // Never through a wall, a prop or a standing person.
                Assert.IsTrue(FieldRules.IsFree(map, walker.Position, cleared, clearance), $"Walked into something at {walker.Position}.");
            }
            Assert.IsFalse(walker.HasPath, $"Still walking to {destination}.");
            return length;
        }

        [Test]
        public void Nav_AShutZoneIsLeftOutOfEveryWay()
        {
            FieldMap map = Bake(0);
            var street = new Vector2(0f, 2.5f);
            // A tap in the shut street lands on the bank, the nearest open ground.
            Assert.IsTrue(nav.Nearest(street, out Vector2 nearest));
            Assert.IsTrue(map.Zones[0].Contains(nearest.x, nearest.y), $"{nearest} is not on the bank.");
            var walker = new FieldWalker(nav, map.Start);
            WalkTo(walker, map, street, 0);
            Assert.IsTrue(map.Zones[0].Contains(walker.Position.x, walker.Position.y));
            Assert.IsNull(FieldRules.OpenZoneAt(map, street, 0));

            // Once 1-1 is cleared the same tap is walked to.
            Bake(1);
            walker = new FieldWalker(nav, map.Start);
            WalkTo(walker, map, street, 1);
            Assert.AreEqual(0f, Vector2.Distance(street, walker.Position), 0.15f);
        }

        [Test]
        public void Nav_ShutZonesStopADragAtTheirEdge()
        {
            FieldMap map = Bake(0);
            var walker = new FieldWalker(nav, new Vector2(6f, 11f));
            // South toward the shut street: stopped at the fence line.
            Run(walker, 4f, Vector2.down);
            Assert.GreaterOrEqual(walker.Position.y, 9.5f);
            Assert.Less(walker.Position.y, 10.2f);
            // West toward the shut bridge.
            walker.Teleport(new Vector2(5f, 14.5f));
            Run(walker, 4f, Vector2.left);
            Assert.GreaterOrEqual(walker.Position.x, 3.5f);
        }

        [Test]
        public void Nav_AWayGoesAroundWhatStandsBetween()
        {
            FieldMap map = Bake(7);
            // The well stands between the two sides of the street.
            var from = new Vector2(4.2f, 2.6f);
            var to = new Vector2(7.7f, 3.1f);
            var corners = new List<Vector2>();
            Assert.IsTrue(nav.FindPath(from, to, corners));
            Assert.Greater(corners.Count, 1, "A straight line would run through the well.");
            var walker = new FieldWalker(nav, from);
            float length = WalkTo(walker, map, to, 7);
            Assert.Greater(length, Vector2.Distance(from, to) + 0.1f);
            Assert.AreEqual(0f, Vector2.Distance(to, walker.Position), 0.15f);
        }

        // Ten places behind something, each reached from the far side of what hides it.
        [Test]
        public void Nav_PlacesBehindPropsAreAllReached()
        {
            FieldMap map = Bake(7);
            (Vector2 from, Vector2 to)[] trips =
            {
                (new Vector2(10.3f, 11.6f), new Vector2(13.4f, 14.9f)),  // behind the boat on the bank
                (new Vector2(6f, 12f), new Vector2(9f, 18.2f)),          // by the net rack
                (new Vector2(6f, 12f), new Vector2(4.6f, 16.9f)),        // behind the barrel under the bridge
                (new Vector2(-8f, 2f), new Vector2(7.6f, 3.2f)),         // past the well
                (new Vector2(7.5f, 4f), new Vector2(-2.2f, 3.4f)),       // in front of the bench
                (new Vector2(6f, 4.5f), new Vector2(-6.5f, 4.9f)),       // the inn's door, between the stalls
                (new Vector2(-6f, 2.5f), new Vector2(0f, 0.6f)),         // between the cart and the crates
                (new Vector2(-12f, 1f), new Vector2(-13.3f, 12.4f)),     // past the chopping block, by the woodpile
                (new Vector2(-12f, 3f), new Vector2(-6.6f, 12.4f)),      // the yard behind the inn
                (new Vector2(10f, 12f), new Vector2(0.9f, 28.9f)),       // the far end of the bridge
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

        // Stage by stage: from where the map puts the protagonist, a tap on the stage's place
        // brings them within reach of it.
        [Test]
        public void Nav_EveryStageIsWalkedUpToInOrder()
        {
            FieldMap map = FieldMaps.ForChapter("1장");
            for (int cleared = 0; cleared < map.StageCount; cleared++)
            {
                Bake(cleared);
                FieldTarget target = map.TargetOf(cleared + 1);
                var walker = new FieldWalker(nav, FieldRules.Spawn(map, cleared));
                Assert.IsTrue(FieldRules.IsFree(map, walker.Position, cleared, 0.2f), $"Spawn with {cleared} cleared is blocked.");
                Vector2 goal = FieldRules.TapDestination(map, target.Position, walker.Position, cleared, out FieldTarget snapped);
                Assert.AreSame(target, snapped);
                WalkTo(walker, map, goal, cleared);
                Assert.AreSame(target, FieldRules.InReach(map, walker.Position, cleared), $"Stage {target.Stage} is out of reach from {walker.Position}.");
            }
        }

        [Test]
        public void Nav_TheBridgeIsClimbedByItsRamp()
        {
            FieldMap map = Bake(7);
            var walker = new FieldWalker(nav, map.Start);
            WalkTo(walker, map, new Vector2(0f, 26f), 7);
            Assert.AreEqual(FieldMaps.BridgeHeight, FieldRules.HeightAt(map, walker.Position.x, walker.Position.y), 1e-3f);
            Assert.AreEqual(FieldMaps.BridgeHeight, nav.ToWorld(walker.Position).y, 1e-3f);
            // Off the side of the deck there is no ground: a drag east stays on the bridge.
            Run(walker, 2f, Vector2.right);
            Assert.LessOrEqual(walker.Position.x, 2.2f);
        }

        // The brief asked for 12 to 15 seconds from end to end at 3.6 m/s; at the walking pace
        // (1.8 m/s, 2026-11-27) the same way takes twice as long.
        [Test]
        public void Nav_EndToEndTakesAboutHalfAMinute()
        {
            FieldMap map = Bake(7);
            var walker = new FieldWalker(nav, new Vector2(-6.2f, 12.6f));
            float length = WalkTo(walker, map, new Vector2(0f, 29f), 7);
            float seconds = length / FieldTuning.MoveSpeed;
            TestContext.WriteLine($"end to end: {length:F1} m, {seconds:F1} s at {FieldTuning.MoveSpeed} m/s");
            Assert.That(seconds, Is.InRange(24f, 33f), $"{length:F1} m, {seconds:F1} s");
        }

        [Test]
        public void Nav_IsRebuiltOnlyWhenTheClearedCountChanges()
        {
            Bake(3);
            Assert.AreEqual(3, nav.Cleared);
            // The person of 1-4 stands at the foot of the bridge with 3 cleared and is gone with 4.
            FieldMap map = FieldMaps.ForChapter("1장");
            Vector2 at = map.TargetOf(4).Position;
            Assert.IsTrue(nav.Nearest(at, out Vector2 near));
            Assert.Greater(Vector2.Distance(at, near), 0.5f);
            nav.Build(4);
            Assert.IsTrue(nav.Nearest(at, out near));
            Assert.Less(Vector2.Distance(at, near), 0.1f);
        }

        // --- buildings that hide the protagonist ---

        private static List<int> HidingAt(FieldMap map, float x, float z)
        {
            var hiding = new List<int>();
            var protagonist = new Vector3(x, FieldRules.HeightAt(map, x, z), z);
            FieldOcclusion.Hiding(map, FieldOcclusion.CameraPosition(protagonist), protagonist, hiding);
            return hiding;
        }

        [Test]
        public void Occlusion_OnlyTheBuildingInTheWayIsPicked()
        {
            FieldMap map = FieldMaps.ForChapter("1장");
            // In the yard behind the inn, the inn is between the camera and the protagonist.
            List<int> hiding = HidingAt(map, -7.5f, 12f);
            Assert.AreEqual(1, hiding.Count);
            Assert.AreEqual(FieldBuildingKind.Inn, map.Buildings[hiding[0]].Kind);
            // In front of it, on the street, nothing is.
            Assert.IsEmpty(HidingAt(map, -6.5f, 3f));
            Assert.IsEmpty(HidingAt(map, map.Start.x, map.Start.y));
        }

        [Test]
        public void Occlusion_TheWaysAreClearExceptBehindTheInn()
        {
            FieldMap map = FieldMaps.ForChapter("1장");
            foreach (FieldZone zone in map.Zones)
            {
                foreach (FieldRect r in zone.Rects)
                {
                    for (float x = r.XMin + 0.5f; x <= r.XMax - 0.5f; x += 0.5f)
                    {
                        for (float z = r.ZMin + 0.5f; z <= r.ZMax - 0.5f; z += 0.5f)
                        {
                            foreach (int i in HidingAt(map, x, z))
                                Assert.AreEqual(FieldBuildingKind.Inn, map.Buildings[i].Kind, $"A {map.Buildings[i].Kind} hides ({x}, {z}).");
                        }
                    }
                }
            }
        }

        [Test]
        public void Occlusion_SegmentAgainstBox()
        {
            var min = new Vector3(-1f, 0f, -1f);
            var max = new Vector3(1f, 2f, 1f);
            Assert.IsTrue(FieldOcclusion.SegmentHitsBox(new Vector3(0f, 1f, -5f), new Vector3(0f, 1f, 5f), min, max));
            // Over the top, beside it, and stopping short of it.
            Assert.IsFalse(FieldOcclusion.SegmentHitsBox(new Vector3(0f, 3f, -5f), new Vector3(0f, 2.5f, 5f), min, max));
            Assert.IsFalse(FieldOcclusion.SegmentHitsBox(new Vector3(2f, 1f, -5f), new Vector3(2f, 1f, 5f), min, max));
            Assert.IsFalse(FieldOcclusion.SegmentHitsBox(new Vector3(0f, 1f, -5f), new Vector3(0f, 1f, -2f), min, max));
            // Down from above into it.
            Assert.IsTrue(FieldOcclusion.SegmentHitsBox(new Vector3(0f, 8f, -8f), new Vector3(0f, 0.5f, 0.5f), min, max));
        }
    }
}
