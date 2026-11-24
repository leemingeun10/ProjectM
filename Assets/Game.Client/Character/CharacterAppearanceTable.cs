using System;
using Game.Client.Story;
using UnityEngine;

namespace Game.Client.Character
{
    // Story progress -> appearance (외형), as data. One row per appearance, in story order: a row
    // names the story chapter it is worn from, and is put on when that chapter's first stage is
    // the one to play. Where that is comes from the story data, not from a number kept here.
    // Which row applies is decided by AppearanceRules.
    [CreateAssetMenu(menuName = "ProjectM/Character Appearance Table", fileName = "CharacterAppearances")]
    public class CharacterAppearanceTable : ScriptableObject
    {
        [Serializable]
        public struct Row
        {
            [Tooltip("Label of the story chapter (StoryChapter.label, e.g. \"2장\") whose first stage puts this appearance on once it is the stage to play. Empty = worn from the very start.")]
            public string fromChapter;
            public string displayName;
            [Tooltip("Humanoid model in its bind T-pose, root at the feet, facing +Z.")]
            public GameObject prefab;
            [Tooltip("Colour the model is given at runtime (its darker materials stay darker). The material assets are not modified.")]
            public Color tint;
        }

        [SerializeField] private Row[] rows = Array.Empty<Row>();

        public int Count => rows.Length;

        public Row this[int index] => rows[index];

        // The cleared-stage count each row is worn from, read from the story: the position of its
        // chapter's first stage. Throws AppearanceTableException for a chapter the story lacks.
        public int[] Thresholds(StoryBook book)
        {
            var labels = new string[rows.Length];
            for (int i = 0; i < rows.Length; i++)
                labels[i] = rows[i].fromChapter;
            return AppearanceRules.Thresholds(book, labels);
        }

        // Throws AppearanceTableException if the table is empty, out of story order, or names a
        // chapter the story does not have.
        public int IndexFor(StoryBook book, int clearedStages) => AppearanceRules.IndexFor(Thresholds(book), clearedStages);

        public void SetRows(Row[] newRows) => rows = newRows ?? Array.Empty<Row>();
    }
}
