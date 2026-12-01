using System;
using System.Collections;
using Game.Client.Audio;
using Game.Client.Character;
using Game.Client.Cultivation;
using Game.Client.Field;
using Game.Client.Flow;
using Game.Client.Online;
using Game.Client.Story;
using Game.Client.Ui;
using Game.Sim.Cultivation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Lobby
{
    // The new home (로비): the protagonist in the chapter's look standing in their battle-ready
    // idle in the middle, over the current chapter's map rendered once and blurred. Top bar:
    // name and chapter on the left, combat power in the middle, "UI 숨기기" on the right (hides
    // everything but the character and the background until the screen is tapped). Bottom
    // right, the largest button: 이어하기, with the next stage, into the story map where the
    // story is. Bottom left: whether today's 단련 is still open, leading to the 단련 tab.
    //
    // The 3D rig and the map picture are made behind the loading screen at app start
    // (IStartupWork); the picture is made again only when the story has moved to another chapter.
    public class LobbyScreenController : MonoBehaviour, IStartupWork
    {
        private static readonly Vector3 StageOrigin = new Vector3(-300f, 0f, -300f);
        private const int StageWidth = 720;
        private const int StageHeight = 1280;
        // Two-handed hold: the blade reaches this far below the right fist (its hilt), and the left
        // fist's centre sits this far below the right one's (metres).
        private const float HiltBelowRightFist = 0.18f;
        private const float FistSpacing = 0.10f;

        [SerializeField] private GameFlowController flow;
        [SerializeField] private NavShell nav;
        [SerializeField] private TextAsset storyData;
        [SerializeField] private CharacterAppearanceTable appearances;
        [Tooltip("The lobby stance, looped: a two-handed sword idle (the left hand is put on the grip by LeftHandOnGrip).")]
        [SerializeField] private AnimationClip idleClip;
        [Header("Map shaders (as on the story field)")]
        [SerializeField] private Shader litShader;
        [SerializeField] private Shader glowShader;
        [SerializeField] private Shader skyShader;

        private StoryBook book;
        private CharacterInfoStage stage;
        private RenderTexture backdrop;
        private FieldMap backdropMap;
        private int backdropCleared = -1;
        private int appearanceShown = -1;

        private RectTransform ui;
        private SoundSettingsPopup settings;
        private CanvasGroup uiGroup;
        private RawImage view;
        private TextMeshProUGUI nameText;
        private TextMeshProUGUI chapterText;
        private TextMeshProUGUI powerText;
        private TextMeshProUGUI onlineText;
        private Button continueButton;
        private TextMeshProUGUI continueStage;
        private Button trainingCard;
        private TextMeshProUGUI trainingState;
        private Button restoreCatcher;
        private bool hidden;

        public bool IsUiHidden => hidden;
        public RenderTexture Backdrop => backdrop;

        public IEnumerator Prepare(Action<float> report)
        {
            EnsureBook();
            EnsureBuilt();
            report(0.1f);
            yield return null;
            RefreshBackdrop();
            report(0.7f);
            yield return null;
            RefreshCharacter();
            stage.SetActive(true);
            stage.RenderNow();
            stage.SetActive(false);
            report(1f);
        }

        private void OnEnable()
        {
            EnsureBook();
            EnsureBuilt();
            SetHidden(false);
            RefreshBackdrop();
            RefreshCharacter();
            stage.SetActive(true);
            Refresh();
            CultivationStore.Saved += OnCultivationSaved;
            OnlineService.Changed += RefreshOnline;
            CloudSyncService.DeviceChanged += OnSavesChanged;
            RefreshOnline();
        }

        private void OnDisable()
        {
            CultivationStore.Saved -= OnCultivationSaved;
            OnlineService.Changed -= RefreshOnline;
            CloudSyncService.DeviceChanged -= OnSavesChanged;
            stage?.SetActive(false);
            if (hidden && nav != null)
                nav.SetChromeHidden(false);
            hidden = false;
        }

        private void OnDestroy()
        {
            stage?.Dispose();
            if (backdrop != null)
            {
                backdrop.Release();
                Destroy(backdrop);
            }
        }

        private void Update() => stage?.Tick(Time.deltaTime);

        private void LateUpdate() => stage?.ApplyLock();

        private void OnCultivationSaved(CultivationStats stats) => Refresh();

        // A cloud merge landed after the lobby was drawn (late start-up sync): draw it again.
        private void OnSavesChanged()
        {
            RefreshBackdrop();
            RefreshCharacter();
            Refresh();
        }

        // The small 온라인 / 오프라인 mark under the chapter line.
        private void RefreshOnline()
        {
            if (onlineText == null)
                return;
            OnlineState state = OnlineService.State;
            onlineText.text = OnlineText.Status(state);
            onlineText.color = state == OnlineState.Online ? InkTheme.Jade : InkTheme.TextMuted;
            if (chapterText != null)
                Refresh();
        }

        private void EnsureBook()
        {
            if (book != null)
                return;
            try
            {
                book = StoryBook.Parse(storyData != null ? storyData.text : null);
            }
            catch (StoryDataException e)
            {
                Debug.LogError($"[Lobby] 스토리 데이터를 읽을 수 없습니다: {e.Message}", this);
            }
        }

        private StoryProgress LoadProgress() => book != null ? StoryProgressStore.Load(book) : default;

        // ---- Picture and character -----------------------------------------------------------

        // The map for the chapter the story is in: the prologue shows 1장's, the ending 3장's (the
        // chapters without a walkable map of their own sit before and after the mapped ones).
        private void RefreshBackdrop()
        {
            if (book == null || litShader == null)
                return;
            StoryProgress progress = LoadProgress();
            int ch = StoryProgressRules.CurrentChapter(book, progress);
            FieldMap map = FieldMaps.ForChapter(book.Chapter(ch).label);
            int mapChapter = ch;
            if (map == null)
            {
                map = ch <= 1 || progress.Cleared == 0 ? FieldMaps.All[0] : FieldMaps.All[FieldMaps.All.Count - 1];
                mapChapter = FieldRules.ChapterOf(book, map);
            }
            int cleared = mapChapter > 0 ? FieldRules.ClearedInChapter(book, progress, mapChapter) : 0;
            if (backdrop != null && map == backdropMap && cleared == backdropCleared)
                return;

            if (backdrop != null)
            {
                backdrop.Release();
                Destroy(backdrop);
            }
            backdrop = LobbyBackdrop.Render(map, Mathf.Max(0, cleared), litShader, glowShader, skyShader);
            backdropMap = map;
            backdropCleared = cleared;
            stage.SetBackdrop(backdrop);
        }

        private void RefreshCharacter()
        {
            if (appearances == null || appearances.Count == 0)
                return;
            int index = 0;
            try
            {
                if (book != null)
                    index = appearances.IndexFor(book, LoadProgress().Cleared);
            }
            catch (AppearanceTableException e)
            {
                Debug.LogError($"[Lobby] 외형을 정할 수 없어 첫 외형을 씁니다: {e.Message}");
            }
            if (index == appearanceShown)
                return;
            CharacterAppearanceTable.Row row = appearances[index];
            stage.SetModel(row.prefab, row.tint);
            appearanceShown = index;
        }

        // ---- Words -----------------------------------------------------------------------------

        private void Refresh()
        {
            StoryProgress progress = LoadProgress();
            chapterText.text = LobbyText.ChapterLine(book, progress);
            CultivationStats stats = CultivationStore.Load();
            powerText.text = NavShell.PowerText(stats);

            bool more = LobbyText.NextStage(book, progress, out string number, out string title);
            continueButton.interactable = more;
            continueStage.text = more ? $"{number}  {title}" : "모든 이야기를 마쳤다";

            TrainingAvailability availability = TrainingGate.Current(stats);
            trainingState.text = availability == TrainingAvailability.NeedsOnline
                ? "<color=#" + ColorUtility.ToHtmlStringRGB(InkTheme.TextMuted) + ">" + TrainingGate.NeedsOnlineText + "</color>\n<size=26>단련은 온라인에서 할 수 있다</size>"
                : availability == TrainingAvailability.TrainedToday
                ? "<color=#" + ColorUtility.ToHtmlStringRGB(InkTheme.TextMuted) + ">오늘은 마쳤다</color>\n<size=26>내일 다시 단련할 수 있다</size>"
                : "<color=#" + ColorUtility.ToHtmlStringRGB(InkTheme.Gold) + ">단련 가능</color>\n<size=26>내공 또는 외공 +" + CultivationRules.DailyGain + "</size>";
        }

        private void Continue()
        {
            if (!flow.IsTransitioning)
                flow.GoTo(GameScreen.Story);
        }

        private void OpenTraining()
        {
            if (!flow.IsTransitioning)
                flow.GoTo(GameScreen.Cultivation);
        }

        public void OpenSettings()
        {
            if (settings == null)
                settings = SoundSettingsPopup.Create(transform);
            settings.Open();
        }

        public SoundSettingsPopup Settings => settings;

        public void SetHidden(bool value)
        {
            hidden = value;
            if (uiGroup == null)
                return;
            uiGroup.alpha = value ? 0f : 1f;
            uiGroup.blocksRaycasts = !value;
            restoreCatcher.gameObject.SetActive(value);
            if (nav != null)
                nav.SetChromeHidden(value);
        }

        // ---- UI --------------------------------------------------------------------------------

        private void EnsureBuilt()
        {
            if (stage != null)
                return;
            stage = new CharacterInfoStage(idleClip, InkTheme.Ink, StageWidth, StageHeight, StageOrigin, trainingSet: false, name: "LobbyStage");
            // The lobby stance holds the sword in both hands (idleClip: a two-handed great-sword idle).
            stage.UseTwoHandedGrip(HiltBelowRightFist, FistSpacing);

            var rootRect = (RectTransform)transform;
            view = new GameObject("Stage", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            view.transform.SetParent(rootRect, false);
            view.texture = stage.Texture;
            view.raycastTarget = false;
            // Cover the screen, cropping the sides of a tall one (the picture is 9:16).
            var fitter = view.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = StageWidth / (float)StageHeight;

            ui = UiKit.Rect(rootRect, "UI");
            UiKit.Stretch(ui);
            ui.gameObject.AddComponent<SafeAreaFitter>().SetInsets(0f, NavShell.TabBarHeight);
            uiGroup = ui.gameObject.AddComponent<CanvasGroup>();

            // Ink shading fading in from the top and the bottom (reaching past the safe area), so
            // the bars and buttons read over the map. Hidden with the rest of the UI.
            Shade("TopShade", true, -60f, 520f, 0.9f);
            Shade("BottomShade", false, -200f, 760f, 0.85f);

            BuildTopBar();
            BuildContinue();
            BuildTrainingCard();

            restoreCatcher = UiKit.Button(rootRect, "ShowUi", "", UiButtonKind.Chip, () => SetHidden(false));
            InkStyle.SetFill(restoreCatcher, Color.clear);
            Transform border = restoreCatcher.transform.Find(InkStyle.BorderName);
            if (border != null)
                border.gameObject.SetActive(false);
            UiKit.Stretch((RectTransform)restoreCatcher.transform);
            restoreCatcher.gameObject.SetActive(false);
        }

        private void Shade(string name, bool atTop, float offset, float height, float strength)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(UIGradient));
            go.transform.SetParent(ui, false);
            var gradient = go.GetComponent<UIGradient>();
            gradient.raycastTarget = false;
            Color ink = new Color(InkTheme.Ink.r, InkTheme.Ink.g, InkTheme.Ink.b, strength);
            Color clear = new Color(ink.r, ink.g, ink.b, 0f);
            gradient.SetColors(atTop ? ink : clear, atTop ? clear : ink);
            UiKit.Band(gradient.rectTransform, atTop, offset, height);
        }

        private void BuildTopBar()
        {
            RectTransform bar = UiKit.Rect(ui, "TopBar");
            UiKit.Band(bar, true, 0f, NavShell.TitleRowHeight + 20f);

            nameText = UiKit.Label(bar, "Name", "꼬리", 56, InkTheme.TextLight, UiFace.Title, TextAlignmentOptions.BottomLeft);
            UiKit.Place(nameText.rectTransform, new Vector2(0f, 1f), new Vector2(44f, -14f), new Vector2(360f, 72f));
            chapterText = UiKit.Label(bar, "Chapter", "", 30, InkTheme.TextLight, UiFace.Body, TextAlignmentOptions.TopLeft);
            UiKit.Place(chapterText.rectTransform, new Vector2(0f, 1f), new Vector2(46f, -88f), new Vector2(420f, 44f));

            onlineText = UiKit.Label(bar, "Online", "", 24, InkTheme.TextMuted, UiFace.Body, TextAlignmentOptions.TopLeft);
            UiKit.Place(onlineText.rectTransform, new Vector2(0f, 1f), new Vector2(46f, -130f), new Vector2(240f, 34f));

            powerText = UiKit.Label(bar, "Power", "", 46, InkTheme.Gold, UiFace.Title);
            UiKit.Place(powerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(40f, -30f), new Vector2(360f, 90f));
            // The map behind is bright in places (fog, snow): the top line gets an ink rim.
            foreach (TextMeshProUGUI label in new[] { nameText, chapterText, powerText, onlineText })
            {
                label.outlineWidth = 0.18f;
                label.outlineColor = new Color32(26, 26, 26, 220);
            }

            Button hide = UiKit.Button(bar, "HideUi", "UI 숨기기", UiButtonKind.Chip, () => SetHidden(true), 28f);
            UiKit.Place((RectTransform)hide.transform, new Vector2(1f, 1f), new Vector2(-32f, -18f), new Vector2(180f, UiKit.MinTouch));
            // 설정: the 배경음 / 효과음 volumes.
            Button gear = UiKit.Button(bar, "Settings", "설정", UiButtonKind.Chip, OpenSettings, 28f);
            UiKit.Place((RectTransform)gear.transform, new Vector2(1f, 1f), new Vector2(-224f, -18f), new Vector2(UiKit.MinTouch + 20f, UiKit.MinTouch));
        }

        private void BuildContinue()
        {
            continueButton = UiKit.Button(ui, "Continue", "", UiButtonKind.Primary, Continue);
            var rt = (RectTransform)continueButton.transform;
            UiKit.Place(rt, new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(560f, 230f));
            TextMeshProUGUI label = UiKit.LabelOf(continueButton);
            label.text = "이어하기";
            label.fontSize = 72;
            label.alignment = TextAlignmentOptions.Top;
            UiKit.Stretch(label.rectTransform, 24f, 0f, 24f, 34f);
            continueStage = UiKit.Label(rt, "Stage", "", 30, InkTheme.TextLight);
            continueStage.alignment = TextAlignmentOptions.Bottom;
            continueStage.overflowMode = TextOverflowModes.Ellipsis;
            UiKit.Stretch(continueStage.rectTransform, 28f, 34f, 28f, 0f);
        }

        private void BuildTrainingCard()
        {
            trainingCard = UiKit.Button(ui, "TrainingCard", "", UiButtonKind.Secondary, OpenTraining);
            var rt = (RectTransform)trainingCard.transform;
            UiKit.Place(rt, new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(400f, 230f));
            TextMeshProUGUI label = UiKit.LabelOf(trainingCard);
            label.text = "오늘의 단련";
            label.fontSize = 36;
            label.alignment = TextAlignmentOptions.Top;
            UiKit.Stretch(label.rectTransform, 20f, 0f, 20f, 30f);
            trainingState = UiKit.Label(rt, "State", "", 34, InkTheme.TextLight);
            trainingState.alignment = TextAlignmentOptions.Bottom;
            UiKit.Stretch(trainingState.rectTransform, 20f, 28f, 20f, 0f);
        }
    }
}
