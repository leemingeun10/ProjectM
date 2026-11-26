using Game.Client.Audio;
using System;
using System.Collections;
using Game.Client.Battle;
using Game.Client.Ui;
using Game.Sim.Battle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Pvp
{
    // The 비무 match-up show: "상대 찾는 중…" with a turning brush ring and a clock, then the
    // opponent's card, then the battle. Presentation only: the opponent is already picked (the
    // fake backend's AI pool) when it starts; there is no server and no real matchmaking.
    public class SparringMatchPresenter : MonoBehaviour
    {
        public const float SearchSeconds = 1.6f;
        public const float CardSeconds = 1.6f;

        private RectTransform searching;
        private RectTransform ring;
        private TextMeshProUGUI clock;
        private InkPopup card;
        private TextMeshProUGUI cardBody;
        private Coroutine running;
        private Action pending;

        public bool IsRunning => running != null;

        private static float NavTop => Game.Client.Flow.NavShell.TopBarHeightFor(Game.Client.Flow.GameScreen.Sparring);
        private const float NavBottom = Game.Client.Flow.NavShell.TabBarHeight;

        private void Awake() => Build();

        private void OnDisable()
        {
            if (running != null)
                StopCoroutine(running);
            running = null;
            pending = null;
            Sound.StopLoop(SoundIds.PvpSearching);
            if (searching != null)
                searching.gameObject.SetActive(false);
            card?.Hide();
        }

        public void Run(PvpOpponentInfo opponent, Action startBattle)
        {
            if (running != null)
                return;
            pending = startBattle;
            running = StartCoroutine(Show(opponent));
        }

        private IEnumerator Show(PvpOpponentInfo opponent)
        {
            searching.SetAsLastSibling();
            searching.gameObject.SetActive(true);
            Sound.StartLoop(SoundIds.PvpSearching);
            for (float t = 0f; t < SearchSeconds; t += Time.deltaTime)
            {
                ring.localRotation = Quaternion.Euler(0f, 0f, -t * 240f);
                clock.text = $"00:{Mathf.FloorToInt(t):00}";
                yield return null;
            }
            searching.gameObject.SetActive(false);
            Sound.StopLoop(SoundIds.PvpSearching);
            Sound.Play(SoundIds.PvpMatched);

            string power = CombatPowerText.Format(CombatStats.Default);
            card.Show("상대를 찾았다", $"<size=56><b>무인 {opponent.Number}호</b></size>\n무공 {opponent.Strength} · 전투력 {power}\n<size=28>비무는 양쪽 모두 내공 100 · 외공 100</size>");
            yield return new WaitForSeconds(CardSeconds);
            card.Hide();

            Action start = pending;
            pending = null;
            running = null;
            start?.Invoke();
        }

        private void Cancel()
        {
            if (running != null)
                StopCoroutine(running);
            running = null;
            pending = null;
            Sound.StopLoop(SoundIds.PvpSearching);
            searching.gameObject.SetActive(false);
            card.Hide();
        }

        private void Build()
        {
            var root = (RectTransform)transform;
            searching = UiKit.Rect(root, "Searching");
            UiKit.Stretch(searching);
            Image scrim = UiKit.Image(searching, "Scrim", new Color(0f, 0f, 0f, 0.85f), raycast: true);
            UiKit.Stretch(scrim.rectTransform, 0f, -NavBottom, 0f, -NavTop);

            Image panel = UiKit.Panel(searching, "Panel", InkPanelKind.Dark);
            panel.color = InkTheme.Charcoal;
            UiKit.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 640f));

            ring = UiKit.Rect(panel.transform, "Ring");
            UiKit.Place(ring, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(220f, 220f));
            ring.pivot = new Vector2(0.5f, 0.5f);
            ring.anchoredPosition = new Vector2(0f, -180f);
            for (int i = 0; i < 3; i++)
            {
                Image stroke = UiKit.Image(ring, $"Stroke{i}", i == 0 ? InkTheme.Gold : InkTheme.GoldDim);
                stroke.sprite = BrushTexture.Sprite;
                stroke.type = Image.Type.Filled;
                stroke.fillMethod = Image.FillMethod.Horizontal;
                stroke.fillAmount = 0.85f;
                RectTransform s = stroke.rectTransform;
                s.anchorMin = s.anchorMax = new Vector2(0.5f, 0.5f);
                s.pivot = new Vector2(0f, 0.5f);
                s.sizeDelta = new Vector2(110f, 26f);
                s.localRotation = Quaternion.Euler(0f, 0f, i * 120f);
                s.anchoredPosition = Vector2.zero;
            }

            TextMeshProUGUI title = UiKit.Label(panel.transform, "Title", "상대 찾는 중…", 52, InkTheme.TextLight, UiFace.Title);
            UiKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(700f, 80f));
            clock = UiKit.Label(panel.transform, "Clock", "00:00", 34, InkTheme.TextMuted);
            UiKit.Place(clock.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -410f), new Vector2(700f, 50f));

            Button cancel = UiKit.Button(panel.transform, "Cancel", "취소", UiButtonKind.Chip, Cancel, 36f);
            UiKit.Place((RectTransform)cancel.transform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(300f, UiKit.MinTouch));
            searching.gameObject.SetActive(false);

            card = InkPopup.Create(root, "OpponentCard");
        }
    }
}
