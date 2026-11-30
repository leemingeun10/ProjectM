using Game.Client.Online;
using Game.Client.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Audio
{
    // 설정: the 배경음 and 효과음 volumes. Dragging a slider is heard at once; the values are
    // written to audio_settings.json when the popup is closed.
    public sealed class SoundSettingsPopup : MonoBehaviour
    {
        private const float RowHeight = 150f;

        private InkPopup popup;
        private Slider musicSlider;
        private Slider effectsSlider;
        private TextMeshProUGUI musicValue;
        private TextMeshProUGUI effectsValue;
        private AudioSettingsData data;
        private AccountSection account;

        public AccountSection Account => account;

        public bool IsOpen => popup != null && popup.IsOpen;

        public static SoundSettingsPopup Create(Transform parent)
        {
            InkPopup popup = InkPopup.Create(parent, "SoundSettings");
            var settings = popup.gameObject.AddComponent<SoundSettingsPopup>();
            settings.popup = popup;
            settings.Build();
            return settings;
        }

        private void Build()
        {
            RectTransform extra = popup.Extra;
            var layout = extra.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;
            layout.spacing = 12f;
            float extraHeight = RowHeight * 2f + 12f + AccountSection.Height + 12f;
            musicSlider = Row(extra, "배경음", out musicValue);
            effectsSlider = Row(extra, "효과음", out effectsValue);
            // 계정: guest / username, 계정 만들기, 로그인, 로그아웃.
            account = AccountSection.Create(extra, popup.transform.parent);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            // Development builds only: FPS/memory, the determinism check, device info.
            Button diagnostics = UiKit.Button(extra, "Diagnostics", "진단", UiButtonKind.Secondary, OpenDiagnostics, 32f);
            ((RectTransform)diagnostics.transform).sizeDelta = new Vector2(0f, UiKit.MinTouch);
            extraHeight += UiKit.MinTouch + 12f;
#endif
            popup.SetExtraHeight(extraHeight);
            musicSlider.onValueChanged.AddListener(v => { data.music = v; Changed(); });
            effectsSlider.onValueChanged.AddListener(v => { data.effects = v; Changed(); });
        }

        private Slider Row(RectTransform parent, string label, out TextMeshProUGUI value)
        {
            RectTransform row = UiKit.Rect(parent, label);
            row.sizeDelta = new Vector2(0f, RowHeight);
            TextMeshProUGUI name = UiKit.Label(row, "Label", label, 38, InkTheme.TextDark, UiFace.Title, TextAlignmentOptions.MidlineLeft);
            UiKit.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(200f, 60f));
            name.rectTransform.pivot = new Vector2(0f, 1f);
            value = UiKit.Label(row, "Value", "", 34, InkTheme.TextDark, UiFace.Body, TextAlignmentOptions.MidlineRight);
            UiKit.Place(value.rectTransform, new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(160f, 60f));
            value.rectTransform.pivot = new Vector2(1f, 1f);

            // Track, fill and a round knob; the whole row height is the touch area.
            RectTransform area = UiKit.Rect(row, "Slider");
            UiKit.Stretch(area, 0f, 0f, 0f, 60f);
            Image hit = UiKit.Image(area, "Hit", Color.clear, raycast: true);
            UiKit.Stretch(hit.rectTransform);
            Image track = UiKit.Image(area, "Track", InkTheme.InkSoft);
            track.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(-40f, 14f);
            RectTransform fillArea = UiKit.Rect(area, "FillArea");
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(-40f, 14f);
            Image fill = UiKit.Image(fillArea, "Fill", InkTheme.Vermilion);
            fill.rectTransform.sizeDelta = Vector2.zero;
            RectTransform handleArea = UiKit.Rect(area, "HandleArea");
            UiKit.Stretch(handleArea, 20f, 0f, 20f, 0f);
            Image handle = UiKit.Image(handleArea, "Handle", InkTheme.Ink);
            handle.sprite = Game.Client.Flow.NavShell.RoundSprite();
            handle.rectTransform.sizeDelta = new Vector2(56f, 0f);
            handle.rectTransform.anchorMin = new Vector2(0f, 0.15f);
            handle.rectTransform.anchorMax = new Vector2(0f, 0.85f);

            Slider slider = area.gameObject.AddComponent<Slider>();
            slider.targetGraphic = handle;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            return slider;
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        private Game.Client.Diagnostics.DiagnosticsPopup diagnosticsPopup;

        public Game.Client.Diagnostics.DiagnosticsPopup Diagnostics => diagnosticsPopup;

        public void OpenDiagnostics()
        {
            if (diagnosticsPopup == null)
                diagnosticsPopup = Game.Client.Diagnostics.DiagnosticsPopup.Create(popup.transform.parent);
            diagnosticsPopup.Open();
        }
#endif

        public void Open()
        {
            data = AudioSettingsStore.Load();
            musicSlider.SetValueWithoutNotify(data.music);
            effectsSlider.SetValueWithoutNotify(data.effects);
            ShowValues();
            account.Refresh();
            popup.Show("설정", "", ("닫기", UiButtonKind.Primary, Close));
        }

        // For checks: what dragging the sliders would do.
        public void SetValues(float music, float effects)
        {
            musicSlider.value = music;
            effectsSlider.value = effects;
        }

        private void Changed()
        {
            ShowValues();
            Sound.Apply(data);
        }

        private void ShowValues()
        {
            musicValue.text = $"{Mathf.RoundToInt(data.music * 100f)}";
            effectsValue.text = $"{Mathf.RoundToInt(data.effects * 100f)}";
        }

        public void Close()
        {
            AudioSettingsStore.Save(data);
            popup.Hide();
        }
    }
}
