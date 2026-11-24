using System.Collections.Generic;
using Game.Client.Stroke;
using Game.Client.Ui;
using Game.Sim.Battle;
using Game.Sim.Stroke;
using Game.Sim.Technique;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Battle.Ink
{
    // The ink duel shown over the battle at the start of every replayed turn: a large pale sheet
    // of hanji under the HP rows with the drawing frame on it, both sides' strokes drawn into that
    // one frame where the battle judged them, ink thrown where they met, and the verdict (the
    // winner darkens, the loser breaks or bleeds away, and the result is stamped as a word above
    // the frame). It covers the fighters while it is up and is gone before the strike lands.
    //
    // Built in code under the replay HUD, on its own nested Canvas so its per-frame mesh rebuilds
    // do not rebuild the rest of the HUD. Presentation only: it reads the TurnEvent and the
    // recorded strokes and decides nothing.
    //
    // It keeps no clock. BattleReplayController calls SetTime with the turn's own time (1x
    // seconds) every frame, so pausing, 2x, restarting and closing need nothing special here.
    public class BattleInkOverlay : MonoBehaviour
    {
        // Layout in canvas units (the HUD canvas is 1080 x 1920). The sheet is about 70% of the
        // screen wide and hangs just below the HP rows (which end at 230), so it never covers them.
        // Top to bottom: a header (a row for the turn, then the band the verdict word is stamped
        // in), the square drawing frame, and a footer band (whose stroke is which). Nothing but ink
        // is ever inside the frame.
        // The sheet covers the HUD's own turn counter while it is up, so the turn row says the same
        // thing ("1턴 / 10", "1/3 · 1턴 / 10" in a series). It has a row of its own because the
        // widest verdict words reach almost across the sheet.
        public const float FrameSide = 736f;
        public const float SheetMargin = 12f;
        public const float SheetTop = 236f;
        public const float TurnRowHeight = 44f;
        public const float VerdictBandHeight = 92f;
        public const float HeaderHeight = TurnRowHeight + VerdictBandHeight;
        public const float FooterHeight = 44f;
        public const float SheetWidth = FrameSide + 2f * SheetMargin;
        public const float SheetHeight = SheetMargin + HeaderHeight + FrameSide + FooterHeight + SheetMargin;

        // The sheet settles in over this long (a short fade and a slight growth, not a pop).
        public const float AppearSeconds = 0.14f;
        private const float AppearScale = 0.965f;
        // The verdict word is stamped over this long: it drops from large to its size.
        private const float StampSeconds = 0.12f;
        public const int VerdictFontSize = 68;
        public const int LongVerdictFontSize = 46;
        // A verdict word longer than this is written in the smaller size.
        public const int LongVerdictLength = 7;
        // Set down by hand, not typeset: the verdict word leans by this much (degrees).
        public const float VerdictTilt = -2.5f;
        public const int LegendFontSize = 28;
        // The turn row's text starts this far below the sheet's top edge.
        public const float TurnLabelTop = SheetMargin + 6f;
        // The verdict word's centre, measured down from the sheet's top edge.
        public const float VerdictCenterY = SheetMargin + TurnRowHeight + VerdictBandHeight * 0.5f;
        // A tip heading for a contact at the very start of its stroke still moves this far while drawing.
        private const float MinStopParam = 0.06f;
        private const float StampRadius = 0.05f;
        private const int StampDrops = 5;

        private Canvas canvas;
        private CanvasGroup group;
        private UIInkDuelStroke strokeA;
        private UIInkDuelStroke strokeB;
        private UIInkSplash splash;
        private UIInkSplash stampA;
        private UIInkSplash stampB;
        private Text legendA;
        private Text legendB;
        private Text turnLabel;
        private Text verdictText;
        private InkVerdictLabel verdict;

        private bool active;
        private InkDuelPlan plan;
        private StrokeContact contact;
        // Where along each side's own stroke the contact is (0..1).
        private float contactParamA;
        private float contactParamB;

        // What the current turn is shown as, for checks.
        public InkDuelPlan Plan => plan;
        public StrokeContact Contact => contact;
        public bool IsShowing => active && canvas.enabled;
        public InkVerdictLabel Verdict => verdict;
        public Text VerdictText => verdictText;
        public Text TurnLabel => turnLabel;
        public float Alpha => group.alpha;
        public RectTransform Sheet { get; private set; }

        public static BattleInkOverlay Create(RectTransform parent, Font font)
        {
            var go = new GameObject("InkDuel", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var overlay = go.AddComponent<BattleInkOverlay>();
            overlay.Build(font);
            return overlay;
        }

        private void Build(Font font)
        {
            canvas = GetComponent<Canvas>();
            group = GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            Image sheet = NewChild<Image>(transform, "Sheet");
            sheet.color = InkTheme.DuelPaper;
            sheet.raycastTarget = false;
            Sheet = sheet.rectTransform;
            Sheet.anchorMin = Sheet.anchorMax = new Vector2(0.5f, 1f);
            Sheet.pivot = new Vector2(0.5f, 1f);
            Sheet.anchoredPosition = new Vector2(0f, -SheetTop);
            Sheet.sizeDelta = new Vector2(SheetWidth, SheetHeight);

            // The drawing frame: its edges are the edges of the picture the strokes are placed in.
            var frame = new GameObject("Frame", typeof(RectTransform)).GetComponent<RectTransform>();
            frame.gameObject.layer = gameObject.layer;
            frame.SetParent(Sheet, false);
            frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 1f);
            frame.pivot = new Vector2(0.5f, 1f);
            frame.anchoredPosition = new Vector2(0f, -(SheetMargin + HeaderHeight));
            frame.sizeDelta = new Vector2(FrameSide, FrameSide);

            UIRectOutline outline = NewChild<UIRectOutline>(frame, "FrameLine");
            Stretch(outline.rectTransform);
            outline.Thickness = 2f;
            outline.color = new Color(InkTheme.DuelInkTheirs.r, InkTheme.DuelInkTheirs.g, InkTheme.DuelInkTheirs.b, 0.28f);
            outline.raycastTarget = false;

            strokeB = NewInk<UIInkDuelStroke>(frame, "StrokeTheirs", InkTheme.DuelInkTheirs);
            strokeA = NewInk<UIInkDuelStroke>(frame, "StrokeMine", InkTheme.DuelInkMine);
            stampB = NewInk<UIInkSplash>(frame, "StampTheirs", InkTheme.DuelInkTheirs);
            stampA = NewInk<UIInkSplash>(frame, "StampMine", InkTheme.DuelInkMine);
            splash = NewInk<UIInkSplash>(frame, "Splash", InkTheme.DuelInkTheirs);

            legendA = NewLegend(font, "LegendMine", TextAnchor.LowerLeft, InkTheme.DuelInkMine, false);
            legendB = NewLegend(font, "LegendTheirs", TextAnchor.LowerRight, InkTheme.DuelInkTheirs, false);
            turnLabel = NewLegend(font, "Turn", TextAnchor.UpperLeft, InkTheme.DuelInkTheirs, true);

            // The verdict word, in the header band above the frame.
            verdictText = NewChild<Text>(Sheet, "Verdict");
            verdictText.font = font;
            verdictText.fontStyle = FontStyle.Bold;
            verdictText.alignment = TextAnchor.MiddleCenter;
            verdictText.raycastTarget = false;
            verdictText.horizontalOverflow = HorizontalWrapMode.Overflow;
            verdictText.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform vr = verdictText.rectTransform;
            vr.anchorMin = vr.anchorMax = new Vector2(0.5f, 1f);
            vr.pivot = new Vector2(0.5f, 0.5f);
            vr.anchoredPosition = new Vector2(0f, -VerdictCenterY);
            vr.sizeDelta = new Vector2(FrameSide - 160f, VerdictBandHeight);
            vr.localRotation = Quaternion.Euler(0f, 0f, VerdictTilt);

            Hide();
        }

        private T NewInk<T>(RectTransform frame, string objectName, Color color) where T : Graphic
        {
            T graphic = NewChild<T>(frame, objectName);
            Stretch(graphic.rectTransform);
            graphic.color = color;
            graphic.raycastTarget = false;
            return graphic;
        }

        // Small labels in the bands above and below the frame: the turn, and whose stroke is which.
        private Text NewLegend(Font font, string objectName, TextAnchor anchor, Color color, bool top)
        {
            Text text = NewChild<Text>(Sheet, objectName);
            text.font = font;
            text.fontSize = LegendFontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = anchor;
            text.color = new Color(color.r, color.g, color.b, 0.85f);
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            RectTransform rt = text.rectTransform;
            float y = top ? 1f : 0f;
            rt.anchorMin = new Vector2(0f, y);
            rt.anchorMax = new Vector2(1f, y);
            rt.pivot = new Vector2(0.5f, y);
            rt.anchoredPosition = new Vector2(0f, top ? -TurnLabelTop : SheetMargin + 2f);
            rt.sizeDelta = new Vector2(-2f * (SheetMargin + 10f), FooterHeight - 4f);
            return text;
        }

        private T NewChild<T>(Transform parent, string objectName) where T : Component
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(parent, false);
            return go.AddComponent<T>();
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // What the turn row says: the turn out of the battle's turns, after the round of a series
        // when there is one ("1턴 / 10", "1/3 · 1턴 / 10").
        public static string TurnText(int turnIndex, string roundLabel = null)
        {
            string turn = $"{turnIndex + 1}턴 / {BattleSimulator.TurnsPerBattle}";
            return string.IsNullOrEmpty(roundLabel) ? turn : $"{roundLabel} · {turn}";
        }

        public static int VerdictFontSizeFor(string verdictWord)
            => verdictWord.Length > LongVerdictLength ? LongVerdictFontSize : VerdictFontSize;

        // Sets up one turn. Nothing is visible until SetTime is called.
        // roundLabel, if given, is the round of a series ("2/3"), shown in front of the turn.
        public void Begin(TurnEvent e, TechniqueStep? stepA, TechniqueStep? stepB, string roundLabel = null)
        {
            plan = InkDuelPlan.For(e);
            IReadOnlyList<StrokePoint> pointsA = stepA?.RawPoints;
            IReadOnlyList<StrokePoint> pointsB = stepB?.RawPoints;
            strokeA.SetStroke(pointsA);
            strokeB.SetStroke(pointsB);
            legendA.text = $"나 · {TurnNarrator.DescribeStepType(e.TypeA)}";
            legendB.text = $"{TurnNarrator.DescribeStepType(e.TypeB)} · 상대";
            turnLabel.text = TurnText(e.TurnIndex, roundLabel);
            verdict = InkVerdictLabel.For(e);
            verdictText.text = verdict.Text;
            verdictText.fontSize = VerdictFontSizeFor(verdict.Text);
            verdictText.color = VerdictColor(verdict.Tone);
            verdictText.enabled = false;

            splash.Hide();
            stampA.Hide();
            stampB.Hide();
            contact = default;
            contactParamA = 1f;
            contactParamB = 1f;

            if (plan.HasContact)
            {
                // The stroke that goes on through the contact is searched along first, so a slash
                // meets a loop where it first reaches it.
                bool alongB = plan.WinnerIsB;
                contact = alongB ? StrokeContactFinder.Find(pointsB, pointsA) : StrokeContactFinder.Find(pointsA, pointsB);
                if (contact.Found)
                {
                    contactParamA = (float)(alongB ? contact.ParamB : contact.ParamA);
                    contactParamB = (float)(alongB ? contact.ParamA : contact.ParamB);
                    // Wide enough to cover the gap when the lines met without crossing.
                    float radius = Mathf.Max(SplashRadius(plan.Splash), InkFrame.LengthToUnit(contact.Gap) * 0.5f * 1.25f);
                    splash.color = plan.WinnerIsA ? InkTheme.DuelInkMine : InkTheme.DuelInkTheirs;
                    splash.Show(new Vector2(InkFrame.ToUnit(contact.X), InkFrame.ToUnit(contact.Y)), radius, SplashDrops(plan.Splash), e.TurnIndex * 7 + 1);
                }
            }

            if (plan.StampA)
                ShowStamp(stampA, pointsA, e.TurnIndex * 7 + 2);
            if (plan.StampB)
                ShowStamp(stampB, pointsB, e.TurnIndex * 7 + 3);

            active = true;
            canvas.enabled = false;
        }

        private static void ShowStamp(UIInkSplash stamp, IReadOnlyList<StrokePoint> loop, int seed)
        {
            if (loop == null || loop.Count == 0)
                return;
            InkFrame.Centroid(loop, out double x, out double y);
            stamp.Show(new Vector2(InkFrame.ToUnit(x), InkFrame.ToUnit(y)), StampRadius, StampDrops, seed);
        }

        // The player's ink when the turn went the player's way, deep vermilion when it went
        // against, plain ink when nobody came out ahead.
        private static Color VerdictColor(InkVerdictTone tone)
        {
            switch (tone)
            {
                case InkVerdictTone.Mine: return InkTheme.DuelInkMine;
                case InkVerdictTone.Theirs: return InkTheme.VermilionDeep;
                default: return InkTheme.DuelInkTheirs;
            }
        }

        // Blot radius as a fraction of the frame's side.
        public static float SplashRadius(InkSplashSize size)
        {
            switch (size)
            {
                case InkSplashSize.Small: return 0.04f;
                case InkSplashSize.Medium: return 0.065f;
                case InkSplashSize.Large: return 0.10f;
                default: return 0f;
            }
        }

        private static int SplashDrops(InkSplashSize size)
        {
            switch (size)
            {
                case InkSplashSize.Small: return 6;
                case InkSplashSize.Medium: return 10;
                case InkSplashSize.Large: return 16;
                default: return 0;
            }
        }

        // Shows the turn as it stands turnTime seconds (1x) into it.
        // clearSeconds: how long after the fighters start to move the sheet takes to clear
        // (InkTurnTiming.ClearSeconds: always done before the strike lands).
        public void SetTime(float turnTime, InkTurnTiming timing, float clearSeconds)
        {
            if (!active)
                return;

            float appear = Mathf.Clamp01(turnTime / AppearSeconds);
            appear = 1f - (1f - appear) * (1f - appear);
            float leave = clearSeconds > 0f
                ? Mathf.Clamp01((turnTime - timing.MotionStart) / clearSeconds)
                : (turnTime >= timing.MotionStart ? 1f : 0f);
            // Eased both ways, so the sheet neither pops in nor cuts out.
            float fade = turnTime < timing.MotionStart ? appear : 1f - Mathf.SmoothStep(0f, 1f, leave);
            canvas.enabled = fade > 0f;
            if (!canvas.enabled)
                return;
            group.alpha = fade;
            float scale = Mathf.Lerp(AppearScale, 1f, appear);
            Sheet.localScale = new Vector3(scale, scale, 1f);

            // The verdict word is stamped as the verdict starts and leaves with the sheet.
            float stamp = Mathf.Clamp01((turnTime - timing.VerdictStart) / StampSeconds);
            verdictText.enabled = turnTime >= timing.VerdictStart;
            if (verdictText.enabled)
            {
                float landed = 1f - (1f - stamp) * (1f - stamp);
                float s = Mathf.Lerp(1.6f, 1f, landed);
                verdictText.rectTransform.localScale = new Vector3(s, s, 1f);
                Color c = verdictText.color;
                c.a = Mathf.Clamp01(stamp * 2.5f);
                verdictText.color = c;
            }

            float draw = Mathf.SmoothStep(0f, 1f, timing.Progress(InkTurnPhase.Draw, turnTime));
            float clash = timing.Progress(InkTurnPhase.Clash, turnTime);
            float verdict = timing.Progress(InkTurnPhase.Verdict, turnTime);
            // A winning stroke carries on through the contact over the clash and half the verdict.
            float through = Mathf.Clamp01((turnTime - timing.ClashStart) / (timing.Clash + timing.Verdict * 0.5f));

            Apply(strokeA, plan.FateA, contactParamA, draw, clash, verdict, through);
            Apply(strokeB, plan.FateB, contactParamB, draw, clash, verdict, through);

            // Thrown at the clash and still settling into the verdict.
            splash.Progress = Mathf.Clamp01((turnTime - timing.ClashStart) / (timing.Clash + timing.Verdict * 0.6f));
            stampA.Progress = verdict;
            stampB.Progress = verdict;
        }

        private void Apply(UIInkDuelStroke stroke, InkStrokeFate fate, float contactParam, float draw, float clash, float verdict, float through)
        {
            bool met = plan.HasContact && contact.Found;
            float stop = Mathf.Max(MinStopParam, contactParam);
            switch (fate)
            {
                case InkStrokeFate.Stay:
                    // On a contact turn the tip reaches the contact as the drawing ends, then goes on.
                    stroke.Reveal = met ? draw * stop + (1f - stop) * through : draw;
                    stroke.Emphasis = verdict;
                    break;

                case InkStrokeFate.StopAndFade:
                    // Stopped at the contact: the rest of the stroke only shows as a pale trace.
                    stroke.Reveal = met ? draw * stop + (1f - stop) * through : draw;
                    stroke.GhostFrom = met ? contactParam : -1f;
                    stroke.Alpha = 1f - 0.4f * verdict;
                    break;

                case InkStrokeFate.Break:
                    if (plan.Kind == InkDuelKind.Cut)
                    {
                        // A loop is drawn whole, then opened where the slash reached it.
                        stroke.Reveal = draw;
                        stroke.BreakAt = met && clash > 0f ? contactParam : -1f;
                        stroke.BreakGap = 0.02f + 0.07f * (0.4f * clash + 0.6f * verdict);
                        stroke.Bleed = 0.6f * verdict;
                    }
                    else
                    {
                        // A slash is stopped at the contact (the rest is a pale trace) and bleeds away.
                        stroke.Reveal = met ? draw * stop + (1f - stop) * through : draw;
                        stroke.GhostFrom = met ? contactParam : -1f;
                        stroke.Bleed = verdict;
                    }
                    break;

                case InkStrokeFate.Bleed:
                    stroke.Reveal = draw;
                    stroke.Bleed = verdict;
                    break;

                default:
                    stroke.Reveal = draw;
                    stroke.Alpha = 1f - 0.55f * verdict;
                    break;
            }
        }

        public void Hide()
        {
            active = false;
            canvas.enabled = false;
        }
    }
}
