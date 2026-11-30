using System.Collections.Generic;
using Game.Shared;
using Game.Sim.Ai;
using Game.Sim.Stroke;
using Game.Sim.Technique;
using NUnit.Framework;

namespace Game.Tests.Online
{
    // Game.Shared: the rules and content the game and the Cloud Code module share.
    public class SharedRulesTests
    {
        [Test]
        public void HiddenShape_IsJudgedOnTheSavedPoints()
        {
            // A closed triangle saved as 24 points (frame cm * 1000), apex up, anticlockwise.
            var pts = new List<StrokePoint>();
            (double x, double y)[] c = { (0, 1.1), (-0.95, -0.55), (0.95, -0.55), (0, 1.1) };
            for (int i = 0; i < 24; i++)
            {
                double t = i / 23.0 * 3;
                int seg = System.Math.Min(2, (int)t);
                double f = t - seg;
                pts.Add(new StrokePoint((long)((c[seg].x + (c[seg + 1].x - c[seg].x) * f) * 1000), (long)((c[seg].y + (c[seg + 1].y - c[seg].y) * f) * 1000)));
            }
            Assert.IsTrue(HiddenShapeRule.IsDrawnAs(pts, "triangle"));
            var shape = HiddenShapeRule.ToShapePoints(pts);
            Assert.AreEqual(24, shape.Length);
            Assert.AreEqual(pts[5].X.Raw, shape[5].X);

            var line = new List<StrokePoint> { new StrokePoint(-1000, 0), new StrokePoint(1000, 0) };
            Assert.IsFalse(HiddenShapeRule.IsDrawnAs(line, "triangle"));
        }

        [Test]
        public void AiPool_IsOneTableOfTen()
        {
            Assert.AreEqual(10, PvpAiPool.All.Length);
            Assert.AreEqual("무인 1호", PvpAiPool.NameOf(0));
            foreach ((AiDifficulty difficulty, ulong seed) in PvpAiPool.All)
                Assert.AreEqual(TechniqueBuilder.MaxTurns, AiTechniqueGenerator.Generate(difficulty, seed).Count);
        }
    }
}
