using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.Client.Ui
{
    public enum UiButtonKind
    {
        // Vermilion fill: the one main action on a screen.
        Primary,
        // Dark fill with a gold inner frame: secondary actions.
        Secondary,
        // A tab in a tab row; its selected look is set with SetTabSelected.
        Tab,
        // Small dark chip with a dim gold frame: utility actions.
        Chip,
    }

    // Shared, code-built UI parts on TextMeshPro and InkTheme: labels, buttons, panels and the
    // placing helpers. Sizes are in canvas units of the 1080x1920 reference; anything pressable
    // is at least MinTouch tall.
    public static class UiKit
    {
        public const float MinTouch = 120f;
        public const string UnderlineName = "TabUnderline";

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static Image Image(Transform parent, string name, Color color, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        public static TextMeshProUGUI Label(Transform parent, string name, string text, float size, Color color,
            UiFace face = UiFace.Body, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = UiFonts.Get(face);
            if (font != null)
                label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.richText = true;
            return label;
        }

        public static Button Button(Transform parent, string name, string text, UiButtonKind kind, UnityAction onClick, float fontSize = 40f)
        {
            Image image = Image(parent, name, Color.white, raycast: true);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;

            Color fill, textColor, frame;
            switch (kind)
            {
                case UiButtonKind.Primary:
                    fill = InkTheme.Vermilion;
                    textColor = InkTheme.TextLight;
                    frame = new Color(1f, 0.9f, 0.75f, 0.35f);
                    break;
                case UiButtonKind.Tab:
                    fill = InkTheme.InkPanel;
                    textColor = InkTheme.TextMuted;
                    frame = Color.clear;
                    break;
                case UiButtonKind.Chip:
                    fill = InkTheme.InkPanel;
                    textColor = InkTheme.TextLight;
                    frame = InkTheme.GoldDim;
                    break;
                default:
                    fill = InkTheme.InkPanelLight;
                    textColor = InkTheme.TextLight;
                    frame = InkTheme.Gold;
                    break;
            }
            InkStyle.SetFill(button, fill);
            if (frame.a > 0f)
                InkStyle.EnsureBorder(image.rectTransform, frame, kind == UiButtonKind.Chip ? 4f : 6f);

            TextMeshProUGUI label = Label(image.transform, "Label", text, fontSize, textColor,
                kind == UiButtonKind.Primary ? UiFace.Title : UiFace.Body);
            label.fontStyle = kind == UiButtonKind.Primary ? FontStyles.Normal : FontStyles.Bold;
            Stretch(label.rectTransform, 12f, 6f, 12f, 6f);

            if (kind == UiButtonKind.Tab)
            {
                Image underline = Image(image.transform, UnderlineName, InkTheme.Gold);
                underline.rectTransform.anchorMin = new Vector2(0.2f, 0f);
                underline.rectTransform.anchorMax = new Vector2(0.8f, 0f);
                underline.rectTransform.pivot = new Vector2(0.5f, 0f);
                underline.rectTransform.offsetMin = new Vector2(0f, 10f);
                underline.rectTransform.offsetMax = new Vector2(0f, 16f);
                underline.enabled = false;
            }

            if (onClick != null)
                button.onClick.AddListener(onClick);
            button.gameObject.AddComponent<InkPressFeedback>();
            return button;
        }

        public static TextMeshProUGUI LabelOf(Button button) => button.GetComponentInChildren<TextMeshProUGUI>(true);

        public static void SetLabel(Button button, string text)
        {
            TextMeshProUGUI label = LabelOf(button);
            if (label != null)
                label.text = text;
        }

        public static void SetTabSelected(Button button, bool selected)
        {
            InkStyle.SetFill(button, selected ? InkTheme.InkPanelLight : InkTheme.InkPanel);
            TextMeshProUGUI label = LabelOf(button);
            if (label != null)
                label.color = selected ? InkTheme.TextLight : InkTheme.TextMuted;
            Transform underline = button.transform.Find(UnderlineName);
            if (underline != null)
                underline.GetComponent<Image>().enabled = selected;
        }

        public static Image Panel(Transform parent, string name, InkPanelKind kind, bool raycast = false)
        {
            Image panel = Image(parent, name, Color.white, raycast);
            InkStyle.StylePanel(panel, kind);
            return panel;
        }

        public static void Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        // anchor and pivot are the same point of the parent and of the rect.
        public static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        // A band across the parent's width, at the top (fromTop) or the bottom.
        public static void Band(RectTransform rt, bool atTop, float offset, float height)
        {
            rt.anchorMin = new Vector2(0f, atTop ? 1f : 0f);
            rt.anchorMax = new Vector2(1f, atTop ? 1f : 0f);
            rt.pivot = new Vector2(0.5f, atTop ? 1f : 0f);
            rt.anchoredPosition = new Vector2(0f, atTop ? -offset : offset);
            rt.sizeDelta = new Vector2(0f, height);
        }
    }
}
