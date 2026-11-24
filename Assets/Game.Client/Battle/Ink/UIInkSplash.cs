using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Battle.Ink
{
    // Ink thrown at one point of the duel frame: a blot that lands at once, and drops flung out
    // from it with thin trails. Drawn entirely as a mesh (no texture). The rect is the frame.
    //
    // Like UIInkDuelStroke it keeps no time: Progress (0..1) is set from outside every frame, and
    // the same seed always gives the same splash, so a paused or restarted turn looks the same.
    [RequireComponent(typeof(CanvasRenderer))]
    public class UIInkSplash : Graphic
    {
        private const int BlotSegments = 28;
        private const int DropSegments = 8;

        private Vector2 center;      // frame units, 0..1
        private float radius;        // of the blot, in rect pixels
        private int drops;
        private int seed;
        private float progress;
        private bool shown;

        // center: frame units (0..1, y up). radius: the blot's radius as a fraction of the frame's side.
        public void Show(Vector2 centerUnit, float radiusUnit, int dropCount, int splashSeed)
        {
            center = centerUnit;
            radius = radiusUnit;
            drops = dropCount;
            seed = splashSeed;
            progress = 0f;
            shown = true;
            SetVerticesDirty();
        }

        public void Hide()
        {
            if (!shown)
                return;
            shown = false;
            SetVerticesDirty();
        }

        // 0 = nothing yet, 1 = fully thrown and settled.
        public float Progress
        {
            get => progress;
            set
            {
                float clamped = Mathf.Clamp01(value);
                if (Mathf.Approximately(clamped, progress))
                    return;
                progress = clamped;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!shown || progress <= 0f)
                return;

            Rect r = rectTransform.rect;
            Vector2 origin = new Vector2(r.xMin + center.x * r.width, r.yMin + center.y * r.height);
            float blot = radius * Mathf.Min(r.width, r.height);
            // The blot lands in the first third; the drops keep flying, slowing as they go.
            float land = EaseOut(Mathf.Clamp01(progress * 3f));
            float fly = EaseOut(progress);

            for (int i = 0; i < drops; i++)
            {
                float angle = Random01(i, 0) * Mathf.PI * 2f;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float distance = blot * (1.3f + 2.3f * Random01(i, 1)) * fly;
                float size = blot * (0.10f + 0.20f * Random01(i, 2)) * (1f - 0.35f * progress);
                Vector2 position = origin + direction * distance;

                // A thin trail from the blot's rim out to the drop, drying as the drop slows.
                Color trail = color;
                trail.a *= 0.55f * (1f - progress);
                AddTrail(vh, origin + direction * blot * 0.6f, position, size * 0.9f, trail);
                AddBlob(vh, position, size, i + 1, color, 0f, DropSegments);
            }

            AddBlob(vh, origin, blot * land, 0, color, 0.22f, BlotSegments);
        }

        // A soft-edged disc; irregular > 0 makes its outline uneven (the blot).
        private void AddBlob(VertexHelper vh, Vector2 position, float size, int index, Color fill, float irregular, int segments)
        {
            if (size <= 0.01f)
                return;

            int baseIndex = vh.currentVertCount;
            Color edge = fill;
            edge.a = 0f;
            UIVertex v = UIVertex.simpleVert;
            v.color = fill;
            v.position = position;
            vh.AddVert(v);
            for (int s = 0; s < segments; s++)
            {
                float angle = 2f * Mathf.PI * s / segments;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                // A slow wobble round the rim (not per-vertex noise, which reads as a star).
                float phase = Random01(index, 3) * Mathf.PI * 2f;
                float rim = size * (1f + irregular * (0.6f * Mathf.Sin(3f * angle + phase) + 0.4f * Mathf.Sin(5f * angle + 2.3f * phase)));
                v.color = fill;
                v.position = position + direction * rim * 0.82f;
                vh.AddVert(v);
                v.color = edge;
                v.position = position + direction * rim * 1.12f;
                vh.AddVert(v);
            }

            for (int s = 0; s < segments; s++)
            {
                int inner = baseIndex + 1 + s * 2;
                int nextInner = baseIndex + 1 + (s + 1) % segments * 2;
                vh.AddTriangle(baseIndex, inner, nextInner);
                vh.AddTriangle(inner, inner + 1, nextInner + 1);
                vh.AddTriangle(inner, nextInner + 1, nextInner);
            }
        }

        // A sliver from a point (width 0) widening to the drop.
        private static void AddTrail(VertexHelper vh, Vector2 from, Vector2 to, float width, Color fill)
        {
            Vector2 along = to - from;
            if (along.sqrMagnitude < 1e-6f || fill.a <= 0f)
                return;
            Vector2 normal = new Vector2(-along.y, along.x).normalized * (width * 0.5f);
            int baseIndex = vh.currentVertCount;
            UIVertex v = UIVertex.simpleVert;
            v.color = fill;
            v.position = from;
            vh.AddVert(v);
            v.position = to - normal;
            vh.AddVert(v);
            v.position = to + normal;
            vh.AddVert(v);
            vh.AddTriangle(baseIndex, baseIndex + 1, baseIndex + 2);
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

        // Repeatable pseudo-random 0..1 from the seed and two indices.
        private float Random01(int index, int channel)
        {
            float x = Mathf.Sin(seed * 12.9898f + index * 78.233f + channel * 37.719f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }
    }
}
