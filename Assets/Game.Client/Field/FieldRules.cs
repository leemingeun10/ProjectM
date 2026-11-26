using System.Collections.Generic;
using Game.Client.Story;
using UnityEngine;

namespace Game.Client.Field
{
    // The numbers to tune by hand, in one place.
    public static class FieldTuning
    {
        // --- walking ---
        // Metres per second (1.8 for a few hours on 2026-11-27, back to 3.6 the same day: the map
        // felt slow).
        public const float MoveSpeed = 3.6f;
        // The ground speed the walk clip is played for: at full pace it runs at
        // WalkClipPace / (0.91 x humanScale), about 1.91x, whatever MoveSpeed is (fixed 2026-11-27;
        // at 3.6 m/s the planted foot slides, measured and reported, not corrected).
        public const float WalkClipPace = 1.8f;
        // How close the protagonist's centre comes to walls and props, in metres.
        public const float BodyRadius = 0.4f;
        // Degrees per second the body turns toward where it walks.
        public const float TurnSpeed = 720f;

        // --- stage targets ---
        // The start button shows within this distance of a target.
        public const float Reach = 2.4f;
        // A tap this close to the stage to play walks up to it ...
        public const float TapSnap = 1.8f;
        // ... and one this close to a played stage's mark does (a wider ring would pull every
        // tap near the mark onto it).
        public const float TapSnapCleared = 0.9f;
        // ... and stops this far in front of it.
        public const float StopDistance = 1.5f;
        // How much room a standing target takes.
        public const float ActorRadius = 0.45f;

        // --- touch (pixels on a 1080-wide screen; scaled with the screen) ---
        // A press that moves farther than this is a drag, not a tap.
        public const float DragThreshold = 28f;
        // Drag distance at which the protagonist runs at full speed.
        public const float JoystickRadius = 110f;
        // A press released sooner than this (seconds) without dragging is a tap.
        public const float TapSeconds = 0.6f;

        // --- camera ---
        // Behind (south of) and above the protagonist, in metres.
        public const float CameraBack = 14f;
        public const float CameraHeight = 7.4f;
        // Degrees the camera looks down.
        public const float CameraPitch = 17f;
        public const float CameraFieldOfView = 55f;
        // How much of the protagonist's sideways position the camera follows.
        public const float CameraSideFollow = 0.85f;
        // How fast the camera catches up (per second; higher = stiffer).
        public const float CameraFollowRate = 6f;

        // --- buildings that hide the protagonist ---
        // How see-through a hiding building gets (0 = gone, 1 = solid) and how fast.
        public const float FadedOpacity = 0.22f;
        public const float FadeRate = 4f;

        // --- ways between floors that do not touch (2장: the jail) ---
        // Coming this close to a way's end takes one through it.
        public const float PortalRadius = 0.8f;
        // Seconds the screen takes to go dark, and to come back, on the way through.
        public const float PortalFadeSeconds = 0.3f;

        // --- 화산 (3장): the hillside around the path ---
        // How far either side of the middle the hillside runs before the rock flanks rise.
        public const float HillsideHalfWidth = 14f;

        // --- start button (canvas units on the 1080 x 1920 canvas, from the bottom centre) ---
        public static readonly Vector2 ActionButtonPosition = new Vector2(0f, 300f);
        public static readonly Vector2 ActionButtonSize = new Vector2(520f, 150f);
    }

    public enum FieldTargetState
    {
        // A later stage: nothing is shown.
        Hidden,
        // The stage to play: its person stands there under a jade ring and beam.
        Current,
        // Played: a faint mark, and it can be seen again.
        Cleared,
    }

    // What the walkable map's state follows from the story's progress. No Unity objects.
    public static class FieldRules
    {
        // How many of a chapter's stages are cleared.
        public static int ClearedInChapter(StoryBook book, StoryProgress progress, int ch)
        {
            int cleared = 0;
            for (int i = 0; i < book.stages.Length; i++)
            {
                if (book.stages[i].ch == ch && StoryProgressRules.StateOf(book, progress, i) == StoryStageState.Cleared)
                    cleared++;
            }
            return cleared;
        }

        // The chapter (StoryChapter.ch) a map is for; 0 if the story has no such chapter.
        public static int ChapterOf(StoryBook book, FieldMap map)
        {
            foreach (StoryChapter c in book.chapters)
            {
                if (c.label == map.ChapterLabel)
                    return c.ch;
            }
            return 0;
        }

