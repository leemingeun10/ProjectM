using System.Collections;
using Game.Client.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Flow
{
    // The loading screen: hanji, a small brush stroke being drawn in the middle, "운기 중…", a
    // tip from the game's rules and an ink progress line. It is shown only while real work runs
    // (app start, the first entry of a screen that takes longer than LoadingThresholdSeconds);
    // it never waits longer than that work.
    public class LoadingOverlay : MonoBehaviour
    {
        private const float StrokeSeconds = 0.9f;
        private const float FadeSeconds = 0.15f;
        private const float BarWidth = 760f;

        private RectTransform root;
        private CanvasGroup group;
        private Image stroke;
        private Image barFill;
        private TextMeshProUGUI tip;
        private float shownProgress;
        private float targetProgress;
        private float strokeTime;
        private static int tipCounter;

        public bool IsShown => root.gameObject.activeSelf;
        public float ShownProgress => shownProgress;

        public static LoadingOverlay Create(Transform canvas)
        {
            RectTransform rt = UiKit.Rect(canvas, "Loading");
            UiKit.Stretch(rt);
            LoadingOverlay overlay = rt.gameObject.AddComponent<LoadingOverlay>();
            overlay.Build(rt);
            return overlay;
        }

        private void Build(RectTransform rt)
        {
            root = rt;
            group = rt.gameObject.AddComponent<CanvasGroup>();
            Image paper = UiKit.Image(rt, "Hanji", InkTheme.Hanji, raycast: true);
            UiKit.Stretch(paper.rectTransform);

            stroke = UiKit.Image(rt, "Stroke", InkTheme.TextDark);
            stroke.sprite = BrushTexture.Sprite;
            stroke.type = Image.Type.Filled;
            stroke.fillMethod = Image.FillMethod.Horizontal;
            stroke.fillOrigin = (int)Image.OriginHorizontal.Left;
            UiKit.Place(stroke.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(420f, 96f));
            stroke.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 8f);

            Image seal = UiKit.Image(rt, "Seal", InkTheme.Vermilion);
            UiKit.Place(seal.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(250f, 40f), new Vector2(56f, 56f));
            TextMeshProUGUI sealGlyph = UiKit.Label(seal.transform, "Glyph", "劍", 40, InkTheme.Hanji, UiFace.Title);
            UiKit.Stretch(sealGlyph.rectTransform);

            TextMeshProUGUI title = UiKit.Label(rt, "Title", "운기 중…", 56, InkTheme.TextDark, UiFace.Title);
            UiKit.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(800f, 90f));

            tip = UiKit.Label(rt, "Tip", "", 32, InkTheme.TextDark * new Color(1f, 1f, 1f, 0.75f));
            tip.textWrappingMode = TextWrappingModes.Normal;
            UiKit.Place(tip.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 250f), new Vector2(900f, 110f));

            Image barBack = UiKit.Image(rt, "BarBack", InkTheme.TextDark * new Color(1f, 1f, 1f, 0.15f));
            UiKit.Place(barBack.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(BarWidth, 6f));
            barFill = UiKit.Image(barBack.transform, "Fill", InkTheme.TextDark);
            barFill.sprite = BrushTexture.Sprite;
            barFill.type = Image.Type.Filled;
            barFill.fillMethod = Image.FillMethod.Horizontal;
            UiKit.Stretch(barFill.rectTransform, 0f, -3f, 0f, -3f);

            rt.gameObject.SetActive(false);
        }

        public void Show()
        {
            root.SetAsLastSibling();
            tip.text = LoadingTips.Pick(tipCounter++);
            shownProgress = targetProgress = 0f;
            strokeTime = 0f;
            group.alpha = 1f;
            root.gameObject.SetActive(true);
            Apply();
        }

        // 0..1; the bar catches up smoothly and never goes back.
        public void SetProgress(float value) => targetProgress = Mathf.Max(targetProgress, Mathf.Clamp01(value));

        public IEnumerator Hide()
        {
            // Let the bar reach the end first (it moves fast; this is a few frames at most).
            while (shownProgress < 0.999f)
                yield return null;
            for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / FadeSeconds;
                yield return null;
            }
            root.gameObject.SetActive(false);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            shownProgress = Mathf.MoveTowards(shownProgress, targetProgress, dt * 4f);
            strokeTime += dt;
            Apply();
        }

        private void Apply()
        {
            float k = (strokeTime % StrokeSeconds) / StrokeSeconds;
            stroke.fillAmount = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / 0.8f));
            stroke.color = new Color(InkTheme.TextDark.r, InkTheme.TextDark.g, InkTheme.TextDark.b, k < 0.85f ? 1f : 1f - (k - 0.85f) / 0.15f);
            barFill.fillAmount = shownProgress;
        }
    }
}
