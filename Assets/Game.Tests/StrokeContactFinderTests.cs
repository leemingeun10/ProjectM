using System;
using System.Collections.Generic;
using Game.Client.Battle.Ink;
using Game.Sim.Ai;
using Game.Sim.Stroke;
using Game.Sim.Technique;
using NUnit.Framework;

namespace Game.Tests
{
    // Where two strokes met (StrokeContactFinder) and where strokes sit in the duel frame (InkFrame).
    public class StrokeContactFinderTests
    {
        private const double Eps = 1e-6;

        private static StrokePoint P(long x, long y) => StrokePoint.FromInt(x, y);

        private static readonly StrokePoint[] Horizontal = { P(0, 0), P(200, 0) };

        // A closed 24-segment loop of the given radius, drawn counter-clockwise from its rightmost point.
        private static StrokePoint[] Loop(double cx, double cy, double radius, int segments = 24)
        {
            var points = new StrokePoint[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                double angle = 2.0 * Math.PI * i / segments;
                points[i] = new StrokePoint((long)Math.Round((cx + radius * Math.Cos(angle)) * Fixed.Scale),
                    (long)Math.Round((cy + radius * Math.Sin(angle)) * Fixed.Scale));
            }
            return points;
        }

        [Test]
        public void CrossingLines_GiveTheCrossing()
        {
            StrokePoint[] vertical = { P(50, -100), P(50, 100) };
            StrokeContact c = StrokeContactFinder.Find(Horizontal, vertical);
            Assert.IsTrue(c.Found);
            Assert.IsTrue(c.Crossed);
            Assert.AreEqual(50.0, c.X, Eps);
            Assert.AreEqual(0.0, c.Y, Eps);
            Assert.AreEqual(0.0, c.Gap, Eps);
            Assert.AreEqual(0.25, c.ParamA, Eps);
            Assert.AreEqual(0.5, c.ParamB, Eps);
            // Both strokes' own points are the crossing.
            Assert.AreEqual(c.X, c.AX, Eps);
            Assert.AreEqual(c.Y, c.BY, Eps);
        }

        [Test]
        public void DiagonalCross_IsFoundOnBothStrokes()
        {
            StrokePoint[] rising = { P(0, 0), P(100, 100) };
            StrokePoint[] falling = { P(0, 100), P(100, 0) };
            StrokeContact c = StrokeContactFinder.Find(rising, falling);
            Assert.IsTrue(c.Crossed);
            Assert.AreEqual(50.0, c.X, Eps);
            Assert.AreEqual(50.0, c.Y, Eps);
            Assert.AreEqual(0.5, c.ParamA, Eps);
            Assert.AreEqual(0.5, c.ParamB, Eps);
        }

        // The battle counts lines that pass close by as meeting; the contact is then the middle
        // of the two nearest points, with the gap between them.
        [Test]
        public void LinesPassingCloseBy_GiveTheMiddleOfTheNearestPoints()
        {
            // The same pair CrossStrokeContactTests.NearMissWithinThreshold uses: gap 5.
            StrokePoint[] near = { P(100, 5), P(100, 200) };
            Assert.IsTrue(StrokeAnalyzer.CrossStrokeContact(Horizontal, near));

            StrokeContact c = StrokeContactFinder.Find(Horizontal, near);
            Assert.IsTrue(c.Found);
            Assert.IsFalse(c.Crossed);
            Assert.AreEqual(5.0, c.Gap, Eps);
            Assert.AreEqual(100.0, c.AX, Eps);
            Assert.AreEqual(0.0, c.AY, Eps);
            Assert.AreEqual(100.0, c.BX, Eps);
            Assert.AreEqual(5.0, c.BY, Eps);
            Assert.AreEqual(100.0, c.X, Eps);
            Assert.AreEqual(2.5, c.Y, Eps);
            Assert.AreEqual(0.5, c.ParamA, Eps);
            Assert.AreEqual(0.0, c.ParamB, Eps);
        }

        [Test]
        public void ParallelLines_GiveTheGapBetweenThem()
        {
            StrokePoint[] above = { P(50, 30), P(150, 30) };
            StrokeContact c = StrokeContactFinder.Find(Horizontal, above);
            Assert.IsFalse(c.Crossed);
            Assert.AreEqual(30.0, c.Gap, Eps);
            Assert.AreEqual(15.0, c.Y, Eps);
        }

