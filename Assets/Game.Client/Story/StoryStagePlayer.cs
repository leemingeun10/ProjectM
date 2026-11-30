using Game.Client.Audio;
using System;
using System.Collections.Generic;
using Game.Client.Battle;
using Game.Client.Cultivation;
using Game.Client.Flow;
using Game.Client.Stage;
using Game.Sim.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Story
{
    // Plays one story stage over the map: the script's entries tapped through one by one in the
    // script's order (StoryRun) — narration and lines under their illustration, blackouts,
    // tutorial notices, the battle where the script has it, and the choices. A battle is the
    // existing one, started through StageSelectController.PlayStoryBattle; when the player leaves
    // the battle screen the result comes back here. Closing the battle, or "지도로", drops the
    // stage without clearing it.
    // All story text comes from the story data; only UI words are written here.
    public class StoryStagePlayer : MonoBehaviour
    {
        [SerializeField] private GameFlowController flow;
        [SerializeField] private StageSelectController battles;
        // The overlay shown while a stage plays.
        [SerializeField] private GameObject root;
        [SerializeField] private Text headText;
        [SerializeField] private Button quitButton;
        [Header("Cut")]
        [SerializeField] private GameObject cutView;
        // Covers the whole cut view: a tap anywhere moves on.
        [SerializeField] private Button nextButton;
        [SerializeField] private Image artBackground;
        [SerializeField] private RawImage artImage;
        [SerializeField] private Text artCaption;
        // The cut illustrations, by stage and cut number (StoryCutArt.Key). A cut without one
        // shows its placeholder.
        [SerializeField] private StoryArtCatalog art;
        // How strongly the common finish (CutFinish: paper wash and hanji grain) lies over an
        // illustration. 0 = none.
        [SerializeField, Range(0f, 1f)] private float finishStrength = 1f;
        // How much an illustration that stays up moves (StoryCutArt.DriftUv). 0 = still.
        [SerializeField, Range(0f, 1f)] private float driftStrength = 0.5f;
        [SerializeField] private Text speakerText;
        [SerializeField] private Text lineText;
        [Header("Panel (tutorial, battle, defeat, choice)")]
        [SerializeField] private GameObject panelView;
        [SerializeField] private Text panelTitle;
        [SerializeField] private Text panelBody;
        [SerializeField] private Button primaryButton;
        [SerializeField] private Text primaryLabel;
        [SerializeField] private Button secondaryButton;
        [SerializeField] private Text secondaryLabel;

        private static readonly Color PlaceholderColor = new Color(0.78f, 0.78f, 0.77f);
        // Behind an illustration (seen only while none is set): the finish's paper.
        private static readonly Color PaperColor = new Color(0.93f, 0.89f, 0.78f);
        private static readonly Color BlackoutColor = new Color(0.067f, 0.078f, 0.09f);
        private static readonly Color BlackoutCaptionColor = new Color(0.79f, 0.8f, 0.81f);
        // A cut the script describes with this one word is a black frame, not a picture.
        private const string BlackoutWord = "암전";
        private const int PanelButtonCount = 3;

        // Three buttons are stacked, one full-width row each (canvas units, from the panel's middle).
        private const float StackTop = -250f;
        private const float StackStep = 180f;
        private const float StackHeight = 150f;
        private const float StackMargin = 60f;

        // The panel's buttons. The scene has two, side by side; the third (the choices have three
        // answers) is a copy of the second made on first use, and three are shown stacked.
        private readonly List<Button> panelButtons = new List<Button>();
        private readonly List<ButtonPlace> sidePlaces = new List<ButtonPlace>();
        private readonly List<Text> panelLabels = new List<Text>();
        private readonly Action[] panelActions = new Action[PanelButtonCount];

        private struct ButtonPlace
        {
            public Vector2 AnchorMin, AnchorMax, Position, Size;
        }

        private StoryRun run;
        private Action<StoryRun> onFinished;
        private Action onLeft;
        // The last line shown, repeated on the choice panel so the question is on screen.
        private StoryEntry lastLine;

        // The layer of the common finish, made on first use over the illustration.
        private RawImage finishLayer;
        // The illustration on screen (null while a placeholder, a blackout or a panel is up), the
        // part of it shown at rest, and when it came up (unscaled time). Cuts that follow each
        // other with the same illustration keep all three, so the screen does not change.
        private Texture2D shownPicture;
        private Rect shownUv;
        private float shownAt;

        // The illustration the cut on screen shows, or null.
        public Texture2D ShownPicture => shownPicture;
        // How long that illustration has been up, in seconds.
        public float ShownSeconds => shownPicture != null ? Time.unscaledTime - shownAt : 0f;

        // The drift's strength, 0..1 (0 = the illustration stays still).
        public float DriftStrength
        {
            get => driftStrength;
            set => driftStrength = Mathf.Clamp01(value);
        }

        public bool IsRunning => run != null;

        // The common finish's strength, 0..1. Setting it shows at once on the cut on screen.
        public float FinishStrength
        {
            get => finishStrength;
            set
            {
                finishStrength = Mathf.Clamp01(value);
                ApplyFinish(artImage.enabled);
            }
        }
        public StoryRun Run => run;

        private void Awake()
        {
            if (run == null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            quitButton.onClick.AddListener(Leave);
            nextButton.onClick.AddListener(OnNext);
        }

        private void OnDisable()
        {
            quitButton.onClick.RemoveListener(Leave);
            nextButton.onClick.RemoveListener(OnNext);
        }

        // progress: the save as it stands (the answers so far). isReplay: the stage was cleared
        // before, so its choices are not asked again. finished: the stage reached its end (the
        // caller records it). left: the player left early (nothing recorded).
        public void Play(StoryBook book, int stageIndex, StoryProgress progress, bool isReplay, Action<StoryRun> finished, Action left)
        {
            run = new StoryRun(book.stages[stageIndex], stageIndex, progress, isReplay);
            onFinished = finished;
            onLeft = left;
            lastLine = null;
            root.SetActive(true);
            Show();
        }

        private void Show()
        {
            if (run.IsFinished)
            {
                StoryRun done = run;
                End();
                onFinished?.Invoke(done);
                return;
            }

            StoryStage stage = run.Stage;
            StoryStep step = run.Current;
            headText.text = $"{stage.id} {stage.name}, {run.EntryNumber}/{run.EntryTotal}";
            switch (step.Kind)
            {
                case StoryStepKind.Line:
                    lastLine = step.Entry;
                    ShowLine(stage, step.Entry);
                    break;
                case StoryStepKind.Blackout:
                    ShowBlackout(step.Entry);
                    break;
                case StoryStepKind.Tutorial:
                    SplitDirective(step.Entry.text, out string tutorialTitle, out string tutorialBody);
                    ShowPanel(tutorialTitle, tutorialBody, ("계속", () => { run.Next(); Show(); }));
                    break;
                case StoryStepKind.Battle:
                    ShowPanel(BattleTitle(), BattleGuide(stage), ("전투 시작", StartBattle));
                    break;
                case StoryStepKind.Lost:
                    ShowPanel("패배", run.BattleCount > 1
                            ? $"{run.BattleCount}판을 모두 이겨야 다음으로 넘어간다. 다시 도전하면 첫 판부터 시작한다."
                            : "이 스테이지는 이겨야 다음으로 넘어간다.",
                        ("다시 싸우기", () => { run.Retry(); Show(); }), ("지도로", Leave));
                    break;
                case StoryStepKind.Choice:
                    ShowChoice("선택", StoryChoiceRules.Options, answer => run.Choose(answer));
                    break;
                case StoryStepKind.FinalChoice:
                    ShowChoice("마지막 선택", run.FinalOptions, answer => run.ChooseFinal(answer));
                    break;
            }
        }

        // "튜토리얼: 한 획 긋기" -> "튜토리얼", "한 획 긋기"; "암전, 둔탁한 소리" -> "암전", "둔탁한 소리".
        private static void SplitDirective(string text, out string head, out string rest)
        {
            int at = text.IndexOf(": ", StringComparison.Ordinal);
            int width = 2;
            if (at < 0)
            {
                at = text.IndexOf(", ", StringComparison.Ordinal);
            }
            if (at < 0)
            {
                at = text.IndexOf(' ');
                width = 1;
            }
            head = at < 0 ? text : text.Substring(0, at);
            rest = at < 0 ? string.Empty : text.Substring(at + width);
        }

        // The opponent's name, with the round of a series ("구호 (2/3)").
        private string BattleTitle()
            => run.BattleCount > 1 ? $"{run.CurrentBattle.enemy} ({RoundLabel()})" : run.CurrentBattle.enemy;

        private string RoundLabel() => $"{run.BattleRound + 1}/{run.BattleCount}";

        // The battle panel's body: the recommended combat power next to the player's own. A forced
        // loss has no recommendation, so only the player's is shown.
        private string BattleGuide(StoryStage stage)
        {
            string own = $"내 전투력 {CombatPowerText.Format(BattleMatchups.PlayerStats(CultivationStore.Load()))}";
            string power = stage.recommendedPowerPermille > 0
                ? $"권장 전투력 {CombatPowerText.Format(stage.recommendedPowerPermille)} · {own}"
                : own;
            return run.BattleCount > 1
                ? $"연전 {RoundLabel()} · {run.BattleCount}판을 모두 이겨야 한다. 첫 판에 고른 무공으로 끝까지 싸운다. 판마다 체력은 새로 채운다.\n{power}"
                : power;
        }

        private void ShowLine(StoryStage stage, StoryEntry entry)
        {
            Sound.Duck(true);
            PlayCues(stage, entry);
            string cut = stage.cuts[entry.cut];
            bool black = cut == BlackoutWord;
            Texture2D picture = black || art == null ? null : art.FindCut(stage.id, entry.cut);
            if (picture != null)
                ShowPicture(picture);
            else
                ShowArt(black, black ? $"<b>{BlackoutWord}</b>" :$"<b>일러스트 자리 {entry.cut + 1}/{stage.cuts.Length}</b>\n{cut}");

            bool spoken = entry.Kind == StoryEntryKind.Line;
            speakerText.gameObject.SetActive(spoken);
            speakerText.text = spoken ? entry.speaker : string.Empty;
            speakerText.color = spoken && entry.hero ? StoryMapPalette.Jade : StoryMapPalette.Ink;
            lineText.text = entry.text;
        }

        // The sounds the script describes in this line (CutSoundCues).
        private static void PlayCues(StoryStage stage, StoryEntry entry)
        {
            foreach (CutSoundCues.Cue cue in CutSoundCues.For(stage, entry))
                Sound.PlayAfter(cue.Id, cue.Delay);
        }

        private void ShowBlackout(StoryEntry entry)
        {
            Sound.Duck(true);
            PlayCues(run.Stage, entry);
            SplitDirective(entry.text, out string head, out string rest);
            ShowArt(true, string.IsNullOrEmpty(rest) ? $"<b>{head}</b>" : $"<b>{head}</b>\n{rest}");
            speakerText.gameObject.SetActive(false);
            speakerText.text = string.Empty;
            lineText.text = string.Empty;
        }

        // A cut with its illustration: the picture fills the square without being stretched (what
        // sticks out of the square is cut off evenly), under the common finish.
        private void ShowPicture(Texture2D picture)
        {
            cutView.SetActive(true);
            panelView.SetActive(false);
            Rect box = artImage.rectTransform.rect;
            if (picture != shownPicture)
            {
                // A new illustration starts at rest; the same one as the cut before just stays.
                shownPicture = picture;
                shownUv = StoryCutArt.CoverUv(picture.width, picture.height, box.width, box.height);
                shownAt = Time.unscaledTime;
                artImage.uvRect = shownUv;
            }
            artImage.texture = picture;
            artImage.color = Color.white;
            artImage.enabled = true;
            ApplyFinish(true);
            artBackground.color = PaperColor;
            artCaption.text = string.Empty;
        }

        // Shows or hides the finish layer. It sits right above the illustration (below the
        // caption) and never takes a tap.
        private void ApplyFinish(bool shown)
        {
            shown = shown && finishStrength > 0f;
            if (finishLayer == null)
            {
                if (!shown)
                    return;
                var go = new GameObject("CutFinish", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
                var rect = (RectTransform)go.transform;
                rect.SetParent(artImage.transform.parent, false);
                rect.SetSiblingIndex(artImage.transform.GetSiblingIndex() + 1);
                rect.anchorMin = artImage.rectTransform.anchorMin;
                rect.anchorMax = artImage.rectTransform.anchorMax;
                rect.offsetMin = artImage.rectTransform.offsetMin;
                rect.offsetMax = artImage.rectTransform.offsetMax;
                finishLayer = go.GetComponent<RawImage>();
                finishLayer.texture = CutFinish.Texture;
                finishLayer.uvRect = new Rect(0f, 0f, CutFinish.Tiling, CutFinish.Tiling);
                finishLayer.raycastTarget = false;
            }
            finishLayer.color = new Color(1f, 1f, 1f, finishStrength);
            finishLayer.gameObject.SetActive(shown);
        }

        // A cut without an illustration (or a blackout): a plain frame naming the picture to come.
        private void ShowArt(bool black, string caption)
        {
            cutView.SetActive(true);
            panelView.SetActive(false);
            artImage.texture = null;
            artImage.enabled = false;
            shownPicture = null;
            ApplyFinish(false);
            artBackground.color = black ? BlackoutColor : PlaceholderColor;
            artCaption.text = caption;
            artCaption.color = black ? BlackoutCaptionColor : StoryMapPalette.InkSoft;
        }

        private void ShowChoice(string title, IReadOnlyList<StoryAnswer> options, Action<StoryAnswer> choose)
        {
            var buttons = new (string, Action)[options.Count];
            for (int i = 0; i < options.Count; i++)
            {
                StoryAnswer answer = options[i];
                buttons[i] = (StoryChoiceRules.Name(answer), () => { choose(answer); Show(); });
            }
            string question = lastLine == null ? string.Empty
                : lastLine.Kind == StoryEntryKind.Line ? $"{lastLine.speaker}: {lastLine.text}"
                : lastLine.text;
            ShowPanel(title, question, buttons);
        }

        private void ShowPanel(string title, string body, params (string label, Action action)[] buttons)
        {
            EnsurePanelButtons();
            cutView.SetActive(false);
            panelView.SetActive(true);
            panelTitle.text = title;
            panelBody.text = body;
            bool stacked = buttons.Length > 2;
            for (int i = 0; i < PanelButtonCount; i++)
            {
                bool used = i < buttons.Length;
                panelButtons[i].gameObject.SetActive(used);
                panelLabels[i].text = used ? buttons[i].label : string.Empty;
                panelActions[i] = used ? buttons[i].action : null;

                var rt = (RectTransform)panelButtons[i].transform;
                if (stacked)
                {
                    rt.anchorMin = new Vector2(0f, 0.5f);
                    rt.anchorMax = new Vector2(1f, 0.5f);
                    rt.anchoredPosition = new Vector2(0f, StackTop - StackStep * i);
                    rt.sizeDelta = new Vector2(-2f * StackMargin, StackHeight);
                }
                else
                {
                    ButtonPlace place = sidePlaces[i];
                    rt.anchorMin = place.AnchorMin;
                    rt.anchorMax = place.AnchorMax;
                    rt.anchoredPosition = place.Position;
                    rt.sizeDelta = place.Size;
                }
            }
        }

        private void EnsurePanelButtons()
        {
            if (panelButtons.Count > 0)
                return;

            Button third = Instantiate(secondaryButton, secondaryButton.transform.parent);
            third.name = "TertiaryButton";
            third.transform.SetSiblingIndex(secondaryButton.transform.GetSiblingIndex() + 1);

            panelButtons.Add(primaryButton);
            panelButtons.Add(secondaryButton);
            panelButtons.Add(third);
            panelLabels.Add(primaryLabel);
            panelLabels.Add(secondaryLabel);
            panelLabels.Add(third.GetComponentInChildren<Text>(true));
            for (int i = 0; i < PanelButtonCount; i++)
            {
                int slot = i;
                panelButtons[i].onClick.AddListener(() => panelActions[slot]?.Invoke());
                // Where the scene puts the buttons (the third is only ever shown stacked).
                var rt = (RectTransform)panelButtons[i].transform;
                sidePlaces.Add(new ButtonPlace { AnchorMin = rt.anchorMin, AnchorMax = rt.anchorMax, Position = rt.anchoredPosition, Size = rt.sizeDelta });
            }
        }

        private void OnNext()
        {
            if (run == null || run.IsFinished)
                return;
            StoryStepKind kind = run.Current.Kind;
            if (kind != StoryStepKind.Line && kind != StoryStepKind.Blackout)
                return;
            run.Next();
            Show();
        }

        private void StartBattle()
        {
            StoryRun battleRun = run;
            StoryStage stage = battleRun.Stage;
            StoryBattle battle = battleRun.CurrentBattle;
            int round = battleRun.BattleRound;
            string outcomeLabel = string.IsNullOrEmpty(stage.outcomeLabel) ? null : stage.outcomeLabel;
            string roundLabel = battleRun.BattleCount > 1 ? RoundLabel() : null;
            Sound.Duck(false);
            Sound.SetNextBattleMusic(SoundRules.BattleMusicFor(stage));
            battles.PlayStoryBattle(battle.aiStage, stage.EnemyStats(round), stage.Theme, stage.Look,
                stage.starter ? StarterTechnique.Create() : null,
                battleRun.SeriesTechnique,
                steps => { if (run == battleRun && !run.IsFinished && run.Current.Kind == StoryStepKind.Battle) run.HoldTechnique(steps); },
                outcome => new BattleReplayController.ReplayExit
                {
                    OutcomeLabel = outcomeLabel,
                    OpponentName = battle.enemy,
                    RoundLabel = roundLabel,
                    ContinueLabel = "계속",
                    OnContinue = () => flow.GoTo(GameScreen.Story, () => OnBattleReturned(battleRun, round, outcome)),
                    CloseLabel = "지도로",
                    OnClose = () => flow.GoTo(GameScreen.Story, () => { if (run == battleRun) Leave(); }),
                });
        }

        private void OnBattleReturned(StoryRun battleRun, int round, BattleOutcome outcome)
        {
            if (run != battleRun || run.IsFinished || run.Current.Kind != StoryStepKind.Battle || run.BattleRound != round)
                return;
            run.ReportBattle(outcome);
            Show();
        }

        // Back to the map without recording anything.
        private void Leave()
        {
            if (run == null)
                return;
            End();
            onLeft?.Invoke();
        }

        // The slow drift of the illustration on screen.
        private void Update()
        {
            if (shownPicture == null || !artImage.enabled)
                return;
            artImage.uvRect = StoryCutArt.DriftUv(shownUv, Time.unscaledTime - shownAt, driftStrength);
        }

        private void End()
        {
            Sound.Duck(false);
            run = null;
            shownPicture = null;
            for (int i = 0; i < PanelButtonCount; i++)
                panelActions[i] = null;
            root.SetActive(false);
        }
    }
}
