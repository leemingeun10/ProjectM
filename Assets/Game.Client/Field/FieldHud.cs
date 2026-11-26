using System;
using System.Collections.Generic;
using Game.Client.Story;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Field
{
    // Everything the walkable map shows over the 3D view, built in code under one root: the top
    // bar (chapter, next goal, clear count, leave and chapter buttons), the start button of the
    // target in reach, a toast, the chapter list, a notice card, the drag stick and the name tag
    // over the stage to play. Words here are UI words only; story text is handed in.
    public sealed class FieldHud
    {
        private const float ToastSeconds = 2.2f;
        private const float BarHeight = 200f;

        private readonly RectTransform root;
        private readonly Font font;
        private readonly Sprite circle;
        private readonly Text titleText, goalText, countText;
        private readonly GameObject action;
        private readonly Text actionTitle, actionLabel;
        private readonly CanvasGroup toast;
        private readonly Text toastText;
        private float toastLeft;
        private readonly GameObject chapters;
        private readonly RectTransform chapterList;
        private readonly GameObject notice;
        private readonly Text noticeTitle, noticeBody, noticePrimaryLabel, noticeSecondaryLabel;
        private Action noticePrimary;
        private readonly RectTransform stickRing, stickKnob;
        private readonly RectTransform tag;
        // Black over everything, for the way through a door.
        private readonly CanvasGroup fade;
        private readonly Text tagText;

        public event Action ExitClicked;
        public event Action ActionClicked;
        public event Action ChapterButtonClicked;
        public event Action<int> ChapterPicked;

        // A list or a card is open over the map: walking waits.
        public bool IsModalOpen => chapters.activeSelf || notice.activeSelf;

        public FieldHud(RectTransform root, Font font)
        {
            this.root = root;
            this.font = font;
            circle = CircleSprite();

            // Under the bar and the buttons, over the touch layer; they take no touches.
            stickRing = Round("StickRing", root, circle, WithAlpha(StoryMapPalette.Ink, 0.22f));
            stickKnob = Round("StickKnob", root, circle, WithAlpha(StoryMapPalette.Ink, 0.5f));
            stickRing.gameObject.SetActive(false);
            stickKnob.gameObject.SetActive(false);

            tag = Panel("TargetTag", root, WithAlpha(StoryMapPalette.Ink, 0.78f), false);
            tag.sizeDelta = new Vector2(420f, 58f);
            tag.pivot = new Vector2(0.5f, 0f);
            tagText = Label("Text", tag, 28, StoryMapPalette.Paper, TextAnchor.MiddleCenter);
            Stretch(tagText.rectTransform, 12f, 0f);
            tag.gameObject.SetActive(false);

            RectTransform bar = Panel("TopBar", root, WithAlpha(StoryMapPalette.Paper, 0.9f), true);
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.sizeDelta = new Vector2(0f, BarHeight);
            bar.anchoredPosition = Vector2.zero;

            Button exit = MakeButton("ExitButton", bar, "나가기", 32, out _);
            Place((RectTransform)exit.transform, new Vector2(0f, 1f), new Vector2(24f, -16f), new Vector2(180f, Game.Client.Ui.UiKit.MinTouch));
            exit.onClick.AddListener(() => ExitClicked?.Invoke());

            Button chapterButton = MakeButton("ChapterButton", bar, "장 바꾸기", 32, out _);
            Place((RectTransform)chapterButton.transform, new Vector2(1f, 1f), new Vector2(-24f, -16f), new Vector2(214f, Game.Client.Ui.UiKit.MinTouch));
            chapterButton.onClick.AddListener(() => ChapterButtonClicked?.Invoke());

            titleText = Label("Title", bar, 40, StoryMapPalette.Ink, TextAnchor.MiddleLeft);
            titleText.fontStyle = FontStyle.Bold;
            titleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            titleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            titleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            titleText.rectTransform.offsetMin = new Vector2(228f, -120f);
            titleText.rectTransform.offsetMax = new Vector2(-258f, -16f);

            goalText = Label("Goal", bar, 30, StoryMapPalette.InkSoft, TextAnchor.MiddleLeft);
            goalText.rectTransform.anchorMin = new Vector2(0f, 1f);
            goalText.rectTransform.anchorMax = new Vector2(1f, 1f);
            goalText.rectTransform.offsetMin = new Vector2(28f, -192f);
            goalText.rectTransform.offsetMax = new Vector2(-250f, -140f);

            countText = Label("Count", bar, 30, StoryMapPalette.Ink, TextAnchor.MiddleRight);
            Place(countText.rectTransform, new Vector2(1f, 1f), new Vector2(-28f, -140f), new Vector2(220f, 52f));

            // The start button: the stage's name over what pressing it does.
            Button actionButton = MakeButton("ActionButton", root, string.Empty, 46, out actionLabel);
            action = actionButton.gameObject;
            var actionRect = (RectTransform)action.transform;
            actionRect.anchorMin = actionRect.anchorMax = new Vector2(0.5f, 0f);
            actionRect.pivot = new Vector2(0.5f, 0.5f);
            actionRect.anchoredPosition = FieldTuning.ActionButtonPosition;
            actionRect.sizeDelta = FieldTuning.ActionButtonSize;
            actionLabel.fontStyle = FontStyle.Bold;
            Stretch(actionLabel.rectTransform, 16f, 0f);
            actionLabel.rectTransform.offsetMax = new Vector2(-16f, -52f);
            actionTitle = Label("Stage", actionRect, 28, StoryMapPalette.Wash, TextAnchor.MiddleCenter);
            actionTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            actionTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            actionTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            actionTitle.rectTransform.offsetMin = new Vector2(16f, -58f);
            actionTitle.rectTransform.offsetMax = new Vector2(-16f, -10f);
            actionButton.onClick.AddListener(() => ActionClicked?.Invoke());
            action.SetActive(false);

            RectTransform toastPanel = Panel("Toast", root, WithAlpha(StoryMapPalette.Ink, 0.82f), false);
            toastPanel.anchorMin = toastPanel.anchorMax = new Vector2(0.5f, 1f);
            toastPanel.pivot = new Vector2(0.5f, 1f);
            toastPanel.anchoredPosition = new Vector2(0f, -(BarHeight + 26f));
            toastPanel.sizeDelta = new Vector2(720f, 76f);
            toast = toastPanel.gameObject.AddComponent<CanvasGroup>();
            toast.blocksRaycasts = false;
            toast.alpha = 0f;
            toastText = Label("Text", toastPanel, 32, StoryMapPalette.Paper, TextAnchor.MiddleCenter);
            Stretch(toastText.rectTransform, 16f, 0f);

            // Chapter list: a scrim (tap to close) and a card of one button per chapter.
            chapters = Scrim("Chapters", () => chapters.SetActive(false));
            chapterList = Panel("Card", chapters.transform, StoryMapPalette.Paper, true);
            chapterList.anchorMin = chapterList.anchorMax = new Vector2(0.5f, 0.5f);
            chapterList.sizeDelta = new Vector2(760f, 200f);
            chapters.SetActive(false);

            notice = Scrim("Notice", null);
            RectTransform card = Panel("Card", notice.transform, StoryMapPalette.Paper, true);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(800f, 520f);
            noticeTitle = Label("Title", card, 52, StoryMapPalette.Ink, TextAnchor.MiddleCenter);
            noticeTitle.fontStyle = FontStyle.Bold;
            Place(noticeTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(720f, 90f));
            noticeBody = Label("Body", card, 32, StoryMapPalette.InkSoft, TextAnchor.UpperCenter);
            Place(noticeBody.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(700f, 180f));
            Button primary = MakeButton("Primary", card, string.Empty, 36, out noticePrimaryLabel);
            Place((RectTransform)primary.transform, new Vector2(0.5f, 0f), new Vector2(-185f, 44f), new Vector2(340f, Game.Client.Ui.UiKit.MinTouch));
            ((RectTransform)primary.transform).pivot = new Vector2(0.5f, 0f);
            primary.onClick.AddListener(() =>
            {
                Action run = noticePrimary;
                HideNotice();
                run?.Invoke();
            });
            Button secondary = MakeButton("Secondary", card, string.Empty, 36, out noticeSecondaryLabel);
            Place((RectTransform)secondary.transform, new Vector2(0.5f, 0f), new Vector2(185f, 44f), new Vector2(340f, Game.Client.Ui.UiKit.MinTouch));
            ((RectTransform)secondary.transform).pivot = new Vector2(0.5f, 0f);
            secondary.onClick.AddListener(HideNotice);
            notice.SetActive(false);

            RectTransform black = Panel("Fade", root, Color.black, true);
            Stretch(black, 0f, 0f);
            fade = black.gameObject.AddComponent<CanvasGroup>();
            SetFade(0f);
        }

        // 0 clear .. 1 black. While any black shows it also takes every touch.
        public void SetFade(float alpha)
        {
            fade.alpha = alpha;
            fade.blocksRaycasts = alpha > 0f;
            if (fade.gameObject.activeSelf != alpha > 0f)
                fade.gameObject.SetActive(alpha > 0f);
        }

        public void SetHeader(string title, string goal, string count)
        {
            titleText.text = title;
            goalText.text = goal;
            countText.text = count;
        }

        public void ShowAction(string stage, string label)
        {
            actionTitle.text = stage;
            actionLabel.text = label;
            if (!action.activeSelf)
                action.SetActive(true);
        }

        public void HideAction()
        {
            if (action.activeSelf)
                action.SetActive(false);
        }

        public bool IsActionShown => action.activeSelf;
        public string ActionLabel => actionLabel.text;

        public void Toast(string message)
        {
            toastText.text = message;
            toastLeft = ToastSeconds;
            toast.alpha = 1f;
        }

        public string ToastMessage => toastLeft > 0f ? toastText.text : string.Empty;

        public void Tick(float deltaTime)
        {
            if (toastLeft <= 0f)
                return;
            toastLeft -= deltaTime;
            toast.alpha = Mathf.Clamp01(toastLeft / 0.4f);
        }

        // One row per chapter: (chapter number, what the row says, whether it is the one shown).
        public void ShowChapters(IList<(int ch, string label, bool current)> rows)
        {
            for (int i = chapterList.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(chapterList.GetChild(i).gameObject);

            const float rowHeight = Game.Client.Ui.UiKit.MinTouch, gap = 14f, pad = 30f;
            chapterList.sizeDelta = new Vector2(760f, pad * 2f + rows.Count * rowHeight + (rows.Count - 1) * gap);
            for (int i = 0; i < rows.Count; i++)
            {
                (int ch, string label, bool current) = rows[i];
                Button row = MakeButton($"Chapter{ch}", chapterList, label, 34, out Text text);
                var rt = (RectTransform)row.transform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.offsetMin = new Vector2(pad, 0f);
                rt.offsetMax = new Vector2(-pad, 0f);
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, rowHeight);
                rt.anchoredPosition = new Vector2(0f, -(pad + i * (rowHeight + gap)));
                if (current)
                {
                    row.GetComponent<Image>().color = StoryMapPalette.Slate;
                    text.fontStyle = FontStyle.Bold;
                }
                row.onClick.AddListener(() =>
                {
                    chapters.SetActive(false);
                    ChapterPicked?.Invoke(ch);
                });
            }
            chapters.SetActive(true);
        }

        public void HideChapters() => chapters.SetActive(false);

        // A card over the map. primary runs onPrimary; secondary only closes the card.
        public void ShowNotice(string title, string body, string primary, Action onPrimary, string secondary)
        {
            noticeTitle.text = title;
            noticeBody.text = body;
            noticePrimaryLabel.text = primary;
            noticeSecondaryLabel.text = secondary;
            noticePrimary = onPrimary;
            notice.SetActive(true);
        }

        public void HideNotice()
        {
            noticePrimary = null;
            notice.SetActive(false);
        }

        public bool IsNoticeShown => notice.activeSelf;
        public string NoticeTitle => noticeTitle.text;

        public void PressNoticePrimary() => notice.transform.Find("Card/Primary").GetComponent<Button>().onClick.Invoke();

        // The drag stick: a ring where the finger went down and a knob where it is. Screen pixels.
        public void SetStick(bool on, Vector2 originScreen, Vector2 offsetScreen, float radiusScreen)
        {
            if (stickRing.gameObject.activeSelf != on)
            {
                stickRing.gameObject.SetActive(on);
                stickKnob.gameObject.SetActive(on);
            }
            if (!on)
                return;
            float scale = root.rect.width / Mathf.Max(1f, Screen.width);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, originScreen, null, out Vector2 origin);
            stickRing.anchoredPosition = origin;
            stickRing.sizeDelta = Vector2.one * radiusScreen * 2f * scale;
            stickKnob.anchoredPosition = origin + offsetScreen * scale;
            stickKnob.sizeDelta = Vector2.one * radiusScreen * 0.8f * scale;
        }

        // The name over the stage to play. Screen pixels of the point above the target's head.
        public void SetTag(bool on, Vector2 screen, string text)
        {
            if (tag.gameObject.activeSelf != on)
                tag.gameObject.SetActive(on);
            if (!on)
                return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 local);
            tag.anchoredPosition = local;
            if (tagText.text != text)
            {
                tagText.text = text;
                tag.sizeDelta = new Vector2(Mathf.Clamp(tagText.preferredWidth + 48f, 160f, 640f), 58f);
            }
        }

        // --- building blocks ---

        private GameObject Scrim(string name, Action onTap)
        {
            RectTransform scrim = Panel(name, root, WithAlpha(StoryMapPalette.Ink, 0.5f), true);
            Stretch(scrim, 0f, 0f);
            if (onTap != null)
            {
                Button button = scrim.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => onTap());
            }
            return scrim.gameObject;
        }

        private static RectTransform Panel(string name, Transform parent, Color color, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            return rt;
        }

        private static RectTransform Round(string name, Transform parent, Sprite sprite, Color color)
        {
            RectTransform rt = Panel(name, parent, color, false);
            rt.GetComponent<Image>().sprite = sprite;
            return rt;
        }

        private Text Label(string name, Transform parent, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Text text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private Button MakeButton(string name, Transform parent, string label, int size, out Text text)
        {
            RectTransform rt = Panel(name, parent, WithAlpha(StoryMapPalette.Ink, 0.92f), true);
            Button button = rt.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            button.colors = colors;
            text = Label("Label", rt, size, StoryMapPalette.Paper, TextAnchor.MiddleCenter);
            text.text = label;
            Stretch(text.rectTransform, 8f, 0f);
            return button;
        }

        // Anchored at one point of the parent, with the pivot at the same corner.
        private static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt, float marginX, float marginY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(marginX, marginY);
            rt.offsetMax = new Vector2(-marginX, -marginY);
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        private static Sprite CircleSprite()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "FieldHudCircle", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(r - d) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