        public static bool IsOpen(FieldZone zone, int cleared) => cleared >= zone.OpenAfter;

        public static bool IsOpen(FieldGate gate, int cleared) => cleared >= gate.OpenAfter;

        public static bool IsOpen(FieldPortal portal, int cleared) => cleared >= portal.OpenAfter;

        // The way through whose end the protagonist stands on, if any. inward: the end is the
        // outside one (it takes them in). Shut ways take no one anywhere.
        public static FieldPortal PortalAt(FieldMap map, Vector2 position, int cleared, out bool inward)
        {
            foreach (FieldPortal p in map.Portals)
            {
                if (!IsOpen(p, cleared))
                    continue;
                if (Vector2.Distance(position, p.OutsideTrigger) <= FieldTuning.PortalRadius)
                {
                    inward = true;
                    return p;
                }
                if (Vector2.Distance(position, p.InsideTrigger) <= FieldTuning.PortalRadius)
                {
                    inward = false;
                    return p;
                }
            }
            inward = false;
            return null;
        }

        // Where a way through leaves the protagonist, and which way they face.
        public static Vector2 ArrivalOf(FieldPortal portal, bool inward, out float facing)
        {
            facing = inward ? portal.InsideFacing : portal.OutsideFacing;
            return inward ? portal.InsideArrival : portal.OutsideArrival;
        }

        public static FieldTargetState StateOf(FieldTarget target, int cleared)
            => target.Stage <= cleared ? FieldTargetState.Cleared
                : target.Stage == cleared + 1 ? FieldTargetState.Current
                : FieldTargetState.Hidden;

        // A target takes room only while its person stands there.
        public static bool Blocks(FieldTarget target, int cleared) => StateOf(target, cleared) == FieldTargetState.Current;

        public static bool AllCleared(FieldMap map, int cleared) => cleared >= map.StageCount;

        // The target whose button shows: the nearest shown one within reach. Of two equally near,
        // the stage to play wins. Null if none is near.
        public static FieldTarget InReach(FieldMap map, Vector2 position, int cleared, float reach = FieldTuning.Reach)
        {
            FieldTarget best = null;
            float bestDistance = float.MaxValue;
            foreach (FieldTarget t in map.Targets)
            {
                FieldTargetState state = StateOf(t, cleared);
                if (state == FieldTargetState.Hidden)
                    continue;
                float d = Vector2.Distance(position, t.Position);
                if (d > reach)
                    continue;
                if (d < bestDistance - 1e-4f || (Mathf.Abs(d - bestDistance) <= 1e-4f && state == FieldTargetState.Current))
                {
                    best = t;
                    bestDistance = d;
                }
            }
            return best;
        }

        // Where a tap sends the protagonist: a tap on (or near) a shown target walks up to it and
        // stops in front, on the side the protagonist comes from; any other tap goes where it
        // points. The stage to play catches taps from farther off than a played stage's mark.
        // snapped: the target walked up to, if any.
        public static Vector2 TapDestination(FieldMap map, Vector2 tap, Vector2 from, int cleared, out FieldTarget snapped)
        {
            snapped = null;
            float nearest = float.MaxValue;
            foreach (FieldTarget t in map.Targets)
            {
                FieldTargetState state = StateOf(t, cleared);
                if (state == FieldTargetState.Hidden)
                    continue;
                float d = Vector2.Distance(tap, t.Position);
                if (d <= (state == FieldTargetState.Current ? FieldTuning.TapSnap : FieldTuning.TapSnapCleared) && d < nearest)
                {
                    snapped = t;
                    nearest = d;
                }
            }
            if (snapped == null)
                return tap;
            Vector2 away = from - snapped.Position;
            if (away.sqrMagnitude < 1e-4f)
                away = Vector2.down;
            return snapped.Position + away.normalized * FieldTuning.StopDistance;
        }

        // Where the protagonist stands on entering the map, worked out from progress alone (the
        // position is never saved): the start with nothing cleared, else where the last cleared
        // stage left them.
        public static Vector2 Spawn(FieldMap map, int cleared)
        {
            if (cleared <= 0)
                return map.Start;
            FieldTarget last = map.TargetOf(Mathf.Min(cleared, map.StageCount));
            return last == null ? map.Start : LeftAt(last);
        }

