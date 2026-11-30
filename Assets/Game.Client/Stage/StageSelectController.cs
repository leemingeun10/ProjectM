using System;
using System.Collections.Generic;
using System.Text;
using Game.Client.Battle;
using Game.Client.Cultivation;
using Game.Client.Flow;
using Game.Client.Online;
using Game.Client.Progress;
using Game.Client.Pvp;
using Game.Client.Scenery;
using Game.Client.Story;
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
    // Battle entry for the 비무 (PvP lobby) screen and the story map's battles.
    // (The 수련 stage list that used to live here moved into the story; StageCatalog stays as the
    // story's source of seeded AI techniques, and progress.json keeps its old 수련 record.)
    // PvP (online, PvpGate): "출전 무공 정하기" sends one complete slot to the server, which checks
    // and keeps it; the start button asks the server for a battle (it picks the opponent, judges
    // and records) and the replay shows what it sent back. Offline the buttons are locked.
    // Story battles run the slot pick against a StageCatalog AI.
    // Stats: story battles pit the player's trained stats against the stage's enemy stats;
    // 비무 is 100 / 100 on both sides (BattleMatchups).
    // Techniques are never drawn here: with no complete slot the popup points to 무공 제작.
    // Game.sim decides everything; this only wires UI and files.
    public class StageSelectController : MonoBehaviour
    {
        [SerializeField] private GameFlowController flow;
        // On the 비무 screen: record card and the start button.
        [SerializeField] private Text pvpStatusText;
        [SerializeField] private Button pvpButton;
        // Global HUD shown on every screen but the title, so the record is always in view.
        [SerializeField] private Text pvpRecordHudText;
        [SerializeField] private BattleReplayController replayController;
        // Story battles fight in their stage's set; 비무 uses its own.
        [SerializeField] private InkWashBackground scenery;
        // The opponent's model: the story stage's enemy; 비무 its own.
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
        // The story (story_part1.json): 비무 opens once part 1 is cleared (PvpUnlockRules).
        [SerializeField] private TextAsset storyData;

        private StoryBook book;
        private bool pvpUnlocked;
        private Action<int> pendingSlotAction;
        // "출전 무공 정하기", made from the start button at run time.
        private Button pvpEntryButton;
        private bool settingEntry;

        private void Awake()
        {
            book = LoadBook();
            BuildEntryButton();
            for (int i = 0; i < slotPickButtons.Length; i++)
            {
                int slot = i + 1;
                slotPickButtons[i].onClick.AddListener(() => OnSlotPicked(slot));
            }

            slotPickPanel.SetActive(false);
            RefreshPvpButton();
            RefreshPvpRecord();
        }

        private void OnEnable()
        {
            slotPickCancelButton.onClick.AddListener(CloseSlotPick);
            slotPickWorkshopButton.onClick.AddListener(GoToWorkshop);
            pvpButton.onClick.AddListener(PlayPvp);
            flow.ScreenEntered += OnScreenEntered;
            flow.ScreenExited += OnScreenExited;
            OnlineService.Changed += OnOnlineChanged;
            PvpGate.Changed += OnOnlineChanged;
        }

        private void OnDisable()
        {
            slotPickCancelButton.onClick.RemoveListener(CloseSlotPick);
            slotPickWorkshopButton.onClick.RemoveListener(GoToWorkshop);
            pvpButton.onClick.RemoveListener(PlayPvp);
            flow.ScreenEntered -= OnScreenEntered;
            flow.ScreenExited -= OnScreenExited;
            OnlineService.Changed -= OnOnlineChanged;
            PvpGate.Changed -= OnOnlineChanged;
        }

        private void OnOnlineChanged()
        {
            RefreshPvpButton();
            RefreshPvpRecord();
        }

        private void OnScreenEntered(GameScreen screen)
        {
            if (screen == GameScreen.Sparring)
            {
                RefreshPvpButton();
                RefreshPvpRecord();
                // The server's record and entry, once per session (the battles keep it current).
                if (PvpGate.CanSpar && !PvpGate.StatusKnown)
                    RefreshStatusFromServer();
            }
        }

        private async void RefreshStatusFromServer()
        {
            try
            {
                await PvpGate.RefreshStatusAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Pvp] 비무 상태를 받지 못했습니다: {e.Message}");
            }
            if (this == null)
                return;
            RefreshPvpButton();
            RefreshPvpRecord();
        }

        private void BuildEntryButton()
        {
            pvpEntryButton = Instantiate(pvpButton, pvpButton.transform.parent);
            pvpEntryButton.name = "PvpEntryButton";
            pvpEntryButton.onClick.RemoveAllListeners();
            pvpEntryButton.onClick.AddListener(ChooseEntry);
            var source = (RectTransform)pvpButton.transform;
            var rt = (RectTransform)pvpEntryButton.transform;
            // Same size as the start button, right under it: two lines (the label and which
            // entry is kept) need the full height.
            rt.anchoredPosition = source.anchoredPosition - new Vector2(0f, source.rect.height + 24f);
            rt.sizeDelta = source.sizeDelta;
            Text label = pvpEntryButton.GetComponentInChildren<Text>(true);
            label.fontSize = 40;
            label.lineSpacing = 0.9f;
            label.verticalOverflow = VerticalWrapMode.Overflow;
        }

        // The popup belongs to whichever screen opened it.
        private void OnScreenExited(GameScreen screen) => CloseSlotPick();

        private void GoToWorkshop()
        {
            CloseSlotPick();
            flow.GoTo(GameScreen.Workshop);
        }

        private StoryBook LoadBook()
        {
            try
            {
                return StoryBook.Parse(storyData != null ? storyData.text : null);
            }
            catch (StoryDataException e)
            {
                Debug.LogError($"[Pvp] 스토리 데이터를 읽을 수 없어 비무를 잠가 둡니다: {e.Message}", this);
                return null;
            }
        }

        // 비무 opens once part 1 of the story is cleared (PvpUnlockRules, from the story save), and
        // only online: the server picks, judges and records.
        private void RefreshPvpButton()
        {
            pvpUnlocked = PvpUnlockRules.IsUnlocked(book);
            bool online = PvpGate.CanSpar;
            pvpButton.interactable = pvpUnlocked && online;
            pvpButton.GetComponentInChildren<Text>(true).text = !pvpUnlocked
                ? $"비무 잠김\n<size=24>{PvpUnlockRules.LockedLabel}</size>"
                : online ? "대전 상대 찾기" : $"비무 잠김\n<size=24>{PvpGate.NeedsOnlineText}</size>";
            if (pvpEntryButton != null)
            {
                pvpEntryButton.gameObject.SetActive(pvpUnlocked);
                pvpEntryButton.interactable = pvpUnlocked && online && !settingEntry;
                string entry = !PvpGate.StatusKnown ? "" : PvpGate.HasEntry ? $"\n<size=22>지금: {PvpGate.EntryName}</size>" : "\n<size=22>아직 정하지 않음</size>";
                pvpEntryButton.GetComponentInChildren<Text>(true).text = online ? "출전 무공 정하기" + entry : "출전 무공 정하기\n<size=22>" + PvpGate.NeedsOnlineText + "</size>";
            }
        }

        public bool IsPvpUnlocked => pvpUnlocked;

        private void RefreshPvpRecord()
        {
            PvpRecord record = PvpGate.CachedRecord();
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

        private void PlayPvp()
        {
            // The button is disabled while locked or offline; this guards against a stale click.
            if (!pvpUnlocked || !PvpGate.CanSpar || (matchPresenter != null && matchPresenter.IsRunning))
                return;
            if (PvpGate.StatusKnown && !PvpGate.HasEntry)
            {
                ShowNotice("출전 무공이 없습니다", "'출전 무공 정하기'로 비무에 내보낼 무공을 먼저 정하세요.");
                return;
            }
            if (matchPresenter != null)
                matchPresenter.RunServer(PvpGate.SparAsync, StartServerPvpBattle, OnSparFailed);
            else
                RunSparWithoutShow();
        }

        private async void RunSparWithoutShow()
        {
            (PvpMatch match, PvpFailure failure) = await PvpGate.SparAsync();
            if (this == null)
                return;
            if (match != null)
                StartServerPvpBattle(match);
            else
                OnSparFailed(failure);
        }

        private void OnSparFailed(PvpFailure failure)
        {
            RefreshPvpButton();
            RefreshPvpRecord();
            switch (failure)
            {
                case PvpFailure.NoEntry:
                    ShowNotice("출전 무공이 없습니다", "'출전 무공 정하기'로 비무에 내보낼 무공을 먼저 정하세요.");
                    break;
                case PvpFailure.NeedsOnline:
                    ShowNotice("온라인 필요", "비무는 서버가 판정합니다. 온라인일 때 다시 오세요.");
                    break;
                default:
                    ShowNotice("비무를 하지 못했습니다", "서버에 닿지 않았습니다. 잠시 뒤 다시 시도하세요.");
                    break;
            }
        }

        // "출전 무공 정하기": the slot goes to the server as saved; the server checks it again.
        private void ChooseEntry()
        {
            if (!pvpUnlocked || !PvpGate.CanSpar || settingEntry)
                return;
            PickSlotThen(SetEntry);
        }

        private async void SetEntry(int slot)
        {
            settingEntry = true;
            RefreshPvpButton();
            (bool accepted, string message) = await PvpGate.SetEntryAsync(slot);
            settingEntry = false;
            if (this == null)
                return;
            RefreshPvpButton();
            ShowNotice(accepted ? "출전 무공을 정했습니다" : "출전 무공으로 정하지 못했습니다", message);
            slotPickWorkshopButton.gameObject.SetActive(!accepted);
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
        // (스토리, 비무) gets them from here, so nothing downstream converts again.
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

        // The server has judged and recorded the battle; this replays the two techniques it sent.
        // If the replay disagrees with the server (it should not: same Game.Sim, same input) the
        // server's result is shown instead of the replay.
        private void StartServerPvpBattle(PvpMatch match)
        {
            RefreshPvpRecord();
            if (!match.ReplayMatchesServer)
            {
                string outcome = match.ServerOutcome == BattleOutcome.WinA ? "승리" : match.ServerOutcome == BattleOutcome.WinB ? "패배" : "무승부";
                ShowNotice($"비무 결과: {outcome}", $"상대 {match.OpponentName}\n(재생을 맞추지 못해 서버의 판정만 보여 줍니다)");
                slotPickWorkshopButton.gameObject.SetActive(false);
                return;
            }
            LogResult("[Pvp] PvP", match.Replay, CombatStats.Default, CombatStats.Default);
            flow.GoTo(GameScreen.Battle, () =>
            {
                scenery.ApplyTheme(ArenaThemes.Sparring);
                enemyModel.Apply(EnemyLooks.Sparring);
                replayController.StartReplay(match.Replay, match.MySteps, match.OpponentSteps, "비무", RefreshPvpRecord);
            });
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

    }
}
