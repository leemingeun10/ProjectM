using Game.Client.Audio;
using System.Collections;
using Game.Client.Battle;
using Game.Client.Cultivation;
using Game.Client.Flow;
using Game.Client.Online;
using Game.Client.Story;
using Game.Client.Ui;
using Game.Sim.Battle;
using Game.Sim.Cultivation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Character
{
    // 단련 tab (the character screen): the character in 3D, the combat power with the 내공/외공
    // used in battle (100 + trained) and what each one decides, the two once-a-day training
    // buttons, and the appearance (외형) that follows story progress. The top bar and the tab
    // bar around it are NavShell's.
    //
    // Training: the result is saved the moment a button is pressed (so leaving mid-motion can
    // neither lose it nor apply it twice); the character plays the training show of the old 단련
    // screen (외공: the drill of the current 외공 tier; 내공: seated, with the qi effect of the
    // current 내공 tier), the numbers go up when it is back in its idle, and a banner follows if
    // the training reached a new tier.
    //
    // The screen's UI is built in code (TextMeshPro, UiKit) under this object on first enable, so
    // the scene only holds the root, this component and its references.
    public class CharacterInfoScreenController : MonoBehaviour
    {
        [SerializeField] private GameFlowController flow;
        [SerializeField] private CharacterAppearanceTable appearances;
        [Tooltip("The story map (story_part1.json); only its stage count is used, to read the story save.")]
        [SerializeField] private TextAsset storyData;
        [Tooltip("Looping stance shown while nothing happens.")]
        [SerializeField] private AnimationClip idleClip;
        [Tooltip("Looping seated (가부좌) clip the 내공 training sits in.")]
        [SerializeField] private AnimationClip meditationClip;
        [Tooltip("외공 drill per tier: 1 push-ups, 2 wooden dummy strikes, 3 one-arm handstand push-ups.")]
        [SerializeField] private AnimationClip[] externalDrills = new AnimationClip[3];
        [Tooltip("Per drill: apply foot IK. On for AI-generated clips (they carry IK goal curves), off for hand-keyed ones.")]
        [SerializeField] private bool[] externalDrillFootIK = new bool[3];

        private const float GainSeconds = 1.4f;
        private const float PulseSeconds = 0.9f;
        private const int PreviewWidth = 1000;
        private const int PreviewHeight = 760;

        private CharacterInfoStage stage;
        private RectTransform root;
        private RectTransform content;
        private TextMeshProUGUI powerText;
        private TextMeshProUGUI internalValue;
        private TextMeshProUGUI internalDetail;
        private TextMeshProUGUI internalTier;
        private TextMeshProUGUI internalEffect;
        private TextMeshProUGUI externalValue;
        private TextMeshProUGUI externalDetail;
        private TextMeshProUGUI externalTier;
        private TextMeshProUGUI externalEffect;
        private Button internalButton;
        private Button externalButton;
        private TextMeshProUGUI statusText;
        private TextMeshProUGUI appearanceText;
        private TextMeshProUGUI gainText;
        private GameObject tierUpBanner;
        private TextMeshProUGUI tierUpText;
        private Image flash;
        private Coroutine show;

        // Row of the appearance table the save calls for.
        private int ownedAppearance;

        public bool IsTraining => show != null;

        private void OnEnable()
        {
            if (root == null)
                Build();
            stage.SetActive(true);
            gainText.gameObject.SetActive(false);
            tierUpBanner.SetActive(false);
            flash.color = Clear(flash.color);
            ResetHighlights();

            ownedAppearance = OwnedAppearanceIndex();
            ShowAppearance(ownedAppearance);
            Refresh(CultivationStore.Load());
            content.localScale = Vector3.one * CharacterInfoLayout.Scale(root.rect.height);
        }

        private void OnDisable()
        {
            // Leaving mid-motion: the result is already saved, so just stop the presentation.
            if (show != null)
                StopCoroutine(show);
            show = null;
            stage?.SetActive(false);
        }

        private void OnDestroy() => stage?.Dispose();

        private void Update()
        {
            if (content != null)
                content.localScale = Vector3.one * CharacterInfoLayout.Scale(root.rect.height);
            stage?.Tick(Time.deltaTime);
            if (flash != null && flash.color.a > 0f)
                flash.color = new Color(flash.color.r, flash.color.g, flash.color.b, Mathf.MoveTowards(flash.color.a, 0f, Time.deltaTime * 1.2f));
        }

        private void LateUpdate() => stage?.ApplyLock();

        // ---- Training ----------------------------------------------------------------------

        public void TrainInternal() => StartTraining(external: false);

        public void TrainExternal() => StartTraining(external: true);

        private bool asking;

        // The server judges the day (TrainingGate); the result is saved when it answers.
        private async void StartTraining(bool external)
        {
            if (show != null || asking)
                return;
            CultivationStats current = CultivationStore.Load();
            // The buttons are locked unless training is open; this guards against a stale click.
            if (TrainingGate.Current(current) != TrainingAvailability.Available)
            {
                Refresh(current);
                return;
            }

            asking = true;
            internalButton.interactable = false;
            externalButton.interactable = false;
            statusText.text = "오늘의 단련: 서버에 묻는 중…";
            TrainingOutcome outcome = await TrainingGate.TrainAsync(external);
            asking = false;
            if (this == null || !isActiveAndEnabled)
                return;
            switch (outcome.Kind)
            {
                case TrainingOutcomeKind.Trained:
                    Sound.Play(external ? SoundIds.CultivationExternal : SoundIds.CultivationInternal);
                    show = StartCoroutine(Show(external, outcome.Before, outcome.After));
                    break;
                case TrainingOutcomeKind.AlreadyTrained:
                    Refresh(outcome.After);
                    statusText.text = "오늘의 단련: 이미 마쳤습니다 (서버 기준) · 내일 다시 단련할 수 있습니다";
                    break;
                default:
                    Refresh(CultivationStore.Load());
                    if (outcome.Kind == TrainingOutcomeKind.Failed)
                        statusText.text = "오늘의 단련: 서버에 닿지 않았습니다 · 잠시 뒤 다시 시도하세요";
                    break;
            }
        }

        private IEnumerator Show(bool external, CultivationStats before, CultivationStats after)
        {
            internalButton.interactable = false;
            externalButton.interactable = false;
            statusText.text = external ? "외공을 단련하는 중…" : "내공을 단련하는 중…";
            // The gain is revealed after the motion, so keep the pre-training numbers up.
            ShowNumbers(before);

            // The show is the one of the tier the training starts from, as on the old 단련 screen.
            int tierBefore = CultivationRules.GetTier(external ? before.ExternalPower : before.InternalPower);
            bool done = false;
            if (external)
            {
                AnimationClip drill = externalDrills != null && externalDrills.Length >= tierBefore ? externalDrills[tierBefore - 1] : null;
                if (drill != null)
                {
                    bool footIK = externalDrillFootIK != null && externalDrillFootIK.Length >= tierBefore && externalDrillFootIK[tierBefore - 1];
                    stage.PlayDrill(drill, CultivationScreenController.DrillFacing, footIK,
                        showDummy: tierBefore == CultivationScreenController.DummyDrillTier, () => done = true);
                }
                else
                {
                    Debug.LogWarning($"[CharacterInfo] 외공 {tierBefore}단계 동작 클립이 지정되지 않았습니다.");
                    done = true;
                }
            }
            else if (meditationClip != null)
            {
                // Sit down, run the qi effect for its whole length, stand back up.
                float sitSeconds = CultivationStage.FadeSeconds;
                stage.PlaySeated(meditationClip, sitSeconds + QiAuraEffect.DurationOf(tierBefore), () => done = true);
                yield return new WaitForSeconds(sitSeconds);
                stage.Qi.Play(tierBefore, () =>
                {
                    // Tier 3 bursts out of the preview: flash the whole screen gold and shake.
                    flash.color = new Color(InkTheme.Gold.r, InkTheme.Gold.g, InkTheme.Gold.b, 0.55f);
                    stage.Shake(1f);
                });
            }
            else
            {
                Debug.LogWarning("[CharacterInfo] 내공 단련의 가부좌 클립이 지정되지 않았습니다.");
                done = true;
            }
            // Done once the character is fully back in its idle.
            while (!done)
                yield return null;

            string name = external ? "외공" : "내공";
            Refresh(after);
            gainText.text = $"{name} +{CultivationRules.DailyGain}";
            gainText.gameObject.SetActive(true);
            Sound.Play(SoundIds.CultivationStatUp);
            StartCoroutine(FloatUp(gainText.rectTransform, GainSeconds));
            yield return Pulse(external
                ? new[] { powerText, externalValue, externalEffect }
                : new[] { powerText, internalValue, internalEffect });

            int tierAfter = CultivationRules.GetTier(external ? after.ExternalPower : after.InternalPower);
            if (tierAfter > tierBefore)
            {
                // Let the floating gain text clear the preview before the banner covers it.
                while (gainText.gameObject.activeSelf)
                    yield return null;
                tierUpText.text = CultivationScreenController.TierUpMessage(name, tierAfter);
                tierUpBanner.SetActive(true);
                Sound.Play(SoundIds.CultivationStatUp);
                yield return new WaitForSeconds(CultivationScreenController.TierUpSeconds);
                tierUpBanner.SetActive(false);
            }
            show = null;
        }

        // The changed numbers swell and flash gold, then settle.
        private static IEnumerator Pulse(TextMeshProUGUI[] texts)
        {
            var colors = new Color[texts.Length];
            for (int i = 0; i < texts.Length; i++)
                colors[i] = texts[i].color;

            for (float t = 0f; t < PulseSeconds; t += Time.deltaTime)
            {
                float k = t / PulseSeconds;
                float swell = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);
                for (int i = 0; i < texts.Length; i++)
                {
                    texts[i].rectTransform.localScale = Vector3.one * (1f + 0.35f * swell);
                    texts[i].color = Color.Lerp(colors[i], HighlightColor, swell);
                }
                yield return null;
            }

            for (int i = 0; i < texts.Length; i++)
            {
                texts[i].rectTransform.localScale = Vector3.one;
                texts[i].color = colors[i];
            }
        }

        private static readonly Color HighlightColor = new Color(1f, 0.86f, 0.42f);

        private IEnumerator FloatUp(RectTransform rt, float seconds)
        {
            Vector2 start = GainPosition;
            var text = rt.GetComponent<TextMeshProUGUI>();
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                rt.anchoredPosition = start + new Vector2(0f, 90f * Mathf.SmoothStep(0f, 1f, k));
                rt.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(0.6f, 1.1f, k / 0.15f) : Mathf.Lerp(1.1f, 1f, (k - 0.15f) / 0.85f));
                text.color = new Color(InkTheme.Gold.r, InkTheme.Gold.g, InkTheme.Gold.b, k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f);
                yield return null;
            }
            rt.gameObject.SetActive(false);
        }

        // A motion cut short (the screen was left) can leave a pulse or the gain text half way.
        private void ResetHighlights()
        {
            gainText.rectTransform.anchoredPosition = GainPosition;
            gainText.rectTransform.localScale = Vector3.one;
            gainText.color = InkTheme.Gold;
            foreach (TextMeshProUGUI text in new[] { internalValue, externalValue })
            {
                text.rectTransform.localScale = Vector3.one;
                text.color = InkTheme.TextLight;
            }
            foreach (TextMeshProUGUI text in new[] { powerText, internalEffect, externalEffect })
            {
                text.rectTransform.localScale = Vector3.one;
                text.color = InkTheme.Gold;
            }
        }

        // ---- Numbers -----------------------------------------------------------------------

        private void Refresh(CultivationStats stats)
        {
            ShowNumbers(stats);

            TrainingAvailability availability = TrainingGate.Current(stats);
            internalButton.interactable = availability == TrainingAvailability.Available;
            externalButton.interactable = availability == TrainingAvailability.Available;
            statusText.text = availability == TrainingAvailability.NeedsOnline
                ? "오늘의 단련: " + TrainingGate.NeedsOnlineText + " · 단련은 서버에서 판정합니다"
                : availability == TrainingAvailability.TrainedToday
                    ? "오늘의 단련: 완료 · 내일 다시 단련할 수 있습니다"
                    : "오늘의 단련: 아직 하지 않음 · 하루 한 번, 내공과 외공 중 하나";
        }

        private void ShowNumbers(CultivationStats stats)
        {
            CharacterInfoNumbers n = CharacterInfoNumbers.From(stats);
            // The tier (단계) goes by the trained amount, as in CultivationRules.
            internalTier.text = CultivationScreenController.TierLabel(stats.InternalPower);
            externalTier.text = CultivationScreenController.TierLabel(stats.ExternalPower);
            powerText.text = $"전투력 {CombatPowerText.Format(n.PowerPermille)}";
            internalValue.text = n.InternalPower.ToString();
            internalDetail.text = $"기본 {CombatPowerRules.BaseStat} + 단련 {n.TrainedInternal}";
            internalEffect.text = $"최대 체력 {n.MaxHp}";
            externalValue.text = n.ExternalPower.ToString();
            externalDetail.text = $"기본 {CombatPowerRules.BaseStat} + 단련 {n.TrainedExternal}";
            externalEffect.text = $"데미지 {n.DamagePercent}%";
        }

        // ---- Appearance --------------------------------------------------------------------

        // The appearance the story save calls for. A bad table or story file is reported and the
        // first row is used.
        private int OwnedAppearanceIndex()
        {
            if (appearances == null || appearances.Count == 0)
            {
                Debug.LogError("[CharacterInfo] 외형 표가 비어 있습니다.");
                return 0;
            }

            try
            {
                StoryBook book = StoryBook.Parse(storyData != null ? storyData.text : null);
                return appearances.IndexFor(book, StoryProgressStore.Load(book).Cleared);
            }
            catch (System.Exception e) when (e is AppearanceTableException || e is StoryDataException)
            {
                Debug.LogError($"[CharacterInfo] 외형을 정할 수 없어 첫 외형을 씁니다: {e.Message}");
                return 0;
            }
        }

        private void ShowAppearance(int index)
        {
            if (appearances == null || appearances.Count == 0)
            {
                appearanceText.text = "외형 없음";
                return;
            }

            CharacterAppearanceTable.Row row = appearances[index];
            stage.SetModel(row.prefab, row.tint);
            appearanceText.text = $"외형 · {row.displayName}";
        }

        // ---- UI construction ---------------------------------------------------------------

        private static readonly Vector2 GainPosition = new Vector2(0f, -560f);
        private static float BarsTop => Game.Client.Flow.NavShell.TopBarHeightFor(Game.Client.Flow.GameScreen.Cultivation);
        private const float BarsBottom = Game.Client.Flow.NavShell.TabBarHeight;

        private void Build()
        {
            root = (RectTransform)transform;
            stage = new CharacterInfoStage(idleClip, InkTheme.Charcoal, 1024, 1024 * PreviewHeight / PreviewWidth);

            // The content lies between the bars; its background reaches under them.
            Image background = UiKit.Image(root, "Background", InkTheme.Ink);
            UiKit.Stretch(background.rectTransform, 0f, -BarsBottom, 0f, -BarsTop);

            // Everything else hangs from the page's top in one container that shrinks to fit a
            // short page (CharacterInfoLayout), so nothing ends up under the tab bar.
            content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(root, false);
            content.anchorMin = new Vector2(0.5f, 1f);
            content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(1080f, CharacterInfoLayout.DesignHeight);

            var preview = new GameObject("Stage", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            preview.transform.SetParent(content, false);
            preview.texture = stage.Texture;
            preview.raycastTarget = false;
            Place(preview.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -400f), new Vector2(PreviewWidth, PreviewHeight));
            InkStyle.EnsureBorder(preview.rectTransform, InkTheme.Gold, -4f);

            Image nameBand = UiKit.Image(content, "AppearanceBand", InkTheme.Dim);
            Place(nameBand.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -744f), new Vector2(PreviewWidth - 8f, 72f));
            appearanceText = UiKit.Label(nameBand.transform, "Appearance", "", 32, InkTheme.TextLight);
            Stretch(appearanceText.rectTransform);

            powerText = UiKit.Label(content, "CombatPower", "", 56, InkTheme.Gold, UiFace.Title);
            Place(powerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(PreviewWidth, 90f));
            powerText.outlineWidth = 0.15f;
            powerText.outlineColor = new Color32(0, 0, 0, 200);

            BuildStatPanel(new Vector2(-250f, -960f), "내공", "內功 · 최대 체력을 정한다", out internalValue, out internalDetail, out internalTier, out internalEffect);
            BuildStatPanel(new Vector2(250f, -960f), "외공", "外功 · 데미지를 정한다", out externalValue, out externalDetail, out externalTier, out externalEffect);

            internalButton = UiKit.Button(content, "TrainInternal", "내공 단련", UiButtonKind.Primary, TrainInternal, 44f);
            Place((RectTransform)internalButton.transform, new Vector2(0.5f, 1f), new Vector2(-250f, CharacterInfoLayout.ButtonCentreY), new Vector2(480f, 140f));
            externalButton = UiKit.Button(content, "TrainExternal", "외공 단련", UiButtonKind.Primary, TrainExternal, 44f);
            Place((RectTransform)externalButton.transform, new Vector2(0.5f, 1f), new Vector2(250f, CharacterInfoLayout.ButtonCentreY), new Vector2(480f, 140f));

            statusText = UiKit.Label(content, "Status", "", 30, InkTheme.TextMuted);
            Place(statusText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -1320f), new Vector2(1000f, 60f));

            gainText = UiKit.Label(content, "Gain", "", 96, InkTheme.Gold, UiFace.Brush);
            gainText.outlineWidth = 0.2f;
            gainText.outlineColor = new Color32(0, 0, 0, 204);
            Place(gainText.rectTransform, new Vector2(0.5f, 1f), GainPosition, new Vector2(900f, 140f));

            Image banner = UiKit.Panel(content, "TierUp", InkPanelKind.Hanji);
            Place(banner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -640f), new Vector2(820f, 130f));
            tierUpText = UiKit.Label(banner.transform, "Text", "", 42, InkTheme.TextDark, UiFace.Title);
            Stretch(tierUpText.rectTransform);
            tierUpBanner = banner.gameObject;

            flash = UiKit.Image(root, "Flash", Clear(InkTheme.Gold));
            UiKit.Stretch(flash.rectTransform, 0f, -BarsBottom, 0f, -BarsTop);
        }

        private static Color Clear(Color c) => new Color(c.r, c.g, c.b, 0f);

        private void BuildStatPanel(Vector2 position, string name, string subtitle,
            out TextMeshProUGUI value, out TextMeshProUGUI detail, out TextMeshProUGUI tier, out TextMeshProUGUI effect)
        {
            Image panel = UiKit.Panel(content, name, InkPanelKind.Dark);
            Place(panel.rectTransform, new Vector2(0.5f, 1f), position, new Vector2(480f, 300f));
            Transform p = panel.transform;

            TextMeshProUGUI label = UiKit.Label(p, "Name", name, 40, InkTheme.Gold, UiFace.Title);
            Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(440f, 52f));

            TextMeshProUGUI sub = UiKit.Label(p, "Subtitle", subtitle, 22, InkTheme.TextMuted);
            Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -76f), new Vector2(440f, 30f));

            value = UiKit.Label(p, "Value", "0", 64, InkTheme.TextLight, UiFace.Title);
            Place(value.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -128f), new Vector2(440f, 74f));

            detail = UiKit.Label(p, "Detail", "", 24, InkTheme.TextMuted);
            Place(detail.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -180f), new Vector2(440f, 32f));

            tier = UiKit.Label(p, "Tier", "", 24, InkTheme.TextMuted);
            Place(tier.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -212f), new Vector2(440f, 32f));

            effect = UiKit.Label(p, "Effect", "", 34, InkTheme.Gold);
            effect.fontStyle = FontStyles.Bold;
            Place(effect.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -258f), new Vector2(440f, 44f));
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }
    }
}
