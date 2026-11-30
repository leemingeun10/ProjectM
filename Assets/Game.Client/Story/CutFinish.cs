using UnityEngine;

namespace Game.Client.Story
{
    // The finish every story cut is shown under: one layer laid over the illustration, the same
    // for all cuts, so pictures that came out with slightly different colours read as one set.
    // It is a wash of warm paper colour (lowers saturation and contrast a little, a weak colour
    // correction) with the grain of hanji on it: lighter fibre streaks and a few dark flecks.
    // The illustration files are not changed. How strong it is belongs to the cut screen
    // (StoryStagePlayer.FinishStrength), which fades this layer as a whole.
    //
    // The pattern is worked out from the pixel position alone (no random source), so it is the
    // same on every device and every run, and it tiles.
    public static class CutFinish
    {
        public const int Size = 512;
        // How many times the pattern repeats across the cut: about one texel per screen pixel on a
        // 1080-wide phone.
        public const float Tiling = 2f;

        // Warm paper, and the fleck colour (a brownish ink).
        public static readonly Color32 Paper = new Color32(238, 226, 200, 255);
        public static readonly Color32 Fleck = new Color32(92, 74, 54, 255);

        // Alpha of the plain wash, how much mottling moves it, what a fibre adds, and a fleck's own.
        public const float WashAlpha = 0.10f;
        public const float MottleAlpha = 0.04f;
        public const float FibreAlpha = 0.16f;
        public const float FleckAlpha = 0.22f;
        // The strongest the layer gets anywhere (a fibre on the densest wash).
        public const float MaxAlpha = WashAlpha + MottleAlpha + FibreAlpha;

        private static Texture2D texture;

        public static Texture2D Texture
        {
            get
            {
                if (texture == null)
                    texture = Make();
                return texture;
            }
        }

        // One pixel of the pattern. x and y wrap at Size.
        public static Color32 Sample(int x, int y)
        {
            x = ((x % Size) + Size) % Size;
            y = ((y % Size) + Size) % Size;

            if (Hash(x, y, 7) > 0.9985f)
                return new Color32(Fleck.r, Fleck.g, Fleck.b, (byte)Mathf.RoundToInt(FleckAlpha * 255f));

            // Clouds a few fingers wide.
            float mottle = Noise(x, y, 8, 8, 1) * 2f - 1f;
            // Fibres: noise stretched along one axis, in two directions, kept only where it peaks.
            float along = Noise(x, y, 6, 96, 2);
            float across = Noise(x, y, 128, 10, 3);
            float fibre = Mathf.Max(Peak(along), Peak(across));
            // The paper's tooth, pixel by pixel.
            float tooth = (Hash(x, y, 4) - 0.5f) * 0.03f;

            float alpha = WashAlpha + MottleAlpha * mottle + FibreAlpha * fibre + tooth;
            alpha = Mathf.Clamp(alpha, 0f, MaxAlpha);
            return new Color32(Paper.r, Paper.g, Paper.b, (byte)Mathf.RoundToInt(alpha * 255f));
        }

        private static float Peak(float value) => Mathf.Clamp01((value - 0.72f) / 0.2f);

        // Value noise with cellsX by cellsY cells across the pattern; wraps at the pattern's edge.
        private static float Noise(int x, int y, int cellsX, int cellsY, int seed)
        {
            float fx = x * cellsX / (float)Size;
            float fy = y * cellsY / (float)Size;
            int x0 = (int)fx, y0 = (int)fy;
            float tx = fx - x0, ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            int x1 = (x0 + 1) % cellsX, y1 = (y0 + 1) % cellsY;
            float a = Mathf.Lerp(Hash(x0, y0, seed), Hash(x1, y0, seed), tx);
            float b = Mathf.Lerp(Hash(x0, y1, seed), Hash(x1, y1, seed), tx);
            return Mathf.Lerp(a, b, ty);
        }

        // 0..1 from two integers and a seed (an integer mix, the same everywhere).
        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)seed * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        private static Texture2D Make()
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "CutFinish",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                    pixels[y * Size + x] = Sample(x, y);
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }
    }
}
