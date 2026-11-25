using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Client.Field
{
    // The 3D map, assembled in code from a FieldMap: a rig of its own far from the battle stage
    // (nothing here touches the battle's set, camera or fighters). The map's (x, z) are this
    // rig's local x and z.
    //
    // Static pieces are merged into a few meshes per zone that share one material. Each building keeps a
    // mesh and a material of its own so it alone can be drawn see-through when it hides the
    // protagonist; each gate is its own object so it can sink away when its zone opens.
    public sealed class FieldWorld : IDisposable
    {
        public static readonly Vector3 Origin = new Vector3(-700f, 0f, 500f);
        private const float GateSinkSeconds = 0.9f;
        private const float GateSinkDepth = 1.5f;
        // The river's surface, below the banks.
        public const float WaterLevel = -0.5f;
        private static readonly int FadeId = Shader.PropertyToID("_Fade");

        private sealed class BuildingView
        {
            public Material Material;
            public float Opacity = 1f;
        }

        private sealed class PersonView
        {
            public Transform Transform;
            public float Yaw;
            public float Phase;
        }

        private sealed class GateView
        {
            public FieldGate Gate;
            public GameObject Object;
            public float Height;
            // 0 = standing, 1 = sunk away.
            public float Sunk;
        }

        public readonly FieldMap Map;
        public readonly GameObject Root;
        private readonly Material lit;
        // See-through bits: steam, strokes on the water.
        private readonly Material soft;
        private readonly List<PersonView> people = new List<PersonView>();
        private readonly Dictionary<int, Mesh> personMeshes = new Dictionary<int, Mesh>();
        private readonly Dictionary<int, int> personTriangles = new Dictionary<int, int>();
        private float time;
        private readonly Shader glowShader;
        private FieldBackdrop backdrop;

        public FieldBackdrop Backdrop => backdrop;
        private readonly List<BuildingView> buildings = new List<BuildingView>();
        private readonly List<GateView> gates = new List<GateView>();
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly List<int> hiding = new List<int>();
        private int cleared = -1;

        public Transform Transform => Root.transform;
        public Matrix4x4 ToWorld => Root.transform.localToWorldMatrix;
        public Material LitMaterial => lit;
        public int TriangleCount { get; private set; }

        public FieldWorld(FieldMap map, Shader litShader, Shader glowShader)
        {
            Map = map;
            Root = new GameObject($"FieldWorld {map.ChapterLabel}");
            Root.transform.position = Origin;

            lit = Own(new Material(litShader) { name = "FieldLit", enableInstancing = true });
            lit.SetTexture("_Detail", Own(DetailTexture()));
            soft = Own(new Material(glowShader) { name = "FieldSoft" });
            this.glowShader = glowShader;

            Build();
        }

        private void Build()
        {
            var m = new FieldMeshBuilder();
            var overlay = new FieldMeshBuilder();

            FieldKit.Terrain(m, overlay, Map);
            if (Map.Setting == FieldSetting.Mountain)
                FieldKit.Hillside(m, Map);
            AddMesh("Terrain", m, lit, castShadows: false);

            // Floors zone by zone; a zone with a ramp up to a raised deck gets its bridge.
            for (int i = 0; i < Map.Zones.Length; i++)
            {
                FieldZone zone = Map.Zones[i];
                m.Clear();
                FieldRect ramp = null, deck = null;
                for (int k = 0; k < zone.Rects.Length; k++)
                {
                    FieldRect r = zone.Rects[k];
                    FieldKit.Floor(m, r, i * 10 + k);
                    if (r.IsSlope)
                        ramp = r;
                    else if (r.Y0 > 0.5f)
                        deck = r;
                }
                AddMesh($"Floor {zone.Id}", m, lit, castShadows: false);
                // Only a river town's raised deck is a bridge (a mountain path also climbs to raised floors).
                if (ramp != null && deck != null && !float.IsPositiveInfinity(Map.WaterFromZ))
                {
                    m.Clear();
                    FieldKit.Bridge(m, ramp, deck, Map.WaterFromZ + Map.RiverWidth + 1.5f, WaterLevel);
                    AddMesh($"Bridge {zone.Id}", m, lit, castShadows: true);
                }
            }

            // Props merged per zone (each goes with the zone it stands in or nearest to), so a
            // zone off screen is one mesh to cull. People stand apart: they move a little.
            var perZone = new FieldMeshBuilder[Map.Zones.Length];
            for (int i = 0; i < perZone.Length; i++)
                perZone[i] = new FieldMeshBuilder();
            foreach (FieldProp p in Map.Props)
            {
                float y = p.Kind == FieldPropKind.Boat && p.Z > Map.WaterFromZ + 0.5f ? WaterLevel - 0.1f : FieldRules.GroundAt(Map, p.X, p.Z);
                if (p.Kind == FieldPropKind.Person)
                    AddPerson(p, y);
                else
                    FieldKit.Prop(perZone[NearestZone(p.X, p.Z)], overlay, p, y);
            }
            for (int i = 0; i < perZone.Length; i++)
                AddMesh($"Props {Map.Zones[i].Id}", perZone[i], lit, castShadows: true);

            foreach (FieldBuilding b in Map.Buildings)
            {
                m.Clear();
                FieldKit.Building(m, overlay, b, FieldRules.GroundAt(Map, b.X, b.Z));
                var view = new BuildingView { Material = Own(new Material(lit) { name = $"FieldLit {b.Kind}" }) };
                AddMesh($"Building {b.Kind} {b.Seed}", m, view.Material, castShadows: true);
                buildings.Add(view);
            }

            foreach (FieldGate gate in Map.Gates)
            {
                m.Clear();
                Vector2 span = gate.To - gate.From;
                FieldKit.Gate(m, span.magnitude);
                GameObject go = AddMesh($"Gate {gate.OpenAfter}", m, lit, castShadows: true);
                Vector2 mid = (gate.From + gate.To) * 0.5f;
                float height = FieldRules.HeightAt(Map, mid.x, mid.y);
                go.transform.localPosition = new Vector3(mid.x, height, mid.y);
                // The fence is built along x.
                go.transform.localRotation = Quaternion.Euler(0f, Mathf.Atan2(span.x, span.y) * Mathf.Rad2Deg - 90f, 0f);
                gates.Add(new GateView { Gate = gate, Object = go, Height = height });
            }

            AddMesh("Overlay", overlay, soft, castShadows: false);

            backdrop = new FieldBackdrop(Map, Root.transform, lit, glowShader);
            TriangleCount += backdrop.TriangleCount;
        }

        // Draws what is instanced (the neighbouring houses and trees) for the map's camera.
        public void Render(Camera camera) => backdrop.Render(camera);

        private int NearestZone(float x, float z)
        {
            int best = 0;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < Map.Zones.Length; i++)
            {
                foreach (FieldRect r in Map.Zones[i].Rects)
                {
                    Vector2 c = r.Clamp(x, z);
                    float d = (c.x - x) * (c.x - x) + (c.y - z) * (c.y - z);
                    if (d < bestDistance)
                    {
                        bestDistance = d;
                        best = i;
                    }
                }
            }
            return best;
        }

        // One mesh per look of person, shared by everyone who wears it.
        private void AddPerson(FieldProp p, float y)
        {
            if (!personMeshes.TryGetValue(p.Tone, out Mesh mesh))
            {
                var builder = new FieldMeshBuilder();
                FieldKit.Person(builder, p.Tone);
                mesh = Own(builder.ToMesh($"Person {p.Tone}"));
                personMeshes[p.Tone] = mesh;
                personTriangles[p.Tone] = builder.TriangleCount;
            }
            var go = new GameObject($"Person {people.Count}");
            go.transform.SetParent(Root.transform, false);
            go.transform.localPosition = new Vector3(p.X, y, p.Z);
            go.transform.localRotation = Quaternion.Euler(0f, p.Yaw, 0f);
            go.transform.localScale = Vector3.one * p.Size;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = lit;
            TriangleCount += personTriangles[p.Tone];
            people.Add(new PersonView { Transform = go.transform, Yaw = p.Yaw, Phase = people.Count * 1.7f });
        }

        private GameObject AddMesh(string name, FieldMeshBuilder builder, Material material, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Root.transform, false);
            if (builder.IsEmpty)
                return go;
            TriangleCount += builder.TriangleCount;
            go.AddComponent<MeshFilter>().sharedMesh = Own(builder.ToMesh(name));
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        private T Own<T>(T item) where T : UnityEngine.Object
        {
            owned.Add(item);
            return item;
        }

        public void SetActive(bool active)
        {
            if (Root != null && Root.activeSelf != active)
                Root.SetActive(active);
        }

        // Shows the map as it is with this many stages cleared. instantly: gates of open zones
        // are simply gone; otherwise a gate that has just opened sinks away (Tick).
        public void SetCleared(int value, bool instantly)
        {
            cleared = value;
            foreach (GateView gate in gates)
            {
                bool open = FieldRules.IsOpen(gate.Gate, cleared);
                if (!open)
                    gate.Sunk = 0f;
                else if (instantly)
                    gate.Sunk = 1f;
                PlaceGate(gate);
            }
        }

        // cameraLocal, protagonistLocal: in the map's frame.
        public void Tick(float deltaTime, Vector3 cameraLocal, Vector3 protagonistLocal)
        {
            foreach (GateView gate in gates)
            {
                if (FieldRules.IsOpen(gate.Gate, cleared) && gate.Sunk < 1f)
                {
                    gate.Sunk = Mathf.MoveTowards(gate.Sunk, 1f, deltaTime / GateSinkSeconds);
                    PlaceGate(gate);
                }
            }

            // People standing about shift their weight and look around a little.
            time += deltaTime;
            foreach (PersonView person in people)
            {
                float sway = Mathf.Sin(time * 0.7f + person.Phase);
                person.Transform.localRotation = Quaternion.Euler(Mathf.Sin(time * 1.3f + person.Phase) * 1.5f, person.Yaw + sway * 9f, 0f);
            }

            FieldOcclusion.Hiding(Map, cameraLocal, protagonistLocal, hiding);
            for (int i = 0; i < buildings.Count; i++)
            {
                BuildingView view = buildings[i];
                float want = hiding.Contains(i) ? FieldTuning.FadedOpacity : 1f;
                if (Mathf.Approximately(view.Opacity, want))
                    continue;
                view.Opacity = Mathf.MoveTowards(view.Opacity, want, FieldTuning.FadeRate * deltaTime);
                view.Material.SetFloat(FadeId, view.Opacity);
            }
        }

        // How see-through each building is right now (1 = solid), in the order of Map.Buildings.
        public float OpacityOf(int building) => buildings[building].Opacity;

        private static void PlaceGate(GateView gate)
        {
            Vector3 p = gate.Object.transform.localPosition;
            p.y = gate.Height - Mathf.SmoothStep(0f, 1f, gate.Sunk) * GateSinkDepth;
            gate.Object.transform.localPosition = p;
            gate.Object.SetActive(gate.Sunk < 1f);
        }

        // A soft grey wash with darker strokes: the grain every surface is tinted with.
        private static Texture2D DetailTexture()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.R8, true) { name = "FieldDetail", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Noise(x, y, 16, size) * 0.5f + Noise(x, y, 32, size) * 0.3f + Noise(x, y, 64, size) * 0.2f;
                    // Long faint strokes along x, like a dry brush.
                    float stroke = Noise(x / 4, y, 64, size);
                    float v = Mathf.Clamp01(0.5f + (n - 0.5f) * 0.9f + (stroke - 0.5f) * 0.25f);
                    byte b = (byte)Mathf.RoundToInt(v * 255f);
                    pixels[y * size + x] = new Color32(b, b, b, 255);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        // Tiling value noise: cells across the texture, smooth between lattice points.
        private static float Noise(int x, int y, int cells, int size)
        {
            float fx = x * cells / (float)size, fy = y * cells / (float)size;
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = Mathf.SmoothStep(0f, 1f, fx - x0), ty = Mathf.SmoothStep(0f, 1f, fy - y0);
            float a = FieldMeshBuilder.Hash(x0 % cells + cells * 7, y0 % cells), b = FieldMeshBuilder.Hash((x0 + 1) % cells + cells * 7, y0 % cells);
            float c = FieldMeshBuilder.Hash(x0 % cells + cells * 7, (y0 + 1) % cells), d = FieldMeshBuilder.Hash((x0 + 1) % cells + cells * 7, (y0 + 1) % cells);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        public void Dispose()
        {
            backdrop?.Dispose();
            if (Root != null)
                Destroy(Root);
            foreach (UnityEngine.Object item in owned)
            {
                if (item != null)
                    Destroy(item);
            }
            owned.Clear();
        }

        private static void Destroy(UnityEngine.Object item)
        {
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(item);
            else
                UnityEngine.Object.DestroyImmediate(item);
        }
    }
}
