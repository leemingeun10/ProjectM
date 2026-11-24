using System.Collections.Generic;
using Game.Sim.Stroke;

namespace Game.Client.Battle.Ink
{
    // Places battle strokes in the picture of the drawing frame: the frame's edges land on the
    // picture's edges (0 and 1 on both axes, y up), and every stroke uses this one mapping, so two
    // strokes sit in the picture exactly as the battle judged them. Unlike StrokeFitter, nothing is
    // fitted per stroke. No Unity types.
    public static class InkFrame
    {
        // Canvas units (not raw) from the frame's centre to its edge, and across it.
        public const double HalfSize = StrokeUnits.FrameHalfCanvasRaw / (double)Fixed.Scale;
        public const double Size = HalfSize * 2.0;

        // A canvas-unit coordinate (measured from the frame centre) as 0..1 across the frame.
        public static float ToUnit(double canvasUnits) => (float)((canvasUnits + HalfSize) / Size);

        public static float ToUnit(Fixed coordinate) => ToUnit(coordinate.Raw / (double)Fixed.Scale);

        // A length in canvas units as a fraction of the frame's side.
        public static float LengthToUnit(double canvasUnits) => (float)(canvasUnits / Size);

        // The centre of a stroke's points (a thrust loop's middle), in canvas units.
        public static void Centroid(IReadOnlyList<StrokePoint> points, out double x, out double y)
        {
            x = 0;
            y = 0;
            int count = points?.Count ?? 0;
            if (count == 0)
                return;
            for (int i = 0; i < count; i++)
            {
                x += points[i].X.Raw / (double)Fixed.Scale;
                y += points[i].Y.Raw / (double)Fixed.Scale;
            }
            x /= count;
            y /= count;
        }
    }
}
