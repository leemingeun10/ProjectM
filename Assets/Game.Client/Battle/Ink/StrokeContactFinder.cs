using System;
using System.Collections.Generic;
using Game.Sim.Stroke;

namespace Game.Client.Battle.Ink
{
    // Where two strokes met, in the units the strokes are in (canvas units in a battle).
    public readonly struct StrokeContact
    {
        // False only when a stroke has fewer than 2 points.
        public readonly bool Found;
        // The lines really cross; otherwise they only pass close by.
        public readonly bool Crossed;
        // The contact point: the crossing, or the middle of the two nearest points.
        public readonly double X;
        public readonly double Y;
        // The nearest point on each stroke (both are the contact point when the lines cross).
        public readonly double AX;
        public readonly double AY;
        public readonly double BX;
        public readonly double BY;
        // Distance between those two points; 0 when the lines cross.
        public readonly double Gap;
        // How far along each stroke its nearest point is, 0..1 by length.
        public readonly double ParamA;
        public readonly double ParamB;

        public StrokeContact(bool crossed, double ax, double ay, double bx, double by, double paramA, double paramB)
        {
            Found = true;
            Crossed = crossed;
            AX = ax;
            AY = ay;
            BX = bx;
            BY = by;
            X = (ax + bx) * 0.5;
            Y = (ay + by) * 0.5;
            double dx = bx - ax, dy = by - ay;
            Gap = crossed ? 0.0 : Math.Sqrt(dx * dx + dy * dy);
            ParamA = paramA;
            ParamB = paramB;
        }
    }

    // Finds the point two recorded strokes met at, for display only. Whether they met is the
    // battle's call (TurnEvent.Reason, from StrokeAnalyzer.CrossStrokeContact); this never
    // overrules it and always answers with the nearest place, so it can be asked for any pair.
    //
    //   Lines that cross: the crossing. With several crossings, the first one along stroke A's
    //     path (pass the stroke that goes on through the contact as A: the cutting slash meets a
    //     thrust loop where it first reaches it).
    //   Lines that only pass close by: the two nearest points and the middle between them.
    //
    // No Unity types; plain doubles on the strokes' own coordinates.
    public static class StrokeContactFinder
    {
        private const double Epsilon = 1e-9;

        public static StrokeContact Find(IReadOnlyList<StrokePoint> a, IReadOnlyList<StrokePoint> b)
        {
            if (a == null || b == null || a.Count < 2 || b.Count < 2)
                return default;

            double[] lengthA = CumulativeLengths(a);
            double[] lengthB = CumulativeLengths(b);

            // First crossing along A.
            for (int i = 0; i < a.Count - 1; i++)
            {
                double bestT = double.MaxValue, bestU = 0;
                int bestJ = -1;
                for (int j = 0; j < b.Count - 1; j++)
                {
                    if (Intersect(a[i], a[i + 1], b[j], b[j + 1], out double t, out double u) && t < bestT)
                    {
                        bestT = t;
                        bestU = u;
                        bestJ = j;
                    }
                }
                if (bestJ < 0)
                    continue;

                double x = Lerp(X(a[i]), X(a[i + 1]), bestT);
                double y = Lerp(Y(a[i]), Y(a[i + 1]), bestT);
                return new StrokeContact(true, x, y, x, y,
                    Param(lengthA, i, bestT), Param(lengthB, bestJ, bestU));
            }

            // No crossing: the nearest pair of points over every pair of segments.
            double best = double.MaxValue;
            double ax = 0, ay = 0, bx = 0, by = 0, pa = 0, pb = 0;
            for (int i = 0; i < a.Count - 1; i++)
            {
                for (int j = 0; j < b.Count - 1; j++)
                {
                    // An endpoint of one segment against the other segment, all four ways.
                    for (int k = 0; k < 4; k++)
                    {
                        bool pointOnA = k < 2;
                        StrokePoint p = k == 0 ? a[i] : k == 1 ? a[i + 1] : k == 2 ? b[j] : b[j + 1];
                        StrokePoint s0 = pointOnA ? b[j] : a[i];
                        StrokePoint s1 = pointOnA ? b[j + 1] : a[i + 1];
                        double t = ClosestParam(p, s0, s1);
                        double cx = Lerp(X(s0), X(s1), t), cy = Lerp(Y(s0), Y(s1), t);
                        double dx = X(p) - cx, dy = Y(p) - cy;
                        double d = dx * dx + dy * dy;
                        if (d >= best)
                            continue;

                        best = d;
                        double pointT = k % 2;
                        if (pointOnA)
                        {
                            ax = X(p); ay = Y(p); bx = cx; by = cy;
                            pa = Param(lengthA, i, pointT); pb = Param(lengthB, j, t);
                        }
                        else
                        {
                            ax = cx; ay = cy; bx = X(p); by = Y(p);
                            pa = Param(lengthA, i, t); pb = Param(lengthB, j, pointT);
                        }
                    }
                }
            }

            // Touching without crossing (an endpoint resting on the other line) counts as crossed.
            return new StrokeContact(best <= Epsilon, ax, ay, bx, by, pa, pb);
        }

