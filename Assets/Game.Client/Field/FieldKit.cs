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
        public static readonly Color Ink = Hex(0x262A2E);
        public static readonly Color Jade = Hex(0x0E9C84);

        public static Color Of(FieldGround ground)
        {
            switch (ground)
            {
                case FieldGround.Paving: return Paving;
                case FieldGround.Sand: return Sand;
                case FieldGround.Planks: return Planks;
                default: return Earth;
            }
        }

        public static Color Hex(int rgb)
            => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }

    // Draws the map's pieces into a mesh builder. (Blockout: every piece is a plain block of its
    // shape; the detailed pieces replace these.)
    public static class FieldKit
    {
        public static void Floor(FieldMeshBuilder m, FieldRect r)
        {
            m.Frame = Matrix4x4.identity;
            Color c = FieldPalette.Of(r.Ground);
            m.Quad(new Vector3(r.XMin, r.Y0, r.ZMin), new Vector3(r.XMin, r.Y1, r.ZMax),
                new Vector3(r.XMax, r.Y1, r.ZMax), new Vector3(r.XMax, r.Y0, r.ZMin), c);
        }

        public static void Building(FieldMeshBuilder m, FieldBuilding b, float ground)
        {
            m.Place(b.X, ground, b.Z);
            m.Box(new Vector3(0f, b.WallHeight * 0.5f, 0f), new Vector3(b.W, b.WallHeight, b.D), FieldPalette.Plaster);
            bool alongX = FieldOcclusion.RidgeAlongX(b);
            if (!alongX)
                m.Place(b.X, ground, b.Z, 90f);
            float e = FieldOcclusion.Eaves * 2f;
            m.Gable(new Vector3(0f, b.WallHeight, 0f), (alongX ? b.W : b.D) + e, (alongX ? b.D : b.W) + e, b.RoofHeight, FieldPalette.Roof, FieldPalette.PlasterDim);
        }

        public static void Prop(FieldMeshBuilder m, FieldProp p, float ground)
        {
            FieldShape s = p.Shape;
            m.Place(p.X, ground, p.Z, p.Yaw);
            if (s.IsEmpty)
                m.Disc(new Vector3(0f, 0.02f, 0f), 0.7f * p.Size, 10, FieldPalette.EarthDark);
            else if (s.IsCircle)
                m.Cylinder(Vector3.zero, s.Radius, s.Height, 10, FieldPalette.Wood);
            else
                m.Box(new Vector3(0f, s.Height * 0.5f, 0f), new Vector3(s.HalfX * 2f, s.Height, s.HalfZ * 2f), FieldPalette.Wood);
        }

        // A fence across a way in, built around the origin along x; length in metres.
        public static void Gate(FieldMeshBuilder m, float length)
        {
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 1.2f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float x = Mathf.Lerp(-length * 0.5f, length * 0.5f, i / (float)(posts - 1));
                m.Box(new Vector3(x, 0.6f, 0f), new Vector3(0.14f, 1.2f, 0.14f), FieldPalette.Timber);
            }
            m.Box(new Vector3(0f, 0.95f, 0f), new Vector3(length, 0.1f, 0.08f), FieldPalette.Wood);
            m.Box(new Vector3(0f, 0.5f, 0f), new Vector3(length, 0.1f, 0.08f), FieldPalette.Wood);
        }
    }
}
