using Game.Client.Field;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    // The story map's walk is played at the rate that makes its stride cover the ground the
    // protagonist actually moves over (no sliding feet).
    public class FieldFigureRateTests
    {
        [Test]
        public void Rate_IsTheMoveSpeedOverTheClipsOwnSpeedTimesTheBodySize()
        {
            // A walk covering 1.037 humanoid units a second on a body of 1.1 m per unit covers
            // 1.1407 m a second at rate 1, so 3.6 m/s needs about 3.16x.
            Assert.AreEqual(3.6f / (1.037f * 1.1f), FieldFigure.RateFor(3.6f, 1.037f, 1.1f), 1e-5f);
            Assert.AreEqual(1f, FieldFigure.RateFor(1.037f * 1.1f, 1.037f, 1.1f), 1e-5f);
        }

        [Test]
        public void Rate_StandingStill_IsZero()
        {
            Assert.AreEqual(0f, FieldFigure.RateFor(0f, 1.037f, 1f));
            Assert.AreEqual(0f, FieldFigure.RateFor(-1f, 1.037f, 1f));
        }

        [Test]
        public void Rate_UnknownClipSpeedOrSize_PlaysAsImported()
        {
            Assert.AreEqual(1f, FieldFigure.RateFor(3.6f, 0f, 1f));
            Assert.AreEqual(1f, FieldFigure.RateFor(3.6f, 1.037f, 0f));
        }

        // ---- Where the feet stand ----

        [Test]
        public void Surface_OnLevelGround_IsTheFloor()
        {
            FieldMap map = FieldMaps.Chapter3();
            Assert.AreEqual(FieldRules.HeightAt(map, 0f, 2f), FieldRules.SurfaceAt(map, 0f, 2f), 1e-6f);
            Assert.AreEqual(FieldRules.HeightAt(map, 0f, 25f), FieldRules.SurfaceAt(map, 0f, 25f), 1e-6f);
        }

        [Test]
        public void Surface_OnTheSteps_IsTheTopOfTheStepUnderTheFoot()
        {
            // 3장's first flight: z 5..10, rising 0 -> 2.2.
            FieldMap map = FieldMaps.Chapter3();
            var flight = new FieldRect(-2f, 2f, 5f, 10f, FieldGround.Steps, 0f, 2.2f);
            float run = flight.Depth / flight.StepCount;
            for (float z = 5.01f; z < 10f; z += 0.05f)
            {
                float slope = FieldRules.HeightAt(map, 0f, z);
                float top = FieldRules.SurfaceAt(map, 0f, z);
                // The step's top, or the slope where the slope runs just over a step's front edge.
                Assert.AreEqual(Mathf.Max(slope, flight.StepTopAt(z)), top, 1e-5f, $"z {z}");
                // Never under the slope the body moves on, at most a lift plus half a riser above.
                Assert.GreaterOrEqual(top, slope - 1e-5f, $"z {z}");
                Assert.LessOrEqual(top - slope, FieldRect.StepLift + 0.5f * run * 2.2f / 5f + 1e-4f, $"z {z}");
            }
        }

        // The walk keeps the rate it had at 1.8 m/s (about 1.91x for the 1-3장 protagonist,
        // clip speed 0.91, humanScale ~1.035) whatever the map's move speed is.
        [Test]
        public void WalkRate_IsFixedToTheWalkClipPace_NotTheMoveSpeed()
        {
            Assert.AreEqual(1.8f, FieldTuning.WalkClipPace);
            Assert.AreEqual(3.6f, FieldTuning.MoveSpeed);
            Assert.AreEqual(1.8f / (0.91f * 1.035f), FieldFigure.WalkRateFor(1f, 0.91f, 1.035f), 1e-5f);
            Assert.AreEqual(1.91f, FieldFigure.WalkRateFor(1f, 0.91f, 1.035f), 0.01f);
            Assert.AreEqual(0.5f * FieldFigure.WalkRateFor(1f, 0.91f, 1.035f), FieldFigure.WalkRateFor(0.5f, 0.91f, 1.035f), 1e-5f);
            Assert.AreEqual(0f, FieldFigure.WalkRateFor(0f, 0.91f, 1.035f));
        }

        // The walk replaces standing by 0.3 m/s of real ground speed (kept at the 3.6 m/s pace).
        [Test]
        public void WalkIn_StaysAtAThirdOfAMetrePerSecond()
        {
            Assert.AreEqual(0.3f, FieldFigure.WalkInSpeed);
        }

        [Test]
        public void Rate_ScalesWithSpeed()
        {
            float half = FieldFigure.RateFor(FieldTuning.MoveSpeed * 0.5f, 1.037f, 1f);
            float full = FieldFigure.RateFor(FieldTuning.MoveSpeed, 1.037f, 1f);
            Assert.AreEqual(full * 0.5f, half, 1e-5f);
        }
    }
}
