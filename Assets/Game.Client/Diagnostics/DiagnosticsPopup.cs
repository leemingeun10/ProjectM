#if DEVELOPMENT_BUILD || UNITY_EDITOR
using Game.Client.Online;
using Game.Client.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Diagnostics
{
    // Development builds only: opened from the bottom of the 설정 popup. FPS/memory overlay on
    // and off, the determinism check (the survey's 100 battles against the editor's hash) and
    // what the device is (model, Android version, resolution, safe area).
    public sealed class DiagnosticsPopup : MonoBehaviour
    {
        private InkPopup popup;
        private TextMeshProUGUI info;
        private TextMeshProUGUI probeResult;
        private Button overlayButton;

        public string ProbeText => probeResult != null ? probeResult.text : "";
        public string InfoText => info != null ? info.text : "";

        public static DiagnosticsPopup Create(Transform parent)
        {
            InkPopup popup = InkPopup.Create(parent, "Diagnostics");
            var d = popup.gameObject.AddComponent<DiagnosticsPopup>();
            d.popup = popup;
            d.Build();
            return d;
        }

        private void Build()
        {
            RectTransform extra = popup.Extra;
            var layout = extra.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 16f;

            info = UiKit.Label(extra, "Info", "", 26, InkTheme.TextDark, UiFace.Body, TextAlignmentOptions.TopLeft);
            info.textWrappingMode = TextWrappingModes.Normal;
            info.gameObject.AddComponent<LayoutElement>().preferredHeight = 300f;

            overlayButton = UiKit.Button(extra, "Overlay", "", UiButtonKind.Secondary, ToggleOverlay, 32f);
            overlayButton.gameObject.AddComponent<LayoutElement>().preferredHeight = UiKit.MinTouch;

            Button probe = UiKit.Button(extra, "Probe", "결정론 검사 (100판)", UiButtonKind.Secondary, RunProbe, 32f);
            probe.gameObject.AddComponent<LayoutElement>().preferredHeight = UiKit.MinTouch;

            probeResult = UiKit.Label(extra, "ProbeResult", "", 26, InkTheme.TextDark, UiFace.Body, TextAlignmentOptions.TopLeft);
            probeResult.textWrappingMode = TextWrappingModes.Normal;
            probeResult.gameObject.AddComponent<LayoutElement>().preferredHeight = 170f;

            popup.SetExtraHeight(300f + UiKit.MinTouch * 2f + 170f + 16f * 3f);
        }

        public void Open()
        {
            info.text = DeviceInfo();
            probeResult.text = $"에디터 해시 {Short(DeterminismProbe.ExpectedSha256)}\n<size=22>검사를 누르면 이 기기에서 같은 100판을 돌립니다.</size>";
            RefreshOverlayLabel();
            popup.Show("진단", "<size=26>개발 빌드 전용</size>", ("닫기", UiButtonKind.Primary, null));
        }

        public static string DeviceInfo()
        {
            Rect safe = Screen.safeArea;
            int top = Mathf.RoundToInt(Screen.height - safe.yMax);
            int bottom = Mathf.RoundToInt(safe.yMin);
            int left = Mathf.RoundToInt(safe.xMin);
            int right = Mathf.RoundToInt(Screen.width - safe.xMax);
            return $"기기 {SystemInfo.deviceModel}\n"
                + $"OS {SystemInfo.operatingSystem}\n"
                + $"화면 {Screen.width}×{Screen.height} · {Screen.currentResolution.refreshRateRatio.value:0}Hz · dpi {Screen.dpi:0}\n"
                + $"세이프 에리어 x{safe.x:0} y{safe.y:0} {safe.width:0}×{safe.height:0}\n"
                + $"  (위 {top} · 아래 {bottom} · 왼쪽 {left} · 오른쪽 {right} px)\n"
                + $"GPU {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType})\n"
                + $"메모리 {SystemInfo.systemMemorySize}MB · CPU {SystemInfo.processorCount}코어\n"
                + $"빌드 {Application.version} · 온라인 {OnlineService.State} · 환경 {AuthProfileRules.EnvironmentName}";
        }

        private void ToggleOverlay()
        {
            DevOverlay.SetShown(!DevOverlay.IsShown);
            RefreshOverlayLabel();
        }

        private void RefreshOverlayLabel()
            => UiKit.SetLabel(overlayButton, DevOverlay.IsShown ? "FPS·메모리 표시 끄기" : "FPS·메모리 표시 켜기");

        public void RunProbe()
        {
            float start = Time.realtimeSinceStartup;
            (string sha, int lines, int turns, bool matches) = DeterminismProbe.Check();
            float ms = (Time.realtimeSinceStartup - start) * 1000f;
            string verdict = matches ? "<color=#0E9C84><b>일치</b></color>" : "<color=#C8432A><b>다름</b></color>";
            probeResult.text = $"결정론 검사: {verdict} ({lines}판, {turns}턴, {ms:0}ms)\n"
                + $"<size=22>기기 {Short(sha)}\n에디터 {Short(DeterminismProbe.ExpectedSha256)}</size>";
            Debug.Log($"[Diagnostics] 결정론 검사 {(matches ? "일치" : "다름")}: 기기 {sha} / 에디터 {DeterminismProbe.ExpectedSha256} ({lines}판, {turns}턴, {ms:0}ms)");
        }

        private static string Short(string sha) => sha.Length > 16 ? sha.Substring(0, 8) + "…" + sha.Substring(sha.Length - 8) : sha;
    }
}
#endif
