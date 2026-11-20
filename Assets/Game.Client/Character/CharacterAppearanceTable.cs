using System;
using UnityEngine;

namespace Game.Client.Character
{
    // Story progress -> appearance (외형), as data. One row per appearance, in rising order of
    // fromClearedStages; add a row to add an appearance at any stage. Which row applies is decided
    // by AppearanceRules.
    [CreateAssetMenu(menuName = "ProjectM/Character Appearance Table", fileName = "CharacterAppearances")]
    public class CharacterAppearanceTable : ScriptableObject
    {
        [Serializable]
        public struct Row
        {
            [Tooltip("Worn once this many story stages are cleared.")]
            public int fromClearedStages;
            public string displayName;
            [Tooltip("Humanoid model in its bind T-pose, root at the feet, facing +Z.")]
            public GameObject prefab;
            [Tooltip("Colour the model is given at runtime (its darker materials stay darker). The material assets are not modified.")]
            public Color tint;
        }

        [SerializeField] private Row[] rows = Array.Empty<Row>();

        public int Count => rows.Length;

        public Row this[int index] => rows[index];

        public int[] Thresholds()
        {
            var thresholds = new int[rows.Length];
            for (int i = 0; i < rows.Length; i++)
                thresholds[i] = rows[i].fromClearedStages;
            return thresholds;
        }

        // Throws AppearanceTableException if the table is empty or out of order.
        public int IndexFor(int clearedStages) => AppearanceRules.IndexFor(Thresholds(), clearedStages);

        public void SetRows(Row[] newRows) => rows = newRows ?? Array.Empty<Row>();
    }
}
