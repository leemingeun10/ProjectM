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
            DistantTree(t);
            treeMesh = Own(t.ToMesh("BackdropTree"));

            Scatter(map, root.localToWorldMatrix);
            houseBatches = new Matrix4x4[HouseKinds][];
            for (int i = 0; i < HouseKinds; i++)
            {
                houseBatches[i] = houses[i].ToArray();
                HouseCount += houses[i].Count;
                TriangleCount += houses[i].Count * houseMeshes[i].triangles.Length / 3;
            }
            treeBatch = trees.ToArray();
            TriangleCount += trees.Count * treeMesh.triangles.Length / 3;

            // Fields and field walls in front and around, merged into one mesh.
            var m = new FieldMeshBuilder();
            Fields(m, map);
            Add("Fields", root, m, lit);

            // Mountains and mist: unlit, with colours already washed toward the sky, so the
            // scene's fog does not swallow them whole.
            Material far = Own(new Material(glowShader) { name = "FieldFar" });
            far.SetFloat(FogId, 0f);
            m.Clear();
            Mountains(m, map);
            Add("Mountains", root, m, far);
        }

        private void Add(string name, Transform root, FieldMeshBuilder m, Material material)
        {
            if (m.IsEmpty)
                return;
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = Own(m.ToMesh(name));
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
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

            Range(m, start + 150f, 46f, 0.55f, Color.Lerp(new Color(0.5f, 0.56f, 0.62f), map.Look.SkyHorizon, 0.62f), mist, 31);
            Range(m, start + 100f, 28f, 0.6f, Color.Lerp(new Color(0.47f, 0.53f, 0.59f), map.Look.SkyHorizon, 0.4f), mist, 17);
            Range(m, start + 58f, 15f, 0.7f, Color.Lerp(new Color(0.42f, 0.48f, 0.53f), map.Look.SkyHorizon, 0.2f), mist, 5);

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
