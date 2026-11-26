using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Ui
{
    // The shared popup: a dimmed scrim and a hanji panel with a title, a body and a row of
    // buttons, opened with PopupAnimator. Built once under a parent and reused.
    public class InkPopup : MonoBehaviour
    {
        private const float Width = 860f;

        private RectTransform panel;
        private TextMeshProUGUI title;
        private TextMeshProUGUI body;
        private RectTransform buttonRow;
        private RectTransform extra;

        public bool IsOpen => gameObject.activeSelf;

        // Content laid out between the body and the buttons (e.g. an opponent card).
        public RectTransform Extra => extra;

        public static InkPopup Create(Transform parent, string name)
        {
            RectTransform root = UiKit.Rect(parent, name);
            UiKit.Stretch(root);
            // Built switched off, so the popup's opening (and its sound) only happens on Show.
            root.gameObject.SetActive(false);
            InkPopup popup = root.gameObject.AddComponent<InkPopup>();
            popup.Build(root);
            return popup;
        }

        private void Build(RectTransform root)
        {
            Image scrim = UiKit.Image(root, "Scrim", InkTheme.Dim, raycast: true);
            UiKit.Stretch(scrim.rectTransform);

            Image p = UiKit.Panel(root, "Panel", InkPanelKind.Hanji, raycast: true);
            panel = p.rectTransform;
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            var layout = p.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 48, 48);
            layout.spacing = 28f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = p.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            panel.sizeDelta = new Vector2(Width, 0f);

            title = UiKit.Label(panel, "Title", "", 52, InkTheme.TextDark, UiFace.Title);
            body = UiKit.Label(panel, "Body", "", 34, InkTheme.TextDark);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.lineSpacing = 12f;

            extra = UiKit.Rect(panel, "Extra");
            var extraLayout = extra.gameObject.AddComponent<LayoutElement>();
            extraLayout.preferredHeight = 0f;

            buttonRow = UiKit.Rect(panel, "Buttons");
            var row = buttonRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 24f;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = true;
            buttonRow.gameObject.AddComponent<LayoutElement>().preferredHeight = UiKit.MinTouch;

            PopupAnimator animator = root.gameObject.AddComponent<PopupAnimator>();
            animator.SetPanel(panel);
        }

        public void SetExtraHeight(float height) => extra.GetComponent<LayoutElement>().preferredHeight = height;

        public void Show(string titleText, string bodyText, params (string label, UiButtonKind kind, Action action)[] buttons)
        {
            title.text = titleText;
            body.text = bodyText;
            body.gameObject.SetActive(!string.IsNullOrEmpty(bodyText));
            for (int i = buttonRow.childCount - 1; i >= 0; i--)
                Destroy(buttonRow.GetChild(i).gameObject);
            foreach ((string label, UiButtonKind kind, Action action) in buttons)
            {
                Action a = action;
                Button b = UiKit.Button(buttonRow, label, label, kind, () =>
                {
                    Hide();
                    a?.Invoke();
                }, 40f);
                b.gameObject.AddComponent<LayoutElement>().preferredHeight = UiKit.MinTouch;
            }
            buttonRow.gameObject.SetActive(buttons.Length > 0);
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
