using System.Collections;
using Game.Client.Battle;
using Game.Client.Cultivation;
using Game.Client.Flow;
using Game.Client.Story;
using Game.Client.Ui;
using Game.Sim.Battle;
using Game.Sim.Cultivation;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Character
{
    // 캐릭터 screen (prototype; takes the place of the 단련 screen): the character in 3D, the combat
    // power with the 내공/외공 used in battle (100 + trained) and what each one decides, the two
    // once-a-day training buttons, and the appearance (외형) that follows story progress.
    //
    // Training: the result is saved the moment a button is pressed (so leaving mid-motion can
    // neither lose it nor apply it twice); the character plays the training show of the old 단련
    // screen (외공: the drill of the current 외공 tier; 내공: seated, with the qi effect of the
    // current 내공 tier), the numbers go up when it is back in its idle, and a banner follows if
    // the training reached a new tier.
    //
    // The screen's UI is built in code under this object on first enable, so the scene only holds
    // the root, this component and its references.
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
        [Tooltip("Leave empty to use the built-in legacy font.")]
        [SerializeField] private Font font;

        private const float GainSeconds = 1.4f;
        private const float PulseSeconds = 0.9f;
        private const int PreviewWidth = 880;
        private const int PreviewHeight = 760;

        private CharacterInfoStage stage;
        private RectTransform root;
        private Text powerText;
        private Text internalValue;
        private Text internalDetail;
        private Text internalTier;
        private Text internalEffect;
        private Text externalValue;
        private Text externalDetail;
        private Text externalTier;
        private Text externalEffect;
        private Button internalButton;
        private Button externalButton;
        private Button previewButton;
        private Text statusText;
        private Text appearanceText;
        private Text gainText;
        private GameObject tierUpBanner;
        private Text tierUpText;
        private Image flash;
        private Coroutine show;

        // Row of the appearance table the save calls for, and the one on screen (the temp preview
        // button moves only the second).
        private int ownedAppearance;
        private int shownAppearance;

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
            stage?.Tick(Time.deltaTime);
            if (flash != null && flash.color.a > 0f)
                flash.color = new Color(flash.color.r, flash.color.g, flash.color.b, Mathf.MoveTowards(flash.color.a, 0f, Time.deltaTime * 1.2f));
        }

        private void LateUpdate() => stage?.ApplyLock();

        // ---- Training ----------------------------------------------------------------------

        public void TrainInternal() => StartTraining(external: false);

        public void TrainExternal() => StartTraining(external: true);

        private void StartTraining(bool external)
        {
            if (show != null)
                return;

            int today = CultivationStore.Today();
            CultivationStats before = CultivationStore.Load();
            // The buttons are disabled once trained; this guards against a stale click.
            if (CultivationRules.HasTrainedToday(before, today))
            {
                Refresh(before);
                return;
            }

            CultivationStats after = external
                ? CultivationRules.AddExternalPower(before, today)
                : CultivationRules.AddInternalPower(before, today);
            CultivationStore.Save(after);
            show = StartCoroutine(Show(external, before, after));
        }

        private IEnumerator Show(bool external, CultivationStats before, CultivationStats after)
        {
            internalButton.interactable = false;
            externalButton.interactable = false;
            previewButton.interactable = false;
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
                yield return new WaitForSeconds(CultivationScreenController.TierUpSeconds);
                tierUpBanner.SetActive(false);
            }
            show = null;
        }

        // The changed numbers swell and flash gold, then settle.
        private static IEnumerator Pulse(Text[] texts)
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
            var text = rt.GetComponent<Text>();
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
            foreach (Text text in new[] { internalValue, externalValue })
            {
                text.rectTransform.localScale = Vector3.one;
                text.color = InkTheme.TextLight;
            }
            foreach (Text text in new[] { powerText, internalEffect, externalEffect })
            {
                text.rectTransform.localScale = Vector3.one;
                text.color = InkTheme.Gold;
            }
        }

        // ---- Numbers -----------------------------------------------------------------------

        private void Refresh(CultivationStats stats)
        {
            ShowNumbers(stats);

            bool trained = CultivationRules.HasTrainedToday(stats, CultivationStore.Today());
            internalButton.interactable = !trained;
            externalButton.interactable = !trained;
            previewButton.interactable = true;
            statusText.text = trained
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
                int stageCount = StoryBook.Parse(storyData != null ? storyData.text : null).StageCount;
                return appearances.IndexFor(StoryProgressStore.Load(stageCount).Cleared);
            }
            catch (System.Exception e) when (e is AppearanceTableException || e is StoryDataException)
            {
                Debug.LogError($"[CharacterInfo] 외형을 정할 수 없어 첫 외형을 씁니다: {e.Message}");
                return 0;
            }
        }

        private void ShowAppearance(int index)
        {
            shownAppearance = index;
            if (appearances == null || appearances.Count == 0)
            {
                appearanceText.text = "외형 없음";
                return;
            }

            CharacterAppearanceTable.Row row = appearances[index];
            stage.SetModel(row.prefab, row.tint);
            appearanceText.text = index == ownedAppearance
                ? $"외형 · {row.displayName}"
                : $"외형 · {row.displayName} <size=24>(미리보기)</size>";
        }

        // TEMP: steps through every appearance. Display only; nothing is saved, and the screen
        // goes back to the owned appearance the next time it opens.
        public void PreviewNextAppearance()
        {
            if (show != null || appearances == null || appearances.Count == 0)
                return;
            ShowAppearance((shownAppearance + 1) % appearances.Count);
        }

        // ---- UI construction ---------------------------------------------------------------

        private static readonly Vector2 GainPosition = new Vector2(0f, -560f);

        private void Build()
        {
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            root = (RectTransform)transform;
            stage = new CharacterInfoStage(idleClip, InkTheme.Charcoal, 1024, 1024 * PreviewHeight / PreviewWidth);

            Image background = MakeImage(root, "Background", InkTheme.Ink);
            Stretch(background.rectTransform);

            Button home = MakeButton(root, "〈 홈으로", InkButtonKind.Chip, 30, () => flow.GoTo(GameScreen.Home));
            Place((RectTransform)home.transform, new Vector2(0f, 1f), new Vector2(150f, -200f), new Vector2(220f, 84f));

            Text title = MakeText(root, "Title", "캐릭터", 56, InkTheme.TextLight, TextAnchor.MiddleCenter);
            InkStyle.StyleTitle(title, 56, InkTheme.TextLight, 14f);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(400f, 90f));

            var preview = new GameObject("Stage", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            preview.transform.SetParent(root, false);
            preview.texture = stage.Texture;
            preview.raycastTarget = false;
            Place(preview.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -650f), new Vector2(PreviewWidth, PreviewHeight));
            InkStyle.EnsureBorder(preview.rectTransform, InkTheme.Gold, -4f);

            Image nameBand = MakeImage(root, "AppearanceBand", InkTheme.Dim);
            nameBand.raycastTarget = false;
            Place(nameBand.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -990f), new Vector2(PreviewWidth - 8f, 72f));
            appearanceText = MakeText(nameBand.rectTransform, "Appearance", "", 34, InkTheme.TextLight, TextAnchor.MiddleCenter);
            Stretch(appearanceText.rectTransform);

            previewButton = MakeButton(root, "외형 미리보기(임시)", InkButtonKind.Chip, 26, PreviewNextAppearance);
            Place((RectTransform)previewButton.transform, new Vector2(0.5f, 1f), new Vector2(270f, -320f), new Vector2(310f, 72f));

            powerText = MakeText(root, "CombatPower", "", 60, InkTheme.Gold, TextAnchor.MiddleCenter);
            InkStyle.StyleTitle(powerText, 60, InkTheme.Gold, 4f);
            Place(powerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -1100f), new Vector2(1000f, 90f));

            BuildStatPanel(new Vector2(-235f, -1320f), "내공", "內功 · 최대 체력을 정한다", out internalValue, out internalDetail, out internalTier, out internalEffect);
            BuildStatPanel(new Vector2(235f, -1320f), "외공", "外功 · 데미지를 정한다", out externalValue, out externalDetail, out externalTier, out externalEffect);

            internalButton = MakeButton(root, "내공 단련", InkButtonKind.Primary, 40, TrainInternal);
            Place((RectTransform)internalButton.transform, new Vector2(0.5f, 1f), new Vector2(-235f, -1570f), new Vector2(440f, 120f));
            externalButton = MakeButton(root, "외공 단련", InkButtonKind.Primary, 40, TrainExternal);
            Place((RectTransform)externalButton.transform, new Vector2(0.5f, 1f), new Vector2(235f, -1570f), new Vector2(440f, 120f));

            statusText = MakeText(root, "Status", "", 30, InkTheme.TextMuted, TextAnchor.MiddleCenter);
            Place(statusText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -1680f), new Vector2(1000f, 60f));

            gainText = MakeText(root, "Gain", "", 84, InkTheme.Gold, TextAnchor.MiddleCenter);
            InkStyle.StyleTitle(gainText, 84, InkTheme.Gold, 6f);
            gainText.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
            Place(gainText.rectTransform, new Vector2(0.5f, 1f), GainPosition, new Vector2(900f, 140f));

            Image banner = MakeImage(root, "TierUp", Color.white);
            InkStyle.StylePanel(banner, InkPanelKind.Hanji);
            banner.raycastTarget = false;
            // Low in the stage view, above the appearance band.
            Place(banner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -870f), new Vector2(820f, 130f));
            tierUpText = MakeText(banner.rectTransform, "Text", "", 40, InkTheme.TextDark, TextAnchor.MiddleCenter);
            InkStyle.StyleTitle(tierUpText, 40, InkTheme.TextDark, 4f);
            Stretch(tierUpText.rectTransform);
            tierUpBanner = banner.gameObject;

            flash = MakeImage(root, "Flash", Clear(InkTheme.Gold));
            flash.raycastTarget = false;
            Stretch(flash.rectTransform);
        }

        private static Color Clear(Color c) => new Color(c.r, c.g, c.b, 0f);

        private void BuildStatPanel(Vector2 position, string name, string subtitle, out Text value, out Text detail, out Text tier, out Text effect)
        {
            Image panel = MakeImage(root, name, Color.white);
            InkStyle.StylePanel(panel, InkPanelKind.Dark);
            Place(panel.rectTransform, new Vector2(0.5f, 1f), position, new Vector2(440f, 330f));

            Text label = MakeText(panel.rectTransform, "Name", name, 36, InkTheme.Gold, TextAnchor.MiddleCenter);
            InkStyle.StyleTitle(label, 36, InkTheme.Gold, 10f);
            Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(400f, 50f));

            Text sub = MakeText(panel.rectTransform, "Subtitle", subtitle, 22, InkTheme.TextMuted, TextAnchor.MiddleCenter);
            Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(400f, 30f));

            value = MakeText(panel.rectTransform, "Value", "0", 64, InkTheme.TextLight, TextAnchor.MiddleCenter);
            InkStyle.StyleTitle(value, 64, InkTheme.TextLight, 2f);
            Place(value.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -136f), new Vector2(400f, 74f));

            detail = MakeText(panel.rectTransform, "Detail", "", 24, InkTheme.TextMuted, TextAnchor.MiddleCenter);
            Place(detail.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -192f), new Vector2(400f, 34f));

            tier = MakeText(panel.rectTransform, "Tier", "", 24, InkTheme.TextMuted, TextAnchor.MiddleCenter);
            Place(tier.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -228f), new Vector2(400f, 34f));

            effect = MakeText(panel.rectTransform, "Effect", "", 34, InkTheme.Gold, TextAnchor.MiddleCenter);
            Place(effect.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -284f), new Vector2(400f, 46f));
        }

        private Button MakeButton(RectTransform parent, string label, InkButtonKind kind, int fontSize, UnityEngine.Events.UnityAction onClick)
        {
            Image image = MakeImage(parent, "Button", Color.white);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text text = MakeText(image.rectTransform, "Text", label, fontSize, InkTheme.TextLight, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            InkStyle.StyleButton(button, kind);
            button.onClick.AddListener(onClick);
            return button;
        }

        private static Image MakeImage(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private Text MakeText(RectTransform parent, string name, string content, int size, Color color, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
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
