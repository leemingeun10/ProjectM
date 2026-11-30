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
    }
}
