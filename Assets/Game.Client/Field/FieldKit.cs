using System.Collections.Generic;
using UnityEngine;

namespace Game.Client.Field
{
    // Ink-wash colours of the walkable maps: greys, ochres and blue-greys. Jade is kept for the
    // protagonist's headband and the mark of the stage to play, so those two always stand out.
    public static class FieldPalette
    {
        public static readonly Color Earth = Hex(0xA69C88);
        public static readonly Color EarthDark = Hex(0x8D8473);
        public static readonly Color Paving = Hex(0x92918B);
        public static readonly Color PavingDark = Hex(0x7C7B76);
        public static readonly Color Sand = Hex(0xB9AE96);
        public static readonly Color Planks = Hex(0x7D6A55);
        public static readonly Color Grass = Hex(0x8C917C);
        public static readonly Color GrassDark = Hex(0x7A8170);
        public static readonly Color Plaster = Hex(0xD8D3C6);
        public static readonly Color PlasterDim = Hex(0xBDB8AB);
        public static readonly Color Timber = Hex(0x4C443C);
        public static readonly Color Wood = Hex(0x80694F);
        public static readonly Color WoodPale = Hex(0xA48C6B);
        public static readonly Color Roof = Hex(0x3D4248);
        public static readonly Color RoofLight = Hex(0x565D66);
        public static readonly Color Thatch = Hex(0x9A8A66);
        public static readonly Color Stone = Hex(0x807F7A);
        public static readonly Color StoneDark = Hex(0x62625F);
        public static readonly Color Water = Hex(0x7E939D);
        public static readonly Color WaterDeep = Hex(0x61767F);
        public static readonly Color Foliage = Hex(0x66705F);
        public static readonly Color FoliageLight = Hex(0x7F8873);
        public static readonly Color Ochre = Hex(0xB4955F);
        public static readonly Color Slate = Hex(0x5E7080);
        public static readonly Color Cloth = Hex(0xCFC8B6);
        public static readonly Color Clay = Hex(0x8A6F5A);
        public static readonly Color Paper = Hex(0xE3D9BE);
        public static readonly Color Shadow = Hex(0x2E2B28);
        public static readonly Color Ink = Hex(0x262A2E);
        public static readonly Color Jade = Hex(0x0E9C84);

        public static Color Of(FieldGround ground)
        {
            switch (ground)
            {
                case FieldGround.Paving: return Paving;
                case FieldGround.Sand: return Sand;
                case FieldGround.Planks: return Planks;
                case FieldGround.Rock: return Stone;
                case FieldGround.Steps: return Paving;
                default: return Earth;
            }
        }

        // Cloth colours for stalls, clothes and washing, picked by a prop's tone.
        public static Color ClothOf(int tone)
        {
            switch (((tone % 5) + 5) % 5)
            {
                case 0: return Ochre;
                case 1: return Slate;
                case 2: return Cloth;
                case 3: return Clay;
                default: return Hex(0x767A78);
            }
        }

        public static Color Hex(int rgb)
            => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }

    // The pieces of a map, drawn into mesh builders out of boxes, cylinders and gables: floors,
    // houses (plinth, posts, plaster, tiled gable roof, door and lattice windows), the inn, the
    // bun shop, a bridge, and the props of a river town. Each piece is drawn around the origin
    // of the frame set for it, facing local +z. "overlay" takes the see-through bits (steam).
    public static class FieldKit
    {
        private static Color V(Color c, int seed, float amount = 0.07f) => FieldMeshBuilder.Vary(c, seed, amount);
        private static float H(int a, int b) => FieldMeshBuilder.Hash(a, b);
        private static Color A(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);

        // ------------------------------------------------------------------ floors

        public static void Floor(FieldMeshBuilder m, FieldRect r, int seed)
        {
            m.Frame = Matrix4x4.identity;
            Color baseColor = FieldPalette.Of(r.Ground);
            switch (r.Ground)
            {
                case FieldGround.Paving:
                    Tiles(m, r, 1.15f, 0.92f, baseColor, seed, 0.09f, true);
                    break;
                case FieldGround.Planks:
                    Tiles(m, r, r.Width, 0.42f, baseColor, seed, 0.1f, false);
                    break;
                case FieldGround.Rock:
                    Tiles(m, r, 2.6f, 2.3f, baseColor, seed, 0.07f, false);
                    Patches(m, r, seed, false);
                    break;
                case FieldGround.Steps:
                    Steps(m, r, seed);
                    break;
                default:
                    Tiles(m, r, 3.2f, 3.2f, baseColor, seed, 0.035f, false);
                    Patches(m, r, seed, r.Ground == FieldGround.Sand);
                    break;
            }
        }

        // A flight of stone steps up a sloped floor: each step a block whose top straddles the
        // slope one walks on, with kerbs up both sides.
        private static void Steps(FieldMeshBuilder m, FieldRect r, int seed)
        {
            int count = Mathf.Max(2, Mathf.RoundToInt(r.Depth / 0.34f));
            float run = r.Depth / count;
            for (int i = 0; i < count; i++)
            {
                float z0 = r.ZMin + i * run, z1 = z0 + run;
                float top = r.HeightAt((z0 + z1) * 0.5f) + 0.06f;
                float bottom = r.Y0 - 0.6f;
                m.Box(new Vector3(r.Center.x, (top + bottom) * 0.5f, (z0 + z1) * 0.5f), new Vector3(r.Width, top - bottom, run + 0.01f), V(FieldPalette.Paving, seed * 31 + i, 0.07f));
                m.Box(new Vector3(r.Center.x, top + 0.005f, z0 + 0.05f), new Vector3(r.Width - 0.1f, 0.012f, 0.08f), FieldPalette.PavingDark);
            }
            float rise = r.Y1 - r.Y0, length = Mathf.Sqrt(r.Depth * r.Depth + rise * rise);
            Quaternion tilt = Quaternion.Euler(-Mathf.Atan2(rise, r.Depth) * Mathf.Rad2Deg, 0f, 0f);
            foreach (float x in new[] { r.XMin - 0.18f, r.XMax + 0.18f })
                m.Box(new Vector3(x, (r.Y0 + r.Y1) * 0.5f + 0.12f, r.Center.y), new Vector3(0.36f, 0.5f, length), tilt, V(FieldPalette.StoneDark, seed, 0.05f));
        }

        // Mountain maps: the hillside the path climbs, from rock flank to rock flank, at the
        // height of the path at each distance north, just under the floors.
        public static void Hillside(FieldMeshBuilder m, FieldMap map)
        {
            m.Frame = Matrix4x4.identity;
            float w = FieldTuning.HillsideHalfWidth + 0.6f;
            Rect bounds = map.Bounds(0f);
            float z0 = bounds.yMin - 34f, z1 = bounds.yMax + 30f;
            var zs = new List<float>();
            for (float z = z0; z < z1; z += 1.5f)
                zs.Add(z);
            foreach (FieldZone zone in map.Zones)
            {
                foreach (FieldRect r in zone.Rects)
                {
                    zs.Add(r.ZMin);
                    zs.Add(r.ZMax);
                }
            }
            zs.Add(z1);
            zs.Sort();
            const int columns = 7;
            for (int i = 0; i + 1 < zs.Count; i++)
            {
                float za = zs[i], zb = zs[i + 1];
                if (zb - za < 0.01f)
                    continue;
                float ya = FieldRules.HillsideHeight(map, za) - 0.05f, yb = FieldRules.HillsideHeight(map, zb) - 0.05f;
                for (int c = 0; c < columns; c++)
                {
                    float xa = Mathf.Lerp(-w, w, c / (float)columns), xb = Mathf.Lerp(-w, w, (c + 1) / (float)columns);
                    Color col = V(H(91, i * 13 + c) > 0.55f ? FieldPalette.Grass : FieldPalette.EarthDark, i * 7 + c, 0.04f);
                    m.Quad(new Vector3(xa, ya, za), new Vector3(xa, yb, zb), new Vector3(xb, yb, zb), new Vector3(xb, ya, za), col);
                }
            }
        }

        // A floor laid as rows of slabs, each a touch lighter or darker; rows are staggered like brickwork.
        private static void Tiles(FieldMeshBuilder m, FieldRect r, float tileX, float tileZ, Color color, int seed, float variation, bool stagger)
        {
            int rows = Mathf.Max(1, Mathf.RoundToInt(r.Depth / tileZ));
            int columns = Mathf.Max(1, Mathf.RoundToInt(r.Width / tileX));
            for (int row = 0; row < rows; row++)
            {
                float z0 = Mathf.Lerp(r.ZMin, r.ZMax, row / (float)rows), z1 = Mathf.Lerp(r.ZMin, r.ZMax, (row + 1) / (float)rows);
                float y0 = r.HeightAt(z0), y1 = r.HeightAt(z1);
                float shift = stagger && (row & 1) == 1 ? 0.5f : 0f;
                for (int column = -1; column < columns; column++)
                {
                    float x0 = Mathf.Lerp(r.XMin, r.XMax, Mathf.Clamp01((column + shift) / columns));
                    float x1 = Mathf.Lerp(r.XMin, r.XMax, Mathf.Clamp01((column + 1 + shift) / columns));
                    if (x1 - x0 < 0.02f)
                        continue;
                    Color c = V(color, seed * 131 + row * 17 + column, variation);
                    m.Quad(new Vector3(x0, y0, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y0, z0), c);
                }
            }
        }

        // Worn patches and pebbles on earth and sand.
        private static void Patches(FieldMeshBuilder m, FieldRect r, int seed, bool sand)
        {
            if (r.IsSlope)
                return;
            int count = Mathf.RoundToInt(r.Width * r.Depth / 9f);
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Lerp(r.XMin + 0.8f, r.XMax - 0.8f, H(seed, i * 3));
                float z = Mathf.Lerp(r.ZMin + 0.8f, r.ZMax - 0.8f, H(seed, i * 3 + 1));
                float size = 0.35f + H(seed, i * 3 + 2) * 0.6f;
                Color ground = sand ? FieldPalette.Sand : FieldPalette.Earth;
                Color c = V(Color.Lerp(ground, sand ? FieldPalette.Earth : FieldPalette.EarthDark, 0.45f), seed + i, 0.04f);
                m.Disc(new Vector3(x, r.Y0 + 0.012f, z), size, 7, c);
                if (i % 2 == 0)
                    m.Blob(new Vector3(x + size * 0.9f, r.Y0 + 0.02f, z + 0.3f), new Vector3(0.09f, 0.05f, 0.07f), 5, V(FieldPalette.Stone, i), seed + i, false);
            }
        }

        // The land around the ways, the river with its bank and the far shore.
        public static void Terrain(FieldMeshBuilder m, FieldMeshBuilder overlay, FieldMap map)
        {
            m.Frame = Matrix4x4.identity;
            const float side = 110f, cell = 11f;
            float south = Mathf.Min(-60f, map.Bounds(0f).yMin - 30f);
            bool river = !float.IsPositiveInfinity(map.WaterFromZ);
            float north = river ? map.WaterFromZ - 0.5f : 150f;
            if (map.Setting == FieldSetting.Valley || map.Setting == FieldSetting.Mountain)
                Land(m, -side, side, south, north, cell, 5, FieldPalette.EarthDark, Color.Lerp(FieldPalette.EarthDark, FieldPalette.StoneDark, 0.3f));
            else
                Land(m, -side, side, south, north, cell, 5, FieldPalette.Grass, FieldPalette.GrassDark);
            if (!river)
                return;

            float w = map.WaterFromZ, far = w + map.RiverWidth;
            // The near bank dips into the water; the far one rises out of it.
            m.Quad(new Vector3(-side, -0.03f, w - 0.5f), new Vector3(-side, -0.6f, w + 0.7f), new Vector3(side, -0.6f, w + 0.7f), new Vector3(side, -0.03f, w - 0.5f), FieldPalette.EarthDark);
            m.Quad(new Vector3(-side, -0.6f, far - 0.7f), new Vector3(-side, -0.03f, far + 0.5f), new Vector3(side, -0.03f, far + 0.5f), new Vector3(side, -0.6f, far - 0.7f), FieldPalette.EarthDark);
            // Water: darker at the near bank, paler toward the far shore, in three bands.
            float[] zs = { w, w + map.RiverWidth * 0.3f, w + map.RiverWidth * 0.65f, far };
            Color[] tones = { FieldPalette.WaterDeep, FieldPalette.Water, Color.Lerp(FieldPalette.Water, FieldPalette.Cloth, 0.3f) };
            for (int i = 0; i < 3; i++)
                m.Quad(new Vector3(-side, -0.5f, zs[i]), new Vector3(-side, -0.5f, zs[i + 1]), new Vector3(side, -0.5f, zs[i + 1]), new Vector3(side, -0.5f, zs[i]), tones[i]);
            Land(m, -side, side, far + 0.5f, far + 90f, cell, 9, FieldPalette.Grass, FieldPalette.GrassDark);

            // Pale strokes on the water, like a dry brush dragged along the current.
            for (int i = 0; i < 46; i++)
            {
                float x = Mathf.Lerp(-55f, 55f, H(71, i));
                float z = Mathf.Lerp(w + 1.2f, far - 1.5f, H(72, i) * H(72, i));
                float length = 1.4f + H(73, i) * 3.4f;
                Color c = A(FieldPalette.Cloth, 0.2f + 0.25f * H(74, i));
                overlay.Quad(new Vector3(x - length, -0.49f, z), new Vector3(x - length * 0.6f, -0.49f, z + 0.07f), new Vector3(x + length, -0.49f, z + 0.03f), new Vector3(x + length * 0.5f, -0.49f, z - 0.04f), c);
            }
        }

