using System.Collections.Generic;
using Game.Sim.Stroke;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Battle.Ink
{
    // One side's stroke of a turn, drawn large as a brush line inside the duel frame. The rect is
    // the frame: a stroke's points are placed by InkFrame, never fitted to the stroke itself.
    //
    // The look is set from outside every frame (BattleInkOverlay), so nothing here keeps time:
    //   Reveal    how much of the stroke is drawn, 0..1 along its length
    //   Emphasis  0..1, a winning stroke grows heavier and darker
    //   Alpha     overall opacity
    //   Bleed     0..1, the line spreads and thins out to nothing
    //   BreakAt / BreakGap  a cut opened around a point along the stroke (BreakAt < 0: none)
    //   GhostFrom  the stroke past this point is only a pale trace: where it would have gone
    //              had it not been stopped (GhostFrom < 0: none)
    //
    // The mesh is rebuilt from fixed buffers: no list is allocated while drawing.
    [RequireComponent(typeof(CanvasRenderer))]
    public class UIInkDuelStroke : Graphic
    {
        // Points the stroke is resampled to, evenly spaced along its length.
        private const int SampleCount = 72;
        // Fraction of the length over which the brush tip and the edges of a cut come to a point.
        private const float TipTaper = 0.05f;

        [SerializeField] private float thickness = 16f;

        private readonly Vector2[] samples = new Vector2[SampleCount];
        private float[] lengthBuffer = new float[32];
        private bool hasStroke;
        private float reveal;
        private float emphasis;
        private float alpha = 1f;
        private float bleed;
        private float breakAt = -1f;
        private float breakGap;
        private float ghostFrom = -1f;

        // Opacity of the part of a stopped stroke past the point it was stopped at.
        private const float GhostAlpha = 0.3f;

        public float Thickness
        {
            get => thickness;
            set { thickness = value; SetVerticesDirty(); }
        }

        public bool HasStroke => hasStroke;

        public float Reveal { get => reveal; set => Set(ref reveal, Mathf.Clamp01(value)); }
        public float Emphasis { get => emphasis; set => Set(ref emphasis, Mathf.Clamp01(value)); }
        public float Alpha { get => alpha; set => Set(ref alpha, Mathf.Clamp01(value)); }
        public float Bleed { get => bleed; set => Set(ref bleed, Mathf.Clamp01(value)); }
        public float BreakAt { get => breakAt; set => Set(ref breakAt, value); }
        public float BreakGap { get => breakGap; set => Set(ref breakGap, Mathf.Max(0f, value)); }
        public float GhostFrom { get => ghostFrom; set => Set(ref ghostFrom, value); }

        private void Set(ref float field, float value)
        {
            if (Mathf.Approximately(field, value))
                return;
            field = value;
            SetVerticesDirty();
        }

        // The stroke in battle (canvas) units, or null for none. Resets the look to "nothing drawn yet".
        public void SetStroke(IReadOnlyList<StrokePoint> points)
        {
            hasStroke = Resample(points);
            reveal = 0f;
            emphasis = 0f;
            alpha = 1f;
            bleed = 0f;
            breakAt = -1f;
            breakGap = 0f;
            ghostFrom = -1f;
            SetVerticesDirty();
        }

        // Fills samples with SampleCount points evenly spaced along the stroke, in frame units (0..1).
        private bool Resample(IReadOnlyList<StrokePoint> points)
        {
            int count = points?.Count ?? 0;
            if (count == 0)
                return false;

            if (lengthBuffer.Length < count)
                lengthBuffer = new float[count];
            float total = 0f;
            lengthBuffer[0] = 0f;
            for (int i = 1; i < count; i++)
            {
                total += Vector2.Distance(Unit(points[i - 1]), Unit(points[i]));
                lengthBuffer[i] = total;
            }

            int segment = 0;
            for (int i = 0; i < SampleCount; i++)
            {
                if (count == 1 || total <= 0f)
                {
                    samples[i] = Unit(points[0]);
                    continue;
                }

                float target = total * i / (SampleCount - 1);
                while (segment < count - 2 && lengthBuffer[segment + 1] < target)
                    segment++;
                float from = lengthBuffer[segment], to = lengthBuffer[segment + 1];
                float t = to > from ? (target - from) / (to - from) : 0f;
                samples[i] = Vector2.Lerp(Unit(points[segment]), Unit(points[segment + 1]), t);
            }
            return true;
        }

        private static Vector2 Unit(StrokePoint p) => new Vector2(InkFrame.ToUnit(p.X), InkFrame.ToUnit(p.Y));

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!hasStroke || reveal <= 0f || alpha <= 0f || bleed >= 1f)
                return;

            Rect r = rectTransform.rect;
            float head = reveal * (SampleCount - 1);
            int whole = Mathf.Min(Mathf.FloorToInt(head), SampleCount - 1);
            bool tip = whole < SampleCount - 1 && head > whole;
            int sections = whole + 1 + (tip ? 1 : 0);

            bool previous = false;
            for (int s = 0; s < sections; s++)
            {
                bool isTip = tip && s == sections - 1;
                float u = isTip ? reveal : (float)s / (SampleCount - 1);
                // Inside the cut nothing is drawn; the strip starts again on its far side.
                if (breakAt >= 0f && Mathf.Abs(u - breakAt) < breakGap)
                {
                    previous = false;
                    continue;
                }

                Vector2 point = SampleAt(s, isTip, head, whole);
                Vector2 before = SampleAt(Mathf.Max(0, s - 1), false, head, whole);
                Vector2 after = s + 1 < sections ? SampleAt(s + 1, tip && s + 1 == sections - 1, head, whole) : point;
                Vector2 direction = after - before;
                direction = direction.sqrMagnitude > 1e-12f ? direction.normalized : Vector2.right;
                Vector2 normal = new Vector2(-direction.y, direction.x);

                AddSection(vh, new Vector2(r.xMin + point.x * r.width, r.yMin + point.y * r.height), normal, u, previous);
                previous = true;
            }
        }

        private Vector2 SampleAt(int section, bool isTip, float head, int whole)
            => isTip ? Vector2.Lerp(samples[whole], samples[whole + 1], head - whole) : samples[section];

        // Four vertices across the line: a solid core between two soft edges.
        private void AddSection(VertexHelper vh, Vector2 position, Vector2 normal, float u, bool joinToPrevious)
        {
            // The brush lands fast, thins toward its end, and comes to a point at the moving tip
            // and at the edges of a cut.
            float attack = Mathf.Clamp01(0.5f + u * 9f);
            float tail = Mathf.Lerp(1f, 0.45f, u * u);
            float point = Mathf.Clamp01((reveal - u) / TipTaper + 0.25f);
            if (breakAt >= 0f)
                point *= Mathf.Clamp01((Mathf.Abs(u - breakAt) - breakGap) / TipTaper + 0.2f);

            float half = thickness * 0.5f * attack * tail * point * (0.8f + 0.45f * emphasis) * (1f + 2.4f * bleed);
            float feather = 1.5f + 7f * bleed;
            Color core = color;
            // The canvas blends in linear space, where a little transparency already pales ink a
            // lot: the line stays nearly opaque and is made heavier by width instead.
            core.a *= alpha * Mathf.Lerp(0.93f, 1f, emphasis) * (1f - bleed);
            if (ghostFrom >= 0f && u > ghostFrom)
                core.a *= Mathf.Lerp(1f, GhostAlpha, Mathf.Clamp01((u - ghostFrom) / 0.03f));
            Color edge = core;
            edge.a = 0f;

            UIVertex v = UIVertex.simpleVert;
            v.color = edge;
            v.position = position - normal * (half + feather);
            vh.AddVert(v);
            v.color = core;
            v.position = position - normal * half;
            vh.AddVert(v);
            v.position = position + normal * half;
            vh.AddVert(v);
            v.color = edge;
            v.position = position + normal * (half + feather);
            vh.AddVert(v);

            if (!joinToPrevious)
                return;
            int k = vh.currentVertCount - 4;
            for (int i = 0; i < 3; i++)
            {
                vh.AddTriangle(k - 4 + i, k - 3 + i, k + 1 + i);
                vh.AddTriangle(k - 4 + i, k + 1 + i, k + i);
            }
        }
    }
}
