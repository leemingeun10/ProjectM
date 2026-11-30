#if DEVELOPMENT_BUILD || UNITY_EDITOR
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.UI;

namespace Game.Client.Diagnostics
{
    // Development builds only: FPS and memory in the top-left corner, on its own canvas above
    // everything. Turned on and off from the 진단 popup; off at start.
    public sealed class DevOverlay : MonoBehaviour
    {
        private static DevOverlay instance;

        private Text label;
        private float elapsed;
        private int frames;
        private float worstFrame;

        public static bool IsShown => instance != null && instance.gameObject.activeSelf;

        public static void SetShown(bool shown)
        {
            if (shown && instance == null)
                instance = Create();
            if (instance != null)
                instance.gameObject.SetActive(shown);
        }

        private static DevOverlay Create()
        {
            var go = new GameObject("DevOverlay", typeof(Canvas), typeof(CanvasScaler));
            DontDestroyOnLoad(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            var back = new GameObject("Back", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            back.transform.SetParent(go.transform, false);
            var backRect = (RectTransform)back.transform;
            backRect.anchorMin = backRect.anchorMax = backRect.pivot = new Vector2(0f, 1f);
            Rect safe = Screen.safeArea;
            backRect.anchoredPosition = new Vector2(16f, -16f - (Screen.height - safe.yMax) * 1920f / Mathf.Max(1, Screen.height));
            backRect.sizeDelta = new Vector2(560f, 120f);
            var image = back.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.6f);
            image.raycastTarget = false;

            var text = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            text.transform.SetParent(back.transform, false);
            var textRect = (RectTransform)text.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f, 6f);
            textRect.offsetMax = new Vector2(-12f, -6f);
            var overlay = go.AddComponent<DevOverlay>();
            overlay.label = text.GetComponent<Text>();
            overlay.label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            overlay.label.fontSize = 30;
            overlay.label.color = Color.white;
            overlay.label.raycastTarget = false;
            return overlay;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            frames++;
            worstFrame = Mathf.Max(worstFrame, dt);
            if (elapsed < 0.5f)
                return;
            float fps = frames / elapsed;
            long allocated = Profiler.GetTotalAllocatedMemoryLong();
            long reserved = Profiler.GetTotalReservedMemoryLong();
            long mono = Profiler.GetMonoUsedSizeLong();
            label.text = $"FPS {fps:0.0}  (최악 {worstFrame * 1000f:0}ms)\n"
                + $"메모리 {allocated / 1048576f:0}/{reserved / 1048576f:0}MB · 관리 {mono / 1048576f:0}MB";
            elapsed = 0f;
            frames = 0;
            worstFrame = 0f;
        }
    }
}
#endif
