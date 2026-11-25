using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Client.Field
{
    // What lies around a walkable map: the neighbouring houses and trees beyond its edges and
    // on the river's far bank, low fields in front (nothing tall stands south of the ways), and
    // three ranges of mountains rising out of the mist.
    //
    // The houses and trees are a few shared meshes drawn with GPU instancing (one draw per
    // mesh, no objects). Nothing here is walked on or bumped into.
    public sealed class FieldBackdrop : IDisposable
    {
        private const int HouseKinds = 3;
        private static readonly int FogId = Shader.PropertyToID("_Fog");

        private readonly Mesh[] houseMeshes = new Mesh[HouseKinds];
        private readonly List<Matrix4x4>[] houses = new List<Matrix4x4>[HouseKinds];
        private Matrix4x4[][] houseBatches;
        private readonly Mesh treeMesh;
        // Valley maps: fallen rock along the foot of the cliffs.
        private Mesh boulderMesh;
        private readonly List<Matrix4x4> boulders = new List<Matrix4x4>();
        private Matrix4x4[] boulderBatch = new Matrix4x4[0];
        private readonly List<Matrix4x4> trees = new List<Matrix4x4>();
        private Matrix4x4[] treeBatch;
        private readonly Material lit;
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly Bounds bounds;

        public int TriangleCount { get; private set; }
        public int HouseCount { get; private set; }
        public int TreeCount => trees.Count;

        public FieldBackdrop(FieldMap map, Transform root, Material lit, Shader glowShader)
        {
            this.lit = lit;
            bounds = new Bounds(root.position, new Vector3(700f, 200f, 700f));

            for (int i = 0; i < HouseKinds; i++)
            {
                var b = new FieldMeshBuilder();
                DistantHouse(b, i);
                houseMeshes[i] = Own(b.ToMesh($"BackdropHouse{i}"));
                houses[i] = new List<Matrix4x4>();
            }
            var t = new FieldMeshBuilder();
            bool valley = map.Setting == FieldSetting.Valley || map.Setting == FieldSetting.Mountain;
            if (valley)
                DistantPine(t);
            else
                DistantTree(t);
            treeMesh = Own(t.ToMesh("BackdropTree"));

            var m = new FieldMeshBuilder();
            if (valley)
            {
                var r = new FieldMeshBuilder();
                r.Blob(new Vector3(0f, 0.35f, 0f), new Vector3(1f, 0.7f, 0.85f), 7, FieldPalette.Stone, 5, false);
                r.Blob(new Vector3(0.7f, 0.2f, 0.4f), new Vector3(0.55f, 0.4f, 0.5f), 6, FieldPalette.StoneDark, 9, false);
                boulderMesh = Own(r.ToMesh("BackdropBoulder"));
                // Cliffs on both sides and across the head, pines along their tops, the jail's
                // block of rock cut open.
                Cliffs(m, map, root.localToWorldMatrix);
                Add("Cliffs", root, m, lit, true);
                m.Clear();
                Cutaway(m, map);
                Add("JailRock", root, m, lit, true);
            }
            else
            {
                Scatter(map, root.localToWorldMatrix);
            }
            houseBatches = new Matrix4x4[HouseKinds][];
            for (int i = 0; i < HouseKinds; i++)
            {
                houseBatches[i] = houses[i].ToArray();
                HouseCount += houses[i].Count;
                TriangleCount += houses[i].Count * houseMeshes[i].triangles.Length / 3;
            }
            treeBatch = trees.ToArray();
            TriangleCount += trees.Count * treeMesh.triangles.Length / 3;
            boulderBatch = boulders.ToArray();
            if (boulderMesh != null)
                TriangleCount += boulders.Count * boulderMesh.triangles.Length / 3;

            // Fields and field walls in front and around, merged into one mesh.
            if (!valley)
            {
                m.Clear();
                Fields(m, map);
                Add("Fields", root, m, lit);
            }

            // Mountains and mist: unlit, with colours already washed toward the sky, so the
            // scene's fog does not swallow them whole.
            Material far = Own(new Material(glowShader) { name = "FieldFar" });
            far.SetFloat(FogId, 0f);
            m.Clear();
            Mountains(m, map);
            Add("Mountains", root, m, far);
        }

        private void Add(string name, Transform root, FieldMeshBuilder m, Material material, bool castShadows = false)
        {
            if (m.IsEmpty)
                return;
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = Own(m.ToMesh(name));
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            TriangleCount += m.TriangleCount;
        }

        // Draws the instanced houses and trees for one camera. Call every frame the map shows.
        public void Render(Camera camera)
        {
            var parameters = new RenderParams(lit)
            {
                camera = camera,
                worldBounds = bounds,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
            };
            for (int i = 0; i < HouseKinds; i++)
            {
                if (houseBatches[i].Length > 0)
                    Graphics.RenderMeshInstanced(parameters, houseMeshes[i], 0, houseBatches[i]);
            }
            if (treeBatch.Length > 0)
                Graphics.RenderMeshInstanced(parameters, treeMesh, 0, treeBatch);
            if (boulderBatch.Length > 0)
                Graphics.RenderMeshInstanced(parameters, boulderMesh, 0, boulderBatch);
        }

        // Rows of houses with trees between them: west and east of the map, and along the far
        // bank. Never south of it, and never in the river.
        private void Scatter(FieldMap map, Matrix4x4 toWorld)
        {
            Rect inner = map.Bounds(6.5f);
            bool river = !float.IsPositiveInfinity(map.WaterFromZ);
            float nearBank = river ? map.WaterFromZ - 3.5f : 60f;
            float farBank = river ? map.WaterFromZ + map.RiverWidth + 4f : 70f;

            var taken = new List<Vector3>();
            bool Free(float x, float z, float spacing)
            {
                foreach (Vector3 p in taken)
                {
                    if ((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) < (spacing + p.y) * (spacing + p.y) * 0.25f)
                        return false;
                }
                return true;
            }
            void House(float x, float z, int seed)
            {
                if (!Free(x, z, 7.5f))
                    return;
                taken.Add(new Vector3(x, 7.5f, z));
                int kind = seed % HouseKinds;
                float scale = 0.9f + FieldMeshBuilder.Hash(seed, 5) * 0.35f;
                float yaw = (seed % 4) * 90f + (FieldMeshBuilder.Hash(seed, 6) - 0.5f) * 14f;
                houses[kind].Add(toWorld * Matrix4x4.TRS(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f), new Vector3(scale, 0.9f + FieldMeshBuilder.Hash(seed, 7) * 0.3f, scale)));
            }
            void Tree(float x, float z, int seed)
            {
                if (!Free(x, z, 3.2f))
                    return;
                taken.Add(new Vector3(x, 3.2f, z));
                float scale = 0.8f + FieldMeshBuilder.Hash(seed, 8) * 0.7f;
                trees.Add(toWorld * Matrix4x4.TRS(new Vector3(x, 0f, z), Quaternion.Euler(0f, FieldMeshBuilder.Hash(seed, 9) * 360f, 0f), Vector3.one * scale));
            }

            int n = 0;
            // West and east: streets of houses running away from the map.
            foreach (float side in new[] { -1f, 1f })
            {
                float edge = side < 0f ? inner.xMin : inner.xMax;
                for (int row = 0; row < 7; row++)
                {
                    for (int col = 0; col < 6; col++)
                    {
                        n++;
                        float x = edge + side * (2f + col * 8.5f + FieldMeshBuilder.Hash(n, 1) * 3f);
                        float z = Mathf.Lerp(inner.yMin + 4f, nearBank - 2f, row / 6f) + (FieldMeshBuilder.Hash(n, 2) - 0.5f) * 3f;
                        if (FieldMeshBuilder.Hash(n, 3) < 0.72f)
                            House(x, z, n);
                        else
                            Tree(x, z, n);
                    }
                }
            }
            // The far bank: a line of houses at the water and a scatter behind it.
            for (int i = 0; i < 46; i++)
            {
                n++;
                float x = Mathf.Lerp(-95f, 95f, FieldMeshBuilder.Hash(n, 1));
                float z = farBank + 2f + FieldMeshBuilder.Hash(n, 2) * FieldMeshBuilder.Hash(n, 4) * 46f;
                House(x, z, n);
            }
            // Trees everywhere houses are, thicker toward the edges.
            for (int i = 0; i < 220; i++)
            {
                n++;
                float x = Mathf.Lerp(-100f, 100f, FieldMeshBuilder.Hash(n, 1));
                bool far = FieldMeshBuilder.Hash(n, 3) < 0.45f;
                float z = far ? farBank + 1f + FieldMeshBuilder.Hash(n, 2) * 60f : Mathf.Lerp(inner.yMin + 6f, nearBank, FieldMeshBuilder.Hash(n, 2));
                if (!far && x > inner.xMin && x < inner.xMax)
                    continue;
                Tree(x, z, n);
            }
        }

        // A house seen from afar: plinth, plaster walls with dark posts, a tiled gable roof.
        private static void DistantHouse(FieldMeshBuilder m, int kind)
        {
            float w = kind == 0 ? 6.2f : kind == 1 ? 5f : 7.4f, d = kind == 2 ? 4.2f : 4.8f, wall = kind == 1 ? 3.6f : 2.8f, roof = 1.4f;
            m.Box(new Vector3(0f, wall * 0.5f, 0f), new Vector3(w, wall, d), kind == 1 ? FieldPalette.PlasterDim : FieldPalette.Plaster);
            m.Box(new Vector3(0f, 0.2f, 0f), new Vector3(w + 0.2f, 0.4f, d + 0.2f), FieldPalette.StoneDark);
            foreach (float x in new[] { -w * 0.5f, 0f, w * 0.5f })
            {
                m.Box(new Vector3(x, wall * 0.5f, d * 0.5f + 0.02f), new Vector3(0.2f, wall, 0.1f), FieldPalette.Timber);
                m.Box(new Vector3(x, wall * 0.5f, -d * 0.5f - 0.02f), new Vector3(0.2f, wall, 0.1f), FieldPalette.Timber);
            }
            m.Box(new Vector3(-w * 0.22f, 1f, d * 0.5f + 0.03f), new Vector3(0.95f, 1.8f, 0.06f), FieldPalette.Wood);
            m.Box(new Vector3(w * 0.25f, wall * 0.6f, d * 0.5f + 0.03f), new Vector3(1.1f, 0.8f, 0.06f), FieldPalette.Paper);
            m.Box(new Vector3(w * 0.25f, wall * 0.6f, -d * 0.5f - 0.03f), new Vector3(1.1f, 0.8f, 0.06f), FieldPalette.Paper);
            m.Gable(new Vector3(0f, wall, 0f), w + 1f, d + 1f, roof, FieldPalette.Roof, FieldPalette.PlasterDim);
            m.Box(new Vector3(0f, wall + roof + 0.05f, 0f), new Vector3(w + 1.1f, 0.2f, 0.3f), FieldPalette.RoofLight);
            if (kind == 1)
            {
                // A second, lower roof line marks the upper storey.
                m.Box(new Vector3(0f, wall * 0.55f, d * 0.5f + 0.5f), new Vector3(w + 0.6f, 0.1f, 1.1f), Quaternion.Euler(18f, 0f, 0f), FieldPalette.Roof);
            }
        }

        // A pine clinging to a cliff top: a bare trunk and three flat tiers.
        private static void DistantPine(FieldMeshBuilder m)
        {
            m.Cylinder(Vector3.zero, 0.2f, 3.4f, 5, FieldPalette.Timber, 0.1f, false);
            m.Cylinder(new Vector3(0.2f, 2.2f, 0f), 1.5f, 0.7f, 7, FieldPalette.Foliage, 0.5f);
            m.Cylinder(new Vector3(-0.2f, 2.9f, 0.1f), 1.15f, 0.6f, 7, FieldPalette.FoliageLight, 0.35f);
            m.Cylinder(new Vector3(0.1f, 3.5f, -0.1f), 0.8f, 0.55f, 7, FieldPalette.Foliage, 0.2f);
        }

        // Cliff walls along a polyline of faces (x, z): from each face the rock leans back as it
        // rises, its top is ragged, and a flat top runs away from the valley. outwardSign: -1
        // for the west side (rock lies toward -x), +1 for the east side.
        private static bool OnAFloor(FieldMap map, float x, float z, float margin)
        {
            foreach (FieldZone zone in map.Zones)
            {
                if (zone.Contains(x, z, -margin))
                    return true;
            }
            return false;
        }

        private void CliffSide(FieldMeshBuilder m, FieldMap map, Vector2[] face, float outwardSign, int seed, Matrix4x4 toWorld, bool alongX)
        {
            m.Frame = Matrix4x4.identity;
            var samples = new List<Vector2>();
            for (int i = 0; i + 1 < face.Length; i++)
            {
                float length = Vector2.Distance(face[i], face[i + 1]);
                int steps = Mathf.Max(1, Mathf.RoundToInt(length / 2.2f));
                for (int k = 0; k < steps; k++)
                    samples.Add(Vector2.Lerp(face[i], face[i + 1], k / (float)steps));
            }
            samples.Add(face[face.Length - 1]);

            Vector3 Out(Vector2 p, float o, float y)
                => alongX ? new Vector3(p.x, y, p.y + o * outwardSign) : new Vector3(p.x + o * outwardSign, y, p.y);

            Color rock = FieldPalette.Stone, dark = FieldPalette.StoneDark;
            bool mountain = map.Setting == FieldSetting.Mountain;
            Vector3 prevBase = default, prevLedge = default, prevTop = default, prevBack = default;
            for (int i = 0; i < samples.Count; i++)
            {
                Vector2 p = samples[i];
                float h = 13f + 6f * FieldMeshBuilder.Hash(seed, i) + 3f * Mathf.Sin(i * 0.7f + seed);
                // On a mountain the flanks stand on the hillside and are lower above it.
                float baseY = mountain ? FieldRules.HillsideHeight(map, alongX ? p.y : p.y) : 0f;
                if (mountain)
                    h = 6f + 5f * FieldMeshBuilder.Hash(seed, i) + 2f * Mathf.Sin(i * 0.9f + seed);
                float ledge = h * (0.35f + 0.2f * FieldMeshBuilder.Hash(seed, i + 50));
                float lean = 0.6f + 1.4f * FieldMeshBuilder.Hash(seed, i + 100);
                Vector3 b = Out(p, -0.2f + 0.4f * FieldMeshBuilder.Hash(seed, i + 150), baseY - 0.5f);
                Vector3 l = Out(p, lean * 0.6f, baseY + ledge);
                Vector3 t = Out(p, lean, baseY + h);
                Vector3 back = Out(p, 26f, baseY + h + 1.5f * FieldMeshBuilder.Hash(seed, i + 200));
                if (i > 0)
                {
                    // Faces wind so they look toward the valley.
                    if (outwardSign > 0f && !alongX)
                    {
                        m.GradientQuad(b, l, prevLedge, prevBase, dark, rock);
                        m.GradientQuad(l, t, prevTop, prevLedge, rock, FieldMeshBuilder.Vary(rock, seed + i, 0.07f));
                        m.Quad(t, back, prevBack, prevTop, FieldPalette.EarthDark);
                    }
                    else
                    {
                        m.GradientQuad(prevBase, prevLedge, l, b, dark, rock);
                        m.GradientQuad(prevLedge, prevTop, t, l, rock, FieldMeshBuilder.Vary(rock, seed + i, 0.07f));
                        m.Quad(prevTop, prevBack, back, t, FieldPalette.EarthDark);
                    }
                    // Pines along the top, set back from the edge, in two loose rows.
                    for (int row = 0; row < 2; row++)
                    {
                        if (FieldMeshBuilder.Hash(seed + row * 7, i + 300) > 0.75f)
                            continue;
                        Vector3 at = Vector3.Lerp(t, back, 0.06f + row * 0.3f + 0.25f * FieldMeshBuilder.Hash(seed + row, i + 400));
                        float scale = 0.8f + 0.7f * FieldMeshBuilder.Hash(seed + row, i + 500);
                        trees.Add(toWorld * Matrix4x4.TRS(at, Quaternion.Euler(0f, FieldMeshBuilder.Hash(seed + row, i + 600) * 360f, 0f), Vector3.one * scale));
                    }
                    // Fallen rock at the foot, never on a floor one walks.
                    if (FieldMeshBuilder.Hash(seed, i + 700) < 0.8f)
                    {
                        Vector3 foot = Out(p, -0.9f - 0.9f * FieldMeshBuilder.Hash(seed, i + 800), baseY);
                        if (!OnAFloor(map, foot.x, foot.z, 1.3f))
                            boulders.Add(toWorld * Matrix4x4.TRS(foot, Quaternion.Euler(0f, FieldMeshBuilder.Hash(seed, i + 900) * 360f, 0f), Vector3.one * (0.6f + 0.8f * FieldMeshBuilder.Hash(seed, i + 950))));
                    }
                }
                prevBase = b; prevLedge = l; prevTop = t; prevBack = back;
            }
        }

        private void Cliffs(FieldMeshBuilder m, FieldMap map, Matrix4x4 toWorld)
        {
            if (map.WestCliff.Length > 1)
                CliffSide(m, map, map.WestCliff, -1f, 11, toWorld, false);
            if (map.EastCliff.Length > 1)
                CliffSide(m, map, map.EastCliff, 1f, 23, toWorld, false);
            // Across the head of the valley, between the two sides' last points.
            if (map.WestCliff.Length > 0 && map.EastCliff.Length > 0)
            {
                Vector2 w = map.WestCliff[map.WestCliff.Length - 1], e = map.EastCliff[map.EastCliff.Length - 1];
                CliffSide(m, map, new[] { w + new Vector2(-2f, 0f), e + new Vector2(2f, 0f) }, 1f, 37, toWorld, true);
            }
        }

        // The jail's rock: blocks around the room left open on top (a cutaway), the room's floor
        // and back wall in shadow. The low edge on the south side lets the camera look in.
        private static void Cutaway(FieldMeshBuilder m, FieldMap map)
        {
            Rect r = map.Cutaway;
            if (r.width <= 0f)
                return;
            // The room: the jail zone's floor, widened north over the cells.
            float roomXMin = float.MaxValue, roomXMax = float.MinValue, roomZMin = float.MaxValue, roomZMax = float.MinValue;
            foreach (FieldZone zone in map.Zones)
            {
                foreach (FieldRect f in zone.Rects)
                {
                    if (!r.Contains(new Vector2(f.Center.x, f.Center.y)))
                        continue;
                    roomXMin = Mathf.Min(roomXMin, f.XMin); roomXMax = Mathf.Max(roomXMax, f.XMax);
                    roomZMin = Mathf.Min(roomZMin, f.ZMin); roomZMax = Mathf.Max(roomZMax, f.ZMax);
                }
            }
            if (roomXMin > roomXMax)
                return;
            float cellsTo = roomZMax + 3.8f;
            m.Frame = Matrix4x4.identity;

            void Block(float x0, float x1, float z0, float z1, float height, int seed)
            {
                var c = new Vector3((x0 + x1) * 0.5f, height * 0.5f - 0.6f, (z0 + z1) * 0.5f);
                m.Box(c, new Vector3(x1 - x0, height + 1.2f, z1 - z0), FieldMeshBuilder.Vary(Color.Lerp(FieldPalette.StoneDark, FieldPalette.Shadow, 0.7f), seed, 0.05f));
                // The cut top: the ground above the jail.
                m.Quad(new Vector3(x0, height + 0.62f, z0), new Vector3(x0, height + 0.62f, z1), new Vector3(x1, height + 0.62f, z1), new Vector3(x1, height + 0.62f, z0), FieldPalette.EarthDark);
            }
            Block(r.xMin, r.xMax, cellsTo, r.yMax, 12.5f, 1);                   // behind the cells
            Block(r.xMin, roomXMin, r.yMin, cellsTo, 5.5f, 2);                  // west
            Block(roomXMax, r.xMax, r.yMin, cellsTo, 5.5f, 3);                  // east
            Block(roomXMin, roomXMax, r.yMin, roomZMin, 0.0f, 4);               // the low south edge
            // The cells' floor, darker than the corridor.
            m.Quad(new Vector3(roomXMin, 0.012f, roomZMax), new Vector3(roomXMin, 0.012f, cellsTo), new Vector3(roomXMax, 0.012f, cellsTo), new Vector3(roomXMax, 0.012f, roomZMax), FieldPalette.Shadow);
            // Bands of rock across the back wall, darker toward the floor.
            for (int i = 0; i < 6; i++)
            {
                float y = 0.6f + i * 1.9f + 0.4f * FieldMeshBuilder.Hash(77, i);
                Color band = Color.Lerp(FieldPalette.Shadow, FieldPalette.StoneDark, i / 6f);
                m.Box(new Vector3((roomXMin + roomXMax) * 0.5f, y, cellsTo - 0.03f), new Vector3(roomXMax - roomXMin + 6f, 0.5f + 0.5f * FieldMeshBuilder.Hash(78, i), 0.06f), band);
            }
        }

        private static void DistantTree(FieldMeshBuilder m)
        {
            m.Cylinder(Vector3.zero, 0.24f, 2.4f, 5, FieldPalette.Timber, 0.13f, false);
            m.Blob(new Vector3(0f, 3.5f, 0f), new Vector3(1.5f, 1.2f, 1.5f), 6, FieldPalette.Foliage, 1);
            m.Blob(new Vector3(0.9f, 2.9f, 0.3f), new Vector3(1f, 0.8f, 1f), 6, FieldPalette.FoliageLight, 2);
            m.Blob(new Vector3(-0.8f, 3f, -0.4f), new Vector3(1.05f, 0.85f, 1.05f), 6, FieldPalette.Foliage, 3);
        }

        // South of the ways the land stays low: vegetable beds, low earth banks, stones, a path.
        private static void Fields(FieldMeshBuilder m, FieldMap map)
        {
            Rect inner = map.Bounds(0f);
            float z1 = inner.yMin - 1.4f;
            int seed = 500;
            for (float x = inner.xMin - 14f; x < inner.xMax + 14f; x += 6.4f)
            {
                for (float z = z1 - 4.2f; z > z1 - 20f; z -= 5.6f)
                {
                    seed++;
                    if (FieldMeshBuilder.Hash(seed, 1) < 0.25f)
                        continue;
                    float w = 4.8f + FieldMeshBuilder.Hash(seed, 2), d = 3.8f + FieldMeshBuilder.Hash(seed, 3);
                    Color soil = FieldMeshBuilder.Vary(FieldPalette.EarthDark, seed, 0.06f);
                    m.Box(new Vector3(x, 0f, z), new Vector3(w, 0.1f, d), soil);
                    // Rows of greens along x.
                    int rows = 5;
                    for (int r = 0; r < rows; r++)
                    {
                        float rz = z - d * 0.5f + (r + 0.5f) * d / rows;
                        m.Box(new Vector3(x, 0.1f, rz), new Vector3(w - 0.4f, 0.14f, 0.3f), FieldMeshBuilder.Vary(seed % 3 == 0 ? FieldPalette.Thatch : FieldPalette.FoliageLight, seed + r, 0.1f));
                    }
                }
            }
            // A cart track running along the field walls.
            m.Frame = Matrix4x4.identity;
            m.Quad(new Vector3(inner.xMin - 30f, -0.02f, z1 - 2.6f), new Vector3(inner.xMin - 30f, -0.02f, z1 - 0.2f),
                new Vector3(inner.xMax + 30f, -0.02f, z1 - 0.2f), new Vector3(inner.xMax + 30f, -0.02f, z1 - 2.6f), FieldPalette.Earth);
            for (int i = 0; i < 26; i++)
            {
                float x = Mathf.Lerp(inner.xMin - 20f, inner.xMax + 20f, FieldMeshBuilder.Hash(900 + i, 1));
                float z = z1 - 2.8f - FieldMeshBuilder.Hash(900 + i, 2) * 14f;
                m.Blob(new Vector3(x, 0.08f, z), new Vector3(0.3f, 0.2f, 0.26f), 5, FieldMeshBuilder.Vary(FieldPalette.Stone, i, 0.1f), i, false);
            }
        }

        // Three ranges beyond the far bank, each paler and taller than the one before, their feet
        // lost in mist; a band of mist lies on the water in front of them.
        private static void Mountains(FieldMeshBuilder m, FieldMap map)
        {
            bool river = !float.IsPositiveInfinity(map.WaterFromZ);
            float start = river ? map.WaterFromZ + map.RiverWidth : 60f;
            Color mist = new Color(map.Look.Fog.r, map.Look.Fog.g, map.Look.Fog.b, 0f);

            float tall = map.Setting == FieldSetting.Mountain ? 1.7f : 1f;
            Range(m, start + 150f, 46f * tall, 0.55f, Color.Lerp(new Color(0.5f, 0.56f, 0.62f), map.Look.SkyHorizon, 0.62f), mist, 31);
            Range(m, start + 100f, 28f * tall, 0.6f, Color.Lerp(new Color(0.47f, 0.53f, 0.59f), map.Look.SkyHorizon, 0.4f), mist, 17);
            Range(m, start + 58f, 15f * tall, 0.7f, Color.Lerp(new Color(0.42f, 0.48f, 0.53f), map.Look.SkyHorizon, 0.2f), mist, 5);

            if (river)
            {
                // Mist on the water near the far bank.
                float z = start - 4f;
                Color thick = new Color(map.Look.Fog.r, map.Look.Fog.g, map.Look.Fog.b, 0.55f);
                m.Quad(new Vector3(-260f, -0.4f, z), new Vector3(-260f, 3f, z), new Vector3(260f, 3f, z), new Vector3(260f, -0.4f, z), thick);
                MistBand(m, z, 3f, 9f, thick, mist);
            }
        }

        private static void MistBand(FieldMeshBuilder m, float z, float y0, float y1, Color bottom, Color top)
            => m.GradientQuad(new Vector3(-260f, y0, z), new Vector3(260f, y0, z), new Vector3(260f, y1, z), new Vector3(-260f, y1, z), bottom, top);

        // One range: a jagged ridge line along x at depth z, solid at the top, see-through at the foot.
        private static void Range(FieldMeshBuilder m, float z, float height, float roughness, Color color, Color mist, int seed)
        {
            const float half = 330f;
            const int segments = 96;
            Vector3 previousTop = default, previousFoot = default, previousMid = default;
            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float x = Mathf.Lerp(-half, half, u);
                float ridge = 0.5f + 0.28f * Mathf.Sin(u * 9.1f + seed) + 0.16f * Mathf.Sin(u * 23.7f + seed * 1.7f) + 0.1f * Mathf.Sin(u * 61f + seed * 0.3f);
                float jag = (FieldMeshBuilder.Hash(seed, i) - 0.5f) * roughness * 0.35f;
                float y = height * Mathf.Clamp(ridge + jag, 0.16f, 1.2f);
                var top = new Vector3(x, y, z);
                var mid = new Vector3(x, y * 0.45f, z);
                var foot = new Vector3(x, -1f, z);
                if (i > 0)
                {
                    m.GradientQuad(previousMid, mid, top, previousTop, color, color);
                    m.GradientQuad(previousFoot, foot, mid, previousMid, mist, color);
                }
                previousTop = top;
                previousMid = mid;
                previousFoot = foot;
            }
        }

        private T Own<T>(T item) where T : UnityEngine.Object
        {
            owned.Add(item);
            return item;
        }

        public void Dispose()
        {
            foreach (UnityEngine.Object item in owned)
            {
                if (item == null)
                    continue;
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(item);
                else
                    UnityEngine.Object.DestroyImmediate(item);
            }
            owned.Clear();
        }
    }
}
