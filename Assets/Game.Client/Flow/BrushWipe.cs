using Game.Client.Audio;
using System;
using System.Collections;
using Game.Client.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Flow
{
    // The weighty transition (이어하기, entering the story, going into a battle and back): a
    // brush stroke slashes across the screen on the diagonal, swells until the screen is ink,
    // the screens are swapped under it, and the stroke draws off toward its tail. ~0.5 s.
    public class BrushWipe : MonoBehaviour
    {
        public const float SlashSeconds = 0.16f;
        public const float SwellSeconds = 0.10f;
        public const float LeaveSeconds = 0.24f;
        public const float TotalSeconds = SlashSeconds + SwellSeconds + LeaveSeconds;
        // Degrees from the horizontal: top-left to bottom-right.
        private const float Angle = -32f;

        private RectTransform root;
        private Image blocker;
        private Image cover;
        private Image stroke;

        public bool IsRunning { get; private set; }

        public static BrushWipe Create(Transform canvas)
        {
            RectTransform rt = UiKit.Rect(canvas, "BrushWipe");
            UiKit.Stretch(rt);
            BrushWipe wipe = rt.gameObject.AddComponent<BrushWipe>();
            wipe.Build(rt);
            return wipe;
        }

        private void Build(RectTransform rt)
        {
            root = rt;
            blocker = UiKit.Image(rt, "Blocker", Color.clear, raycast: true);
            UiKit.Stretch(blocker.rectTransform);
            cover = UiKit.Image(rt, "Cover", Clear(InkTheme.Ink));
            UiKit.Stretch(cover.rectTransform);
            stroke = UiKit.Image(rt, "Stroke", InkTheme.Ink);
            stroke.sprite = BrushTexture.Sprite;
            stroke.type = Image.Type.Filled;
            stroke.fillMethod = Image.FillMethod.Horizontal;
            RectTransform s = stroke.rectTransform;
            s.anchorMin = s.anchorMax = new Vector2(0.5f, 0.5f);
            s.pivot = new Vector2(0.5f, 0.5f);
            s.localRotation = Quaternion.Euler(0f, 0f, Angle);
            rt.gameObject.SetActive(false);
        }

        // atCover runs once the screen is fully covered (swap the screens there).
        public IEnumerator Run(Action atCover)
        {
            Sound.Play(SoundIds.UiBrushWipe);
            IsRunning = true;
            root.SetAsLastSibling();
            root.gameObject.SetActive(true);
            Vector2 size = root.rect.size;
            float diagonal = size.magnitude;
            float length = diagonal * 1.25f;
            float thin = diagonal * 0.09f;
            float thick = diagonal * 1.2f;
            RectTransform s = stroke.rectTransform;
            s.anchoredPosition = Vector2.zero;
            stroke.fillOrigin = (int)Image.OriginHorizontal.Left;
            cover.color = Clear(InkTheme.Ink);

            // The slash: a thin stroke drawn across.
            for (float t = 0f; t < SlashSeconds; t += Time.unscaledDeltaTime)
            {
                float k = EaseOut(t / SlashSeconds);
                s.sizeDelta = new Vector2(length, thin);
                stroke.fillAmount = k;
                yield return null;
            }
            stroke.fillAmount = 1f;

            // It swells until the screen is ink.
            for (float t = 0f; t < SwellSeconds; t += Time.unscaledDeltaTime)
            {
                float k = EaseIn(t / SwellSeconds);
                s.sizeDelta = new Vector2(length, Mathf.Lerp(thin, thick, k));
                cover.color = new Color(InkTheme.Ink.r, InkTheme.Ink.g, InkTheme.Ink.b, k);
                yield return null;
            }
            s.sizeDelta = new Vector2(length, thick);
            cover.color = InkTheme.Ink;

            atCover?.Invoke();
            // Let the new screen lay out (and any first-entry work finish) before revealing it.
            yield return null;

            // The stroke draws off toward its tail, uncovering the new screen along the diagonal.
            stroke.fillOrigin = (int)Image.OriginHorizontal.Right;
            for (float t = 0f; t < LeaveSeconds; t += Time.unscaledDeltaTime)
            {
                float k = EaseInOut(t / LeaveSeconds);
                stroke.fillAmount = 1f - k;
                cover.color = new Color(InkTheme.Ink.r, InkTheme.Ink.g, InkTheme.Ink.b, Mathf.Clamp01(1f - k * 4f));
                s.sizeDelta = new Vector2(length, Mathf.Lerp(thick, thin * 2f, k));
                yield return null;
            }
            root.gameObject.SetActive(false);
            IsRunning = false;
        }

        // For captures: the wipe frozen at a point of its run (0..1), without swapping anything.
        public void Pose(float progress)
        {
            root.SetAsLastSibling();
            root.gameObject.SetActive(true);
            Vector2 size = root.rect.size;
            float diagonal = size.magnitude;
            RectTransform s = stroke.rectTransform;
            float t = progress * TotalSeconds;
            stroke.fillOrigin = (int)Image.OriginHorizontal.Left;
            if (t < SlashSeconds)
            {
                s.sizeDelta = new Vector2(diagonal * 1.25f, diagonal * 0.09f);
                stroke.fillAmount = EaseOut(t / SlashSeconds);
                cover.color = Clear(InkTheme.Ink);
            }
            else
            {
                float k = EaseIn(Mathf.Clamp01((t - SlashSeconds) / SwellSeconds));
                s.sizeDelta = new Vector2(diagonal * 1.25f, Mathf.Lerp(diagonal * 0.09f, diagonal * 1.2f, k));
                stroke.fillAmount = 1f;
                cover.color = new Color(InkTheme.Ink.r, InkTheme.Ink.g, InkTheme.Ink.b, k);
            }
        }

        public void Hide() => root.gameObject.SetActive(false);

        private static Color Clear(Color c) => new Color(c.r, c.g, c.b, 0f);
        private static float EaseOut(float k) => 1f - (1f - Mathf.Clamp01(k)) * (1f - Mathf.Clamp01(k));
        private static float EaseIn(float k) => Mathf.Clamp01(k) * Mathf.Clamp01(k);
        private static float EaseInOut(float k) => Mathf.SmoothStep(0f, 1f, k);
    }
}