        // Where a stage leaves the protagonist: its "after" spot, or in front (south) of its place.
        public static Vector2 LeftAt(FieldTarget target)
            => target.After ?? target.Position + Vector2.down * FieldTuning.StopDistance;

        // The floor's height at a point: the highest floor of the zones there. Points off every
        // floor take the height of the nearest one.
        public static float HeightAt(FieldMap map, float x, float z)
        {
            bool found = false;
            float height = 0f;
            float nearest = float.MaxValue, nearestHeight = 0f;
            foreach (FieldZone zone in map.Zones)
            {
                foreach (FieldRect r in zone.Rects)
                {
                    if (r.Contains(x, z))
                    {
                        float h = r.HeightAt(z);
                        height = found ? Mathf.Max(height, h) : h;
                        found = true;
                    }
                    else if (!found)
                    {
                        Vector2 c = r.Clamp(x, z);
                        float d = (c.x - x) * (c.x - x) + (c.y - z) * (c.y - z);
                        if (d < nearest)
                        {
                            nearest = d;
                            nearestHeight = r.HeightAt(c.y);
                        }
                    }
                }
            }
            return found ? height : nearestHeight;
        }

        // The kind of floor under a point (the highest floor there): its footstep sound. Off the
        // floors, earth.
        public static FieldGround FloorAt(FieldMap map, float x, float z)
        {
            FieldGround ground = FieldGround.Earth;
            float best = float.MinValue;
            foreach (FieldZone zone in map.Zones)
            {
                foreach (FieldRect r in zone.Rects)
                {
                    if (!r.Contains(x, z))
                        continue;
                    float h = r.HeightAt(z);
                    if (h > best)
                    {
                        best = h;
                        ground = r.Ground;
                    }
                }
            }
            return ground;
        }

        // Inside the room cut out of the rock (2장's jail).
        public static bool InCutaway(FieldMap map, Vector2 p)
            => map.Cutaway.width > 0f && map.Cutaway.Contains(p);

        // What a foot stands on: the floor's height, or on a flight of steps the top of the step
        // under it (HeightAt there is the slope the body moves along).
        public static float SurfaceAt(FieldMap map, float x, float z)
        {
            float height = HeightAt(map, x, z);
            foreach (FieldZone zone in map.Zones)
            {
                foreach (FieldRect r in zone.Rects)
                {
                    if (r.Ground == FieldGround.Steps && r.Contains(x, z))
                        height = Mathf.Max(height, r.StepTopAt(z));
                }
            }
            return height;
        }

        // Mountain maps: the hillside's height at a distance north (z), the height of the path's
        // floor there; it never stands higher than the floor one walks on at the same z, so the
        // ground south of the protagonist never rises into the camera's view of them.
        public static float HillsideHeight(FieldMap map, float z)
        {
            float best = float.MinValue;
            float nearest = float.MaxValue, nearestHeight = 0f;
            foreach (FieldZone zone in map.Zones)
            {
                foreach (FieldRect r in zone.Rects)
                {
                    if (z >= r.ZMin && z <= r.ZMax)
                        best = Mathf.Max(best, r.HeightAt(z));
                    float d = z < r.ZMin ? r.ZMin - z : z > r.ZMax ? z - r.ZMax : 0f;
                    if (d < nearest)
                    {
                        nearest = d;
                        nearestHeight = r.HeightAt(Mathf.Clamp(z, r.ZMin, r.ZMax));
                    }
                }
            }
            return best > float.MinValue ? best : nearestHeight;
        }

        // The ground under a point: a floor's height on a floor; off the floors, the hillside on a
        // mountain map, else the nearest floor's height. Things that stand on the ground (props,
        // buildings, a person off their mark) are put at this height.
        public static float GroundAt(FieldMap map, float x, float z)
        {
            if (map.Setting != FieldSetting.Mountain)
                return HeightAt(map, x, z);
            foreach (FieldZone zone in map.Zones)
            {
                foreach (FieldRect r in zone.Rects)
                {
                    if (r.Contains(x, z))
                        return HeightAt(map, x, z);
                }
            }
            return HillsideHeight(map, z);
        }

