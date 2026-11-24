using Game.Client.Ui;
using Game.Sim.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Battle
{
    // The damage number floated over a fighter the moment its HP starts to drop: it rises and
    // fades. Its size follows the share of that fighter's maximum HP the hit took
    // (DamageNumberRules). Damage the player dealt is pale paper, damage the player took vermilion.
    //
    // Built in code under the replay HUD on its own nested Canvas. Like the ink duel it keeps no
    // clock: BattleReplayController calls SetTime every frame with the turn-clock seconds since
    // the impact, so pausing, 2x, restarting and closing need nothing special here.
    public class BattleDamageNumbers : MonoBehaviour
    {
        // Canvas units: where the number starts above the fighter's head-top HP bar, and how far it rises.
        private const float StartOffset = 46f;
        private const float Rise = 110f;
        // Fractions of its life: it lands (scales down into place) first and fades out last.
        private const float LandFraction = 0.18f;
        private const float FadeFrom = 0.6f;

        private Canvas canvas;
        private Text numberA;
        private Text numberB;
        private bool shownA;
        private bool shownB;
        private float duration;

        public bool IsShowing => canvas.enabled;
        public Text NumberOverPlayer => numberA;
        public Text NumberOverOpponent => numberB;

        public static BattleDamageNumbers Create(RectTransform parent, Font font)
        {
            var go = new GameObject("DamageNumbers", typeof(RectTransform), typeof(Canvas));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var numbers = go.AddComponent<BattleDamageNumbers>();
            numbers.canvas = go.GetComponent<Canvas>();
            // Over the player: damage taken. Over the opponent: damage dealt.
            numbers.numberA = numbers.NewNumber(font, "OverPlayer", InkTheme.Vermilion);
            numbers.numberB = numbers.NewNumber(font, "OverOpponent", InkTheme.TextLight);
            numbers.Hide();
            return numbers;
        }

        private Text NewNumber(Font font, string objectName, Color color)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            Text text = go.AddComponent<Text>();
            text.font = font;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(300f, 140f);
            // A dark rim so the number reads over the 3D scene whatever is behind it.
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = InkTheme.Ink;
            outline.effectDistance = new Vector2(3f, -3f);
            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(InkTheme.Ink.r, InkTheme.Ink.g, InkTheme.Ink.b, 0.8f);
            shadow.effectDistance = new Vector2(0f, -5f);
            return text;
        }

        // Sets up one turn's numbers. Nothing is visible until SetTime is called with a time >= 0.
        // impact / interval: the turn's ReplayTurnTiming, to fit the number into what is left of the turn.
        public void Begin(TurnEvent e, int maxHpA, int maxHpB, float impact, float interval)
        {
            shownA = Prepare(numberA, e.DamageToA, maxHpA);
            shownB = Prepare(numberB, e.DamageToB, maxHpB);
            duration = DamageNumberRules.Duration(impact, interval);
            canvas.enabled = false;
        }

        private static bool Prepare(Text number, int damage, int maxHp)
        {
            number.enabled = DamageNumberRules.IsShown(damage);
            if (!number.enabled)
                return false;
            number.text = damage.ToString();
            number.fontSize = DamageNumberRules.FontSize(damage, maxHp);
            return true;
        }

        // sinceImpact: turn-clock seconds (1x) since the impact; negative before it.
        // worldA / worldB: the points the numbers hang over (the fighters' head-top HP bars).
        public void SetTime(float sinceImpact, Vector3 worldA, Vector3 worldB)
        {
            bool visible = (shownA || shownB) && duration > 0f && sinceImpact >= 0f && sinceImpact < duration;
            canvas.enabled = visible;
            if (!visible)
                return;

            float p = sinceImpact / duration;
            Place(numberA, shownA, worldA, p);
            Place(numberB, shownB, worldB, p);
        }

        private void Place(Text number, bool shown, Vector3 world, float p)
        {
            number.enabled = shown;
            Camera cam = Camera.main;
            if (!shown || cam == null)
                return;

            Canvas root = canvas.rootCanvas;
            Camera uiCamera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            Vector3 screen = cam.WorldToScreenPoint(world);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screen, uiCamera, out Vector2 local))
                return;

            float rise = 1f - (1f - p) * (1f - p);
            number.rectTransform.anchoredPosition = local + new Vector2(0f, StartOffset + Rise * rise);
            float land = Mathf.Clamp01(p / LandFraction);
            float scale = Mathf.Lerp(1.5f, 1f, 1f - (1f - land) * (1f - land));
            number.rectTransform.localScale = new Vector3(scale, scale, 1f);
            Color c = number.color;
            c.a = Mathf.Clamp01(land * 2f) * (1f - Mathf.Clamp01((p - FadeFrom) / (1f - FadeFrom)));
            number.color = c;
        }

        public void Hide()
        {
            shownA = false;
            shownB = false;
            canvas.enabled = false;
        }
    }
}
