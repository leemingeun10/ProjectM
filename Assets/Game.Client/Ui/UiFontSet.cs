using TMPro;
using UnityEngine;

namespace Game.Client.Ui
{
    // The game's three faces (all SIL OFL, from Google Fonts; licences next to each file under
    // Assets/Fonts): Noto Sans KR for body text, Noto Serif KR for titles, Nanum Brush Script for
    // verdict words and large decorative titles. legacyBody is the same body face for the uGUI
    // Text widgets that are not on TextMeshPro yet, so no screen falls back to the OS font.
    [CreateAssetMenu(menuName = "ProjectM/UI Font Set", fileName = "UiFontSet")]
    public class UiFontSet : ScriptableObject
    {
        public TMP_FontAsset body;
        public TMP_FontAsset title;
        public TMP_FontAsset brush;
        public Font legacyBody;
    }
}