        public static double PathLength(IReadOnlyList<StrokePoint> points)
        {
            if (points == null || points.Count < 2)
                return 0.0;
            double[] lengths = CumulativeLengths(points);
            return lengths[lengths.Length - 1];
        }

        // The distance StrokeAnalyzer.CrossStrokeContact allows between two strokes that "met".
        public static double ContactThreshold(IReadOnlyList<StrokePoint> a, IReadOnlyList<StrokePoint> b)
            => (PathLength(a) + PathLength(b)) * StrokeAnalyzer.CrossContactThreshold.Raw / Fixed.Scale;

        private static double X(StrokePoint p) => p.X.Raw / (double)Fixed.Scale;
        private static double Y(StrokePoint p) => p.Y.Raw / (double)Fixed.Scale;
        private static double Lerp(double from, double to, double t) => from + (to - from) * t;

        private static double[] CumulativeLengths(IReadOnlyList<StrokePoint> points)
        {
            var lengths = new double[points.Count];
            for (int i = 1; i < points.Count; i++)
            {
                double dx = X(points[i]) - X(points[i - 1]), dy = Y(points[i]) - Y(points[i - 1]);
                lengths[i] = lengths[i - 1] + Math.Sqrt(dx * dx + dy * dy);
            }
            return lengths;
        }

        private static double Param(double[] lengths, int segment, double t)
        {
            double total = lengths[lengths.Length - 1];
            if (total <= 0.0)
                return 0.0;
            return (lengths[segment] + (lengths[segment + 1] - lengths[segment]) * t) / total;
        }

        // Proper crossing of segment a1-a2 with b1-b2: t along a, u along b. Parallel and
        // collinear pairs are left to the nearest-point search.
        private static bool Intersect(StrokePoint a1, StrokePoint a2, StrokePoint b1, StrokePoint b2, out double t, out double u)
        {
            double rx = X(a2) - X(a1), ry = Y(a2) - Y(a1);
            double sx = X(b2) - X(b1), sy = Y(b2) - Y(b1);
            double denominator = rx * sy - ry * sx;
            t = 0;
            u = 0;
            if (Math.Abs(denominator) < Epsilon)
                return false;

            double qx = X(b1) - X(a1), qy = Y(b1) - Y(a1);
            t = (qx * sy - qy * sx) / denominator;
            u = (qx * ry - qy * rx) / denominator;
            // A crossing exactly on a shared point must not slip between two segments by rounding.
            if (t < -Epsilon || t > 1.0 + Epsilon || u < -Epsilon || u > 1.0 + Epsilon)
                return false;
            t = t < 0.0 ? 0.0 : t > 1.0 ? 1.0 : t;
            u = u < 0.0 ? 0.0 : u > 1.0 ? 1.0 : u;
            return true;
        }

        private static double ClosestParam(StrokePoint p, StrokePoint s0, StrokePoint s1)
        {
            double sx = X(s1) - X(s0), sy = Y(s1) - Y(s0);
            double lengthSquared = sx * sx + sy * sy;
            if (lengthSquared <= 0.0)
                return 0.0;
            double t = ((X(p) - X(s0)) * sx + (Y(p) - Y(s0)) * sy) / lengthSquared;
            return t < 0.0 ? 0.0 : t > 1.0 ? 1.0 : t;
        }
    }
}
