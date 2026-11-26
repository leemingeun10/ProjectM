using System;
using System.Collections.Generic;
using System.Text;
using Game.Client.Battle;
using Game.Client.Cultivation;
using Game.Client.Flow;
using Game.Client.Progress;
using Game.Client.Pvp;
using Game.Client.Scenery;
using Game.Client.Stroke;
using Game.Client.Technique;
using Game.Client.Ui;
using Game.Sim.Ai;
using Game.Sim.Battle;
using Game.Sim.Cultivation;
using Game.Sim.Progress;
using Game.Sim.Pvp;
using Game.Sim.Stroke;
using Game.Sim.Technique;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Stage
{
    // Battle entry for both the 수련 (PvE stage list) and 비무 (PvP lobby) screens.
    // 수련 opens on a chapter list (StageChapters); a chapter whose first stage is still locked is
    // disabled. Picking one shows only that chapter's stages, its last stage marked as the boss.
    // Stage list: one button per StageCatalog entry, locked ones disabled. Picking a stage pits
    // one of the player's complete technique slots (asking which when there are several) against
    // that stage's seeded AI, moves to the battle screen to replay it, and records the clear on a win.
    // PvP: the lobby's start button runs the same slot pick against an opponent from IPvpBackend
    // and reports the outcome once the replay ends.
    // Stats: 수련 and story battles pit the player's trained stats against the stage's enemy stats;
    // 비무 is 100 / 100 on both sides (BattleMatchups).
    // Techniques are never drawn here: with no complete slot the popup points to 무공 제작.
    // Game.sim decides everything; this only wires UI and files.
    public class StageSelectController : MonoBehaviour
    {
        // Darker than InkTheme.Gold so it stays readable on hanji cards.
        private const string ClearedColorTag = "#7A5A1E";
        // InkTheme.Vermilion, which reads well on hanji.
        private const string BossColorTag = "#C8432A";

        [SerializeField] private GameFlowController flow;
        // 수련 has two panels: the chapter list, and the stage list of the chosen chapter.
        [SerializeField] private GameObject chapterPanel;
        [SerializeField] private RectTransform chapterButtonContainer;
        // Inactive template cloned once per chapter; must have a Text child for the label.
        [SerializeField] private Button chapterButtonTemplate;
        [SerializeField] private GameObject stagePanel;
        [SerializeField] private Text stagePanelTitle;
        // Header title, and the "장 선택" button shown next to 홈으로 while a chapter is open.
        [SerializeField] private Text trainingHeaderTitle;
        [SerializeField] private Button chapterBackButton;
        [SerializeField] private RectTransform stageButtonContainer;
        // Inactive template cloned once per stage; must have a Text child for the label.
        [SerializeField] private Button stageButtonTemplate;
        // On the 비무 screen: record card and the start button.
        [SerializeField] private Text pvpStatusText;
        [SerializeField] private Button pvpButton;
        // Global HUD shown on every screen but the title, so the record is always in view.
        [SerializeField] private Text pvpRecordHudText;
        [SerializeField] private Text messageText;
        [SerializeField] private BattleReplayController replayController;
        // Each 수련 chapter fights in its own set (ArenaThemes.ForChapter); 비무 uses its own.
        [SerializeField] private InkWashBackground scenery;
        // The opponent's model: each chapter's enemy (EnemyLooks.ForChapter); 비무 its own.
        [SerializeField] private CharacterModelSwitcher enemyModel;
        // Popup shared by both screens: picks among complete slots, or explains why a battle
        // cannot start (offering the way to 무공 제작).
        [SerializeField] private GameObject slotPickPanel;
        [SerializeField] private Text slotPickTitle;
        [SerializeField] private Text slotPickBody;
        // One entry per slot (index 0 = slot 1); each needs a Text child.
        [SerializeField] private Button[] slotPickButtons = new Button[TechniqueSlotStore.SlotCount];
        [SerializeField] private Button slotPickCancelButton;
        [SerializeField] private Button slotPickWorkshopButton;
        // 비무: "상대 찾는 중…" and the opponent card before the battle (optional).
        [SerializeField] private SparringMatchPresenter matchPresenter;

        private readonly List<Button> chapterButtons = new List<Button>();
        private readonly List<Button> stageButtons = new List<Button>();
        // Chapter whose stages are listed; 0 while the chapter list is shown.
        private int openChapter;
        private ProgressData progress;
        private Action<int> pendingSlotAction;
        // Swap point for a real server: nothing else here knows which backend is in use.
        private IPvpBackend pvpBackend;

        private void Awake()
        {
            progress = ProgressStore.Load();
            pvpBackend = new LocalFakePvpBackend();
            stageButtonTemplate.gameObject.SetActive(false);
            chapterButtonTemplate.gameObject.SetActive(false);

            for (int chapter = 1; chapter <= StageChapters.ChapterCount; chapter++)
            {
                Button button = Instantiate(chapterButtonTemplate, chapterButtonContainer);
                button.name = $"Chapter{chapter}";
                button.gameObject.SetActive(true);
                int chosen = chapter;
                button.onClick.AddListener(() => OpenChapter(chosen));
                chapterButtons.Add(button);
            }

            foreach (StageDefinition stage in StageCatalog.Stages)
            {
                Button button = Instantiate(stageButtonTemplate, stageButtonContainer);
                button.name = $"Stage{stage.StageIndex}";
                button.gameObject.SetActive(true);
                int stageIndex = stage.StageIndex;
                button.onClick.AddListener(() => PlayStage(stageIndex));
                if (StageChapters.IsBoss(stageIndex))
                    MarkAsBoss(button);
                stageButtons.Add(button);
            }

            for (int i = 0; i < slotPickButtons.Length; i++)
            {
                int slot = i + 1;
                slotPickButtons[i].onClick.AddListener(() => OnSlotPicked(slot));
            }

            messageText.text = string.Empty;
            slotPickPanel.SetActive(false);
            ShowChapterList();
            RefreshPvpRecord();
        }

        private void OnEnable()
        {
            slotPickCancelButton.onClick.AddListener(CloseSlotPick);
            slotPickWorkshopButton.onClick.AddListener(GoToWorkshop);
            pvpButton.onClick.AddListener(PlayPvp);
            chapterBackButton.onClick.AddListener(ShowChapterList);
            flow.ScreenEntered += OnScreenEntered;
            flow.ScreenExited += OnScreenExited;
        }

        private void OnDisable()
        {
            slotPickCancelButton.onClick.RemoveListener(CloseSlotPick);
            slotPickWorkshopButton.onClick.RemoveListener(GoToWorkshop);
            pvpButton.onClick.RemoveListener(PlayPvp);
            chapterBackButton.onClick.RemoveListener(ShowChapterList);
            flow.ScreenEntered -= OnScreenEntered;
            flow.ScreenExited -= OnScreenExited;
        }

        private void OnScreenEntered(GameScreen screen)
        {
            // Every visit starts from the chapter list.
            if (screen == GameScreen.Training)
                ShowChapterList();
            else if (screen == GameScreen.Sparring)
            {
                RefreshPvpRecord();
            }
        }

        // The popup belongs to whichever screen opened it.
        private void OnScreenExited(GameScreen screen) => CloseSlotPick();

        private void GoToWorkshop()
        {
            CloseSlotPick();
            flow.GoTo(GameScreen.Workshop);
        }

        private void ShowChapterList()
        {
            openChapter = 0;
            CloseSlotPick();
            messageText.text = string.Empty;
            chapterPanel.SetActive(true);
            stagePanel.SetActive(false);
            chapterBackButton.gameObject.SetActive(false);
            trainingHeaderTitle.text = "수련";
            RefreshStageButtons();
        }

        private void OpenChapter(int chapter)
        {
            // The button is disabled while locked; this guards against a stale click.
            if (!StageChapters.IsUnlocked(progress, chapter))
                return;

            openChapter = chapter;
            messageText.text = string.Empty;
            chapterPanel.SetActive(false);
            stagePanel.SetActive(true);
            chapterBackButton.gameObject.SetActive(true);
            trainingHeaderTitle.text = $"수련 · {ChapterName(chapter)}";
            stagePanelTitle.text = $"{ChapterName(chapter)} — 스테이지를 골라 수련하라";
            RefreshStageButtons();
        }

        // Placeholder until chapters get their own themes.
        private static string ChapterName(int chapter) => $"{chapter}장";

        // A boss card has four lines (number, 보스전, status, 권장) where the others have three.
        private const float BossLabelLineSpacing = 0.78f;

        // Boss stages keep the hanji card but get a heavier vermilion frame and a 보스전 line.
        private static void MarkAsBoss(Button button)
        {
            button.GetComponentInChildren<Text>(true).lineSpacing = BossLabelLineSpacing;
            UIRectOutline border = InkStyle.EnsureBorder(button.GetComponent<RectTransform>(), InkTheme.Vermilion, 5f);
            border.Thickness = 4f;
            button.GetComponent<InkButtonLabel>().Configure(button, button.GetComponentInChildren<Text>(true), border,
                InkTheme.TextDark, InkTheme.Vermilion);
        }

        private void RefreshStageButtons()
        {
            for (int i = 0; i < chapterButtons.Count; i++)
            {
                int chapter = i + 1;
                int first = StageChapters.FirstStage(chapter);
                int last = StageChapters.LastStage(chapter);
                int cleared = StageChapters.ClearedCount(progress, chapter);
                bool unlocked = StageChapters.IsUnlocked(progress, chapter);

                Button button = chapterButtons[i];
                button.interactable = unlocked;
                string detail = !unlocked ? $"잠김 · 스테이지 {first - 1} 클리어 시 해제"
                    : cleared == last - first + 1 ? $"스테이지 {first}–{last} · <color={ClearedColorTag}>모두 클리어</color>"
                    : $"스테이지 {first}–{last} · {cleared} / {last - first + 1} 클리어";
                button.GetComponentInChildren<Text>(true).text = $"{ChapterName(chapter)}\n<size=26>{detail}</size>";
            }

            for (int i = 0; i < stageButtons.Count; i++)
            {
                StageDefinition stage = StageCatalog.Stages[i];
                bool unlocked = ProgressRules.IsStageUnlocked(progress, stage.StageIndex);
                bool cleared = stage.StageIndex <= progress.HighestClearedStage;

                // Locked colours come from InkButtonLabel, which follows interactable; a colour tag
                // would override them, so a locked boss line stays untagged.
                Button button = stageButtons[i];
                button.gameObject.SetActive(StageChapters.ChapterOf(stage.StageIndex) == openChapter);
                button.interactable = unlocked;
                string bossLine = !StageChapters.IsBoss(stage.StageIndex) ? string.Empty
                    : unlocked ? $"\n<size=26><color={BossColorTag}>보스전</color></size>"
                    : "\n<size=26>보스전</size>";
                string status = cleared ? $"<color={ClearedColorTag}>클리어</color>"
                    : unlocked ? DescribeDifficulty(stage.Difficulty)
                    : "잠김";
                string power = $"권장 {CombatPowerText.Format(stage.RecommendedPowerPermille)}";
                button.GetComponentInChildren<Text>(true).text = $"{stage.StageIndex}{bossLine}\n<size=24>{status}</size>\n<size=22>{power}</size>";
            }

            bool pvpUnlocked = ProgressRules.IsPvpUnlocked(progress);
            pvpButton.interactable = pvpUnlocked;
            pvpButton.GetComponentInChildren<Text>(true).text = pvpUnlocked
                ? "대전 상대 찾기"
                : $"비무 잠김\n<size=24>스테이지 {StageCatalog.PvpUnlockStageIndex} 클리어 시 해제</size>";
        }

        private void RefreshPvpRecord()
        {
            PvpRecord record = pvpBackend.GetRecord();
            int score = RankingRules.CalculateScore(record);
            RankingTier tier = RankingRules.GetTier(score);
            string tierTag = ColorUtility.ToHtmlStringRGB(TierColor(tier));

            pvpStatusText.text = $"{record.Wins}승  {record.Losses}패  {record.Draws}무\n"
                + $"<size=40><color=#{tierTag}>{DescribeTier(tier)}</color>  {score}점</size>";
            pvpRecordHudText.text = $"비무 {record.Wins}승 {record.Losses}패 {record.Draws}무\n"
                + $"<color=#{tierTag}>{DescribeTier(tier)} · {score}점</color>";
        }

        private static string DescribeTier(RankingTier tier)
        {
            switch (tier)
            {
                case RankingTier.Silver: return "은패";
                case RankingTier.Gold: return "금패";
                case RankingTier.Platinum: return "백금패";
                default: return "동패";
            }
        }

        private static Color TierColor(RankingTier tier)
        {
            switch (tier)
            {
                case RankingTier.Silver: return new Color(0.75f, 0.75f, 0.78f);   // #BFBFC7
                case RankingTier.Gold: return InkTheme.Gold;
                case RankingTier.Platinum: return new Color(0.45f, 0.8f, 1f);     // #73CCFF
                default: return new Color(0.72f, 0.45f, 0.2f);                    // #B87333 bronze
            }
        }

        private void PlayStage(int stageIndex) => PickSlotThen(slot => PlayStageWithSlot(stageIndex, slot));

        private void PlayPvp()
        {
            // The button is disabled while locked; this guards against a stale click.
            if (!ProgressRules.IsPvpUnlocked(progress) || (matchPresenter != null && matchPresenter.IsRunning))
                return;
            PickSlotThen(PlayPvpWithSlot);
        }

        // Runs onPicked with the only complete slot, or asks which one when there are several.
        private void PickSlotThen(Action<int> onPicked)
        {
            var completeSlots = new List<int>();
            for (int slot = 1; slot <= TechniqueSlotStore.SlotCount; slot++)
            {
                if (TechniqueSlotStore.GetStatus(slot).State == TechniqueSlotState.Complete)
                    completeSlots.Add(slot);
            }

            if (completeSlots.Count == 0)
            {
                ShowNotice("완성된 무공이 없습니다", $"무공 제작에서 {BattleSimulator.TurnsPerBattle}턴을 모두 채워\n슬롯에 저장한 뒤 다시 오세요.");
                return;
            }

            if (completeSlots.Count == 1)
            {
                onPicked(completeSlots[0]);
                return;
            }

            pendingSlotAction = onPicked;
            for (int i = 0; i < slotPickButtons.Length; i++)
            {
                int slot = i + 1;
                slotPickButtons[i].gameObject.SetActive(completeSlots.Contains(slot));
                slotPickButtons[i].GetComponentInChildren<Text>(true).text = $"슬롯 {slot}";
            }
            slotPickTitle.text = "출전할 무공";
            slotPickBody.text = "완성된 무공 중 하나를 고르세요.";
            slotPickWorkshopButton.gameObject.SetActive(false);
            messageText.text = string.Empty;
            slotPickPanel.SetActive(true);
        }

        // Same popup without slot choices: a message plus the way to 무공 제작.
        private void ShowNotice(string title, string body)
        {
            pendingSlotAction = null;
            foreach (Button button in slotPickButtons)
                button.gameObject.SetActive(false);
            slotPickTitle.text = title;
            slotPickBody.text = body;
            slotPickWorkshopButton.gameObject.SetActive(true);
            slotPickPanel.SetActive(true);
        }

        private void OnSlotPicked(int slot)
        {
            slotPickPanel.SetActive(false);
            Action<int> action = pendingSlotAction;
            pendingSlotAction = null;
            action?.Invoke(slot);
        }

        private void CloseSlotPick()
        {
            pendingSlotAction = null;
            slotPickPanel.SetActive(false);
        }

        // Re-checked on load: the file may have changed since the status scan.
        // BattleSimulator requires a full sequence; report it here instead of letting it throw.
        // The steps come back in battle units (see PlayerStepsForBattle); every battle with a slot
        // (수련, 스토리, 비무) gets them from here, so nothing downstream converts again.
        private bool TryLoadPlayerSteps(int slot, out List<TechniqueStep> playerSteps)
        {
            if (TechniqueSlotStore.TryLoad(slot, out List<TechniqueStep> savedSteps) && savedSteps.Count == BattleSimulator.TurnsPerBattle)
            {
                playerSteps = PlayerStepsForBattle(savedSteps);
                return true;
            }

            playerSteps = null;
            ShowNotice("무공을 불러올 수 없습니다", $"슬롯 {slot}의 무공이 손상되었거나 미완성입니다.\n무공 제작에서 다시 저장하세요.");
            return false;
        }

        // A slot stores what the player drew, in frame centimetres; battles are computed in canvas
        // units, the space AI techniques are generated in. Only slot steps go through this:
        // StarterTechnique, StageCatalog AIs and the 비무 opponent pool are already canvas units.
        public static List<TechniqueStep> PlayerStepsForBattle(IReadOnlyList<TechniqueStep> savedSteps)
            => StrokeUnits.CmToCanvas(savedSteps);

        private void PlayStageWithSlot(int stageIndex, int slot)
        {
            if (!TryLoadPlayerSteps(slot, out List<TechniqueStep> playerSteps))
                return;

            Debug.Log($"[Stage] 스테이지 {stageIndex}: 슬롯 {slot} 무공으로 전투");
            StageDefinition stage = StageCatalog.Get(stageIndex);
            List<TechniqueStep> aiSteps = AiTechniqueGenerator.Generate(stage.Difficulty, stage.Seed);
            CultivationStats cultivation = CultivationStore.Load();
            BattleResult result = BattleMatchups.Training(playerSteps, aiSteps, stage, cultivation);
            LogResult($"[Stage] 스테이지 {stage.StageIndex} ({stage.Difficulty}, 권장 전투력 {CombatPowerText.Format(stage.RecommendedPowerPermille)})",
                result, BattleMatchups.PlayerStats(cultivation), stage.EnemyStats);

            string note = null;
            if (result.Outcome == BattleOutcome.WinA)
                note = RecordClear(stageIndex);

            messageText.text = note ?? string.Empty;
            int chapter = StageChapters.ChapterOf(stageIndex);
            ArenaTheme theme = ArenaThemes.ForChapter(chapter);
            EnemyLook enemy = EnemyLooks.ForChapter(chapter);
            flow.GoTo(GameScreen.Battle, () =>
            {
                scenery.ApplyTheme(theme);
                enemyModel.Apply(enemy);
                replayController.StartReplay(result, playerSteps, aiSteps, note);
            });
        }

        // A story map battle (StoryStagePlayer): the same slot pick, seeded StageCatalog AI, scenery
        // and replay as a stage, but nothing is recorded here; the story keeps its own save.
        // enemyStats are the story stage's own (StoryStage.EnemyStats), not the aiStage's.
        // starterSteps, if given, is fought with when the player has no complete slot (1-1, 1-4);
        // without it the usual popup points to 무공 제작. heldSteps, if given, is fought with
        // without asking (the later rounds of the 2-5 series, already in battle units). onTechnique
        // is told the steps the battle starts with, so the story can hold them for a series.
        // exitFor builds the replay's exit buttons from the outcome, so the story learns the
        // result when the player leaves the battle screen.
        public void PlayStoryBattle(int aiStageIndex, CombatStats enemyStats, ArenaTheme theme, EnemyLook look,
            IReadOnlyList<TechniqueStep> starterSteps, IReadOnlyList<TechniqueStep> heldSteps,
            Action<IReadOnlyList<TechniqueStep>> onTechnique,
            Func<BattleOutcome, BattleReplayController.ReplayExit> exitFor)
        {
            void Begin(IReadOnlyList<TechniqueStep> steps)
            {
                onTechnique?.Invoke(steps);
                StartStoryBattle(steps, aiStageIndex, enemyStats, theme, look, exitFor);
            }

            if (heldSteps != null)
            {
                Begin(heldSteps);
                return;
            }

            if (starterSteps != null && !HasCompleteSlot())
            {
                Begin(starterSteps);
                return;
            }

            PickSlotThen(slot =>
            {
                if (TryLoadPlayerSteps(slot, out List<TechniqueStep> playerSteps))
                    Begin(playerSteps);
            });
        }

        private static bool HasCompleteSlot()
        {
            for (int slot = 1; slot <= TechniqueSlotStore.SlotCount; slot++)
            {
                if (TechniqueSlotStore.GetStatus(slot).State == TechniqueSlotState.Complete)
                    return true;
            }
            return false;
        }

        private void StartStoryBattle(IReadOnlyList<TechniqueStep> playerSteps, int aiStageIndex, CombatStats enemyStats,
            ArenaTheme theme, EnemyLook look,
            Func<BattleOutcome, BattleReplayController.ReplayExit> exitFor)
        {
            StageDefinition stage = StageCatalog.Get(aiStageIndex);
            List<TechniqueStep> aiSteps = AiTechniqueGenerator.Generate(stage.Difficulty, stage.Seed);
            CultivationStats cultivation = CultivationStore.Load();
            BattleResult result = BattleMatchups.Story(playerSteps, aiSteps, enemyStats, cultivation);
            LogResult($"[Story] 스토리 전투 (상대 스테이지 {stage.StageIndex}, {stage.Difficulty})",
                result, BattleMatchups.PlayerStats(cultivation), enemyStats);

            BattleReplayController.ReplayExit exit = exitFor?.Invoke(result.Outcome);
            flow.GoTo(GameScreen.Battle, () =>
            {
                scenery.ApplyTheme(theme);
                enemyModel.Apply(look);
                replayController.StartReplay(result, playerSteps, aiSteps, exit: exit);
            });
        }

        // Unlike stage clears, the PvP result is reported when the replay ends (or is closed early;
        // see BattleReplayController.StartReplay), the point a real backend would learn of it.
        private void PlayPvpWithSlot(int slot)
        {
            if (!TryLoadPlayerSteps(slot, out List<TechniqueStep> playerSteps))
                return;

            Debug.Log($"[Pvp] 슬롯 {slot} 무공으로 PvP 전투");
            IReadOnlyList<TechniqueStep> opponentSteps = pvpBackend.FetchRandomOpponent();
            if (matchPresenter != null)
                matchPresenter.Run(pvpBackend.LastOpponent, () => StartPvpBattle(playerSteps, opponentSteps));
            else
                StartPvpBattle(playerSteps, opponentSteps);
        }

        private void StartPvpBattle(List<TechniqueStep> playerSteps, IReadOnlyList<TechniqueStep> opponentSteps)
        {
            BattleResult result = BattleMatchups.Sparring(playerSteps, opponentSteps);
            LogResult("[Pvp] PvP", result, CombatStats.Default, CombatStats.Default);

            messageText.text = string.Empty;
            flow.GoTo(GameScreen.Battle, () =>
            {
                scenery.ApplyTheme(ArenaThemes.Sparring);
                enemyModel.Apply(EnemyLooks.Sparring);
                replayController.StartReplay(result, playerSteps, opponentSteps, "비무", () =>
                {
                    pvpBackend.ReportResult(result.Outcome);
                    RefreshPvpRecord();
                });
            });
        }

        // Saved right away rather than after the replay, so quitting mid-replay keeps the clear.
        private string RecordClear(int stageIndex)
        {
            bool isNewClear = stageIndex > progress.HighestClearedStage;
            bool pvpWasUnlocked = ProgressRules.IsPvpUnlocked(progress);

            progress = ProgressRules.RecordStageCleared(progress, stageIndex);
            ProgressStore.Save(progress);
            RefreshStageButtons();

            if (!isNewClear)
                return $"스테이지 {stageIndex} 재클리어!";

            var sb = new StringBuilder($"스테이지 {stageIndex} 클리어!");
            if (StageCatalog.IsValidStageIndex(stageIndex + 1))
            {
                sb.Append($"\n다음 스테이지({stageIndex + 1}) 해제!");
                if (StageChapters.IsBoss(stageIndex))
                    sb.Append($"\n{ChapterName(StageChapters.ChapterOf(stageIndex + 1))} 해제!");
            }
            else
                sb.Append("\n모든 스테이지 클리어!");
            if (!pvpWasUnlocked && ProgressRules.IsPvpUnlocked(progress))
                sb.Append("\n비무 해제!");
            return sb.ToString();
        }

        private static void LogResult(string title, BattleResult result, CombatStats player, CombatStats enemy)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"{title} 대전 결과");
            sb.AppendLine($"플레이어 {player} (전투력 {CombatPowerText.Format(player)}) vs 상대 {enemy} (전투력 {CombatPowerText.Format(enemy)})");
            foreach (TurnEvent e in result.Events)
                sb.AppendLine($"턴 {e.TurnIndex + 1}: 플레이어({e.TypeA}) vs AI({e.TypeB}) - 판정:{e.Reason} - 플레이어 데미지 {e.DamageToA} AI 데미지 {e.DamageToB} - HP 플레이어:{e.HpAAfter} AI:{e.HpBAfter}");
            sb.AppendLine($"최종 결과: {result.Outcome} - 최종 HP 플레이어:{result.FinalHpA}/{result.MaxHpA} AI:{result.FinalHpB}/{result.MaxHpB}");
            Debug.Log(sb.ToString());
        }

        private static string DescribeDifficulty(AiDifficulty difficulty)
        {
            switch (difficulty)
            {
                case AiDifficulty.Easy: return "쉬움";
                case AiDifficulty.Normal: return "보통";
                case AiDifficulty.Hard: return "어려움";
                default: return difficulty.ToString();
            }
        }
    }
}