        [Test]
        public void SwappingTheStrokes_GivesTheSamePlace()
        {
            StrokePoint[] near = { P(100, 5), P(100, 200) };
            StrokeContact ab = StrokeContactFinder.Find(Horizontal, near);
            StrokeContact ba = StrokeContactFinder.Find(near, Horizontal);
            Assert.AreEqual(ab.X, ba.X, Eps);
            Assert.AreEqual(ab.Y, ba.Y, Eps);
            Assert.AreEqual(ab.Gap, ba.Gap, Eps);
            Assert.AreEqual(ab.ParamA, ba.ParamB, Eps);
            Assert.AreEqual(ab.ParamB, ba.ParamA, Eps);
        }

        // With several crossings, the first one along the first stroke's path.
        [Test]
        public void SlashThroughAThrustLoop_MeetsItWhereItFirstReachesIt()
        {
            StrokePoint[] loop = Loop(0, 0, 100);
            StrokePoint[] leftToRight = { P(-200, 0), P(200, 0) };
            StrokePoint[] rightToLeft = { P(200, 0), P(-200, 0) };

            StrokeContact fromLeft = StrokeContactFinder.Find(leftToRight, loop);
            Assert.IsTrue(fromLeft.Crossed);
            Assert.AreEqual(-100.0, fromLeft.X, 1e-3);
            Assert.AreEqual(0.0, fromLeft.Y, 1e-3);
            Assert.AreEqual(0.25, fromLeft.ParamA, 1e-3);
            // Half way round a loop drawn from its rightmost point.
            Assert.AreEqual(0.5, fromLeft.ParamB, 1e-3);

            StrokeContact fromRight = StrokeContactFinder.Find(rightToLeft, loop);
            Assert.IsTrue(fromRight.Crossed);
            Assert.AreEqual(100.0, fromRight.X, 1e-3);
            Assert.AreEqual(0.25, fromRight.ParamA, 1e-3);
        }

        // A slash that passes just outside a loop: the contact is between the loop and the slash,
        // and the loop's own nearest point is on the loop.
        [Test]
        public void SlashPassingJustOutsideALoop_MeetsItAtTheNearestPoint()
        {
            StrokePoint[] loop = Loop(0, 0, 100);
            StrokePoint[] above = { P(-150, 110), P(150, 110) };
            Assert.IsTrue(StrokeAnalyzer.CrossStrokeContact(above, loop), "within the battle's contact distance");

            StrokeContact c = StrokeContactFinder.Find(above, loop);
            Assert.IsFalse(c.Crossed);
            Assert.AreEqual(10.0, c.Gap, 1e-3);
            Assert.AreEqual(0.0, c.X, 1e-3);
            Assert.AreEqual(105.0, c.Y, 1e-3);
            Assert.AreEqual(100.0, Math.Sqrt(c.BX * c.BX + c.BY * c.BY), 1e-3, "B's point lies on the loop");
            Assert.AreEqual(0.25, c.ParamB, 1e-3, "a quarter of the way round");
        }

        [Test]
        public void StrokeWithoutSegments_HasNoContact()
        {
            Assert.IsFalse(StrokeContactFinder.Find(Horizontal, new StrokePoint[0]).Found);
            Assert.IsFalse(StrokeContactFinder.Find(new[] { P(1, 1) }, Horizontal).Found);
            Assert.IsFalse(StrokeContactFinder.Find(null, Horizontal).Found);
        }

        [Test]
        public void Threshold_IsThreePercentOfBothLengths()
        {
            StrokePoint[] near = { P(100, 5), P(100, 200) };
            Assert.AreEqual(200.0, StrokeContactFinder.PathLength(Horizontal), Eps);
            Assert.AreEqual(11.85, StrokeContactFinder.ContactThreshold(Horizontal, near), Eps);
        }

