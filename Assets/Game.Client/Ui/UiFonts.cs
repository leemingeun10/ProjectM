using TMPro;
using UnityEngine;

namespace Game.Client.Ui
{
    public enum UiFace
    {
        Body,
        Title,
        Brush,
    }

    public static class UiFonts
    {
        public const string ResourcePath = "UiFontSet";

        private static UiFontSet set;
        private static Font builtin;

        private static UiFontSet Set
        {
            get
            {
                if (set == null)
                    set = Resources.Load<UiFontSet>(ResourcePath);
                return set;
            }
        }

        // Null when the set is missing; TextMeshPro then uses its default font.
        public static TMP_FontAsset Get(UiFace face)
        {
            UiFontSet s = Set;
            if (s == null)
                return null;
            switch (face)
            {
                case UiFace.Title: return s.title != null ? s.title : s.body;
                case UiFace.Brush: return s.brush != null ? s.brush : s.body;
                default: return s.body;
            }
        }

        public static Font Legacy
        {
            get
            {
                UiFontSet s = Set;
                if (s != null && s.legacyBody != null)
                    return s.legacyBody;
                if (builtin == null)
                    builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return builtin;
            }
        }
    }
}
