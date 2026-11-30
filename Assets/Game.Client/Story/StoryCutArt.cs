using UnityEngine;

namespace Game.Client.Story
{
    // How a story cut finds its illustration, and how the illustration sits in the cut screen's
    // square. The story data is not involved: a cut is named by its stage and its place among that
    // stage's cuts, which the data already has (StoryStage.id, StoryEntry.cut).
    public static class StoryCutArt
    {
        // The catalog key of a cut: "<stage id>/<cut number>", the number counted from 1 as the
        // script's "컷:" line lists them ("0-0/1", "1-2/2", "E-3/3").
        public static string Key(string stageId, int cutIndex) => $"{stageId}/{cutIndex + 1}";

        // Splits a key made by Key. False for anything else (the catalog may hold other keys).
        public static bool TryParseKey(string key, out string stageId, out int cutIndex)
        {
            stageId = null;
            cutIndex = -1;
            if (string.IsNullOrEmpty(key))
                return false;
            int slash = key.LastIndexOf('/');
            if (slash <= 0 || slash == key.Length - 1)
                return false;
            if (!int.TryParse(key.Substring(slash + 1), out int number) || number < 1)
                return false;
            stageId = key.Substring(0, slash);
            cutIndex = number - 1;
            return true;
        }

        // The part of a texture (as a RawImage.uvRect) that fills a box of another shape without
        // stretching: the texture covers the box and what sticks out is cut off evenly on both
        // sides. A texture of the box's own shape is shown whole.
        public static Rect CoverUv(float textureWidth, float textureHeight, float boxWidth, float boxHeight)
        {
            if (textureWidth <= 0f || textureHeight <= 0f || boxWidth <= 0f || boxHeight <= 0f)
                return new Rect(0f, 0f, 1f, 1f);
            float texture = textureWidth / textureHeight;
            float box = boxWidth / boxHeight;
            if (texture > box)
            {
                float width = box / texture;
                return new Rect((1f - width) * 0.5f, 0f, width, 1f);
            }
            float height = texture / box;
            return new Rect(0f, (1f - height) * 0.5f, 1f, height);
        }

        // One slow breath of the drift below, in seconds.
        public const float DriftPeriod = 48f;
        // How far the picture is drawn in at full strength (a fraction of its width).
        public const float DriftAmount = 0.06f;

        // A picture that stays on screen for many lines should not look like a frozen frame: the
        // shown part closes in a little and back again, very slowly, sliding slightly sideways.
        // uv is the part shown at rest (CoverUv); seconds is how long this picture has been up;
        // strength 0..1 scales the movement (0 = none). At seconds 0 the result is uv itself, so a
        // new picture never jumps, and the result always lies inside uv with uv's own shape.
        public static Rect DriftUv(Rect uv, float seconds, float strength)
        {
            strength = Mathf.Clamp01(strength);
            if (strength <= 0f || seconds <= 0f)
                return uv;
            float phase = seconds * 2f * Mathf.PI / DriftPeriod;
            float closeIn = 0.5f - 0.5f * Mathf.Cos(phase);
            float scale = 1f - DriftAmount * strength * closeIn;
            float width = uv.width * scale;
            float height = uv.height * scale;
            // Where the smaller window sits in the room it freed: centred at first, then swaying.
            float sway = 0.5f + 0.5f * Mathf.Sin(phase / 1.5f);
            return new Rect(uv.x + (uv.width - width) * sway, uv.y + (uv.height - height) * 0.5f, width, height);
        }
    }
}
