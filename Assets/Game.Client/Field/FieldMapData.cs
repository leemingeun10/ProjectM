using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Client.Field
{
    // A walkable story map, as data: where one can walk (zones), what stands in the way
    // (buildings, props), where each stage of the chapter waits (targets) and which fences come
    // down as stages are cleared (gates). The 3D map, its navigation mesh, the collision and the
    // rule that fades buildings are all made from this one description (FieldMapBuilder,
    // FieldNavigation, FieldRules, FieldOcclusion).
    //
    // Coordinates are the map's own, in metres: +x east, +z north, y up. The camera looks north,
    // so nothing tall is put south of a place one can walk.
    // "cleared" everywhere means the number of the chapter's stages that are cleared (0..N).

    public enum FieldGround
    {
        Earth,
        Paving,
        Sand,
        Planks,
        // Bare rock (화산's ledges) and stone steps (drawn step by step on a sloped floor).
        Rock,
        Steps,
    }

    // A rectangle of floor. The floor may slope along z: y0 at zMin, y1 at zMax (a ramp).
    public sealed class FieldRect
    {
        public readonly float XMin, XMax, ZMin, ZMax, Y0, Y1;
        public readonly FieldGround Ground;

        public FieldRect(float xMin, float xMax, float zMin, float zMax, FieldGround ground, float y0 = 0f, float y1 = 0f)
        {
            XMin = xMin; XMax = xMax; ZMin = zMin; ZMax = zMax; Ground = ground; Y0 = y0; Y1 = y1;
        }

        public float Width => XMax - XMin;
        public float Depth => ZMax - ZMin;
        public Vector2 Center => new Vector2((XMin + XMax) * 0.5f, (ZMin + ZMax) * 0.5f);
        public bool IsSlope => !Mathf.Approximately(Y0, Y1);

        // margin > 0 shrinks the rectangle, margin < 0 grows it.
        public bool Contains(float x, float z, float margin = 0f)
            => x >= XMin + margin && x <= XMax - margin && z >= ZMin + margin && z <= ZMax - margin;

        public float HeightAt(float z) => Mathf.Lerp(Y0, Y1, Mathf.InverseLerp(ZMin, ZMax, z));

        // A flight of steps (FieldGround.Steps) is built as blocks about StepRun deep, each top
        // StepLift above the slope at its middle; one walks on the slope, the feet on the tops.
        public const float StepRun = 0.34f;
        public const float StepLift = 0.06f;
        public int StepCount => Mathf.Max(2, Mathf.RoundToInt(Depth / StepRun));

        // The top of the step over z (clamped to the flight).
        public float StepTopAt(float z)
        {
            int count = StepCount;
            float run = Depth / count;
            int i = Mathf.Clamp(Mathf.FloorToInt((z - ZMin) / run), 0, count - 1);
            return HeightAt(ZMin + (i + 0.5f) * run) + StepLift;
        }

        public Vector2 Clamp(float x, float z) => new Vector2(Mathf.Clamp(x, XMin, XMax), Mathf.Clamp(z, ZMin, ZMax));
    }

    // A part of the map that opens as a whole.
    public sealed class FieldZone
    {
        public readonly string Id;
        public readonly string Name;
        // Open once this many of the chapter's stages are cleared (0 = from the start).
        public readonly int OpenAfter;
        public readonly FieldRect[] Rects;

        public FieldZone(string id, string name, int openAfter, params FieldRect[] rects)
        {
            Id = id; Name = name; OpenAfter = openAfter; Rects = rects;
        }

        public bool Contains(float x, float z, float margin = 0f)
        {
            foreach (FieldRect r in Rects)
            {
                if (r.Contains(x, z, margin))
                    return true;
            }
            return false;
        }
    }

    // A fence across a way in, standing until its zone opens. Shown only: what keeps the player
    // out is that a closed zone has no floor in the navigation mesh.
    public sealed class FieldGate
    {
        public readonly int OpenAfter;
        public readonly Vector2 From, To;

        public FieldGate(int openAfter, float x0, float z0, float x1, float z1)
        {
            OpenAfter = openAfter; From = new Vector2(x0, z0); To = new Vector2(x1, z1);
        }
    }

    // Who stands at a stage's place. Named people wear one of the existing models, recoloured.
    public enum FieldActorModel
    {
        Ronin,
        BlackSwordsman,
        PlumSwordsman,
    }

    // Where a stage of the chapter waits.
    public sealed class FieldTarget
    {
        // The stage's number within its chapter (StoryStage.n): 1 = the chapter's first.
        public readonly int Stage;
        public readonly Vector2 Position;
        public readonly FieldActorModel Model;
        public readonly Color Tint;
        public readonly float Scale;
        // Where the protagonist is put when the stage ends; null = stays where they stood.
        public Vector2? After;
        // The stage's mood ("밤", "눈" ...). Written down for later; the map does not show it yet.
        public string Mood = string.Empty;
        // Where the person stands, from the place's mark, when it is not on the mark itself (노팔
        // behind his cell's bars while the mark is on the corridor side).
        public Vector2 ActorOffset;

        public FieldTarget(int stage, float x, float z, FieldActorModel model, Color tint, float scale = 1f)
        {
            Stage = stage; Position = new Vector2(x, z); Model = model; Tint = tint; Scale = scale;
        }

        public FieldTarget MovesTo(float x, float z) { After = new Vector2(x, z); return this; }
        public FieldTarget WithMood(string mood) { Mood = mood; return this; }
        public FieldTarget Behind(float dx, float dz) { ActorOffset = new Vector2(dx, dz); return this; }
        public Vector2 ActorPosition => Position + ActorOffset;
    }

    public enum FieldSide
    {
        South,
        North,
        East,
        West,
    }

    public enum FieldBuildingKind
    {
        House,
        // Long and low, plank walls, a row of doors: the 야곡 barracks.
        Barracks,
        // A hall on a raised base with a hipped roof: the instructor's hall at the head of the yard.
        Hall,
        // A gate of two posts under a tiled roof standing on its own (화산's 산문).
        MountainGate,
        // Two storeys with a balcony rail: the 객점.
        Inn,
        // Low and open-fronted, with a counter: 왕가포자.
        BunShop,
        Shed,
    }

    // A building: a footprint nobody walks through, tall enough to hide the protagonist.
    public sealed class FieldBuilding
    {
        public readonly FieldBuildingKind Kind;
        // Centre, width (x) and depth (z) of the footprint.
        public readonly float X, Z, W, D;
        public readonly float WallHeight, RoofHeight;
        public readonly FieldSide Door;
        public readonly int Seed;

        public FieldBuilding(FieldBuildingKind kind, float x, float z, float w, float d, float wallHeight, float roofHeight, FieldSide door, int seed)
        {
            Kind = kind; X = x; Z = z; W = w; D = d; WallHeight = wallHeight; RoofHeight = roofHeight; Door = door; Seed = seed;
        }

        public float Height => WallHeight + RoofHeight;
        public FieldShape Shape => FieldShape.Box(X, Z, W * 0.5f, D * 0.5f, 0f, Height);
    }

    public enum FieldPropKind
    {
        Crate,
        CrateStack,
        Barrel,
        Jar,
        Basket,
        Sacks,
        Well,
        Cart,
        Stall,
        Steamer,
        Table,
        Bench,
        Woodpile,
        ChoppingBlock,
        Boat,
        NetRack,
        Laundry,
        LanternPost,
        SignPost,
        Bollard,
        Tree,
        Willow,
        Bush,
        Rock,
        LowWall,
        Fence,
        // Lying flat: nobody bumps into these.
        StrawMat,
        Puddle,
        // A landing stage over the water; Size is its length.
        Pier,
        // Reeds at the water's edge and the ashes of a fire: walked through.
        Reeds,
        Campfire,
        // Fish hung to dry on a pole.
        DryingRack,
        // 야곡: a black-clad figure kneeling; a rack of practice weapons; a wooden practice dummy;
        // a torch brazier on a stand; the board of thirteen ranked plaques (Size = length);
        // the instructor's low stone platform.
        Kneeler,
        WeaponRack,
        Dummy,
        Brazier,
        PlaqueBoard,
        Platform,
        // The jail: a row of iron bars and a partition between cells (Size = length), a
        // bucket, a straw bed (flat), steps leading up out of it (walked onto).
        Bars,
        CellWall,
        Bucket,
        StrawBed,
        Stairs,
        // The jail's door in the cliff face, seen from the valley (nothing to bump into: the
        // cliff already ends the floor there).
        JailDoor,
        // 화산: a plum tree in blossom, a pine, a stone lantern, a stone tablet; a plastered wall
        // with a tiled cap and a stone gate post (Size = length for the wall).
        Plum,
        Pine,
        StoneLantern,
        Stele,
        Wall,
        GatePost,
        // A simple figure standing about (merchants, passers-by).
        Person,
    }

    public sealed class FieldProp
    {
        public readonly FieldPropKind Kind;
        public readonly float X, Z;
        // Degrees, clockwise seen from above; 0 = facing north.
        public readonly float Yaw;
        // Length in metres for walls and fences; a size factor for everything else.
        public readonly float Size;
        // Picks a colour variation.
        public readonly int Tone;

        public FieldProp(FieldPropKind kind, float x, float z, float yaw = 0f, float size = 1f, int tone = 0)
        {
            Kind = kind; X = x; Z = z; Yaw = yaw; Size = size; Tone = tone;
        }

        // What it blocks; an empty shape for things lying flat.
        public FieldShape Shape => FieldPropShapes.Of(this);
    }

    // What a thing blocks, seen from above: a circle or a box turned by Yaw. Height is how tall
    // it stands (for the rule that fades what hides the protagonist).
    public readonly struct FieldShape
    {
        public readonly bool IsCircle;
        public readonly float X, Z, Radius, HalfX, HalfZ, Yaw, Height;

        private FieldShape(bool circle, float x, float z, float radius, float halfX, float halfZ, float yaw, float height)
        {
            IsCircle = circle; X = x; Z = z; Radius = radius; HalfX = halfX; HalfZ = halfZ; Yaw = yaw; Height = height;
        }

        public static FieldShape Circle(float x, float z, float radius, float height) => new FieldShape(true, x, z, radius, radius, radius, 0f, height);
        public static FieldShape Box(float x, float z, float halfX, float halfZ, float yaw, float height) => new FieldShape(false, x, z, 0f, halfX, halfZ, yaw, height);

        public bool IsEmpty => IsCircle ? Radius <= 0f : HalfX <= 0f || HalfZ <= 0f;

        // How far the point is outside the shape (negative inside).
        public float Distance(float x, float z)
        {
            float dx = x - X, dz = z - Z;
            if (IsCircle)
                return Mathf.Sqrt(dx * dx + dz * dz) - Radius;
            float rad = Yaw * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
            // Into the box's own frame (yaw is clockwise seen from above).
            float lx = dx * cos - dz * sin, lz = dx * sin + dz * cos;
            float ox = Mathf.Abs(lx) - HalfX, oz = Mathf.Abs(lz) - HalfZ;
            if (ox <= 0f && oz <= 0f)
                return Mathf.Max(ox, oz);
            return Mathf.Sqrt(Mathf.Max(ox, 0f) * Mathf.Max(ox, 0f) + Mathf.Max(oz, 0f) * Mathf.Max(oz, 0f));
        }
    }

    // What each kind of prop blocks. Kept apart from how it is drawn so the map can be checked
    // (and its navigation built) without building any object.
    public static class FieldPropShapes
    {
        // How tall the 화산 back-yard wall stands.
        public const float WallHeight = 2.2f;

        public static FieldShape Of(FieldProp p)
        {
            float s = p.Size;
            switch (p.Kind)
            {
                case FieldPropKind.Crate: return FieldShape.Box(p.X, p.Z, 0.4f * s, 0.4f * s, p.Yaw, 0.8f * s);
                case FieldPropKind.CrateStack: return FieldShape.Box(p.X, p.Z, 0.8f * s, 0.45f * s, p.Yaw, 1.5f * s);
                case FieldPropKind.Barrel: return FieldShape.Circle(p.X, p.Z, 0.4f * s, 0.95f * s);
                case FieldPropKind.Jar: return FieldShape.Circle(p.X, p.Z, 0.36f * s, 0.8f * s);
                case FieldPropKind.Basket: return FieldShape.Circle(p.X, p.Z, 0.34f * s, 0.4f * s);
                case FieldPropKind.Sacks: return FieldShape.Circle(p.X, p.Z, 0.6f * s, 0.7f * s);
                case FieldPropKind.Well: return FieldShape.Circle(p.X, p.Z, 0.9f * s, 2.3f * s);
                case FieldPropKind.Cart: return FieldShape.Box(p.X, p.Z, 0.7f * s, 1.3f * s, p.Yaw, 1.1f * s);
                case FieldPropKind.Stall: return FieldShape.Box(p.X, p.Z, 1.2f * s, 0.6f * s, p.Yaw, 2.2f * s);
                case FieldPropKind.Steamer: return FieldShape.Circle(p.X, p.Z, 0.5f * s, 1.5f * s);
                case FieldPropKind.Table: return FieldShape.Box(p.X, p.Z, 0.7f * s, 0.45f * s, p.Yaw, 0.75f * s);
                case FieldPropKind.Bench: return FieldShape.Box(p.X, p.Z, 0.7f * s, 0.2f * s, p.Yaw, 0.45f * s);
                case FieldPropKind.Woodpile: return FieldShape.Box(p.X, p.Z, 1.5f * s, 0.45f * s, p.Yaw, 1.25f * s);
                case FieldPropKind.ChoppingBlock: return FieldShape.Circle(p.X, p.Z, 0.38f * s, 0.5f * s);
                case FieldPropKind.Boat: return FieldShape.Box(p.X, p.Z, 0.7f * s, 2.1f * s, p.Yaw, 0.6f * s);
                case FieldPropKind.NetRack: return FieldShape.Box(p.X, p.Z, 1.2f * s, 0.18f * s, p.Yaw, 1.7f * s);
                case FieldPropKind.Laundry: return FieldShape.Box(p.X, p.Z, 1.5f * s, 0.12f * s, p.Yaw, 1.8f * s);
                case FieldPropKind.DryingRack: return FieldShape.Box(p.X, p.Z, 1.1f * s, 0.15f * s, p.Yaw, 1.7f * s);
                case FieldPropKind.Kneeler: return FieldShape.Circle(p.X, p.Z, 0.36f * s, 1.0f * s);
                case FieldPropKind.WeaponRack: return FieldShape.Box(p.X, p.Z, 0.9f * s, 0.25f * s, p.Yaw, 1.8f * s);
                case FieldPropKind.Dummy: return FieldShape.Circle(p.X, p.Z, 0.3f * s, 1.7f * s);
                case FieldPropKind.Brazier: return FieldShape.Circle(p.X, p.Z, 0.32f * s, 1.5f * s);
                case FieldPropKind.PlaqueBoard: return FieldShape.Box(p.X, p.Z, s * 0.5f, 0.22f, p.Yaw, 2.4f);
                case FieldPropKind.Platform: return FieldShape.Box(p.X, p.Z, 2.6f * s, 1.3f * s, p.Yaw, 0.6f * s);
                case FieldPropKind.Bars: return FieldShape.Box(p.X, p.Z, s * 0.5f, 0.1f, p.Yaw, 2.4f);
                case FieldPropKind.CellWall: return FieldShape.Box(p.X, p.Z, s * 0.5f, 0.18f, p.Yaw, 2.4f);
                case FieldPropKind.Bucket: return FieldShape.Circle(p.X, p.Z, 0.25f * s, 0.45f * s);
                case FieldPropKind.Plum: return FieldShape.Circle(p.X, p.Z, 0.32f * s, 3.4f * s);
                case FieldPropKind.Pine: return FieldShape.Circle(p.X, p.Z, 0.34f * s, 5.2f * s);
                case FieldPropKind.StoneLantern: return FieldShape.Circle(p.X, p.Z, 0.32f * s, 1.7f * s);
                case FieldPropKind.Stele: return FieldShape.Box(p.X, p.Z, 0.55f * s, 0.35f * s, p.Yaw, 2.1f * s);
                case FieldPropKind.Wall: return FieldShape.Box(p.X, p.Z, s * 0.5f, 0.25f, p.Yaw, WallHeight);
                case FieldPropKind.GatePost: return FieldShape.Circle(p.X, p.Z, 0.3f, 2.6f);
                case FieldPropKind.LanternPost: return FieldShape.Circle(p.X, p.Z, 0.18f * s, 2.6f * s);
                case FieldPropKind.SignPost: return FieldShape.Circle(p.X, p.Z, 0.16f * s, 2.2f * s);
                case FieldPropKind.Bollard: return FieldShape.Circle(p.X, p.Z, 0.2f * s, 0.8f * s);
                case FieldPropKind.Tree: return FieldShape.Circle(p.X, p.Z, 0.35f * s, 4.2f * s);
                case FieldPropKind.Willow: return FieldShape.Circle(p.X, p.Z, 0.4f * s, 4.6f * s);
                case FieldPropKind.Bush: return FieldShape.Circle(p.X, p.Z, 0.55f * s, 0.8f * s);
                case FieldPropKind.Rock: return FieldShape.Circle(p.X, p.Z, 0.55f * s, 0.6f * s);
                case FieldPropKind.LowWall: return FieldShape.Box(p.X, p.Z, s * 0.5f, 0.2f, p.Yaw, 0.9f);
                case FieldPropKind.Fence: return FieldShape.Box(p.X, p.Z, s * 0.5f, 0.1f, p.Yaw, 1.0f);
                case FieldPropKind.Person: return FieldShape.Circle(p.X, p.Z, 0.34f, 1.6f * s);
                default: return FieldShape.Circle(p.X, p.Z, 0f, 0f);
            }
        }
    }

    // A way between two floors that do not touch (the valley and the jail under it): walking
    // onto one end puts the protagonist at the other, behind a fade to black.
    public sealed class FieldPortal
    {
        public readonly string Name;
        // Usable once this many of the chapter's stages are cleared.
        public readonly int OpenAfter;
        // Outside: the spot that takes one in, and where one comes out.
        public readonly Vector2 OutsideTrigger, OutsideArrival;
        // Inside: the spot that takes one out, and where one comes in.
        public readonly Vector2 InsideTrigger, InsideArrival;
        // Degrees the protagonist faces on arriving inside and outside (0 = north).
        public readonly float InsideFacing, OutsideFacing;

        public FieldPortal(string name, int openAfter, Vector2 outsideTrigger, Vector2 outsideArrival, float outsideFacing,
            Vector2 insideTrigger, Vector2 insideArrival, float insideFacing)
        {
            Name = name; OpenAfter = openAfter;
            OutsideTrigger = outsideTrigger; OutsideArrival = outsideArrival; OutsideFacing = outsideFacing;
            InsideTrigger = insideTrigger; InsideArrival = insideArrival; InsideFacing = insideFacing;
        }
    }

    // What lies around a map: a river town on a bank (1장), or a valley between cliffs (2장).
    public enum FieldSetting
    {
        RiverTown,
        Valley,
        // A path climbing north up a mountainside, the hillside rising with it between rock flanks.
        Mountain,
    }

    // Sky and fog of a map.
    public struct FieldLook
    {
        public Color SkyTop, SkyHorizon, Fog;
        public float FogStart, FogEnd;
    }

    public sealed class FieldMap
    {
        // StoryChapter.label of the chapter this map is for ("1장").
        public string ChapterLabel;
        public string PlaceName;
        public FieldZone[] Zones = Array.Empty<FieldZone>();
        public FieldGate[] Gates = Array.Empty<FieldGate>();
        public FieldTarget[] Targets = Array.Empty<FieldTarget>();
        public FieldBuilding[] Buildings = Array.Empty<FieldBuilding>();
        public FieldProp[] Props = Array.Empty<FieldProp>();
        public FieldPortal[] Portals = Array.Empty<FieldPortal>();
        public FieldSetting Setting = FieldSetting.RiverTown;
        // Valley maps: the cliff faces, as points (x, z) from south to north, west side and east side.
        public Vector2[] WestCliff = Array.Empty<Vector2>();
        public Vector2[] EastCliff = Array.Empty<Vector2>();
        // Valley maps: a room cut out of the rock (the jail), drawn as a cutaway; the rect of rock it is in.
        public Rect Cutaway;
        // Where the protagonist stands with nothing cleared.
        public Vector2 Start;
        public FieldLook Look;
        // z from which the river runs north (the builder draws water there); maps without water
        // leave it at +infinity.
        public float WaterFromZ = float.PositiveInfinity;
        // How wide the river is; a bridge lands on the far bank.
        public float RiverWidth = 38f;

        public int StageCount => Targets.Length;

        public FieldTarget TargetOf(int stage)
        {
            foreach (FieldTarget t in Targets)
            {
                if (t.Stage == stage)
                    return t;
            }
            return null;
        }

        // Everything fixed that blocks the way: buildings and props.
        public List<FieldShape> StaticShapes()
        {
            var list = new List<FieldShape>(Buildings.Length + Props.Length);
            foreach (FieldBuilding b in Buildings)
                list.Add(b.Shape);
            foreach (FieldProp p in Props)
            {
                FieldShape s = p.Shape;
                if (!s.IsEmpty)
                    list.Add(s);
            }
            return list;
        }

        // The smallest box around every zone, grown by margin.
        public Rect Bounds(float margin)
        {
            float xMin = float.MaxValue, xMax = float.MinValue, zMin = float.MaxValue, zMax = float.MinValue;
            foreach (FieldZone zone in Zones)
            {
                foreach (FieldRect r in zone.Rects)
                {
                    xMin = Mathf.Min(xMin, r.XMin); xMax = Mathf.Max(xMax, r.XMax);
                    zMin = Mathf.Min(zMin, r.ZMin); zMax = Mathf.Max(zMax, r.ZMax);
                }
            }
            return Rect.MinMaxRect(xMin - margin, zMin - margin, xMax + margin, zMax + margin);
        }
    }
}