        // The finder never decides whether strokes met, but its distance has to tell the same
        // story as the battle's own check: over AI-generated strokes, "met" is exactly "the gap
        // is within the contact distance" (pairs within rounding of the limit are skipped).
        [Test]
        public void GapAgreesWithTheBattlesContactCheck_OnGeneratedStrokes()
        {
            const double band = 2.0;
            int met = 0, apart = 0, skipped = 0, crossed = 0;
            var difficulties = new[] { AiDifficulty.Easy, AiDifficulty.Normal, AiDifficulty.Hard };
            for (ulong seed = 1; seed <= 30; seed++)
            {
                foreach (AiDifficulty difficulty in difficulties)
                {
                    List<TechniqueStep> a = AiTechniqueGenerator.Generate(difficulty, seed);
                    List<TechniqueStep> b = AiTechniqueGenerator.Generate(difficulty, seed + 1000);
                    for (int turn = 0; turn < a.Count; turn++)
                    {
                        IReadOnlyList<StrokePoint> pa = a[turn].RawPoints, pb = b[turn].RawPoints;
                        bool contact = StrokeAnalyzer.CrossStrokeContact(pa, pb);
                        StrokeContact c = StrokeContactFinder.Find(pa, pb);
                        double threshold = StrokeContactFinder.ContactThreshold(pa, pb);
                        Assert.IsTrue(c.Found);
                        if (c.Crossed)
                        {
                            crossed++;
                            Assert.IsTrue(contact, $"crossing lines met (seed {seed}, {difficulty}, turn {turn})");
                        }
                        if (Math.Abs(c.Gap - threshold) < band)
                        {
                            skipped++;
                            continue;
                        }
                        Assert.AreEqual(contact, c.Gap <= threshold, $"seed {seed}, {difficulty}, turn {turn}: gap {c.Gap}, limit {threshold}");
                        if (contact) met++; else apart++;

                        // The contact point lies between the two nearest points, inside the frame.
                        Assert.That(c.X, Is.InRange(-InkFrame.HalfSize, InkFrame.HalfSize));
                        Assert.That(c.Y, Is.InRange(-InkFrame.HalfSize, InkFrame.HalfSize));
                        Assert.That(c.ParamA, Is.InRange(0.0, 1.0));
                        Assert.That(c.ParamB, Is.InRange(0.0, 1.0));
                    }
                }
            }

            Assert.Greater(met, 50, "pairs that met");
            Assert.Greater(apart, 50, "pairs that did not");
            Assert.Greater(crossed, 20, "pairs that crossed");
            Assert.Less(skipped, (met + apart) / 10, "pairs too close to the limit to compare");
        }

        // ---- InkFrame: the frame's edges are the picture's edges ----

        [Test]
        public void FrameEdges_LandOnThePictureEdges()
        {
            Assert.AreEqual(480.0, InkFrame.HalfSize, Eps);
            Assert.AreEqual(960.0, InkFrame.Size, Eps);
            Assert.AreEqual(0f, InkFrame.ToUnit(-480.0), 1e-6f);
            Assert.AreEqual(0.5f, InkFrame.ToUnit(0.0), 1e-6f);
            Assert.AreEqual(1f, InkFrame.ToUnit(480.0), 1e-6f);
            Assert.AreEqual(0f, InkFrame.ToUnit(Fixed.FromRaw(-StrokeUnits.FrameHalfCanvasRaw)), 1e-6f);
            Assert.AreEqual(1f, InkFrame.ToUnit(Fixed.FromRaw(StrokeUnits.FrameHalfCanvasRaw)), 1e-6f);
            Assert.AreEqual(0.75f, InkFrame.ToUnit(Fixed.FromInt(240)), 1e-6f);
        }

        // One mapping for every stroke: nothing is fitted to a stroke's own size, so a small
        // stroke stays small and two strokes keep their distance.
        [Test]
        public void Mapping_KeepsSizesAndDistances()
        {
            Assert.AreEqual(0.25f, InkFrame.LengthToUnit(240.0), 1e-6f);
            Assert.AreEqual(InkFrame.LengthToUnit(100.0), InkFrame.ToUnit(150.0) - InkFrame.ToUnit(50.0), 1e-6f);
            Assert.AreEqual(InkFrame.LengthToUnit(100.0), InkFrame.ToUnit(-300.0) - InkFrame.ToUnit(-400.0), 1e-6f);
        }

        // A player's stroke drawn at the frame's edge (4.5 cm frame, converted for battle) lands on the picture's edge.
        [Test]
        public void PlayerStrokeAtTheFrameEdge_LandsOnThePictureEdge()
        {
            long halfCm = StrokeUnits.FrameWidthCmRaw / 2;
            StrokePoint corner = StrokeUnits.CmToCanvas(new StrokePoint(halfCm, -halfCm));
            Assert.AreEqual(1f, InkFrame.ToUnit(corner.X), 1e-6f);
            Assert.AreEqual(0f, InkFrame.ToUnit(corner.Y), 1e-6f);
        }

        [Test]
        public void Centroid_IsTheMiddleOfALoop()
        {
            InkFrame.Centroid(Loop(120, -60, 80, 24), out double x, out double y);
            // The closing point repeats the first, pulling the mean a little toward it.
            Assert.AreEqual(120.0, x, 4.0);
            Assert.AreEqual(-60.0, y, 4.0);
            InkFrame.Centroid(null, out x, out y);
            Assert.AreEqual(0.0, x);
            Assert.AreEqual(0.0, y);
        }
    }
}
