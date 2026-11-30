using System;
using System.Collections.Generic;
using Game.Sim;
using Game.Sim.Shape;
using Game.Sim.Stroke;
using Game.Sim.Technique;

namespace ProjectM.Training
{
    // The answer to "is this technique allowed into 비무?".
    public sealed class EntryCheck
    {
        public bool Accepted { get; init; }
        // "ok", "unreadable", "turn_count", "turn_order", "counter_limit", "points", "out_of_frame",
        // "too_long", "hidden_rule", "hidden_shape", "hidden_cost"
        public string Reason { get; init; }
        public string Detail { get; init; }
        // Steps whose saved classification differed from the points (recalculated, not refused).
        public int Recalculated { get; init; }
        // The checked technique, rebuilt from the points (frame centimetres), as technique JSON.
        public string Json { get; init; }
        public List<TechniqueStep> Steps { get; init; }

        public static EntryCheck Refuse(string reason, string detail) => new EntryCheck { Accepted = false, Reason = reason, Detail = detail };
    }

    // Re-checks a technique slot sent by a client. The saved judgement (Slash/Thrust, length,
    // directions, area) is never trusted: every turn is classified again from its points with
    // Game.Sim's StrokeAnalyzer, and every rule the workshop applies is applied again.
    public static class PvpEntryValidator
    {
        public const int MinPoints = 2;
        public const int MaxPoints = 64;
        // The workshop resamples a stroke to 24 points; a little slack for rounding.
        public const long LengthToleranceRaw = StrokeUnits.MaxStrokeLengthCmRaw / 100;
        // Points may leave the drawing frame (a stroke only has to start in it), but not by much:
        // three frame widths from the centre is already far outside the screen.
        public const long CoordinateLimitRaw = StrokeUnits.FrameWidthCmRaw * 3;

        // internalPower: the player's trained 내공 (server record), the budget for hidden turns.
        public static EntryCheck Check(string json, int internalPower)
        {
            List<TechniqueStep> steps;
            try
            {
                steps = TechniqueJsonSerializer.Deserialize(json ?? "").steps;
            }
            catch (TechniqueJsonException e)
            {
                return EntryCheck.Refuse("unreadable", e.Message);
            }
            catch (ArgumentException e)
            {
                return EntryCheck.Refuse("unreadable", e.Message);
            }

            if (steps.Count != TechniqueBuilder.MaxTurns)
                return EntryCheck.Refuse("turn_count", $"{steps.Count} turns (need {TechniqueBuilder.MaxTurns})");

            var builder = new TechniqueBuilder { InternalPower = Math.Max(0, internalPower) };
            int recalculated = 0;
            for (int i = 0; i < steps.Count; i++)
            {
                TechniqueStep step = steps[i];
                if (step.TurnIndex != i)
                    return EntryCheck.Refuse("turn_order", $"turn {i} has index {step.TurnIndex}");

                IReadOnlyList<StrokePoint> points = step.RawPoints;
                if (points.Count < MinPoints || points.Count > MaxPoints)
                    return EntryCheck.Refuse("points", $"turn {i}: {points.Count} points");
                foreach (StrokePoint p in points)
                {
                    if (Math.Abs(p.X.Raw) > CoordinateLimitRaw || Math.Abs(p.Y.Raw) > CoordinateLimitRaw)
                        return EntryCheck.Refuse("out_of_frame", $"turn {i}: point ({p.X.Raw}, {p.Y.Raw})");
                }
                long length = PathLengthRaw(points);
                if (length > StrokeUnits.MaxStrokeLengthCmRaw + LengthToleranceRaw)
                    return EntryCheck.Refuse("too_long", $"turn {i}: {length / (double)Fixed.Scale:0.00} cm (max {StrokeUnits.MaxStrokeLengthCmRaw / (double)Fixed.Scale:0.##} cm)");

                // The judgement comes from the points, whatever the file says.
                StrokeResult stroke = StrokeAnalyzer.Analyze(points);
                if (!SameJudgement(stroke, step.Stroke))
                    recalculated++;

                if (step.IsHidden)
                {
                    if (HiddenTechniques.Check(step) != TechniqueAddResult.Success)
                        return EntryCheck.Refuse("hidden_rule", $"turn {i}: {HiddenTechniques.Check(step)}");
                    if (!DrawnAs(points, step.HiddenTechniqueId))
                        return EntryCheck.Refuse("hidden_shape", $"turn {i}: not drawn as {step.HiddenTechniqueId}");
                }

                TechniqueAddResult added = builder.TryAddStep(step.IsCounter, stroke, points, step.HiddenTechniqueId, step.HiddenMove);
                switch (added)
                {
                    case TechniqueAddResult.Success:
                        break;
                    case TechniqueAddResult.CounterLimitReached:
                        return EntryCheck.Refuse("counter_limit", $"turn {i}: more than {TechniqueBuilder.MaxCounters} counters");
                    case TechniqueAddResult.NotEnoughInternalPower:
                        return EntryCheck.Refuse("hidden_cost", $"turn {i}: hidden turns cost more than 내공 {internalPower}");
                    default:
                        return EntryCheck.Refuse("hidden_rule", $"turn {i}: {added}");
                }
            }

            return new EntryCheck
            {
                Accepted = true,
                Reason = "ok",
                Recalculated = recalculated,
                Json = TechniqueJsonSerializer.Serialize(builder),
                Steps = new List<TechniqueStep>(builder.Steps),
            };
        }

        private static bool SameJudgement(StrokeResult a, StrokeResult b)
            => a.Type == b.Type && a.Length.Raw == b.Length.Raw && a.Area.Raw == b.Area.Raw
               && a.StartDirectionX.Raw == b.StartDirectionX.Raw && a.StartDirectionY.Raw == b.StartDirectionY.Raw
               && a.EndDirectionX.Raw == b.EndDirectionX.Raw && a.EndDirectionY.Raw == b.EndDirectionY.Raw;

        // The hidden turn's shape must be recognised as its technique, as in the workshop.
        private static bool DrawnAs(IReadOnlyList<StrokePoint> points, string id)
        {
            var shape = new ShapePoint[points.Count];
            for (int i = 0; i < points.Count; i++)
                shape[i] = new ShapePoint((int)points[i].X.Raw, (int)points[i].Y.Raw);
            ShapeMatchResult? match = ShapeRecognizer.Recognize(shape, ShapeTemplates.Active, ShapeRecognizer.DefaultThreshold);
            return match.HasValue && match.Value.TemplateId == id;
        }

        public static long PathLengthRaw(IReadOnlyList<StrokePoint> points)
        {
            long total = 0;
            for (int i = 1; i < points.Count; i++)
            {
                double dx = points[i].X.Raw - points[i - 1].X.Raw;
                double dy = points[i].Y.Raw - points[i - 1].Y.Raw;
                total += (long)Math.Round(Math.Sqrt(dx * dx + dy * dy));
            }
            return total;
        }
    }
}
