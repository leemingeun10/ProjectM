using UnityEngine;

namespace Game.Client.Ui
{
    // A procedural dry-brush stroke (white, shape in alpha) for the brush wipe and the loading
    // stroke: a long band with a blunt start, a dry tapering tail, bristle streaks along its
    // length and ragged edges. Made once and shared.
    public static class BrushTexture
    {
        private const int Width = 512;
        private const int Height = 128;

        private static Sprite sprite;

        public static Sprite Sprite
        {
            get
            {
                if (sprite == null)
                    sprite = Make();
                return sprite;
            }
        }

        private static Sprite Make()
        {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = "BrushStroke",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var pixels = new Color32[Width * Height];
            for (int x = 0; x < Width; x++)
            {
                float u = x / (Width - 1f);
                // Blunt attack, full body, long dry tail.
                float body = Mathf.SmoothStep(0f, 1f, u / 0.06f) * (u < 0.7f ? 1f : Mathf.Lerp(1f, 0.35f, (u - 0.7f) / 0.3f));
                float edgeTop = 0.5f + 0.47f * body + 0.025f * Mathf.PerlinNoise(u * 18f, 1.7f);
                float edgeBottom = 0.5f - 0.47f * body - 0.025f * Mathf.PerlinNoise(u * 21f, 5.3f);
                // Dryness grows toward the tail: bristle gaps open up.
                float dry = Mathf.Clamp01((u - 0.45f) / 0.55f);
                for (int y = 0; y < Height; y++)
                {
                    float v = y / (Height - 1f);
                    float inside = Mathf.Clamp01(Mathf.Min(v - edgeBottom, edgeTop - v) * 60f);
                    float bristle = Mathf.PerlinNoise(v * 40f, u * 2.2f + 3.1f);
                    float gap = Mathf.Clamp01((bristle - (1f - dry * 0.75f)) * 6f);
                    float a = inside * (1f - gap) * (0.9f + 0.1f * Mathf.PerlinNoise(u * 60f, v * 30f));
                    pixels[y * Width + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, Width, Height), new Vector2(0f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
    }
}
