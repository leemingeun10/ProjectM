using Game.Client.Audio;
using System;
using System.Collections.Generic;
using Game.Client.Battle;
using Game.Client.Character;
using Game.Client.Cultivation;
using Game.Client.Ui;
using Game.Sim.Cultivation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Flow
{
    // The frame around the menu screens: the bottom tab bar (스토리 · 단련 · 로비 · 무공 · 대련) and,
    // on the tab screens, a top bar with the screen's title, the combat power and a row of
    // sub-tabs. The lobby draws its own top bar. Both bars sit inside the safe area; each screen
    // root's SafeAreaFitter is given the bars' heights as insets so its content lies between them.
    // The tab bar shows on the lobby and the tab screens and hides in battle, on the walkable
    // map / cuts (the Story screen), on the title and during loading.
    public class NavShell : MonoBehaviour
    {
        public const float TabBarHeight = 168f;
        public const float TitleRowHeight = 132f;
        public const float SubTabRowHeight = UiKit.MinTouch;
        public const float TopBarHeight = TitleRowHeight + SubTabRowHeight;

        // The top bar's height on a tab screen: the title row, plus the sub-tab row if it has one.
        public static float TopBarHeightFor(GameScreen screen)
            => ScreenTransitionRules.HasSubTabRow(screen) ? TopBarHeight : TitleRowHeight;

        private struct TabDef
        {
            public string Glyph;
            public string Label;
            public GameScreen Screen;
        }

        private static readonly TabDef[] Tabs =
        {
            new TabDef { Glyph = "路", Label = "스토리", Screen = GameScreen.StoryChapters },
            new TabDef { Glyph = "鍊", Label = "단련", Screen = GameScreen.Cultivation },
            new TabDef { Glyph = "門", Label = "로비", Screen = GameScreen.Home },
            new TabDef { Glyph = "武", Label = "무공", Screen = GameScreen.Workshop },
            new TabDef { Glyph = "對", Label = "비무", Screen = GameScreen.Sparring },
        };

        [SerializeField] private GameFlowController flow;
        [SerializeField] private RectTransform canvasRoot;

        private RectTransform tabBarArea;
        private CanvasGroup tabBarGroup;
        private readonly List<Button> tabButtons = new List<Button>();
        private RectTransform topBarArea;
        private RectTransform topBar;
        private TextMeshProUGUI topTitle;
        private TextMeshProUGUI topPower;
        private RectTransform subTabRow;
        private bool chromeHidden;

        // Lobby: hides the tab bar while "UI 숨기기" is on.
        public void SetChromeHidden(bool hidden)
        {
            chromeHidden = hidden;
            ApplyVisibility(flow.Current);
        }

        private void Awake()
        {
            Transform screens = canvasRoot.Find("Screens");
            int index = screens != null ? screens.GetSiblingIndex() + 1 : canvasRoot.childCount;
            BuildTopBar(index);
            BuildTabBar(index + 1);
            foreach (GameScreen s in (GameScreen[])Enum.GetValues(typeof(GameScreen)))
                PrepareScreenRoot(s);
            ApplyVisibility(GameScreen.Title);
        }

        private void OnEnable()
        {
            flow.ScreenEntered += OnScreenEntered;
            CultivationStore.Saved += OnCultivationSaved;
        }

        private void OnDisable()
        {
            flow.ScreenEntered -= OnScreenEntered;
            CultivationStore.Saved -= OnCultivationSaved;
        }

        private void Start() => InkPressFeedback.AttachAll(canvasRoot);

        private void OnCultivationSaved(CultivationStats stats) => topPower.text = PowerText(stats);

        public static string PowerText(CultivationStats stats)
            => $"<size=26><color=#{ColorUtility.ToHtmlStringRGB(InkTheme.TextMuted)}>전투력</color></size>  {CombatPowerText.Format(CharacterInfoNumbers.From(stats).PowerPermille)}";

        // Each screen root keeps inside the safe area; the tab screens also leave room for the bars.
        private void PrepareScreenRoot(GameScreen screen)
        {
            GameObject root = flow.RootOf(screen);
            if (root == null || screen == GameScreen.Home)
                return;
            SafeAreaFitter fitter = root.GetComponent<SafeAreaFitter>();
            if (fitter == null)
                fitter = root.AddComponent<SafeAreaFitter>();
            bool tab = ScreenTransitionRules.HasTabBar(screen);
            fitter.SetInsets(tab ? TopBarHeightFor(screen) : 0f, tab ? TabBarHeight : 0f);
        }

        private void OnScreenEntered(GameScreen screen)
        {
            if (screen != GameScreen.Home)
                chromeHidden = false;
            ApplyVisibility(screen);
            if (ScreenTransitionRules.HasTabBar(screen) && screen != GameScreen.Home)
                ConfigureTopBar(screen);
            for (int i = 0; i < tabButtons.Count; i++)
                SetTabLook(tabButtons[i], i == ScreenTransitionRules.TabIndex(screen));
            // Buttons made since the last visit (code-built screens build on first enable).
            InkPressFeedback.AttachAll(canvasRoot);
        }

        private void ApplyVisibility(GameScreen screen)
        {
            bool tabs = ScreenTransitionRules.HasTabBar(screen);
            tabBarArea.gameObject.SetActive(tabs);
            tabBarGroup.alpha = chromeHidden ? 0f : 1f;
            tabBarGroup.blocksRaycasts = !chromeHidden;
            topBarArea.gameObject.SetActive(tabs && screen != GameScreen.Home);
        }

        private void ConfigureTopBar(GameScreen screen)
        {
            topPower.text = PowerText(CultivationStore.Load());
            for (int i = subTabRow.childCount - 1; i >= 0; i--)
                Destroy(subTabRow.GetChild(i).gameObject);
            bool row = ScreenTransitionRules.HasSubTabRow(screen);
            subTabRow.gameObject.SetActive(row);
            topBar.sizeDelta = new Vector2(topBar.sizeDelta.x, TopBarHeightFor(screen));

            switch (screen)
            {
                // A tab with two or more pages adds its sub-tabs here (AddSubTab); a row of one is
                // left out (ScreenTransitionRules.HasSubTabRow).
                case GameScreen.StoryChapters:
                    topTitle.text = "스토리";
                    break;
                case GameScreen.Cultivation:
                    topTitle.text = "단련";
                    break;
                case GameScreen.Workshop:
                    topTitle.text = "무공 제작";
                    break;
                case GameScreen.Sparring:
                    topTitle.text = "비무";
                    break;
            }
        }

        private void AddSubTab(string label, bool selected, bool interactable, Action onClick)
        {
            Button tab = UiKit.Button(subTabRow, label, label, UiButtonKind.Tab, () =>
            {
                if (!selected)
                    onClick?.Invoke();
            }, 36f);
            UiKit.SetTabSelected(tab, selected);
            tab.interactable = interactable;
        }

        private void BuildTopBar(int siblingIndex)
        {
            RectTransform safe = UiKit.Rect(canvasRoot, "TopBarArea");
            safe.SetSiblingIndex(siblingIndex);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            topBarArea = safe;

            // Ink behind a notch above the bar, so nothing shows through there.
            Image notch = UiKit.Image(safe, "NotchFill", InkTheme.Ink);
            UiKit.Band(notch.rectTransform, true, -400f, 400f);
            Image bar = UiKit.Image(safe, "TopBar", InkTheme.Ink, raycast: true);
            UiKit.Band(bar.rectTransform, true, 0f, TopBarHeight);
            topBar = bar.rectTransform;
            Image line = UiKit.Image(bar.transform, "GoldLine", InkTheme.GoldDim);
            UiKit.Band(line.rectTransform, false, 0f, 2f);

            topTitle = UiKit.Label(bar.transform, "Title", "", 60, InkTheme.TextLight, UiFace.Title, TextAlignmentOptions.MidlineLeft);
            topTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            topTitle.rectTransform.anchorMax = new Vector2(0.55f, 1f);
            topTitle.rectTransform.pivot = new Vector2(0f, 1f);
            topTitle.rectTransform.offsetMin = new Vector2(48f, -TitleRowHeight);
            topTitle.rectTransform.offsetMax = new Vector2(0f, 0f);

            topPower = UiKit.Label(bar.transform, "Power", "", 46, InkTheme.Gold, UiFace.Title, TextAlignmentOptions.MidlineRight);
            topPower.rectTransform.anchorMin = new Vector2(0.45f, 1f);
            topPower.rectTransform.anchorMax = new Vector2(1f, 1f);
            topPower.rectTransform.pivot = new Vector2(1f, 1f);
            topPower.rectTransform.offsetMin = new Vector2(0f, -TitleRowHeight);
            topPower.rectTransform.offsetMax = new Vector2(-48f, 0f);

            subTabRow = UiKit.Rect(bar.transform, "SubTabs");
            UiKit.Band(subTabRow, false, 2f, SubTabRowHeight);
            var layout = subTabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 0, 0);
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
        }

        private void BuildTabBar(int siblingIndex)
        {
            RectTransform safe = UiKit.Rect(canvasRoot, "TabBarArea");
            safe.SetSiblingIndex(siblingIndex);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            tabBarArea = safe;
            tabBarGroup = safe.gameObject.AddComponent<CanvasGroup>();

            // Ink down behind the home indicator.
            Image under = UiKit.Image(safe, "IndicatorFill", InkTheme.Ink);
            UiKit.Band(under.rectTransform, false, -400f, 400f);
            Image bar = UiKit.Image(safe, "TabBar", InkTheme.Ink, raycast: true);
            UiKit.Band(bar.rectTransform, false, 0f, TabBarHeight);
            Image line = UiKit.Image(bar.transform, "GoldLine", InkTheme.GoldDim);
            UiKit.Band(line.rectTransform, true, 0f, 2f);

            RectTransform row = UiKit.Rect(bar.transform, "Tabs");
            UiKit.Band(row, true, 2f, TabBarHeight - 2f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            foreach (TabDef def in Tabs)
            {
                TabDef d = def;
                Image cell = UiKit.Image(row, d.Label, Color.white, raycast: true);
                Button button = cell.gameObject.AddComponent<Button>();
                button.targetGraphic = cell;
                cell.gameObject.AddComponent<UiSoundId>().Id = SoundIds.UiTab;
                InkStyle.SetFill(button, Color.clear);
                button.onClick.AddListener(() => OnTabClicked(d.Screen));

                bool lobby = d.Screen == GameScreen.Home;
                if (lobby)
                {
                    // The lobby tab is the raised seal in the middle.
                    Image seal = UiKit.Image(cell.transform, "Seal", InkTheme.Vermilion);
                    UiKit.Place(seal.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 40f), new Vector2(124f, 124f));
                    seal.sprite = RoundSprite();
                }
                TextMeshProUGUI glyph = UiKit.Label(cell.transform, "Glyph", d.Glyph, lobby ? 64 : 50, InkTheme.TextMuted, UiFace.Title);
                UiKit.Place(glyph.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, lobby ? 18f : -16f), new Vector2(160f, 80f));
                TextMeshProUGUI label = UiKit.Label(cell.transform, "Label", d.Label, 28, InkTheme.TextMuted);
                UiKit.Place(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(180f, 40f));
                tabButtons.Add(button);
            }
        }

        private void SetTabLook(Button button, bool selected)
        {
            TextMeshProUGUI[] labels = button.GetComponentsInChildren<TextMeshProUGUI>(true);
            bool lobby = button.transform.Find("Seal") != null;
            foreach (TextMeshProUGUI l in labels)
            {
                // The lobby glyph sits on its seal and stays light.
                bool onSeal = lobby && l.name == "Glyph";
                l.color = onSeal ? InkTheme.TextLight : selected ? InkTheme.Gold : InkTheme.TextMuted;
            }
            Transform seal = button.transform.Find("Seal");
            if (seal != null)
                seal.GetComponent<Image>().color = selected ? InkTheme.Vermilion : InkTheme.VermilionDeep;
        }

        private void OnTabClicked(GameScreen screen)
        {
            if (flow.IsTransitioning)
                return;
            GameScreen current = flow.Current;
            if (ScreenTransitionRules.TabIndex(current) == ScreenTransitionRules.TabIndex(screen))
                return;
            flow.GoTo(screen);
        }

        private static Sprite round;

        // A filled circle, made once.
        public static Sprite RoundSprite()
        {
            if (round != null)
                return round;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Round", hideFlags = HideFlags.DontSave };
            var px = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                    byte a = (byte)(Mathf.Clamp01(r - d) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            round = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return round;
        }
    }
}
