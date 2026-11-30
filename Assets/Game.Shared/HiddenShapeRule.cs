using System.Collections.Generic;
using Game.Sim.Shape;
using Game.Sim.Stroke;

namespace Game.Shared
{
    // Which hidden technique a turn's shape is, judged on the points the turn is SAVED with
    // (the resampled stroke in frame centimetres, raw = cm * 1000). The workshop and the server
    // both call this, so a shape the workshop offers as a hidden technique is the shape the
    // server accepts. Shared by Game.Client (assembly reference) and the Cloud Code module
    // (source link); no engine code here.
    public static class HiddenShapeRule
    {
        public static ShapePoint[] ToShapePoints(IReadOnlyList<StrokePoint> savedPoints)
        {
            int count = savedPoints?.Count ?? 0;
            var shape = new ShapePoint[count];
            for (int i = 0; i < count; i++)
                shape[i] = new ShapePoint((int)savedPoints[i].X.Raw, (int)savedPoints[i].Y.Raw);
            return shape;
        }

        // The active hidden technique the shape is recognised as, or null.
        public static ShapeMatchResult? Recognize(IReadOnlyList<StrokePoint> savedPoints)
            => ShapeRecognizer.Recognize(ToShapePoints(savedPoints), ShapeTemplates.Active, ShapeRecognizer.DefaultThreshold);

        public static bool IsDrawnAs(IReadOnlyList<StrokePoint> savedPoints, string hiddenTechniqueId)
        {
            ShapeMatchResult? match = Recognize(savedPoints);
            return match.HasValue && match.Value.TemplateId == hiddenTechniqueId;
        }
    }
}