        // The open zone holding a point (with the body's radius to spare); null if none does.
        public static FieldZone OpenZoneAt(FieldMap map, Vector2 p, int cleared, float margin = 0f)
        {
            foreach (FieldZone zone in map.Zones)
            {
                if (IsOpen(zone, cleared) && zone.Contains(p.x, p.y, margin))
                    return zone;
            }
            return null;
        }

        // Whether a body of the given radius fits at the point: on an open floor (the union of the
        // open zones) and clear of every fixed thing and standing target.
        public static bool IsFree(FieldMap map, Vector2 p, int cleared, float radius)
        {
            if (!OnOpenFloor(map, p, cleared, radius))
                return false;
            foreach (FieldShape s in map.StaticShapes())
            {
                if (s.Distance(p.x, p.y) < radius)
                    return false;
            }
            foreach (FieldTarget t in map.Targets)
            {
                if (Blocks(t, cleared) && Vector2.Distance(p, t.Position) < radius + FieldTuning.ActorRadius)
                    return false;
            }
            return true;
        }

        // The point and the four points a radius away all lie on open floor.
        public static bool OnOpenFloor(FieldMap map, Vector2 p, int cleared, float radius)
        {
            if (OpenZoneAt(map, p, cleared) == null)
                return false;
            if (radius <= 0f)
                return true;
            return OpenZoneAt(map, p + Vector2.right * radius, cleared) != null
                && OpenZoneAt(map, p + Vector2.left * radius, cleared) != null
                && OpenZoneAt(map, p + Vector2.up * radius, cleared) != null
                && OpenZoneAt(map, p + Vector2.down * radius, cleared) != null;
        }

        // Everything wrong with a map's data; empty when it is sound. stageCount: how many stages
        // the story gives the map's chapter.
        public static List<string> Problems(FieldMap map, int stageCount)
        {
            var problems = new List<string>();
            if (map.Zones.Length == 0)
            {
                problems.Add("The map has no zones.");
                return problems;
            }

            foreach (FieldZone zone in map.Zones)
            {
                if (zone.Rects.Length == 0)
                    problems.Add($"Zone {zone.Id} has no floor.");
                if (zone.OpenAfter < 0 || zone.OpenAfter >= stageCount)
                    problems.Add($"Zone {zone.Id} opens after stage {zone.OpenAfter}, which is not a stage that leaves something to play.");
                foreach (FieldRect r in zone.Rects)
                {
                    if (r.Width <= 2f * FieldTuning.BodyRadius || r.Depth <= 2f * FieldTuning.BodyRadius)
                        problems.Add($"Zone {zone.Id} has a floor too narrow to walk on.");
                }
            }

            foreach (FieldGate gate in map.Gates)
            {
                bool matches = false;
                foreach (FieldZone zone in map.Zones)
                    matches |= zone.OpenAfter == gate.OpenAfter;
                if (!matches || gate.OpenAfter <= 0)
                    problems.Add($"A gate opens after stage {gate.OpenAfter}, but no zone opens then.");
            }

            if (!IsFree(map, map.Start, 0, FieldTuning.BodyRadius))
                problems.Add("The start is not on open, free floor.");

            foreach (FieldPortal p in map.Portals)
            {
                int open = p.OpenAfter;
                if (!IsFree(map, p.OutsideArrival, open, FieldTuning.BodyRadius) || !IsFree(map, p.InsideArrival, open, FieldTuning.BodyRadius))
                    problems.Add($"Way {p.Name}: one of its arrivals is not free floor.");
                if (OpenZoneAt(map, p.OutsideTrigger, open) == null || OpenZoneAt(map, p.InsideTrigger, open) == null)
                    problems.Add($"Way {p.Name}: one of its ends is not on open floor.");
                // Arriving must not take one straight back.
                if (Vector2.Distance(p.OutsideArrival, p.OutsideTrigger) <= FieldTuning.PortalRadius + 0.3f
                    || Vector2.Distance(p.InsideArrival, p.InsideTrigger) <= FieldTuning.PortalRadius + 0.3f)
                    problems.Add($"Way {p.Name}: an arrival is too close to an end.");
            }

            // Every stage of the chapter has exactly one place.
            if (map.StageCount != stageCount)
                problems.Add($"The map has {map.StageCount} targets for {stageCount} stages.");
            for (int stage = 1; stage <= stageCount; stage++)
            {
                int count = 0;
                foreach (FieldTarget t in map.Targets)
                {
                    if (t.Stage == stage)
                        count++;
                }
                if (count != 1)
                    problems.Add($"Stage {stage} has {count} targets.");
            }

            List<FieldShape> shapes = map.StaticShapes();
            foreach (FieldTarget t in map.Targets)
            {
                // The stage is the one to play with the stages before it cleared.
                int before = t.Stage - 1;
                if (OpenZoneAt(map, t.Position, before, FieldTuning.ActorRadius) == null)
                    problems.Add($"Target {t.Stage} does not stand in a zone that is open when it is the stage to play.");
                foreach (FieldShape s in shapes)
                {
                    if (s.Distance(t.Position.x, t.Position.y) < FieldTuning.ActorRadius)
                        problems.Add($"Target {t.Stage} stands inside something.");
                }
                // The spot it leaves the protagonist at must be free once it is cleared.
                if (!IsFree(map, LeftAt(t), t.Stage, FieldTuning.BodyRadius))
                    problems.Add($"Target {t.Stage} leaves the protagonist somewhere they cannot stand.");
                foreach (FieldTarget other in map.Targets)
                {
                    if (other.Stage > t.Stage && Vector2.Distance(other.Position, t.Position) < FieldTuning.Reach)
                        problems.Add($"Targets {t.Stage} and {other.Stage} are closer than the reach: their buttons would fight.");
                }
            }

            // With any number of stages cleared, the open zones hang together from the start.
            for (int cleared = 0; cleared <= stageCount; cleared++)
            {
                foreach (FieldZone zone in map.Zones)
                {
                    if (IsOpen(zone, cleared) && !Connected(map, zone, cleared))
                        problems.Add($"Zone {zone.Id} is open with {cleared} cleared but cannot be reached from the start.");
                }
            }
            return problems;
        }