        private static void Land(FieldMeshBuilder m, float xMin, float xMax, float zMin, float zMax, float cell, int seed, Color light, Color dark)
        {
            int columns = Mathf.CeilToInt((xMax - xMin) / cell), rows = Mathf.CeilToInt((zMax - zMin) / cell);
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    float x0 = xMin + column * cell, x1 = Mathf.Min(xMax, x0 + cell);
                    float z0 = zMin + row * cell, z1 = Mathf.Min(zMax, z0 + cell);
                    Color c = V(H(seed, row * 31 + column) > 0.6f ? dark : light, seed * 97 + row * 31 + column, 0.05f);
                    m.Quad(new Vector3(x0, -0.03f, z0), new Vector3(x0, -0.03f, z1), new Vector3(x1, -0.03f, z1), new Vector3(x1, -0.03f, z0), c);
                }
            }
        }

        // ------------------------------------------------------------------ the bridge

        // A stone ramp and a timber deck on stone piers, with railings. ramp and deck are the
        // zone's floors (their surfaces are drawn as floors); endZ is where the deck lands on
        // the far bank, waterY the river's level.
        public static void Bridge(FieldMeshBuilder m, FieldRect ramp, FieldRect deck, float endZ, float waterY)
        {
            m.Frame = Matrix4x4.identity;
            float x0 = deck.XMin - 0.35f, x1 = deck.XMax + 0.35f, top = deck.Y0;
            float cx = (x0 + x1) * 0.5f, width = x1 - x0;

            // The ramp: a stone wedge with the paved floor on top.
            Color stone = FieldPalette.Stone;
            Vector3 a0 = new Vector3(x0, ramp.Y0 - 0.03f, ramp.ZMin), a1 = new Vector3(x0, top, ramp.ZMax), a2 = new Vector3(x0, -0.6f, ramp.ZMax), a3 = new Vector3(x0, -0.6f, ramp.ZMin);
            Vector3 b0 = new Vector3(x1, ramp.Y0 - 0.03f, ramp.ZMin), b1 = new Vector3(x1, top, ramp.ZMax), b2 = new Vector3(x1, -0.6f, ramp.ZMax), b3 = new Vector3(x1, -0.6f, ramp.ZMin);
            m.Quad(a2, a1, a0, a3, V(stone, 1));
            m.Quad(b3, b0, b1, b2, V(stone, 2));
            // Kerbs up both sides of the ramp, and a strip of paving under each.
            float rise = top - ramp.Y0, run = ramp.Depth;
            Quaternion tilt = Quaternion.Euler(-Mathf.Atan2(rise, run) * Mathf.Rad2Deg, 0f, 0f);
            float slopeLength = Mathf.Sqrt(rise * rise + run * run);
            var mid = new Vector3(0f, (ramp.Y0 + top) * 0.5f, (ramp.ZMin + ramp.ZMax) * 0.5f);
            foreach (float x in new[] { x0 + 0.17f, x1 - 0.17f })
            {
                m.Box(mid + new Vector3(x, 0.02f, 0f), new Vector3(0.36f, 0.1f, slopeLength), tilt, FieldPalette.PavingDark);
                m.Box(mid + new Vector3(x, 0.26f, 0f), new Vector3(0.24f, 0.42f, slopeLength), tilt, V(stone, 3));
            }

            // The deck: side beams, a soffit, planks beyond the walked part, piers in the water.
            float length = endZ - deck.ZMin;
            float zMid = (deck.ZMin + endZ) * 0.5f;
            m.Box(new Vector3(cx, top - 0.2f, zMid), new Vector3(width, 0.3f, length), FieldPalette.Timber);
            foreach (float x in new[] { x0 + 0.17f, x1 - 0.17f })
                m.Box(new Vector3(x, top + 0.03f, zMid), new Vector3(0.36f, 0.12f, length), V(FieldPalette.Wood, 4, 0.04f));
            int far = Mathf.CeilToInt((endZ - deck.ZMax) / 0.9f);
            for (int i = 0; i < far; i++)
            {
                float z = deck.ZMax + 0.45f + i * 0.9f;
                m.Box(new Vector3(cx, top - 0.02f, z), new Vector3(deck.Width, 0.05f, 0.86f), V(FieldPalette.Planks, 200 + i, 0.1f));
            }
            for (float z = deck.ZMin + 2.6f; z < endZ - 2f; z += 7.2f)
            {
                m.Box(new Vector3(cx, (top - 0.35f + waterY - 0.6f) * 0.5f, z), new Vector3(width + 0.5f, top - 0.35f - (waterY - 0.6f), 1.3f), V(stone, (int)z, 0.05f));
                m.Box(new Vector3(cx, top - 0.5f, z), new Vector3(width + 0.9f, 0.3f, 1.7f), FieldPalette.StoneDark);
            }

            // Railings: posts with a cap, two rails between them.
            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                float x = sideIndex == 0 ? x0 + 0.17f : x1 - 0.17f;
                for (float z = deck.ZMin + 0.2f; z < endZ; z += 1.8f)
                {
                    m.Box(new Vector3(x, top + 0.58f, z), new Vector3(0.16f, 1.1f, 0.16f), FieldPalette.Timber);
                    m.Box(new Vector3(x, top + 1.16f, z), new Vector3(0.24f, 0.08f, 0.24f), FieldPalette.Wood);
                }
                m.Box(new Vector3(x, top + 1.0f, zMid), new Vector3(0.1f, 0.1f, length), FieldPalette.Wood);
                m.Box(new Vector3(x, top + 0.55f, zMid), new Vector3(0.07f, 0.07f, length), FieldPalette.Wood);
            }
        }

        // ------------------------------------------------------------------ buildings

        public static void Building(FieldMeshBuilder m, FieldMeshBuilder overlay, FieldBuilding b, float ground)
        {
            bool alongX = FieldOcclusion.RidgeAlongX(b);
            float w = alongX ? b.W : b.D, d = alongX ? b.D : b.W;
            float yaw = b.Door == FieldSide.South ? 180f : b.Door == FieldSide.North ? 0f : b.Door == FieldSide.East ? 90f : 270f;
            m.Place(b.X, ground, b.Z, yaw);
            overlay.Place(b.X, ground, b.Z, yaw);
            switch (b.Kind)
            {
                case FieldBuildingKind.Inn: Inn(m, w, d, b); break;
                case FieldBuildingKind.BunShop: BunShop(m, overlay, w, d, b); break;
                case FieldBuildingKind.Shed: Shed(m, w, d, b); break;
                case FieldBuildingKind.Barracks: Barracks(m, w, d, b); break;
                case FieldBuildingKind.Hall: Hall(m, overlay, w, d, b); break;
                case FieldBuildingKind.MountainGate: MountainGate(m, w, d, b); break;
                default: House(m, w, d, b); break;
            }
        }

        private static void House(FieldMeshBuilder m, float w, float d, FieldBuilding b)
        {
            int seed = b.Seed;
            float wall = b.WallHeight;
            Plinth(m, w, d);
            m.Box(new Vector3(0f, 0.3f + (wall - 0.3f) * 0.5f, 0f), new Vector3(w, wall - 0.3f, d), V(FieldPalette.Plaster, seed, 0.04f));
            TimberFrame(m, w, d, 0.3f, wall, 3);

            // The door in one bay of the front, lattice windows in the others and on the sides.
            float bay = w / 3f;
            int doorBay = seed % 3;
            for (int i = 0; i < 3; i++)
            {
                float x = -w * 0.5f + bay * (i + 0.5f);
                if (i == doorBay)
                    Door(m, new Vector3(x, 0.3f, d * 0.5f), 0f, 0.95f, 1.85f, seed);
                else
                    Window(m, new Vector3(x, 0.3f + (wall - 0.3f) * 0.58f, d * 0.5f), 0f, bay * 0.55f, 0.75f);
            }
            Window(m, new Vector3(w * 0.5f, 0.3f + (wall - 0.3f) * 0.58f, d * 0.12f), 90f, 0.9f, 0.7f);
            Window(m, new Vector3(-w * 0.5f, 0.3f + (wall - 0.3f) * 0.58f, -d * 0.12f), 270f, 0.9f, 0.7f);
            m.Box(new Vector3(-w * 0.5f + bay * (doorBay + 0.5f), 0.1f, d * 0.5f + 0.38f), new Vector3(1.4f, 0.2f, 0.55f), V(FieldPalette.Stone, seed));

            // Some houses shade their door with a small lean-to.
            if (seed % 2 == 0)
            {
                float x = -w * 0.5f + bay * (doorBay + 0.5f);
                m.Box(new Vector3(x, 2.25f, d * 0.5f + 0.5f), new Vector3(1.9f, 0.07f, 1.15f), Quaternion.Euler(16f, 0f, 0f), FieldPalette.RoofLight);
                m.Box(new Vector3(x - 0.85f, 1.05f, d * 0.5f + 0.98f), new Vector3(0.1f, 2.1f, 0.1f), FieldPalette.Timber);
                m.Box(new Vector3(x + 0.85f, 1.05f, d * 0.5f + 0.98f), new Vector3(0.1f, 2.1f, 0.1f), FieldPalette.Timber);
            }
            TiledRoof(m, w, d, wall, b.RoofHeight, seed);
        }

        // 객점: two storeys, a skirt roof over a porch, a wide doorway with a half curtain,
        // hanging lanterns, a signboard and a tall cloth banner.
        private static void Inn(FieldMeshBuilder m, float w, float d, FieldBuilding b)
        {
            int seed = b.Seed;
            float wall = b.WallHeight, floor = 2.35f, front = d * 0.5f;
            Plinth(m, w, d);
            m.Box(new Vector3(0f, 0.3f + (wall - 0.3f) * 0.5f, 0f), new Vector3(w, wall - 0.3f, d), V(FieldPalette.Plaster, seed, 0.03f));
            TimberFrame(m, w, d, 0.3f, wall, 4);
            // The band between the storeys.
            m.Box(new Vector3(0f, floor + 0.08f, 0f), new Vector3(w + 0.1f, 0.2f, d + 0.1f), FieldPalette.Timber);

            // The doorway: dark inside, a half curtain, the signboard over it.
            m.Box(new Vector3(0f, 0.3f + 0.98f, front + 0.03f), new Vector3(1.9f, 1.96f, 0.08f), FieldPalette.Shadow);
            m.Box(new Vector3(-1.02f, 1.3f, front + 0.07f), new Vector3(0.14f, 2f, 0.14f), FieldPalette.Timber);
            m.Box(new Vector3(1.02f, 1.3f, front + 0.07f), new Vector3(0.14f, 2f, 0.14f), FieldPalette.Timber);
            for (int i = 0; i < 3; i++)
                m.Box(new Vector3(-0.6f + i * 0.6f, 1.92f, front + 0.1f), new Vector3(0.56f, 0.7f, 0.03f), V(FieldPalette.Slate, seed + i, 0.05f));
            m.Box(new Vector3(0f, 0.1f, front + 0.5f), new Vector3(2.6f, 0.2f, 0.8f), FieldPalette.Stone);
            Window(m, new Vector3(-w * 0.5f + 0.95f, 1.45f, front), 0f, 1.0f, 0.8f);
            Window(m, new Vector3(w * 0.5f - 0.95f, 1.45f, front), 0f, 1.0f, 0.8f);

            // The skirt roof over the porch and its posts.
            float reach = 1.25f, drop = 0.42f;
            Quaternion pitch = Quaternion.Euler(Mathf.Atan2(drop, reach) * Mathf.Rad2Deg, 0f, 0f);
            var skirt = new Vector3(0f, floor + 0.32f - drop * 0.5f, front + reach * 0.5f);
            m.Box(skirt, new Vector3(w + 0.8f, 0.1f, Mathf.Sqrt(reach * reach + drop * drop)), pitch, FieldPalette.Roof);
            for (float x = -w * 0.5f - 0.2f; x <= w * 0.5f + 0.21f; x += 0.62f)
                m.Box(skirt + new Vector3(x, 0.07f, 0f), new Vector3(0.12f, 0.07f, 1.3f), pitch, FieldPalette.RoofLight);
            foreach (float x in new[] { -w * 0.5f - 0.15f, -1.5f, 1.5f, w * 0.5f + 0.15f })
                m.Box(new Vector3(x, (floor - 0.1f) * 0.5f, front + reach - 0.12f), new Vector3(0.16f, floor - 0.1f, 0.16f), FieldPalette.Timber);
            Sign(m, new Vector3(0f, floor - 0.28f, front + reach - 0.1f), 1.5f, 0.42f, 2);
            foreach (float x in new[] { -1.5f, 1.5f })
                Lantern(m, new Vector3(x, 1.75f, front + reach + 0.12f));

            // Upstairs: a row of lattice windows over a balcony rail.
            for (int i = 0; i < 4; i++)
                Window(m, new Vector3(-w * 0.5f + (i + 0.5f) * w / 4f, floor + 1.12f, front), 0f, w / 4f * 0.6f, 0.85f);
            m.Box(new Vector3(0f, floor + 0.52f, front + 0.12f), new Vector3(w - 0.1f, 0.07f, 0.07f), FieldPalette.Wood);
            for (float x = -w * 0.5f + 0.2f; x < w * 0.5f; x += 0.4f)
                m.Box(new Vector3(x, floor + 0.36f, front + 0.12f), new Vector3(0.05f, 0.32f, 0.05f), FieldPalette.Wood);
            foreach (float side in new[] { 1f, -1f })
            {
                Window(m, new Vector3(side * w * 0.5f, 1.45f, 0.6f), side * 90f, 1f, 0.8f);
                Window(m, new Vector3(side * w * 0.5f, floor + 1.12f, -0.4f), side * 90f, 1.1f, 0.85f);
            }

            // The banner by the corner: a tall pole and a long cloth with three ink marks.
            float px = -w * 0.5f - 0.75f, pz = front + 1.5f;
            m.Cylinder(new Vector3(px, 0f, pz), 0.07f, 5.4f, 6, FieldPalette.Timber, 0.05f);
            m.Box(new Vector3(px + 0.35f, 5.1f, pz), new Vector3(0.8f, 0.06f, 0.06f), FieldPalette.Timber);
            m.Box(new Vector3(px + 0.42f, 3.85f, pz), new Vector3(0.6f, 2.4f, 0.03f), FieldPalette.Cloth);
            for (int i = 0; i < 3; i++)
                m.Box(new Vector3(px + 0.42f, 4.65f - i * 0.72f, pz + 0.02f), new Vector3(0.34f, 0.42f, 0.02f), FieldPalette.Ink);

            TiledRoof(m, w, d, wall, b.RoofHeight, seed);
        }

        // 왕가포자: low, its front open over a counter stacked with steamers under a striped
        // awning, a four-mark signboard on the eaves.
        private static void BunShop(FieldMeshBuilder m, FieldMeshBuilder overlay, float w, float d, FieldBuilding b)
        {
            int seed = b.Seed;
            float wall = b.WallHeight, front = d * 0.5f;
            Plinth(m, w, d);
            // Back and side walls; the front is only posts and a counter.
            m.Box(new Vector3(0f, 0.3f + (wall - 0.3f) * 0.5f, -front + 0.12f), new Vector3(w, wall - 0.3f, 0.24f), FieldPalette.Plaster);
            foreach (float side in new[] { 1f, -1f })
                m.Box(new Vector3(side * (w * 0.5f - 0.12f), 0.3f + (wall - 0.3f) * 0.5f, 0f), new Vector3(0.24f, wall - 0.3f, d), V(FieldPalette.Plaster, seed, 0.03f));
            // The shaded inside, shelves against its back.
            m.Box(new Vector3(0f, 0.3f + (wall - 0.5f) * 0.5f, -0.35f), new Vector3(w - 0.5f, wall - 0.5f, d - 1.1f), FieldPalette.Shadow);
            m.Box(new Vector3(0f, 1.25f, front - 0.9f), new Vector3(w - 1f, 0.06f, 0.35f), FieldPalette.Wood);
            for (int i = 0; i < 6; i++)
                m.Cylinder(new Vector3(-w * 0.5f + 0.9f + i * (w - 1.8f) / 5f, 1.28f, front - 0.9f), 0.13f, 0.22f, 7, V(FieldPalette.Clay, i, 0.1f), 0.09f);
            TimberFrame(m, w, d, 0.3f, wall, 3);

            // The counter, the steamers on it, a plate of buns.
            m.Box(new Vector3(0f, 0.3f + 0.42f, front - 0.2f), new Vector3(w - 0.5f, 0.84f, 0.42f), V(FieldPalette.Wood, seed));
            m.Box(new Vector3(0f, 1.17f, front - 0.15f), new Vector3(w - 0.3f, 0.07f, 0.62f), FieldPalette.WoodPale);
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3(-w * 0.5f + 0.95f + i * 1.05f, 1.2f, front - 0.15f);
                SteamerStack(m, at, 0.27f, 2 + (i + seed) % 2);
                Steam(overlay, at + Vector3.up * 0.75f, 3 + i);
            }
            m.Cylinder(new Vector3(w * 0.5f - 0.95f, 1.2f, front - 0.13f), 0.3f, 0.03f, 10, FieldPalette.Clay);
            for (int i = 0; i < 5; i++)
                m.Blob(new Vector3(w * 0.5f - 0.95f + Mathf.Cos(i * 1.26f) * 0.16f, 1.29f, front - 0.13f + Mathf.Sin(i * 1.26f) * 0.16f), new Vector3(0.09f, 0.07f, 0.09f), 6, FieldPalette.Paper, i);

            // The awning: striped cloth sloping out over the street on two poles.
            float reach = 1.25f, drop = 0.34f, top = wall - 0.08f;
            Quaternion pitch = Quaternion.Euler(Mathf.Atan2(drop, reach) * Mathf.Rad2Deg, 0f, 0f);
            int strips = 7;
            float stripWidth = (w + 0.3f) / strips;
            for (int i = 0; i < strips; i++)
                m.Box(new Vector3(-(w + 0.3f) * 0.5f + stripWidth * (i + 0.5f), top - drop * 0.5f, front + reach * 0.5f), new Vector3(stripWidth, 0.04f, Mathf.Sqrt(reach * reach + drop * drop)), pitch, i % 2 == 0 ? FieldPalette.Ochre : FieldPalette.Cloth);
            foreach (float side in new[] { 1f, -1f })
                m.Cylinder(new Vector3(side * (w * 0.5f + 0.05f), 0f, front + reach - 0.06f), 0.05f, top - drop, 6, FieldPalette.Timber);
            Sign(m, new Vector3(0f, wall + 0.42f, front + 0.2f), 2.3f, 0.52f, 4);

            TiledRoof(m, w, d, wall, b.RoofHeight, seed);
        }

        // 야곡's barracks: long and low, dark plank walls between posts, a row of doors and small
        // barred windows, a plain tiled roof.
        private static void Barracks(FieldMeshBuilder m, float w, float d, FieldBuilding b)
        {
            int seed = b.Seed;
            float wall = b.WallHeight, front = d * 0.5f;
            Plinth(m, w, d);
            m.Box(new Vector3(0f, 0.3f + (wall - 0.3f) * 0.5f, 0f), new Vector3(w, wall - 0.3f, d), V(FieldPalette.Timber, seed, 0.04f));
            // Vertical planks on the front.
            for (float x = -w * 0.5f + 0.18f; x < w * 0.5f; x += 0.36f)
                m.Box(new Vector3(x, 0.3f + (wall - 0.3f) * 0.5f, front + 0.02f), new Vector3(0.3f, wall - 0.36f, 0.03f), V(FieldPalette.Wood, seed + (int)(x * 10f), 0.08f));
            TimberFrame(m, w, d, 0.3f, wall, 6);
            int doors = 3;
            for (int i = 0; i < doors; i++)
            {
                float x = -w * 0.5f + w * (i + 0.5f) / doors;
                Door(m, new Vector3(x, 0.3f, front + 0.03f), 0f, 0.9f, 1.75f, seed + i);
                // A barred slit window either side of each door.
                foreach (float dx in new[] { -1.05f, 1.05f })
                {
                    var c = new Vector3(x + dx, 1.55f, front + 0.04f);
                    m.Box(c, new Vector3(0.62f, 0.34f, 0.04f), FieldPalette.Shadow);
                    for (int k = 0; k < 4; k++)
                        m.Box(c + new Vector3(-0.22f + k * 0.147f, 0f, 0.03f), new Vector3(0.04f, 0.36f, 0.03f), FieldPalette.Timber);
                }
            }
            // A plank walk along the doors.
            m.Box(new Vector3(0f, 0.34f, front + 0.4f), new Vector3(w - 0.2f, 0.08f, 0.7f), FieldPalette.Planks);
            TiledRoof(m, w, d, wall, b.RoofHeight, seed);
        }

        // The instructor's hall: a stone base with steps, dark columns before plaster walls, a
        // double door, lattice windows, a signboard and a tall tiled roof.
        private static void Hall(FieldMeshBuilder m, FieldMeshBuilder overlay, float w, float d, FieldBuilding b)
        {
            int seed = b.Seed;
            float baseH = 0.8f, wall = b.WallHeight, front = d * 0.5f;
            m.Box(new Vector3(0f, baseH * 0.5f, 0f), new Vector3(w + 1.2f, baseH, d + 1.2f), FieldPalette.StoneDark);
            m.Box(new Vector3(0f, baseH + 0.04f, 0f), new Vector3(w + 1.3f, 0.08f, d + 1.3f), FieldPalette.Stone);
            for (int i = 0; i < 3; i++)
                m.Box(new Vector3(0f, baseH * (i + 0.5f) / 3f, front + 0.6f + 0.35f * (3 - i)), new Vector3(3.2f, baseH * (i + 1) / 3f, 0.35f), V(FieldPalette.Stone, i, 0.04f));
            float y0 = baseH, h = wall - baseH;
            m.Box(new Vector3(0f, y0 + h * 0.5f, -0.3f), new Vector3(w - 0.6f, h, d - 0.8f), V(FieldPalette.Plaster, seed, 0.03f));
            for (int i = 0; i <= 5; i++)
            {
                float x = -w * 0.5f + 0.3f + (w - 0.6f) * i / 5f;
                m.Cylinder(new Vector3(x, y0, front - 0.2f), 0.16f, h, 8, FieldPalette.Shadow);
            }
            m.Box(new Vector3(0f, wall - 0.12f, front - 0.2f), new Vector3(w, 0.24f, 0.24f), FieldPalette.Timber);
            Door(m, new Vector3(-0.55f, y0, d * 0.5f - 0.68f), 0f, 1.0f, 2.0f, seed);
            Door(m, new Vector3(0.55f, y0, d * 0.5f - 0.68f), 0f, 1.0f, 2.0f, seed + 1);
            foreach (float x in new[] { -3.2f, 3.2f })
                Window(m, new Vector3(x, y0 + h * 0.55f, d * 0.5f - 0.68f), 0f, 1.3f, 1.0f);
            Sign(m, new Vector3(0f, wall + 0.25f, front + 0.05f), 2.2f, 0.55f, 3);
            foreach (float x in new[] { -1.6f, 1.6f })
                Lantern(m, new Vector3(x, wall - 0.65f, front + 0.05f));
            TiledRoof(m, w, d, wall, b.RoofHeight, seed);
        }

        // 화산's mountain gate: two thick posts on stone bases, tie beams, a signboard and a
        // tiled roof, open between the posts.
        private static void MountainGate(FieldMeshBuilder m, float w, float d, FieldBuilding b)
        {
            float post = b.WallHeight, half = w * 0.5f - 0.6f;
            foreach (float x in new[] { -half, half })
            {
                m.Box(new Vector3(x, 0.3f, 0f), new Vector3(0.9f, 0.6f, 0.9f), FieldPalette.StoneDark);
                m.Cylinder(new Vector3(x, 0.6f, 0f), 0.3f, post - 0.6f, 10, FieldPalette.Timber, 0.28f);
                // Braces against the wind, front and back.
                m.Rod(new Vector3(x, 0.1f, 0.9f), new Vector3(x, 1.9f, 0.2f), 0.09f, 6, FieldPalette.Timber, FieldPalette.Wood);
                m.Rod(new Vector3(x, 0.1f, -0.9f), new Vector3(x, 1.9f, -0.2f), 0.09f, 6, FieldPalette.Timber, FieldPalette.Wood);
            }
            m.Box(new Vector3(0f, post - 0.2f, 0f), new Vector3(w - 0.6f, 0.3f, 0.36f), FieldPalette.Timber);
            m.Box(new Vector3(0f, post - 0.9f, 0f), new Vector3(w - 1.2f, 0.2f, 0.26f), FieldPalette.Timber);
            Sign(m, new Vector3(0f, post - 0.55f, 0.2f), 1.8f, 0.42f, 4);
            m.Box(new Vector3(0f, post + 0.15f, 0f), new Vector3(w, 0.4f, d * 0.7f), FieldPalette.Wood);
            TiledRoof(m, w, d, post + 0.35f, b.RoofHeight, b.Seed);
        }

        // A plank shed under thatch.
        private static void Shed(FieldMeshBuilder m, float w, float d, FieldBuilding b)
        {
            int seed = b.Seed;
            float wall = b.WallHeight, front = d * 0.5f;
            m.Box(new Vector3(0f, wall * 0.5f, 0f), new Vector3(w, wall, d), V(FieldPalette.Wood, seed, 0.05f));
            for (float x = -w * 0.5f + 0.25f; x < w * 0.5f; x += 0.5f)
                m.Box(new Vector3(x, wall * 0.5f, front + 0.02f), new Vector3(0.07f, wall, 0.04f), FieldPalette.Timber);
            foreach (float side in new[] { 1f, -1f })
            {
                for (float z = -front + 0.25f; z < front; z += 0.5f)
                    m.Box(new Vector3(side * (w * 0.5f + 0.02f), wall * 0.5f, z), new Vector3(0.04f, wall, 0.07f), FieldPalette.Timber);
            }
            m.Box(new Vector3(-w * 0.15f, 0.9f, front + 0.04f), new Vector3(1.1f, 1.8f, 0.06f), FieldPalette.Shadow);
            m.Box(new Vector3(-w * 0.15f + 0.85f, 0.9f, front + 0.12f), new Vector3(0.9f, 1.8f, 0.06f), Quaternion.Euler(0f, 25f, 0f), FieldPalette.WoodPale);

            float e = FieldOcclusion.Eaves;
            m.Gable(new Vector3(0f, wall, 0f), w + e * 2f, d + e * 2f, b.RoofHeight, V(FieldPalette.Thatch, seed, 0.05f), FieldPalette.Wood);
            m.Rod(new Vector3(-w * 0.5f - e - 0.1f, wall + b.RoofHeight + 0.04f, 0f), new Vector3(w * 0.5f + e + 0.1f, wall + b.RoofHeight + 0.04f, 0f), 0.09f, 6, FieldPalette.Timber, FieldPalette.WoodPale);
            // Thatch held down by poles laid along the slopes.
            float half = front + e, slope = Mathf.Sqrt(half * half + b.RoofHeight * b.RoofHeight), angle = Mathf.Atan2(b.RoofHeight, half) * Mathf.Rad2Deg;
            for (float x = -w * 0.5f; x <= w * 0.5f + 0.01f; x += w / 3f)
            {
                m.Box(new Vector3(x, wall + b.RoofHeight * 0.5f + 0.05f, -half * 0.5f), new Vector3(0.07f, 0.06f, slope), Quaternion.Euler(-angle, 0f, 0f), FieldPalette.Wood);
                m.Box(new Vector3(x, wall + b.RoofHeight * 0.5f + 0.05f, half * 0.5f), new Vector3(0.07f, 0.06f, slope), Quaternion.Euler(angle, 0f, 0f), FieldPalette.Wood);
            }
        }

        private static void Plinth(FieldMeshBuilder m, float w, float d)
            => m.Box(new Vector3(0f, 0.15f, 0f), new Vector3(w + 0.26f, 0.3f, d + 0.26f), FieldPalette.StoneDark);

        // Posts at the corners and between the front's bays, a beam under the eaves.
        private static void TimberFrame(FieldMeshBuilder m, float w, float d, float y0, float y1, int bays)
        {
            float h = y1 - y0, hx = w * 0.5f, hz = d * 0.5f;
            Color c = FieldPalette.Timber;
            foreach (float x in new[] { -hx, hx })
            {
                foreach (float z in new[] { -hz, hz })
                    m.Box(new Vector3(x, y0 + h * 0.5f, z), new Vector3(0.2f, h, 0.2f), c);
            }
            for (int i = 1; i < bays; i++)
                m.Box(new Vector3(-hx + w * i / bays, y0 + h * 0.5f, hz + 0.02f), new Vector3(0.16f, h, 0.1f), c);
            m.Box(new Vector3(0f, y1 - 0.09f, hz + 0.02f), new Vector3(w + 0.1f, 0.18f, 0.12f), c);
            m.Box(new Vector3(0f, y1 - 0.09f, -hz - 0.02f), new Vector3(w + 0.1f, 0.18f, 0.12f), c);
            m.Box(new Vector3(hx + 0.02f, y1 - 0.09f, 0f), new Vector3(0.12f, 0.18f, d + 0.1f), c);
            m.Box(new Vector3(-hx - 0.02f, y1 - 0.09f, 0f), new Vector3(0.12f, 0.18f, d + 0.1f), c);
            m.Box(new Vector3(0f, y0 + 0.07f, hz + 0.02f), new Vector3(w, 0.14f, 0.1f), c);
        }

        // A plank door in its frame, on a wall at "at" (its sill) facing the wall's yaw.
        private static void Door(FieldMeshBuilder m, Vector3 at, float yaw, float width, float height, int seed)
        {
            Matrix4x4 outer = m.Enter(at, Quaternion.Euler(0f, yaw, 0f));
            m.Box(new Vector3(0f, height * 0.5f, 0.03f), new Vector3(width + 0.22f, height + 0.12f, 0.08f), FieldPalette.Timber);
            m.Box(new Vector3(0f, height * 0.5f - 0.03f, 0.06f), new Vector3(width, height - 0.06f, 0.05f), V(FieldPalette.Wood, seed, 0.06f));
            m.Box(new Vector3(0f, height * 0.5f, 0.09f), new Vector3(0.04f, height - 0.1f, 0.02f), FieldPalette.Timber);
            m.Box(new Vector3(0f, height * 0.62f, 0.09f), new Vector3(width - 0.1f, 0.05f, 0.02f), FieldPalette.Timber);
            m.Frame = outer;
        }

        // A lattice window: paper behind a grid of thin bars. "at" is its centre on the wall.
        private static void Window(FieldMeshBuilder m, Vector3 at, float yaw, float width, float height)
        {
            Matrix4x4 outer = m.Enter(at, Quaternion.Euler(0f, yaw, 0f));
            m.Box(new Vector3(0f, 0f, 0.03f), new Vector3(width + 0.14f, height + 0.14f, 0.08f), FieldPalette.Timber);
            m.Box(new Vector3(0f, 0f, 0.055f), new Vector3(width, height, 0.05f), FieldPalette.Paper);
            m.Box(new Vector3(-width / 6f, 0f, 0.085f), new Vector3(0.035f, height, 0.02f), FieldPalette.Timber);
            m.Box(new Vector3(width / 6f, 0f, 0.085f), new Vector3(0.035f, height, 0.02f), FieldPalette.Timber);
            m.Box(new Vector3(0f, height * 0.18f, 0.085f), new Vector3(width, 0.035f, 0.02f), FieldPalette.Timber);
            m.Box(new Vector3(0f, -height * 0.18f, 0.085f), new Vector3(width, 0.035f, 0.02f), FieldPalette.Timber);
            m.Frame = outer;
        }

        // A dark signboard with pale marks for its characters.
        private static void Sign(FieldMeshBuilder m, Vector3 center, float width, float height, int marks)
        {
            m.Box(center, new Vector3(width, height, 0.07f), FieldPalette.Shadow);
            m.Box(center + new Vector3(0f, 0f, 0.01f), new Vector3(width + 0.1f, height + 0.1f, 0.04f), FieldPalette.Timber);
            float step = width / (marks + 0.6f);
            for (int i = 0; i < marks; i++)
                m.Box(center + new Vector3(-(marks - 1) * step * 0.5f + i * step, 0f, 0.045f), new Vector3(step * 0.62f, height * 0.6f, 0.02f), FieldPalette.Paper);
        }

        // A paper lantern hanging from a short cord.
        private static void Lantern(FieldMeshBuilder m, Vector3 center)
        {
            m.Box(center + Vector3.up * 0.42f, new Vector3(0.02f, 0.4f, 0.02f), FieldPalette.Timber);
            m.Cylinder(center - Vector3.up * 0.2f, 0.16f, 0.4f, 8, FieldPalette.Paper, 0.16f);
            m.Cylinder(center + Vector3.up * 0.2f, 0.12f, 0.06f, 8, FieldPalette.Timber);
            m.Cylinder(center - Vector3.up * 0.26f, 0.12f, 0.06f, 8, FieldPalette.Timber);
        }

        // A gabled roof of dark tiles: ribs down both slopes, a ridge with raised ends, barge
        // boards on the gables, a fascia under the eaves.
        private static void TiledRoof(FieldMeshBuilder m, float w, float d, float y, float height, int seed)
        {
            float e = FieldOcclusion.Eaves;
            float span = w + e * 2f, half = d * 0.5f + e;
            float slope = Mathf.Sqrt(half * half + height * height), angle = Mathf.Atan2(height, half) * Mathf.Rad2Deg;
            m.Gable(new Vector3(0f, y, 0f), span, half * 2f, height, V(FieldPalette.Roof, seed, 0.05f), FieldPalette.PlasterDim);

            Quaternion south = Quaternion.Euler(-angle, 0f, 0f), north = Quaternion.Euler(angle, 0f, 0f);
            int ribs = Mathf.Max(3, Mathf.RoundToInt(span / 0.62f));
            for (int i = 0; i <= ribs; i++)
            {
                float x = Mathf.Lerp(-span * 0.5f + 0.08f, span * 0.5f - 0.08f, i / (float)ribs);
                bool edge = i == 0 || i == ribs;
                var size = new Vector3(edge ? 0.14f : 0.1f, edge ? 0.2f : 0.08f, slope + 0.06f);
                Color c = edge ? FieldPalette.Timber : FieldPalette.RoofLight;
                m.Box(new Vector3(x, y + height * 0.5f + 0.03f, -half * 0.5f), size, south, c);
                m.Box(new Vector3(x, y + height * 0.5f + 0.03f, half * 0.5f), size, north, c);
            }
            m.Box(new Vector3(0f, y + height + 0.06f, 0f), new Vector3(span + 0.12f, 0.18f, 0.26f), FieldPalette.RoofLight);
            foreach (float x in new[] { -span * 0.5f, span * 0.5f })
                m.Box(new Vector3(x, y + height + 0.17f, 0f), new Vector3(0.22f, 0.26f, 0.3f), FieldPalette.Roof);
            m.Box(new Vector3(0f, y - 0.02f, -half), new Vector3(span, 0.1f, 0.08f), FieldPalette.Timber);
            m.Box(new Vector3(0f, y - 0.02f, half), new Vector3(span, 0.1f, 0.08f), FieldPalette.Timber);
        }

        // ------------------------------------------------------------------ gates

        // The fence across a way that is still shut: built around the origin along x.
        public static void Gate(FieldMeshBuilder m, float length)
        {
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 1.25f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float x = Mathf.Lerp(-length * 0.5f + 0.1f, length * 0.5f - 0.1f, i / (float)(posts - 1));
                m.Cylinder(new Vector3(x, 0f, 0f), 0.08f, 1.25f, 6, FieldPalette.Timber, 0.06f);
                // Crossed stakes between the posts.
                if (i + 1 < posts)
                {
                    float next = Mathf.Lerp(-length * 0.5f + 0.1f, length * 0.5f - 0.1f, (i + 1) / (float)(posts - 1));
                    m.Rod(new Vector3(x, 0.25f, 0.04f), new Vector3(next, 1.05f, 0.04f), 0.035f, 5, FieldPalette.Wood, FieldPalette.WoodPale);
                    m.Rod(new Vector3(x, 1.05f, -0.04f), new Vector3(next, 0.25f, -0.04f), 0.035f, 5, FieldPalette.Wood, FieldPalette.WoodPale);
                }
            }
            m.Rod(new Vector3(-length * 0.5f, 1.02f, 0f), new Vector3(length * 0.5f, 1.02f, 0f), 0.045f, 5, FieldPalette.Wood, FieldPalette.WoodPale);
            // Strips of cloth tied to the rail: the way is shut.
            for (int i = 0; i < posts - 1; i++)
            {
                float x = Mathf.Lerp(-length * 0.5f, length * 0.5f, (i + 0.5f) / (posts - 1));
                m.Box(new Vector3(x, 0.82f, 0f), new Vector3(0.1f, 0.36f, 0.02f), i % 2 == 0 ? FieldPalette.Cloth : FieldPalette.Ochre);
            }
        }

        // ------------------------------------------------------------------ props

        public static void Prop(FieldMeshBuilder m, FieldMeshBuilder overlay, FieldProp p, float ground)
        {
            m.Place(p.X, ground, p.Z, p.Yaw, IsSized(p.Kind) ? 1f : p.Size);
            overlay.Place(p.X, ground, p.Z, p.Yaw);
            int seed = Mathf.RoundToInt(p.X * 37f + p.Z * 91f) + p.Tone * 7;
            switch (p.Kind)
            {
                case FieldPropKind.Crate: Crate(m, Vector3.zero, 0.8f, seed); break;
                case FieldPropKind.CrateStack:
                    Crate(m, new Vector3(-0.4f, 0f, 0f), 0.78f, seed);
                    Crate(m, new Vector3(0.42f, 0f, 0.03f), 0.74f, seed + 1);
                    m.Frame *= Matrix4x4.Rotate(Quaternion.Euler(0f, 14f, 0f));
                    Crate(m, new Vector3(-0.05f, 0.78f, 0f), 0.7f, seed + 2);
                    break;
                case FieldPropKind.Barrel: Barrel(m, seed); break;
                case FieldPropKind.Jar: Jar(m, seed); break;
                case FieldPropKind.Basket: Basket(m, seed, p.Tone); break;
                case FieldPropKind.Sacks: Sacks(m, seed); break;
                case FieldPropKind.Well: Well(m); break;
                case FieldPropKind.Cart: Cart(m, seed); break;
                case FieldPropKind.Stall: Stall(m, seed, p.Tone); break;
                case FieldPropKind.Steamer:
                    m.Cylinder(Vector3.zero, 0.46f, 0.55f, 10, V(FieldPalette.Stone, seed));
                    m.Box(new Vector3(0f, 0.2f, 0.44f), new Vector3(0.3f, 0.26f, 0.08f), FieldPalette.Shadow);
                    SteamerStack(m, new Vector3(0f, 0.55f, 0f), 0.42f, 4);
                    Steam(overlay, new Vector3(0f, 1.55f, 0f), seed);
                    break;
                case FieldPropKind.Table: Table(m, seed); break;
                case FieldPropKind.Bench:
                    m.Box(new Vector3(0f, 0.42f, 0f), new Vector3(1.4f, 0.06f, 0.36f), V(FieldPalette.Wood, seed));
                    m.Box(new Vector3(-0.55f, 0.2f, 0f), new Vector3(0.08f, 0.4f, 0.32f), FieldPalette.Timber);
                    m.Box(new Vector3(0.55f, 0.2f, 0f), new Vector3(0.08f, 0.4f, 0.32f), FieldPalette.Timber);
                    break;
                case FieldPropKind.Woodpile: Woodpile(m, seed); break;
                case FieldPropKind.ChoppingBlock: ChoppingBlock(m, seed); break;
                case FieldPropKind.Boat: Boat(m, seed); break;
                case FieldPropKind.NetRack: NetRack(m); break;
                case FieldPropKind.Laundry: Laundry(m, seed); break;
                case FieldPropKind.LanternPost:
                    m.Box(new Vector3(0f, 1.3f, 0f), new Vector3(0.12f, 2.6f, 0.12f), FieldPalette.Timber);
                    m.Box(new Vector3(0f, 0.12f, 0f), new Vector3(0.3f, 0.24f, 0.3f), FieldPalette.StoneDark);
                    m.Box(new Vector3(0.3f, 2.5f, 0f), new Vector3(0.7f, 0.08f, 0.08f), FieldPalette.Timber);
                    Lantern(m, new Vector3(0.55f, 1.85f, 0f));
                    break;
                case FieldPropKind.SignPost:
                    m.Box(new Vector3(0f, 1.1f, 0f), new Vector3(0.1f, 2.2f, 0.1f), FieldPalette.Timber);
                    Sign(m, new Vector3(0f, 1.8f, 0.07f), 0.9f, 0.5f, 2);
                    break;
                case FieldPropKind.Bollard:
                    m.Cylinder(Vector3.zero, 0.15f, 0.8f, 8, FieldPalette.Timber, 0.12f);
                    m.Cylinder(new Vector3(0f, 0.3f, 0f), 0.2f, 0.16f, 8, FieldPalette.WoodPale);
                    break;
                case FieldPropKind.Tree: Tree(m, seed, false); break;
                case FieldPropKind.Willow: Tree(m, seed, true); break;
                case FieldPropKind.Bush:
                    m.Blob(new Vector3(0f, 0.38f, 0f), new Vector3(0.62f, 0.45f, 0.6f), 7, V(FieldPalette.Foliage, seed), seed);
                    m.Blob(new Vector3(0.3f, 0.3f, 0.2f), new Vector3(0.4f, 0.32f, 0.4f), 6, V(FieldPalette.FoliageLight, seed + 1), seed + 1);
                    break;
                case FieldPropKind.Rock:
                    m.Blob(new Vector3(0f, 0.22f, 0f), new Vector3(0.6f, 0.42f, 0.5f), 7, V(FieldPalette.Stone, seed), seed, false);
                    m.Blob(new Vector3(0.45f, 0.1f, 0.25f), new Vector3(0.28f, 0.2f, 0.24f), 5, V(FieldPalette.StoneDark, seed), seed + 3, false);
                    break;
                case FieldPropKind.LowWall: LowWall(m, p.Size, seed); break;
                case FieldPropKind.Fence: Fence(m, p.Size); break;
                case FieldPropKind.StrawMat:
                    m.Box(new Vector3(0f, 0.02f, 0f), new Vector3(0.95f, 0.04f, 1.9f), FieldPalette.Thatch);
                    for (int i = 0; i < 4; i++)
                        m.Box(new Vector3(0f, 0.045f, -0.7f + i * 0.47f), new Vector3(0.97f, 0.01f, 0.05f), FieldPalette.Wood);
                    m.Rod(new Vector3(-0.42f, 0.14f, 0.8f), new Vector3(0.42f, 0.14f, 0.8f), 0.13f, 7, FieldPalette.Clay, FieldPalette.Cloth);
                    break;
                case FieldPropKind.Puddle:
                    m.Disc(new Vector3(0f, 0.014f, 0f), 0.75f, 9, FieldPalette.WaterDeep);
                    m.Disc(new Vector3(0.5f, 0.014f, 0.35f), 0.45f, 8, FieldPalette.WaterDeep);
                    m.Disc(new Vector3(0.1f, 0.016f, 0.05f), 0.4f, 8, FieldPalette.Water);
                    break;
                case FieldPropKind.Pier: Pier(m, p.Size); break;
                case FieldPropKind.Reeds: Reeds(m, seed); break;
                case FieldPropKind.Campfire: Campfire(m, seed); break;
                case FieldPropKind.DryingRack: DryingRack(m, seed); break;
                case FieldPropKind.Person: Person(m, p.Tone); break;
                case FieldPropKind.Kneeler: Kneeler(m, p.Tone); break;
                case FieldPropKind.WeaponRack: WeaponRack(m, seed); break;
                case FieldPropKind.Dummy: Dummy(m, seed); break;
                case FieldPropKind.Brazier: Brazier(m, overlay, seed); break;
                case FieldPropKind.PlaqueBoard: PlaqueBoard(m, p.Size, seed); break;
                case FieldPropKind.Platform: Platform(m); break;
                case FieldPropKind.Bars: Bars(m, p.Size); break;
                case FieldPropKind.CellWall:
                    m.Box(new Vector3(0f, 1.2f, 0f), new Vector3(p.Size, 2.4f, 0.36f), V(FieldPalette.StoneDark, seed, 0.06f));
                    break;
                case FieldPropKind.Bucket:
                    m.Cylinder(Vector3.zero, 0.2f, 0.42f, 8, V(FieldPalette.Wood, seed), 0.25f, false);
                    m.Disc(new Vector3(0f, 0.36f, 0f), 0.23f, 8, FieldPalette.WaterDeep);
                    m.Cylinder(new Vector3(0f, 0.08f, 0f), 0.21f, 0.04f, 8, FieldPalette.Shadow, 0.215f, false);
                    break;
                case FieldPropKind.StrawBed:
                    m.Box(new Vector3(0f, 0.06f, 0f), new Vector3(0.9f, 0.12f, 1.9f), V(FieldPalette.Thatch, seed, 0.06f));
                    m.Blob(new Vector3(0.1f, 0.14f, 0.5f), new Vector3(0.4f, 0.1f, 0.3f), 6, FieldPalette.Thatch, seed);
                    break;
                case FieldPropKind.Stairs: Stairs(m); break;
                case FieldPropKind.JailDoor: JailDoor(m); break;
                case FieldPropKind.Plum: Plum(m, overlay, seed, p.Tone); break;
                case FieldPropKind.Pine: Pine(m, seed); break;
                case FieldPropKind.StoneLantern: StoneLantern(m, overlay); break;
                case FieldPropKind.Stele:
                    m.Box(new Vector3(0f, 0.18f, 0f), new Vector3(1.2f, 0.36f, 0.8f), FieldPalette.StoneDark);
                    m.Box(new Vector3(0f, 1.15f, 0f), new Vector3(0.82f, 1.6f, 0.24f), V(FieldPalette.Stone, seed, 0.05f));
                    m.Box(new Vector3(0f, 1.25f, 0.125f), new Vector3(0.12f, 1.1f, 0.01f), FieldPalette.Ink);
                    m.Gable(new Vector3(0f, 1.95f, 0f), 1f, 0.42f, 0.16f, FieldPalette.Roof, FieldPalette.StoneDark);
                    break;
                case FieldPropKind.Wall: Wall(m, p.Size, seed); break;
                case FieldPropKind.GatePost:
                    m.Box(new Vector3(0f, 1.2f, 0f), new Vector3(0.5f, 2.4f, 0.5f), V(FieldPalette.Stone, seed, 0.04f));
                    m.Box(new Vector3(0f, 2.5f, 0f), new Vector3(0.66f, 0.2f, 0.66f), FieldPalette.StoneDark);
                    break;
            }
        }

        // Kinds whose Size is a length, not a scale.
        private static bool IsSized(FieldPropKind kind)
            => kind == FieldPropKind.LowWall || kind == FieldPropKind.Fence || kind == FieldPropKind.Pier
            || kind == FieldPropKind.PlaqueBoard || kind == FieldPropKind.Bars || kind == FieldPropKind.CellWall
            || kind == FieldPropKind.Wall;

        private static void Crate(FieldMeshBuilder m, Vector3 at, float size, int seed)
        {
            Color c = V(FieldPalette.Wood, seed, 0.1f);
            m.Box(at + new Vector3(0f, size * 0.5f, 0f), new Vector3(size, size, size), c);
            float h = size * 0.5f + 0.012f;
            Color batten = FieldPalette.Timber;
            foreach (float side in new[] { 1f, -1f })
            {
                m.Box(at + new Vector3(0f, size * 0.5f, side * h), new Vector3(size * 1.02f, size * 0.1f, 0.03f), Quaternion.Euler(0f, 0f, 40f), batten);
                m.Box(at + new Vector3(side * h, size * 0.5f, 0f), new Vector3(0.03f, size * 0.1f, size * 1.02f), Quaternion.Euler(40f, 0f, 0f), batten);
            }
            m.Box(at + new Vector3(0f, size + 0.012f, 0f), new Vector3(size * 1.04f, 0.03f, size * 0.16f), batten);
        }

        private static void Barrel(FieldMeshBuilder m, int seed)
        {
            Color c = V(FieldPalette.Wood, seed, 0.08f);
            m.Cylinder(Vector3.zero, 0.33f, 0.46f, 10, c, 0.4f, false);
            m.Cylinder(new Vector3(0f, 0.46f, 0f), 0.4f, 0.46f, 10, c, 0.33f, false);
            m.Disc(new Vector3(0f, 0.88f, 0f), 0.31f, 10, FieldPalette.Timber);
            m.Cylinder(new Vector3(0f, 0.16f, 0f), 0.375f, 0.05f, 10, FieldPalette.Shadow, 0.385f, false);
            m.Cylinder(new Vector3(0f, 0.7f, 0f), 0.385f, 0.05f, 10, FieldPalette.Shadow, 0.37f, false);
        }

        private static void Jar(FieldMeshBuilder m, int seed)
        {
            Color c = V(FieldPalette.Clay, seed, 0.1f);
            m.Cylinder(Vector3.zero, 0.2f, 0.3f, 10, c, 0.36f, false);
            m.Cylinder(new Vector3(0f, 0.3f, 0f), 0.36f, 0.28f, 10, c, 0.3f, false);
            m.Cylinder(new Vector3(0f, 0.58f, 0f), 0.3f, 0.12f, 10, c, 0.2f, false);
            m.Cylinder(new Vector3(0f, 0.7f, 0f), 0.24f, 0.06f, 10, FieldPalette.Timber);
        }

        private static void Basket(FieldMeshBuilder m, int seed, int tone)
        {
            m.Cylinder(Vector3.zero, 0.25f, 0.36f, 9, V(FieldPalette.WoodPale, seed), 0.34f, false);
            m.Disc(new Vector3(0f, 0.3f, 0f), 0.31f, 9, FieldPalette.Timber);
            Color goods = tone % 2 == 0 ? FieldPalette.FoliageLight : FieldPalette.Ochre;
            for (int i = 0; i < 4; i++)
                m.Blob(new Vector3(Mathf.Cos(i * 1.6f) * 0.13f, 0.36f, Mathf.Sin(i * 1.6f) * 0.13f), new Vector3(0.12f, 0.09f, 0.12f), 5, V(goods, seed + i, 0.1f), seed + i);
        }

        private static void Sacks(FieldMeshBuilder m, int seed)
        {
            m.Blob(new Vector3(-0.2f, 0.24f, 0f), new Vector3(0.42f, 0.3f, 0.34f), 7, V(FieldPalette.Cloth, seed, 0.06f), seed);
            m.Blob(new Vector3(0.28f, 0.22f, 0.1f), new Vector3(0.38f, 0.28f, 0.32f), 7, V(FieldPalette.Ochre, seed, 0.06f), seed + 1);
            m.Blob(new Vector3(0.02f, 0.55f, 0.03f), new Vector3(0.36f, 0.24f, 0.3f), 7, V(FieldPalette.Cloth, seed + 2, 0.08f), seed + 2);
        }

        // A stone well under a small roof, its bucket on a rope.
        private static void Well(FieldMeshBuilder m)
        {
            m.Cylinder(Vector3.zero, 0.92f, 0.16f, 12, FieldPalette.StoneDark);
            m.Cylinder(new Vector3(0f, 0.16f, 0f), 0.8f, 0.58f, 12, FieldPalette.Stone, 0.78f, false);
            m.Ring(new Vector3(0f, 0.74f, 0f), 0.58f, 0.8f, 12, FieldPalette.Stone, FieldPalette.Stone);
            m.Disc(new Vector3(0f, 0.45f, 0f), 0.6f, 12, FieldPalette.Shadow);
            foreach (float x in new[] { -0.72f, 0.72f })
                m.Box(new Vector3(x, 1.2f, 0f), new Vector3(0.14f, 2.3f, 0.14f), FieldPalette.Timber);
            m.Rod(new Vector3(-0.85f, 1.75f, 0f), new Vector3(0.85f, 1.75f, 0f), 0.07f, 6, FieldPalette.Wood, FieldPalette.WoodPale);
            m.Box(new Vector3(0.15f, 1.3f, 0f), new Vector3(0.02f, 0.9f, 0.02f), FieldPalette.WoodPale);
            m.Cylinder(new Vector3(0.15f, 0.72f, 0f), 0.13f, 0.22f, 7, FieldPalette.Wood, 0.16f);
            m.Gable(new Vector3(0f, 2.2f, 0f), 2.1f, 1.5f, 0.42f, FieldPalette.Roof, FieldPalette.Wood);
            m.Box(new Vector3(0f, 2.66f, 0f), new Vector3(2.2f, 0.1f, 0.14f), FieldPalette.RoofLight);
        }

        // A handcart: a bed on two wheels, its shafts resting on the ground, a few sacks aboard.
        private static void Cart(FieldMeshBuilder m, int seed)
        {
            m.Box(new Vector3(0f, 0.62f, 0f), new Vector3(1.05f, 0.1f, 1.9f), V(FieldPalette.Wood, seed));
            foreach (float x in new[] { -0.5f, 0.5f })
            {
                m.Box(new Vector3(x, 0.84f, 0f), new Vector3(0.06f, 0.36f, 1.9f), FieldPalette.Timber);
                m.Rod(new Vector3(x * 1.26f, 0.5f, -0.2f), new Vector3(x * 1.42f, 0.5f, -0.2f), 0.5f, 12, FieldPalette.Timber, FieldPalette.Wood);
                m.Rod(new Vector3(x * 1.2f, 0.5f, -0.2f), new Vector3(x * 1.5f, 0.5f, -0.2f), 0.09f, 6, FieldPalette.Shadow, FieldPalette.Shadow);
                m.Rod(new Vector3(x * 0.8f, 0.6f, 0.9f), new Vector3(x * 0.8f, 0.06f, 2.15f), 0.045f, 5, FieldPalette.Wood, FieldPalette.WoodPale);
            }
            m.Box(new Vector3(0f, 0.84f, -0.93f), new Vector3(1.05f, 0.36f, 0.06f), FieldPalette.Timber);
            m.Blob(new Vector3(-0.15f, 0.9f, -0.35f), new Vector3(0.36f, 0.26f, 0.42f), 7, V(FieldPalette.Cloth, seed), seed);
            m.Blob(new Vector3(0.18f, 0.88f, 0.3f), new Vector3(0.34f, 0.24f, 0.4f), 7, V(FieldPalette.Ochre, seed), seed + 1);
        }

        // A market stall: a counter with a cloth skirt and goods on it under a striped awning.
        private static void Stall(FieldMeshBuilder m, int seed, int tone)
        {
            Color cloth = FieldPalette.ClothOf(tone);
            foreach (float x in new[] { -1.12f, 1.12f })
            {
                m.Box(new Vector3(x, 1.05f, -0.5f), new Vector3(0.09f, 2.1f, 0.09f), FieldPalette.Timber);
                m.Box(new Vector3(x, 0.92f, 0.5f), new Vector3(0.09f, 1.84f, 0.09f), FieldPalette.Timber);
            }
            m.Box(new Vector3(0f, 0.86f, 0f), new Vector3(2.36f, 0.07f, 1.1f), V(FieldPalette.WoodPale, seed));
            m.Box(new Vector3(0f, 0.5f, 0.54f), new Vector3(2.3f, 0.66f, 0.03f), V(cloth, seed, 0.04f));
            // Awning: sloping toward the front, in stripes.
            Quaternion pitch = Quaternion.Euler(14f, 0f, 0f);
            for (int i = 0; i < 6; i++)
                m.Box(new Vector3(-1.1f + i * 0.44f, 2.0f, 0.02f), new Vector3(0.44f, 0.035f, 1.5f), pitch, i % 2 == 0 ? cloth : FieldPalette.Cloth);
            // Goods: two baskets of produce, a few jars.
            for (int i = 0; i < 2; i++)
            {
                var at = new Vector3(-0.7f + i * 0.75f, 0.9f, 0.1f);
                m.Cylinder(at, 0.24f, 0.14f, 8, FieldPalette.Wood, 0.3f, false);
                for (int k = 0; k < 5; k++)
                    m.Blob(at + new Vector3(Mathf.Cos(k * 1.3f) * 0.14f, 0.17f, Mathf.Sin(k * 1.3f) * 0.14f), new Vector3(0.1f, 0.08f, 0.1f), 5, V((i + tone) % 2 == 0 ? FieldPalette.Ochre : FieldPalette.FoliageLight, seed + k, 0.12f), seed + k);
            }
            m.Cylinder(new Vector3(0.75f, 0.9f, -0.1f), 0.11f, 0.26f, 7, FieldPalette.Clay, 0.08f);
            m.Cylinder(new Vector3(0.98f, 0.9f, 0.18f), 0.09f, 0.2f, 7, V(FieldPalette.Clay, seed, 0.15f), 0.07f);
        }

        // Bamboo steamers stacked under a lid.
        private static void SteamerStack(FieldMeshBuilder m, Vector3 at, float radius, int layers)
        {
            for (int i = 0; i < layers; i++)
            {
                m.Cylinder(at + Vector3.up * (i * 0.19f), radius, 0.15f, 12, V(FieldPalette.WoodPale, i, 0.05f), -1f, false);
                m.Cylinder(at + Vector3.up * (i * 0.19f + 0.15f), radius * 1.04f, 0.04f, 12, FieldPalette.Wood, -1f, false);
            }
            float top = layers * 0.19f;
            m.Cylinder(at + Vector3.up * top, radius * 1.02f, 0.1f, 12, FieldPalette.WoodPale, radius * 0.3f);
            m.Cylinder(at + Vector3.up * (top + 0.1f), 0.05f, 0.05f, 6, FieldPalette.Timber);
        }

        // A few soft puffs rising from a steamer.
        private static void Steam(FieldMeshBuilder overlay, Vector3 at, int seed)
        {
            for (int i = 0; i < 4; i++)
            {
                float r = 0.16f + i * 0.07f;
                var c = new Vector3((H(seed, i) - 0.5f) * 0.3f, i * 0.32f, (H(seed, i + 9) - 0.5f) * 0.3f);
                overlay.Blob(at + c, new Vector3(r, r * 0.8f, r), 7, A(Color.white, 0.2f - i * 0.035f), seed + i);
            }
        }

        private static void Table(FieldMeshBuilder m, int seed)
        {
            m.Box(new Vector3(0f, 0.72f, 0f), new Vector3(1.4f, 0.06f, 0.9f), V(FieldPalette.Wood, seed));
            foreach (float x in new[] { -0.62f, 0.62f })
            {
                foreach (float z in new[] { -0.37f, 0.37f })
                    m.Box(new Vector3(x, 0.35f, z), new Vector3(0.08f, 0.7f, 0.08f), FieldPalette.Timber);
            }
            m.Cylinder(new Vector3(-0.3f, 0.75f, 0.05f), 0.1f, 0.07f, 7, FieldPalette.Paper, 0.14f, false);
            m.Cylinder(new Vector3(0.15f, 0.75f, -0.15f), 0.1f, 0.07f, 7, FieldPalette.Clay, 0.14f, false);
            m.Cylinder(new Vector3(0.42f, 0.75f, 0.18f), 0.07f, 0.2f, 6, FieldPalette.Clay, 0.05f);
        }

        // Split firewood stacked between two stakes: the cut ends face the front.
        private static void Woodpile(FieldMeshBuilder m, int seed)
        {
            const float radius = 0.15f, depth = 0.4f;
            int[] rows = { 9, 8, 9, 8, 7 };
            for (int row = 0; row < rows.Length; row++)
            {
                float y = radius + row * radius * 1.74f;
                float start = -(rows[row] - 1) * radius;
                for (int i = 0; i < rows[row]; i++)
                {
                    float x = start + i * radius * 2f + (H(seed, row * 10 + i) - 0.5f) * 0.03f;
                    float r = radius * (0.86f + 0.2f * H(seed, row * 20 + i));
                    m.Rod(new Vector3(x, y, -depth), new Vector3(x, y, depth + (H(seed, row * 30 + i) - 0.5f) * 0.1f), r, 6,
                        V(FieldPalette.Wood, seed + row * 10 + i, 0.12f), V(FieldPalette.WoodPale, seed + i, 0.1f));
                }
            }
            foreach (float x in new[] { -1.45f, 1.45f })
                m.Cylinder(new Vector3(x, 0f, 0f), 0.06f, 1.45f, 5, FieldPalette.Timber);
            // A plank over the top keeps the rain off.
            m.Box(new Vector3(0f, 1.33f, 0f), new Vector3(2.9f, 0.05f, 1f), Quaternion.Euler(6f, 0f, 0f), FieldPalette.Wood);
        }

        // A stump with an axe sunk in it, split logs lying around.
        private static void ChoppingBlock(FieldMeshBuilder m, int seed)
        {
            m.Cylinder(Vector3.zero, 0.36f, 0.48f, 9, V(FieldPalette.Wood, seed), 0.33f, false);
            m.Disc(new Vector3(0f, 0.48f, 0f), 0.33f, 9, FieldPalette.WoodPale);
            m.Rod(new Vector3(0.05f, 0.5f, 0f), new Vector3(0.48f, 1.05f, 0.1f), 0.025f, 5, FieldPalette.Wood, FieldPalette.Wood);
            m.Box(new Vector3(0.05f, 0.55f, 0f), new Vector3(0.22f, 0.14f, 0.05f), Quaternion.Euler(0f, 0f, 50f), FieldPalette.StoneDark);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.2f + 0.5f;
                Vector3 from = new Vector3(Mathf.Cos(a) * 0.62f, 0.07f, Mathf.Sin(a) * 0.62f);
                m.Rod(from, from + new Vector3(Mathf.Sin(a) * 0.4f, 0f, Mathf.Cos(a) * 0.4f), 0.07f, 5, FieldPalette.Wood, FieldPalette.WoodPale);
            }
        }

        // A flat-bottomed river boat, bow to local +z.
        private static void Boat(FieldMeshBuilder m, int seed)
        {
            Color hull = V(FieldPalette.Wood, seed, 0.08f), inside = FieldPalette.Timber;
            // Stations along the hull: z, half-width at the gunwale, half-width at the bottom, sheer.
            float[] z = { -2.05f, -1.2f, 0.4f, 1.5f, 2.1f };
            float[] top = { 0.5f, 0.68f, 0.66f, 0.38f, 0.04f };
            float[] bottom = { 0.3f, 0.44f, 0.42f, 0.2f, 0.02f };
            float[] sheer = { 0.56f, 0.5f, 0.5f, 0.56f, 0.7f };
            for (int i = 0; i + 1 < z.Length; i++)
            {
                foreach (float s in new[] { 1f, -1f })
                {
                    m.QuadTwoSided(new Vector3(s * bottom[i], 0.05f, z[i]), new Vector3(s * top[i], sheer[i], z[i]),
                        new Vector3(s * top[i + 1], sheer[i + 1], z[i + 1]), new Vector3(s * bottom[i + 1], 0.05f, z[i + 1]), hull);
                }
                m.QuadTwoSided(new Vector3(-bottom[i], 0.05f, z[i]), new Vector3(-bottom[i + 1], 0.05f, z[i + 1]),
                    new Vector3(bottom[i + 1], 0.05f, z[i + 1]), new Vector3(bottom[i], 0.05f, z[i]), inside);
            }
            m.QuadTwoSided(new Vector3(-bottom[0], 0.05f, z[0]), new Vector3(bottom[0], 0.05f, z[0]), new Vector3(top[0], sheer[0], z[0]), new Vector3(-top[0], sheer[0], z[0]), hull);
            m.Box(new Vector3(0f, 0.4f, -0.9f), new Vector3(1.25f, 0.05f, 0.26f), FieldPalette.WoodPale);
            m.Box(new Vector3(0f, 0.4f, 0.7f), new Vector3(1.2f, 0.05f, 0.24f), FieldPalette.WoodPale);
            m.Rod(new Vector3(0.25f, 0.5f, -1.9f), new Vector3(-0.2f, 0.52f, 1.2f), 0.03f, 5, FieldPalette.WoodPale, FieldPalette.WoodPale);
        }

        // Fishing nets hung to dry between two posts.
        private static void NetRack(FieldMeshBuilder m)
        {
            foreach (float x in new[] { -1.15f, 1.15f })
                m.Cylinder(new Vector3(x, 0f, 0f), 0.06f, 1.75f, 6, FieldPalette.Timber, 0.045f);
            m.Rod(new Vector3(-1.25f, 1.62f, 0f), new Vector3(1.25f, 1.62f, 0f), 0.04f, 5, FieldPalette.Wood, FieldPalette.WoodPale);
            Color net = Color.Lerp(FieldPalette.Slate, FieldPalette.Cloth, 0.45f);
            for (int i = 0; i < 9; i++)
                m.Box(new Vector3(-1f + i * 0.25f, 1.05f + 0.06f * Mathf.Sin(i * 1.7f), 0f), new Vector3(0.025f, 1.1f, 0.02f), net);
            for (int i = 0; i < 4; i++)
                m.Box(new Vector3(0f, 0.62f + i * 0.28f, 0f), new Vector3(2.1f, 0.025f, 0.02f), net);
        }

        // Washing on a line.
        private static void Laundry(FieldMeshBuilder m, int seed)
        {
            foreach (float x in new[] { -1.45f, 1.45f })
                m.Cylinder(new Vector3(x, 0f, 0f), 0.05f, 1.85f, 6, FieldPalette.Timber, 0.04f);
            m.Box(new Vector3(0f, 1.74f, 0f), new Vector3(2.9f, 0.02f, 0.02f), FieldPalette.WoodPale);
            float x0 = -1.2f;
            for (int i = 0; i < 4; i++)
            {
                float width = 0.42f + H(seed, i) * 0.3f, length = 0.6f + H(seed, i + 5) * 0.55f;
                m.Box(new Vector3(x0 + width * 0.5f, 1.72f - length * 0.5f, 0f), new Vector3(width, length, 0.025f), V(FieldPalette.ClothOf(i + seed), seed + i, 0.05f));
                x0 += width + 0.14f;
            }
        }

        // A tree with a few clumps of leaves; a willow hangs its strands down.
        private static void Tree(FieldMeshBuilder m, int seed, bool willow)
        {
            float height = 2.1f + H(seed, 1) * 0.5f;
            m.Cylinder(Vector3.zero, 0.22f, height, 6, V(FieldPalette.Timber, seed, 0.1f), 0.12f, false);
            m.Rod(new Vector3(0f, height * 0.7f, 0f), new Vector3(0.7f, height + 0.5f, 0.2f), 0.07f, 5, FieldPalette.Timber, FieldPalette.Timber);
            m.Rod(new Vector3(0f, height * 0.6f, 0f), new Vector3(-0.6f, height + 0.3f, -0.3f), 0.07f, 5, FieldPalette.Timber, FieldPalette.Timber);
            int clumps = willow ? 4 : 5;
            for (int i = 0; i < clumps; i++)
            {
                float a = i * 2.4f + H(seed, i + 3) * 1.5f;
                float reach = i == 0 ? 0f : 0.75f + H(seed, i + 7) * 0.35f;
                var c = new Vector3(Mathf.Cos(a) * reach, height + 0.7f + H(seed, i + 11) * 0.7f, Mathf.Sin(a) * reach);
                float r = (i == 0 ? 1.15f : 0.85f) + H(seed, i + 15) * 0.25f;
                Color leaf = V(i % 2 == 0 ? FieldPalette.Foliage : FieldPalette.FoliageLight, seed + i, 0.07f);
                m.Blob(c, new Vector3(r, r * (willow ? 0.9f : 0.72f), r), 7, leaf, seed + i);
                if (!willow)
                    continue;
                for (int k = 0; k < 7; k++)
                {
                    float b = k * 0.9f + i;
                    Vector3 from = c + new Vector3(Mathf.Cos(b) * r * 0.8f, -r * 0.2f, Mathf.Sin(b) * r * 0.8f);
                    float fall = 1.3f + H(seed, i * 10 + k) * 1.1f;
                    m.Box(from - Vector3.up * fall * 0.5f, new Vector3(0.05f, fall, 0.03f), Quaternion.Euler(0f, b * 57f, 0f), V(FieldPalette.FoliageLight, seed + k, 0.08f));
                }
            }
        }

        // A stone wall topped with tiles, length metres long along x.
        private static void LowWall(FieldMeshBuilder m, float length, int seed)
        {
            m.Box(new Vector3(0f, 0.38f, 0f), new Vector3(length, 0.76f, 0.38f), V(FieldPalette.PlasterDim, seed, 0.04f));
            m.Box(new Vector3(0f, 0.1f, 0f), new Vector3(length + 0.04f, 0.2f, 0.46f), FieldPalette.StoneDark);
            m.Gable(new Vector3(0f, 0.76f, 0f), length + 0.1f, 0.6f, 0.16f, FieldPalette.Roof, FieldPalette.Roof);
            for (float x = -length * 0.5f + 0.4f; x < length * 0.5f; x += 0.8f)
                m.Box(new Vector3(x, 0.86f, 0f), new Vector3(0.09f, 0.1f, 0.62f), FieldPalette.RoofLight);
        }

        // A plain rail fence, length metres long along x.
        private static void Fence(FieldMeshBuilder m, float length)
        {
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 1.3f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float x = Mathf.Lerp(-length * 0.5f, length * 0.5f, i / (float)(posts - 1));
                m.Cylinder(new Vector3(x, 0f, 0f), 0.07f, 1.05f, 6, FieldPalette.Timber, 0.055f);
            }
            m.Rod(new Vector3(-length * 0.5f, 0.9f, 0f), new Vector3(length * 0.5f, 0.9f, 0f), 0.04f, 5, FieldPalette.Wood, FieldPalette.WoodPale);
            m.Rod(new Vector3(-length * 0.5f, 0.5f, 0f), new Vector3(length * 0.5f, 0.5f, 0f), 0.04f, 5, FieldPalette.Wood, FieldPalette.WoodPale);
        }

        // A clump of reeds leaning this way and that.
        private static void Reeds(FieldMeshBuilder m, int seed)
        {
            for (int i = 0; i < 9; i++)
            {
                float a = H(seed, i) * 6.28f, reach = H(seed, i + 20) * 0.55f;
                var foot = new Vector3(Mathf.Cos(a) * reach, -0.2f, Mathf.Sin(a) * reach);
                float height = 1.0f + H(seed, i + 40) * 0.8f;
                var tip = foot + new Vector3((H(seed, i + 60) - 0.5f) * 0.5f, height, (H(seed, i + 80) - 0.5f) * 0.5f);
                m.Rod(foot, tip, 0.022f, 4, V(i % 3 == 0 ? FieldPalette.Thatch : FieldPalette.FoliageLight, seed + i, 0.1f), FieldPalette.Thatch);
                if (i % 2 == 0)
                    m.Rod(tip, tip + Vector3.up * 0.2f, 0.045f, 4, FieldPalette.Wood, FieldPalette.Wood);
            }
        }

        // A ring of stones around charred wood and ash.
        private static void Campfire(FieldMeshBuilder m, int seed)
        {
            m.Disc(new Vector3(0f, 0.015f, 0f), 0.5f, 9, FieldPalette.Shadow);
            m.Disc(new Vector3(0.05f, 0.02f, 0f), 0.28f, 8, FieldPalette.Stone);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f;
                m.Blob(new Vector3(Mathf.Cos(a) * 0.5f, 0.06f, Mathf.Sin(a) * 0.5f), new Vector3(0.13f, 0.1f, 0.12f), 5, V(FieldPalette.StoneDark, seed + i, 0.12f), seed + i, false);
            }
            m.Rod(new Vector3(-0.3f, 0.06f, -0.1f), new Vector3(0.25f, 0.12f, 0.15f), 0.05f, 5, FieldPalette.Shadow, FieldPalette.Timber);
            m.Rod(new Vector3(0.2f, 0.06f, -0.28f), new Vector3(-0.15f, 0.1f, 0.25f), 0.045f, 5, FieldPalette.Timber, FieldPalette.Shadow);
        }

        // Fish hung by the tail on a pole between two posts.
        private static void DryingRack(FieldMeshBuilder m, int seed)
        {
            foreach (float x in new[] { -1.05f, 1.05f })
                m.Cylinder(new Vector3(x, 0f, 0f), 0.055f, 1.7f, 6, FieldPalette.Timber, 0.04f);
            m.Rod(new Vector3(-1.15f, 1.6f, 0f), new Vector3(1.15f, 1.6f, 0f), 0.035f, 5, FieldPalette.Wood, FieldPalette.WoodPale);
            for (int i = 0; i < 8; i++)
            {
                float x = -0.88f + i * 0.25f, length = 0.3f + H(seed, i) * 0.14f;
                m.Box(new Vector3(x, 1.58f - length * 0.5f, 0f), new Vector3(0.09f, length, 0.03f), V(Color.Lerp(FieldPalette.Slate, FieldPalette.Cloth, 0.55f), seed + i, 0.1f));
                m.Box(new Vector3(x, 1.57f - length, 0f), new Vector3(0.14f, 0.07f, 0.02f), FieldPalette.Slate);
            }
        }

        // A landing stage running out over the water along local +z, length metres long.
        private static void Pier(FieldMeshBuilder m, float length)
        {
            int planks = Mathf.RoundToInt(length / 0.4f);
            for (int i = 0; i < planks; i++)
                m.Box(new Vector3(0f, 0.08f, (i + 0.5f) * length / planks), new Vector3(1.5f, 0.06f, length / planks - 0.03f), V(FieldPalette.Planks, i, 0.1f));
            foreach (float x in new[] { -0.7f, 0.7f })
            {
                m.Box(new Vector3(x, 0f, length * 0.5f), new Vector3(0.12f, 0.12f, length), FieldPalette.Timber);
                for (float z = 0.5f; z < length + 0.01f; z += 1.6f)
                    m.Cylinder(new Vector3(x * 1.08f, -1.3f, z), 0.09f, 1.75f, 6, FieldPalette.Timber, 0.08f);
            }
        }

        // ------------------------------------------------------------------ 야곡

        // A black-clad figure kneeling, hands on thighs, head bowed. Faces local +z.
        public static void Kneeler(FieldMeshBuilder m, int tone)
        {
            Color robe = V(FieldPalette.Hex(0x2C2D31), tone * 11, 0.06f);
            Color skin = FieldPalette.Hex(0xC2A786);
            m.Box(new Vector3(0f, 0.17f, -0.12f), new Vector3(0.5f, 0.34f, 0.62f), robe);
            m.Box(new Vector3(0f, 0.08f, -0.42f), new Vector3(0.44f, 0.16f, 0.18f), V(robe, 3, 0.05f));
            m.Cylinder(new Vector3(0f, 0.32f, -0.08f), 0.21f, 0.48f, 8, robe, 0.17f);
            m.Cylinder(new Vector3(0f, 0.32f, -0.08f), 0.215f, 0.06f, 8, FieldPalette.Timber, 0.21f, false);
            foreach (float x in new[] { -0.22f, 0.22f })
                m.Box(new Vector3(x, 0.55f, 0.04f), new Vector3(0.1f, 0.42f, 0.12f), Quaternion.Euler(-24f, 0f, 0f), robe);
            m.Blob(new Vector3(0f, 0.92f, 0.06f), new Vector3(0.14f, 0.15f, 0.14f), 8, skin, tone);
            m.Blob(new Vector3(0f, 1.0f, 0.0f), new Vector3(0.145f, 0.1f, 0.15f), 8, FieldPalette.Ink, tone + 4);
        }

        // Wooden swords and staves in a two-post rack. Faces local +z.
        private static void WeaponRack(FieldMeshBuilder m, int seed)
        {
            foreach (float x in new[] { -0.85f, 0.85f })
                m.Box(new Vector3(x, 0.9f, 0f), new Vector3(0.12f, 1.8f, 0.12f), FieldPalette.Timber);
            m.Box(new Vector3(0f, 1.55f, 0f), new Vector3(1.9f, 0.1f, 0.12f), FieldPalette.Timber);
            m.Box(new Vector3(0f, 0.35f, 0.05f), new Vector3(1.9f, 0.08f, 0.22f), FieldPalette.Timber);
            for (int i = 0; i < 6; i++)
            {
                float x = -0.65f + i * 0.26f;
                bool staff = i % 3 == 2;
                float length = staff ? 1.75f : 1.15f;
                m.Box(new Vector3(x, 0.38f + length * 0.5f, 0.1f), new Vector3(staff ? 0.05f : 0.06f, length, staff ? 0.05f : 0.025f), Quaternion.Euler(-8f, 0f, 0f), V(FieldPalette.WoodPale, seed + i, 0.08f));
                if (!staff)
                    m.Box(new Vector3(x, 0.62f, 0.08f), new Vector3(0.16f, 0.03f, 0.05f), FieldPalette.Timber);
            }
        }

        // A post with three arms, a practice dummy (목인).
        private static void Dummy(FieldMeshBuilder m, int seed)
        {
            m.Box(new Vector3(0f, 0.1f, 0f), new Vector3(0.7f, 0.2f, 0.7f), FieldPalette.StoneDark);
            m.Cylinder(new Vector3(0f, 0.2f, 0f), 0.2f, 1.55f, 8, V(FieldPalette.Wood, seed, 0.06f), 0.18f);
            m.Rod(new Vector3(-0.1f, 1.25f, 0.1f), new Vector3(-0.42f, 1.32f, 0.5f), 0.045f, 5, FieldPalette.WoodPale, FieldPalette.WoodPale);
            m.Rod(new Vector3(0.1f, 1.25f, 0.1f), new Vector3(0.42f, 1.32f, 0.5f), 0.045f, 5, FieldPalette.WoodPale, FieldPalette.WoodPale);
            m.Rod(new Vector3(0f, 0.85f, 0.12f), new Vector3(0f, 0.75f, 0.55f), 0.05f, 5, FieldPalette.WoodPale, FieldPalette.WoodPale);
            m.Cylinder(new Vector3(0f, 1.0f, 0f), 0.205f, 0.05f, 8, FieldPalette.Timber, -1f, false);
        }

        // A fire bowl on three legs, its flames in the see-through overlay.
        private static void Brazier(FieldMeshBuilder m, FieldMeshBuilder overlay, int seed)
        {
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.094f;
                m.Rod(new Vector3(Mathf.Sin(a) * 0.3f, 0f, Mathf.Cos(a) * 0.3f), new Vector3(Mathf.Sin(a) * 0.14f, 0.95f, Mathf.Cos(a) * 0.14f), 0.03f, 4, FieldPalette.Shadow, FieldPalette.Shadow);
            }
            m.Cylinder(new Vector3(0f, 0.95f, 0f), 0.18f, 0.24f, 10, FieldPalette.StoneDark, 0.32f, false);
            m.Disc(new Vector3(0f, 1.15f, 0f), 0.29f, 10, FieldPalette.Shadow);
            for (int i = 0; i < 4; i++)
                m.Rod(new Vector3((i - 1.5f) * 0.1f, 1.17f, -0.15f), new Vector3((i - 1.5f) * 0.08f, 1.22f, 0.15f), 0.035f, 4, FieldPalette.Timber, FieldPalette.Ochre);
            overlay.Blob(new Vector3(0f, 1.4f, 0f), new Vector3(0.22f, 0.3f, 0.22f), 7, new Color(0.95f, 0.62f, 0.3f, 0.55f), seed);
            overlay.Blob(new Vector3(0.03f, 1.62f, 0.02f), new Vector3(0.12f, 0.22f, 0.12f), 6, new Color(1f, 0.82f, 0.5f, 0.45f), seed + 1);
        }

        // The board of ranked plaques on two posts under a small roof; length metres along x.
        private static void PlaqueBoard(FieldMeshBuilder m, float length, int seed)
        {
            foreach (float x in new[] { -length * 0.5f, length * 0.5f })
                m.Box(new Vector3(x, 1.2f, 0f), new Vector3(0.16f, 2.4f, 0.16f), FieldPalette.Timber);
            m.Box(new Vector3(0f, 1.55f, 0f), new Vector3(length, 1.3f, 0.1f), V(FieldPalette.Timber, seed, 0.04f));
            m.Gable(new Vector3(0f, 2.3f, 0f), length + 0.5f, 0.6f, 0.22f, FieldPalette.Roof, FieldPalette.Roof);
            // Thirteen plaques in two rows, each with an ink number.
            for (int i = 0; i < 13; i++)
            {
                int row = i < 7 ? 0 : 1;
                int col = row == 0 ? i : i - 7;
                int count = row == 0 ? 7 : 6;
                float x = -length * 0.5f + 0.35f + (length - 0.7f) * (col + 0.5f) / count;
                float y = row == 0 ? 1.85f : 1.25f;
                m.Box(new Vector3(x, y, 0.07f), new Vector3(0.36f, 0.48f, 0.04f), V(FieldPalette.Paper, seed + i, 0.05f));
                m.Box(new Vector3(x, y + 0.05f, 0.095f), new Vector3(0.12f, 0.24f, 0.01f), FieldPalette.Ink);
            }
        }

        // The instructor's stone platform, a step on its front.
        private static void Platform(FieldMeshBuilder m)
        {
            m.Box(new Vector3(0f, 0.3f, 0f), new Vector3(5.2f, 0.6f, 2.6f), FieldPalette.StoneDark);
            m.Box(new Vector3(0f, 0.62f, 0f), new Vector3(5.3f, 0.06f, 2.7f), FieldPalette.Stone);
            m.Box(new Vector3(0f, 0.15f, -1.45f), new Vector3(2f, 0.3f, 0.3f), FieldPalette.Stone);
            m.Box(new Vector3(0f, 0.66f, 0.5f), new Vector3(1.2f, 0.05f, 0.9f), FieldPalette.Thatch);
        }

        // Iron bars between two rails, length metres along x.
        private static void Bars(FieldMeshBuilder m, float length)
        {
            m.Box(new Vector3(0f, 0.08f, 0f), new Vector3(length, 0.16f, 0.16f), FieldPalette.StoneDark);
            m.Box(new Vector3(0f, 2.3f, 0f), new Vector3(length, 0.14f, 0.14f), FieldPalette.Shadow);
            m.Box(new Vector3(0f, 1.2f, 0f), new Vector3(length, 0.06f, 0.08f), FieldPalette.Shadow);
            int count = Mathf.RoundToInt(length / 0.16f);
            for (int i = 0; i <= count; i++)
                m.Box(new Vector3(-length * 0.5f + length * i / count, 1.2f, 0f), new Vector3(0.035f, 2.2f, 0.035f), FieldPalette.Shadow);
        }

        // Stone steps rising toward local +z into a dark opening.
        private static void Stairs(FieldMeshBuilder m)
        {
            for (int i = 0; i < 6; i++)
                m.Box(new Vector3(0f, 0.12f + i * 0.24f, 0.5f + i * 0.32f), new Vector3(1.7f, 0.24f + i * 0.48f, 0.32f), V(FieldPalette.Stone, i, 0.05f));
            m.Box(new Vector3(0f, 2.1f, 2.5f), new Vector3(1.6f, 2.6f, 0.1f), FieldPalette.Shadow);
            foreach (float x in new[] { -0.95f, 0.95f })
                m.Box(new Vector3(x, 1.5f, 1.4f), new Vector3(0.2f, 3f, 2.4f), FieldPalette.StoneDark);
        }

        // The jail's door in a cliff face: a stone frame, a dark mouth, steps going down. Faces local +z.
        private static void JailDoor(FieldMeshBuilder m)
        {
            m.Box(new Vector3(0f, 1.2f, -0.35f), new Vector3(2.2f, 2.4f, 0.6f), FieldPalette.Shadow);
            foreach (float x in new[] { -1.25f, 1.25f })
                m.Box(new Vector3(x, 1.25f, 0f), new Vector3(0.4f, 2.5f, 0.5f), FieldPalette.StoneDark);
            m.Box(new Vector3(0f, 2.65f, 0f), new Vector3(3f, 0.4f, 0.6f), FieldPalette.StoneDark);
            Sign(m, new Vector3(0f, 2.65f, 0.32f), 1.2f, 0.3f, 2);
            for (int i = 0; i < 3; i++)
                m.Box(new Vector3(0f, 0.02f - i * 0.18f, -0.1f - i * 0.28f), new Vector3(2f, 0.08f, 0.28f), V(FieldPalette.Stone, i, 0.05f));
        }

        // ------------------------------------------------------------------ 화산

        private static readonly Color BlossomRed = FieldPalette.Hex(0xB8807F);
        private static readonly Color BlossomPale = FieldPalette.Hex(0xE2CEC9);

        // A plum tree in blossom: a crooked trunk splitting into bare dark branches, clusters of
        // flowers along them, a few petals fallen round its foot.
        private static void Plum(FieldMeshBuilder m, FieldMeshBuilder overlay, int seed, int tone)
        {
            Color bark = FieldPalette.Hex(0x3E3632);
            Color flower = tone % 2 == 0 ? BlossomRed : BlossomPale;
            var fork = new Vector3((H(seed, 1) - 0.5f) * 0.4f, 1.3f, (H(seed, 2) - 0.5f) * 0.3f);
            m.Rod(Vector3.zero, fork, 0.17f, 6, bark, bark);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.57f + H(seed, i + 3) * 0.9f;
                var mid = fork + new Vector3(Mathf.Sin(a) * 0.7f, 0.7f + H(seed, i + 8) * 0.4f, Mathf.Cos(a) * 0.55f);
                var tip = mid + new Vector3(Mathf.Sin(a + 0.6f) * 0.8f, 0.55f + H(seed, i + 12) * 0.5f, Mathf.Cos(a + 0.6f) * 0.6f);
                m.Rod(fork, mid, 0.09f, 5, bark, bark);
                m.Rod(mid, tip, 0.05f, 4, bark, bark);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 c = Vector3.Lerp(mid, tip, 0.3f + k * 0.35f) + new Vector3((H(seed, i * 9 + k) - 0.5f) * 0.4f, 0.05f, (H(seed, i * 7 + k) - 0.5f) * 0.4f);
                    float rr = 0.32f + 0.16f * H(seed, i * 5 + k);
                    m.Blob(c, new Vector3(rr, rr * 0.75f, rr), 6, V(flower, seed + i * 3 + k, 0.08f), seed + i * 3 + k);
                }
            }
            for (int i = 0; i < 7; i++)
            {
                float a = H(seed, 40 + i) * 6.28f, d = 0.4f + H(seed, 50 + i) * 1.1f;
                overlay.Disc(new Vector3(Mathf.Sin(a) * d, 0.03f, Mathf.Cos(a) * d), 0.06f + 0.04f * H(seed, 60 + i), 5, new Color(flower.r, flower.g, flower.b, 0.85f));
            }
        }

        // A mountain pine: a leaning trunk and flat tiers of needles.
        private static void Pine(FieldMeshBuilder m, int seed)
        {
            float lean = (H(seed, 1) - 0.5f) * 0.6f;
            var top = new Vector3(lean, 4.2f, (H(seed, 2) - 0.5f) * 0.4f);
            m.Rod(Vector3.zero, top, 0.2f, 6, FieldPalette.Timber, FieldPalette.Timber);
            for (int i = 0; i < 4; i++)
            {
                float y = 2.2f + i * 0.75f;
                Vector3 at = Vector3.Lerp(Vector3.zero, top, y / 4.2f) + new Vector3((H(seed, i + 5) - 0.5f) * 0.5f, 0f, (H(seed, i + 9) - 0.5f) * 0.5f);
                float r = 1.6f - i * 0.3f;
                m.Cylinder(at, r, 0.45f, 7, V(i % 2 == 0 ? FieldPalette.Foliage : FieldPalette.FoliageLight, seed + i, 0.06f), r * 0.45f);
            }
        }

        // A stone lantern: base, post, a light box with a paper window, a little roof.
        private static void StoneLantern(FieldMeshBuilder m, FieldMeshBuilder overlay)
        {
            m.Box(new Vector3(0f, 0.12f, 0f), new Vector3(0.6f, 0.24f, 0.6f), FieldPalette.StoneDark);
            m.Cylinder(new Vector3(0f, 0.24f, 0f), 0.13f, 0.7f, 8, FieldPalette.Stone);
            m.Box(new Vector3(0f, 0.98f, 0f), new Vector3(0.5f, 0.08f, 0.5f), FieldPalette.Stone);
            m.Box(new Vector3(0f, 1.2f, 0f), new Vector3(0.38f, 0.36f, 0.38f), FieldPalette.Stone);
            foreach (float z in new[] { 0.195f, -0.195f })
                m.Box(new Vector3(0f, 1.2f, z), new Vector3(0.2f, 0.2f, 0.01f), FieldPalette.Paper);
            m.Gable(new Vector3(0f, 1.38f, 0f), 0.62f, 0.62f, 0.2f, FieldPalette.StoneDark, FieldPalette.StoneDark);
            m.Cylinder(new Vector3(0f, 1.58f, 0f), 0.05f, 0.12f, 6, FieldPalette.StoneDark, 0.02f);
        }

        // The back-yard wall: plaster on a stone footing under a tiled cap; length metres along x.
        private static void Wall(FieldMeshBuilder m, float length, int seed)
        {
            float h = FieldPropShapes.WallHeight;
            m.Box(new Vector3(0f, 0.25f, 0f), new Vector3(length, 0.5f, 0.56f), FieldPalette.StoneDark);
            m.Box(new Vector3(0f, 0.5f + (h - 0.75f) * 0.5f, 0f), new Vector3(length, h - 0.75f, 0.46f), V(FieldPalette.Plaster, seed, 0.03f));
            for (float x = -length * 0.5f + 1.4f; x < length * 0.5f - 0.5f; x += 2.8f)
                m.Box(new Vector3(x, 0.5f + (h - 0.75f) * 0.5f, 0f), new Vector3(0.14f, h - 0.75f, 0.5f), FieldPalette.Timber);
            m.Box(new Vector3(0f, h - 0.2f, 0f), new Vector3(length + 0.04f, 0.14f, 0.6f), FieldPalette.Timber);
            m.Gable(new Vector3(0f, h - 0.13f, 0f), length + 0.2f, 0.8f, 0.2f, FieldPalette.Roof, FieldPalette.Roof);
            for (float x = -length * 0.5f + 0.3f; x < length * 0.5f; x += 0.62f)
                m.Box(new Vector3(x, h + 0.0f, 0f), new Vector3(0.09f, 0.08f, 0.84f), FieldPalette.RoofLight);
        }

        // ------------------------------------------------------------------ people

        // A simple figure for merchants and passers-by: a robe, a head, a topknot or a straw hat.
        public static void Person(FieldMeshBuilder m, int tone)
        {
            Color robe = V(FieldPalette.ClothOf(tone), tone * 13, 0.05f);
            Color skin = FieldPalette.Hex(0xC9AE8E);
            m.Cylinder(Vector3.zero, 0.27f, 0.95f, 8, robe, 0.2f, false);
            m.Cylinder(new Vector3(0f, 0.95f, 0f), 0.22f, 0.42f, 8, robe, 0.16f);
            m.Cylinder(new Vector3(0f, 0.86f, 0f), 0.235f, 0.09f, 8, FieldPalette.Timber, 0.225f, false);
            foreach (float x in new[] { -0.27f, 0.27f })
                m.Box(new Vector3(x, 1.05f, 0.03f), new Vector3(0.11f, 0.6f, 0.13f), Quaternion.Euler(-8f, 0f, x > 0f ? -7f : 7f), robe);
            m.Blob(new Vector3(0f, 1.52f, 0f), new Vector3(0.16f, 0.18f, 0.16f), 8, skin, tone);
            if (tone % 2 == 1)
            {
                m.Cylinder(new Vector3(0f, 1.62f, 0f), 0.36f, 0.16f, 10, FieldPalette.Thatch, 0.03f);
            }
            else
            {
                m.Blob(new Vector3(0f, 1.62f, -0.03f), new Vector3(0.165f, 0.11f, 0.17f), 8, FieldPalette.Ink, tone + 5);
                m.Blob(new Vector3(0f, 1.76f, -0.05f), new Vector3(0.07f, 0.07f, 0.07f), 6, FieldPalette.Ink, tone + 6);
            }
        }
    }
}
