using UnityEngine;

namespace Game.Client.Ui
{
    // Pure part of the safe-area fit, so it can be tested without a screen.
    public static class SafeAreaMath
    {
        // Anchors (min, max) of a full-screen rect shrunk to the safe area. A degenerate screen
        // or safe area gives the whole rect.
        public static (Vector2 min, Vector2 max) Anchors(Rect safeArea, Vector2 screenSize)
        {
            if (screenSize.x <= 0f || screenSize.y <= 0f)
                return (Vector2.zero, Vector2.one);
            Rect s = Rect.MinMaxRect(
                Mathf.Clamp(safeArea.xMin, 0f, screenSize.x), Mathf.Clamp(safeArea.yMin, 0f, screenSize.y),
                Mathf.Clamp(safeArea.xMax, 0f, screenSize.x), Mathf.Clamp(safeArea.yMax, 0f, screenSize.y));
            if (s.width <= 0f || s.height <= 0f)
                return (Vector2.zero, Vector2.one);
            return (new Vector2(s.xMin / screenSize.x, s.yMin / screenSize.y),
                    new Vector2(s.xMax / screenSize.x, s.yMax / screenSize.y));
        }
    }

    // Keeps a full-screen RectTransform inside Screen.safeArea (notches, rounded corners, the
    // home indicator), less extra insets in canvas units at the top and bottom (the top bar and
    // the tab bar). Re-applied whenever the safe area, the screen or the insets change.
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        // Editor checks: a pretend safe area (e.g. a notch on a 1080x2400 Game view, which has
        // none of its own). Null uses the real one.
        public static Rect? Override;

        [SerializeField] private float extraTop;
        [SerializeField] private float extraBottom;

        private Rect appliedArea;
        private Vector2 appliedScreen;
        private float appliedTop = float.NaN, appliedBottom = float.NaN;

        public static Rect CurrentSafeArea => Override ?? Screen.safeArea;

        public float ExtraTop => extraTop;
        public float ExtraBottom => extraBottom;

        public void SetInsets(float top, float bottom)
        {
            extraTop = top;
            extraBottom = bottom;
            Apply(true);
        }

        private void OnEnable() => Apply(true);

        private void Update() => Apply(false);

        public void Apply(bool force)
        {
            Rect area = CurrentSafeArea;
            var screen = new Vector2(Screen.width, Screen.height);
            if (!force && area == appliedArea && screen == appliedScreen && extraTop == appliedTop && extraBottom == appliedBottom)
                return;
            appliedArea = area;
            appliedScreen = screen;
            appliedTop = extraTop;
            appliedBottom = extraBottom;

            (Vector2 min, Vector2 max) = SafeAreaMath.Anchors(area, screen);
            var rt = (RectTransform)transform;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = new Vector2(0f, extraBottom);
            rt.offsetMax = new Vector2(0f, -extraTop);
        }
    }
}
