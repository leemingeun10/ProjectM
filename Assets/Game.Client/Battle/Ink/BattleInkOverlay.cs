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
    // The ink duel shown over the battle at the start of every replayed turn: a pale sheet of
    // hanji near the top of the screen with the drawing frame on it, both sides' strokes drawn
    // into that one frame where the battle judged them, ink thrown where they met, and the
    // verdict (the winner darkens, the loser breaks or bleeds away). It clears as the fighters
    // start to move.
    //
    // Built in code under the replay HUD, on its own nested Canvas so its per-frame mesh rebuilds
    // do not rebuild the rest of the HUD. Presentation only: it reads the TurnEvent and the
    // recorded strokes and decides nothing.
    //
    // It keeps no clock. BattleReplayController calls SetTime with the turn's own time (1x
    // seconds) every frame, so pausing, 2x, restarting and closing need nothing special here.
    public class BattleInkOverlay : MonoBehaviour
    {
        // Layout in canvas units (the HUD canvas is 1080 x 1920). The sheet hangs just below the
        // HP rows (which end at 230) and stops above the fighters' own HP bars (from about 630),
        // so it covers neither; the turn counter under it is repeated on the sheet.
        public const float FrameSide = 350f;
        public const float SheetMargin = 12f;
        public const float SheetTop = 236f;
        private const float LegendHeight = 34f;

        private const float AppearSeconds = 0.08f;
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

            float sheetSide = FrameSide + 2f * SheetMargin;
            Image sheet = NewChild<Image>(transform, "Sheet");
            sheet.color = InkTheme.DuelPaper;
            sheet.raycastTarget = false;
            Sheet = sheet.rectTransform;
            Sheet.anchorMin = Sheet.anchorMax = new Vector2(0.5f, 1f);
            Sheet.pivot = new Vector2(0.5f, 1f);
            Sheet.anchoredPosition = new Vector2(0f, -SheetTop);
            Sheet.sizeDelta = new Vector2(sheetSide, sheetSide);

            // The drawing frame: its edges are the edges of the picture the strokes are placed in.
            var frame = new GameObject("Frame", typeof(RectTransform)).GetComponent<RectTransform>();
            frame.gameObject.layer = gameObject.layer;
            frame.SetParent(Sheet, false);
            frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 1f);
            frame.pivot = new Vector2(0.5f, 1f);
            frame.anchoredPosition = new Vector2(0f, -SheetMargin);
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

        // Small labels in the corners of the sheet: whose stroke is which, and the turn.
        private Text NewLegend(Font font, string objectName, TextAnchor anchor, Color color, bool top)
        {
            Text text = NewChild<Text>(Sheet, objectName);
            text.font = font;
            text.fontSize = 24;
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
            rt.anchoredPosition = new Vector2(0f, (top ? -1f : 1f) * (SheetMargin + 6f));
            rt.sizeDelta = new Vector2(-2f * (SheetMargin + 10f), LegendHeight);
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

        // Sets up one turn. Nothing is visible until SetTime is called.
        public void Begin(TurnEvent e, TechniqueStep? stepA, TechniqueStep? stepB)
        {
            plan = InkDuelPlan.For(e);
            IReadOnlyList<StrokePoint> pointsA = stepA?.RawPoints;
            IReadOnlyList<StrokePoint> pointsB = stepB?.RawPoints;
            strokeA.SetStroke(pointsA);
            strokeB.SetStroke(pointsB);
            legendA.text = $"나 · {TurnNarrator.DescribeStepType(e.TypeA)}";
            legendB.text = $"{TurnNarrator.DescribeStepType(e.TypeB)} · 상대";
            turnLabel.text = $"{e.TurnIndex + 1}턴";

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
        public void SetTime(float turnTime, InkTurnTiming timing)
        {
            if (!active)
                return;

            float fade = turnTime < timing.MotionStart
                ? Mathf.Clamp01(turnTime / AppearSeconds)
                : 1f - Mathf.Clamp01((turnTime - timing.MotionStart) / InkTurnTiming.FrameFadeSeconds);
            canvas.enabled = fade > 0f;
            if (!canvas.enabled)
                return;
            group.alpha = fade;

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