        // Whether a zone can be reached from the start's zone through open floors that share an
        // edge at least a body wide.
        private static bool Connected(FieldMap map, FieldZone goal, int cleared)
        {
            var rects = new List<FieldRect>();
            var owner = new List<FieldZone>();
            foreach (FieldZone zone in map.Zones)
            {
                if (!IsOpen(zone, cleared))
                    continue;
                foreach (FieldRect r in zone.Rects)
                {
                    rects.Add(r);
                    owner.Add(zone);
                }
            }

            var reached = new bool[rects.Count];
            var queue = new Queue<int>();
            for (int i = 0; i < rects.Count; i++)
            {
                if (rects[i].Contains(map.Start.x, map.Start.y))
                {
                    reached[i] = true;
                    queue.Enqueue(i);
                }
            }
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                if (owner[i] == goal)
                    return true;
                for (int k = 0; k < rects.Count; k++)
                {
                    if (!reached[k] && (Touch(rects[i], rects[k]) || Linked(map, cleared, rects[i], rects[k])))
                    {
                        reached[k] = true;
                        queue.Enqueue(k);
                    }
                }
            }
            return false;
        }

        // An open way through has one end on each floor.
        private static bool Linked(FieldMap map, int cleared, FieldRect a, FieldRect b)
        {
            foreach (FieldPortal p in map.Portals)
            {
                if (!IsOpen(p, cleared))
                    continue;
                bool outA = a.Contains(p.OutsideTrigger.x, p.OutsideTrigger.y), inA = a.Contains(p.InsideTrigger.x, p.InsideTrigger.y);
                bool outB = b.Contains(p.OutsideTrigger.x, p.OutsideTrigger.y), inB = b.Contains(p.InsideTrigger.x, p.InsideTrigger.y);
                if ((outA && inB) || (inA && outB))
                    return true;
            }
            return false;
        }

        private static bool Touch(FieldRect a, FieldRect b)
        {
            const float eps = 0.05f;
            float need = 2f * FieldTuning.BodyRadius + 0.2f;
            float overlapX = Mathf.Min(a.XMax, b.XMax) - Mathf.Max(a.XMin, b.XMin);
            float overlapZ = Mathf.Min(a.ZMax, b.ZMax) - Mathf.Max(a.ZMin, b.ZMin);
            // Side by side along x (sharing a z edge) or along z, or overlapping outright.
            return (overlapX >= need && overlapZ >= -eps) || (overlapZ >= need && overlapX >= -eps);
        }
    }
}
