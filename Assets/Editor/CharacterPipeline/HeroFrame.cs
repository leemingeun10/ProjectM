using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CharacterPipeline
{
    // The "frame" of a character model in its bind pose: height, joint heights, arm angle, palm
    // direction, finger shape, leg spread, facing and origin, measured the same way on any model
    // (the Mixamo Character_TPose the clips were made on, or a new hero). Silhouettes are drawn
    // in software (orthographic, front = x/y, side = z/y) so the pictures don't depend on the
    // render pipeline, and two models can be laid over each other at the same scale.
    public static class HeroFrame
    {
        public const string MixamoPath = "Assets/CharacterArt/Character_TPose.fbx";

        public sealed class Frame
        {
            public string name;
            public Vector3 meshMin, meshMax;
            public Vector3 rootPosition;
            public readonly Dictionary<string, Vector3> joints = new Dictionary<string, Vector3>();
            public readonly List<Vector3[]> triangles = new List<Vector3[]>();
            public readonly Dictionary<string, float> values = new Dictionary<string, float>();
            public readonly List<string> notes = new List<string>();
            public float Height => meshMax.y - meshMin.y;
        }

        static readonly (string label, HumanBodyBones bone)[] Bones =
        {
            ("Hips", HumanBodyBones.Hips), ("Spine", HumanBodyBones.Spine), ("Chest", HumanBodyBones.Chest),
            ("UpperChest", HumanBodyBones.UpperChest), ("Neck", HumanBodyBones.Neck), ("Head", HumanBodyBones.Head),
            ("LShoulder", HumanBodyBones.LeftShoulder), ("LUpperArm", HumanBodyBones.LeftUpperArm), ("LLowerArm", HumanBodyBones.LeftLowerArm), ("LHand", HumanBodyBones.LeftHand),
            ("RShoulder", HumanBodyBones.RightShoulder), ("RUpperArm", HumanBodyBones.RightUpperArm), ("RLowerArm", HumanBodyBones.RightLowerArm), ("RHand", HumanBodyBones.RightHand),
            ("LUpperLeg", HumanBodyBones.LeftUpperLeg), ("LLowerLeg", HumanBodyBones.LeftLowerLeg), ("LFoot", HumanBodyBones.LeftFoot), ("LToes", HumanBodyBones.LeftToes),
            ("RUpperLeg", HumanBodyBones.RightUpperLeg), ("RLowerLeg", HumanBodyBones.RightLowerLeg), ("RFoot", HumanBodyBones.RightFoot), ("RToes", HumanBodyBones.RightToes),
            ("LIndex1", HumanBodyBones.LeftIndexProximal), ("LIndex3", HumanBodyBones.LeftIndexDistal), ("LMiddle1", HumanBodyBones.LeftMiddleProximal), ("LMiddle3", HumanBodyBones.LeftMiddleDistal),
            ("LLittle1", HumanBodyBones.LeftLittleProximal), ("LLittle3", HumanBodyBones.LeftLittleDistal), ("LThumb1", HumanBodyBones.LeftThumbProximal), ("LThumb3", HumanBodyBones.LeftThumbDistal),
            ("RIndex1", HumanBodyBones.RightIndexProximal), ("RIndex3", HumanBodyBones.RightIndexDistal), ("RMiddle1", HumanBodyBones.RightMiddleProximal), ("RMiddle3", HumanBodyBones.RightMiddleDistal),
            ("RLittle1", HumanBodyBones.RightLittleProximal), ("RLittle3", HumanBodyBones.RightLittleDistal), ("RThumb1", HumanBodyBones.RightThumbProximal), ("RThumb3", HumanBodyBones.RightThumbDistal),
        };

        // Measures an instance in the pose it has (place it at the origin, unrotated, beforehand).
        // Bones come from its Animator when it has a Humanoid avatar; an unrigged mesh gives the
        // mesh values only.
        public static Frame Measure(GameObject instance, string name)
        {
            var frame = new Frame { name = name, rootPosition = instance.transform.position };
            frame.meshMin = Vector3.one * float.MaxValue;
            frame.meshMax = Vector3.one * float.MinValue;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                Vector3[] verts;
                int[] tris;
                if (renderer is SkinnedMeshRenderer smr)
                {
                    var baked = new UnityEngine.Mesh();
                    smr.BakeMesh(baked, true);
                    // BakeMesh(useScale: true) already applied the scale; remove it from the matrix.
                    Matrix4x4 noScale = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                    verts = baked.vertices.Select(v => noScale.MultiplyPoint3x4(v)).ToArray();
                    tris = baked.triangles;
                    Object.DestroyImmediate(baked);
                }
                else if (renderer is MeshRenderer && renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
                {
                    verts = filter.sharedMesh.vertices.Select(v => renderer.transform.localToWorldMatrix.MultiplyPoint3x4(v)).ToArray();
                    tris = filter.sharedMesh.triangles;
                }
                else
                    continue;
                foreach (Vector3 v in verts)
                {
                    frame.meshMin = Vector3.Min(frame.meshMin, v);
                    frame.meshMax = Vector3.Max(frame.meshMax, v);
                }
                for (int i = 0; i + 2 < tris.Length; i += 3)
                    frame.triangles.Add(new[] { verts[tris[i]], verts[tris[i + 1]], verts[tris[i + 2]] });
            }

            var animator = instance.GetComponentInChildren<Animator>();
            if (animator != null && animator.isHuman)
            {
                foreach (var (label, bone) in Bones)
                {
                    Transform t = animator.GetBoneTransform(bone);
                    if (t != null)
                        frame.joints[label] = t.position;
                }
            }
            Derive(frame);
            return frame;
        }

        static bool J(Frame f, string a, out Vector3 p) => f.joints.TryGetValue(a, out p);

        static void Derive(Frame f)
        {
            var v = f.values;
            float floor = f.meshMin.y;
            v["height"] = f.Height;
            v["meshWidthX"] = f.meshMax.x - f.meshMin.x;
            v["meshDepthZ"] = f.meshMax.z - f.meshMin.z;
            v["soleY"] = floor;
            v["rootY"] = f.rootPosition.y;
            v["meshCentreX"] = (f.meshMax.x + f.meshMin.x) * 0.5f;
            v["meshCentreZ"] = (f.meshMax.z + f.meshMin.z) * 0.5f;
            if (f.joints.Count == 0)
                return;

            void H(string key, string joint)
            {
                if (J(f, joint, out Vector3 p))
                    v[key] = p.y - floor;
            }
            H("hipsY", "Hips");
            H("headBoneY", "Head");
            H("neckY", "Neck");
            H("shoulderY", "LUpperArm");
            H("pelvisY", "LUpperLeg");
            H("kneeY", "LLowerLeg");
            H("ankleY", "LFoot");
            if (J(f, "LUpperArm", out Vector3 lu) && J(f, "RUpperArm", out Vector3 ru))
                v["shoulderWidth"] = Vector3.Distance(lu, ru);
            if (J(f, "LUpperLeg", out Vector3 ll) && J(f, "RUpperLeg", out Vector3 rl))
                v["hipWidth"] = Vector3.Distance(ll, rl);
            if (J(f, "LHand", out Vector3 lh) && J(f, "RHand", out Vector3 rh))
                v["wristSpan"] = Vector3.Distance(lh, rh);

            // Arm angles: degrees below horizontal (positive = hanging down), and forward tilt.
            void Arm(string side, string a, string b, string label)
            {
                if (!J(f, a, out Vector3 p) || !J(f, b, out Vector3 q))
                    return;
                Vector3 d = q - p;
                float horizontal = new Vector2(d.x, d.z).magnitude;
                v[side + label + "Down"] = Mathf.Atan2(-d.y, horizontal) * Mathf.Rad2Deg;
                v[side + label + "Forward"] = Mathf.Atan2(d.z, Mathf.Abs(d.x)) * Mathf.Rad2Deg;
            }
            foreach (string s in new[] { "L", "R" })
            {
                Arm(s, s + "UpperArm", s + "LowerArm", "UpperArm");
                Arm(s, s + "LowerArm", s + "Hand", "LowerArm");
                // Legs: degrees off vertical sideways (positive = foot outward).
                if (J(f, s + "UpperLeg", out Vector3 up) && J(f, s + "Foot", out Vector3 foot))
                {
                    Vector3 d = foot - up;
                    float outward = s == "L" ? -d.x : d.x;
                    v[s + "LegSpread"] = Mathf.Atan2(outward, -d.y) * Mathf.Rad2Deg;
                }
                if (J(f, s + "Foot", out Vector3 ankle) && J(f, s + "Toes", out Vector3 toes))
                {
                    Vector3 d = toes - ankle;
                    v[s + "FootYaw"] = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; // 0 = straight +Z
                }
                // Palm: normal of the plane hand -> middle finger and index -> little finger,
                // signed so it points out of the palm. Reported as the angle from straight down.
                if (J(f, s + "Hand", out Vector3 hand) && J(f, s + "Middle1", out Vector3 mid)
                    && J(f, s + "Index1", out Vector3 index) && J(f, s + "Little1", out Vector3 little))
                {
                    Vector3 along = (mid - hand).normalized;
                    Vector3 across = (little - index).normalized;
                    Vector3 palm = (s == "L" ? Vector3.Cross(along, across) : Vector3.Cross(across, along)).normalized;
                    v[s + "PalmFromDown"] = Vector3.Angle(palm, Vector3.down);
                    v[s + "PalmY"] = palm.y;
                    v[s + "PalmZ"] = palm.z;
                    // Finger shape: how far the middle finger bends from the hand line, and the
                    // spread between the index and little fingers.
                    if (J(f, s + "Middle3", out Vector3 mid3))
                        v[s + "MiddleBend"] = Vector3.Angle(mid - hand, mid3 - mid);
                    if (J(f, s + "Index3", out Vector3 i3) && J(f, s + "Little3", out Vector3 l3))
                        v[s + "FingerSpread"] = Vector3.Angle(i3 - index, l3 - little);
                    if (J(f, s + "Thumb1", out Vector3 t1) && J(f, s + "Thumb3", out Vector3 t3))
                    {
                        v[s + "ThumbFromHand"] = Vector3.Angle(t3 - t1, mid - hand);
                        v[s + "ThumbForward"] = (t3 - hand).z;
                    }
                }
            }
            if (J(f, "LFoot", out Vector3 lf) && J(f, "RFoot", out Vector3 rf))
            {
                v["ankleGap"] = Mathf.Abs(rf.x - lf.x);
                v["feetMidX"] = (lf.x + rf.x) * 0.5f;
                v["feetMidZ"] = (lf.z + rf.z) * 0.5f;
            }
            if (J(f, "Hips", out Vector3 hips))
            {
                v["hipsX"] = hips.x;
                v["hipsZ"] = hips.z;
            }
            if (J(f, "Head", out Vector3 head) && J(f, "Neck", out Vector3 neck))
                v["headLean"] = Mathf.Atan2(head.z - neck.z, head.y - neck.y) * Mathf.Rad2Deg;
        }

        public static string Report(Frame f)
        {
            var sb = new StringBuilder();
            sb.Append(f.name).Append('\n');
            foreach (KeyValuePair<string, float> kv in f.values)
                sb.Append("  ").Append(kv.Key).Append(" = ").Append(kv.Value.ToString("F4")).Append('\n');
            return sb.ToString();
        }

        // ---- silhouettes ----

        public enum View { Front, Side }

        // Fixed scale so every picture is comparable: metres covered by the image and the floor line.
        public const float Span = 2.2f;
        public const float FloorMargin = 0.05f;

        static Vector2 Project(Vector3 p, View view, float floorY)
        {
            // Front: we look at the model's face (it faces +Z), so its right (+X) is on the image's left.
            float x = view == View.Front ? -p.x : p.z;
            return new Vector2(x, p.y - floorY);
        }

        // Paints the frame's triangles into `mask` (size*size, row 0 = bottom).
        public static void Rasterize(Frame f, View view, int size, bool[] mask, float floorY)
        {
            float scale = size / Span;
            foreach (Vector3[] t in f.triangles)
            {
                Vector2 a = ToPixel(Project(t[0], view, floorY), scale, size);
                Vector2 b = ToPixel(Project(t[1], view, floorY), scale, size);
                Vector2 c = ToPixel(Project(t[2], view, floorY), scale, size);
                FillTriangle(a, b, c, size, mask);
            }
        }

        static Vector2 ToPixel(Vector2 m, float scale, int size) => new Vector2(size * 0.5f + m.x * scale, (m.y + FloorMargin) * scale);

        static void FillTriangle(Vector2 a, Vector2 b, Vector2 c, int size, bool[] mask)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
            int x1 = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
            int y1 = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
            float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
            if (Mathf.Abs(area) < 1e-6f)
                return;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float w0 = ((b.x - px) * (c.y - py) - (c.x - px) * (b.y - py)) / area;
                    float w1 = ((c.x - px) * (a.y - py) - (a.x - px) * (c.y - py)) / area;
                    float w2 = 1f - w0 - w1;
                    if (w0 >= 0f && w1 >= 0f && w2 >= 0f)
                        mask[y * size + x] = true;
                }
            }
        }

        public static void SavePng(Color32[] pixels, int size, string path)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            File.WriteAllBytes(Path.GetFullPath(path), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        // Black silhouette on white.
        public static void SaveSilhouette(Frame f, View view, int size, string path)
        {
            var mask = new bool[size * size];
            Rasterize(f, view, size, mask, f.meshMin.y);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = mask[i] ? new Color32(0, 0, 0, 255) : new Color32(255, 255, 255, 255);
            SavePng(pixels, size, path);
        }

        // Two models laid over each other, each standing on the floor: a = gray, b = blue outline
        // fill, overlap dark. Height marks every 10 cm on the left edge.
        public static void SaveOverlay(Frame a, Frame b, View view, int size, string path)
        {
            var ma = new bool[size * size];
            var mb = new bool[size * size];
            Rasterize(a, view, size, ma, a.meshMin.y);
            Rasterize(b, view, size, mb, b.meshMin.y);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                if (ma[i] && mb[i]) pixels[i] = new Color32(40, 40, 70, 255);
                else if (ma[i]) pixels[i] = new Color32(170, 170, 170, 255);
                else if (mb[i]) pixels[i] = new Color32(60, 120, 230, 255);
                else pixels[i] = new Color32(255, 255, 255, 255);
            }
            float scale = size / Span;
            for (int cm = 0; cm <= 210; cm += 10)
            {
                int y = Mathf.RoundToInt((cm / 100f + FloorMargin) * scale);
                int len = cm % 50 == 0 ? 30 : 12;
                for (int x = 0; x < len && y < size; x++)
                    pixels[y * size + x] = new Color32(200, 40, 40, 255);
            }
            SavePng(pixels, size, path);
        }

        // ---- mesh landmarks (no bones needed): measured on a fine front silhouette ----

        public sealed class Landmarks
        {
            public float height, halfSpanL, halfSpanR;
            public float armYL, armYR;          // arm centre height at |x| = 0.30 H
            public float armSlopeL, armSlopeR;  // degrees below horizontal, 0.22 H -> 0.40 H
            public float shoulderTopL, shoulderTopR; // top of the outline at |x| = 0.11 H
            public float crotchY;               // lowest filled point of the centre column above the feet
            public float legSpreadL, legSpreadR; // degrees off vertical (foot outward positive)
            public float ankleGap;              // between leg centres at 0.08 H
            public float torsoWidth;            // outline width at 0.62 H (waist/chest, arms excluded)

            public string Format(string name)
            {
                return $"{name}: height {height:F3} m | arm centre height L {armYL:F3} R {armYR:F3} ({armYL / height:F3} H) | arm slope L {armSlopeL:F1}° R {armSlopeR:F1}° | " +
                       $"shoulder top L {shoulderTopL:F3} R {shoulderTopR:F3} ({shoulderTopL / height:F3} H) | crotch {crotchY:F3} ({crotchY / height:F3} H) | " +
                       $"leg spread L {legSpreadL:F1}° R {legSpreadR:F1}° | ankle gap {ankleGap:F3} ({ankleGap / height:F3} H) | half span L {halfSpanL:F3} R {halfSpanR:F3} ({(halfSpanL + halfSpanR) / height:F3} H) | torso width {torsoWidth:F3} ({torsoWidth / height:F3} H)";
            }
        }

        public static Landmarks MeasureLandmarks(Frame f)
        {
            const int n = 2048;
            var mask = new bool[n * n];
            float floor = f.meshMin.y;
            Rasterize(f, View.Front, n, mask, floor);
            float ppm = n / Span;
            // Image x is the model's -x (we face the model). Helpers in model metres.
            bool Filled(float modelX, float y)
            {
                int px = Mathf.RoundToInt(n * 0.5f - modelX * ppm);
                int py = Mathf.RoundToInt((y + FloorMargin) * ppm);
                return px >= 0 && px < n && py >= 0 && py < n && mask[py * n + px];
            }
            float H = f.Height;
            var lm = new Landmarks { height = H };
            float step = 1f / ppm;
            float ColumnMean(float x, float yMin, float yMax)
            {
                float sum = 0f;
                int count = 0;
                for (float y = yMin; y <= yMax; y += step)
                    if (Filled(x, y)) { sum += y; count++; }
                return count > 0 ? sum / count : float.NaN;
            }
            float ColumnTop(float x, float yMax)
            {
                for (float y = yMax; y > 0f; y -= step)
                    if (Filled(x, y)) return y;
                return float.NaN;
            }
            float RowCentre(float y, float xFrom, float xTo)
            {
                float sum = 0f;
                int count = 0;
                float a = Mathf.Min(xFrom, xTo), b = Mathf.Max(xFrom, xTo);
                for (float x = a; x <= b; x += step)
                    if (Filled(x, y)) { sum += x; count++; }
                return count > 0 ? sum / count : float.NaN;
            }
            // Model's left is -x... no: Mixamo/Unity humanoids face +Z with their left at -x.
            foreach (int side in new[] { -1, 1 })
            {
                float yLo = 0.6f * H, yHi = 0.95f * H;
                float armY = ColumnMean(side * 0.30f * H, yLo, yHi);
                float a = ColumnMean(side * 0.22f * H, yLo, yHi), b = ColumnMean(side * 0.40f * H, yLo, yHi);
                float slope = Mathf.Atan2(a - b, 0.18f * H) * Mathf.Rad2Deg;
                float shoulder = ColumnTop(side * 0.11f * H, 0.93f * H);
                float span = 0f;
                for (float x = 0f; x < Span * 0.5f; x += step)
                    for (float y = yLo; y < yHi; y += step * 4f)
                        if (Filled(side * x, y)) { span = x; break; }
                if (side < 0) { lm.armYL = armY; lm.armSlopeL = slope; lm.shoulderTopL = shoulder; lm.halfSpanL = span; }
                else { lm.armYR = armY; lm.armSlopeR = slope; lm.shoulderTopR = shoulder; lm.halfSpanR = span; }
            }
            for (float y = 0.2f * H; y < 0.8f * H; y += step)
                if (Filled(0f, y)) { lm.crotchY = y; break; }
            float lowY = 0.08f * H, highY = lm.crotchY - 0.05f * H;
            float l0 = RowCentre(lowY, -0.2f * H, -0.002f), l1 = RowCentre(highY, -0.2f * H, -0.002f);
            float r0 = RowCentre(lowY, 0.002f, 0.2f * H), r1 = RowCentre(highY, 0.002f, 0.2f * H);
            lm.legSpreadL = Mathf.Atan2(-(l0 - l1), highY - lowY) * Mathf.Rad2Deg;
            lm.legSpreadR = Mathf.Atan2(r0 - r1, highY - lowY) * Mathf.Rad2Deg;
            lm.ankleGap = r0 - l0;
            float w0 = float.NaN, w1 = float.NaN;
            for (float x = 0f; x < 0.25f * H; x += step) if (Filled(-x, 0.62f * H)) w0 = x;
            for (float x = 0f; x < 0.25f * H; x += step) if (Filled(x, 0.62f * H)) w1 = x;
            lm.torsoWidth = w0 + w1;
            return lm;
        }

        // ---- coloured previews (a real render, for looks) ----

        // Renders `instance` (already placed) with a temporary orthographic camera looking along
        // `forward` at its bounds centre. The instance is moved far from the open scene for the
        // render and put back afterwards. Returns nothing; writes a PNG.
        public static void RenderPreview(GameObject instance, Vector3 forward, int width, int height, string path, float paddingMetres = 0.1f)
        {
            Vector3 oldPos = instance.transform.position;
            Vector3 away = new Vector3(5000f, 0f, 5000f);
            instance.transform.position = oldPos + away;
            var camGo = new GameObject("HeroPreviewCam") { hideFlags = HideFlags.HideAndDontSave };
            var lightGo = new GameObject("HeroPreviewLight") { hideFlags = HideFlags.HideAndDontSave };
            RenderTexture rt = null;
            try
            {
                var bounds = new Bounds(instance.transform.position, Vector3.zero);
                foreach (Renderer r in instance.GetComponentsInChildren<Renderer>())
                {
                    if (r is SkinnedMeshRenderer smr)
                    {
                        var baked = new UnityEngine.Mesh();
                        smr.BakeMesh(baked, true);
                        Matrix4x4 m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                        foreach (Vector3 v in baked.vertices)
                            bounds.Encapsulate(m.MultiplyPoint3x4(v));
                        Object.DestroyImmediate(baked);
                    }
                    else
                        bounds.Encapsulate(r.bounds);
                }
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.1f;
                lightGo.transform.rotation = Quaternion.LookRotation(forward + Vector3.down * 0.5f + Vector3.Cross(Vector3.up, forward) * 0.3f);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.86f, 0.86f, 0.84f);
                float aspect = width / (float)height;
                Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
                float halfW = Mathf.Abs(Vector3.Dot(bounds.extents, new Vector3(Mathf.Abs(right.x), Mathf.Abs(right.y), Mathf.Abs(right.z)))) + paddingMetres;
                float halfH = bounds.extents.y + paddingMetres;
                cam.orthographicSize = Mathf.Max(halfH, halfW / aspect);
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = 20f;
                camGo.transform.SetPositionAndRotation(bounds.center - forward.normalized * 5f, Quaternion.LookRotation(forward, Vector3.up));
                rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                cam.targetTexture = rt;
                cam.aspect = aspect;
                cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                File.WriteAllBytes(Path.GetFullPath(path), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                cam.targetTexture = null;
            }
            finally
            {
                instance.transform.position = oldPos;
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(lightGo);
                if (rt != null)
                    Object.DestroyImmediate(rt);
            }
        }

        // Front, side, back and three-quarter views side by side in one strip.
        public static void RenderTurnaround(GameObject instance, string path, int cell = 512)
        {
            Vector3 face = instance.transform.forward;
            Vector3[] dirs =
            {
                -face, Quaternion.Euler(0, 90, 0) * -face, face, Quaternion.Euler(0, -45, 0) * -face,
            };
            var strip = new Texture2D(cell * dirs.Length, cell * 2, TextureFormat.RGBA32, false);
            string tmp = Path.Combine(Path.GetTempPath(), "hero_view.png");
            for (int i = 0; i < dirs.Length; i++)
            {
                RenderPreview(instance, dirs[i], cell, cell * 2, tmp);
                var view = new Texture2D(2, 2);
                view.LoadImage(File.ReadAllBytes(tmp));
                strip.SetPixels(i * cell, 0, cell, cell * 2, view.GetPixels());
                Object.DestroyImmediate(view);
            }
            strip.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            File.WriteAllBytes(Path.GetFullPath(path), strip.EncodeToPNG());
            Object.DestroyImmediate(strip);
        }

        // ---- the Mixamo reference ----

        public static GameObject InstantiateAtOrigin(GameObject asset)
        {
            var instance = (GameObject)Object.Instantiate(asset);
            instance.hideFlags = HideFlags.HideAndDontSave;
            // Keep the asset's own root rotation: generated prefabs carry their axis fix there.
            instance.transform.SetPositionAndRotation(Vector3.zero, asset.transform.rotation);
            return instance;
        }

        public static Frame MeasureAsset(GameObject asset, string name)
        {
            GameObject instance = InstantiateAtOrigin(asset);
            try
            {
                return Measure(instance, name);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        public static Frame MeasureMixamo() => MeasureAsset(AssetDatabase.LoadAssetAtPath<GameObject>(MixamoPath), "Mixamo Character_TPose (bind pose)");

        // Step 1: report and silhouettes of the Mixamo character.
        public static string WriteMixamoReference(string folder)
        {
            Frame f = MeasureMixamo();
            SaveSilhouette(f, View.Front, 1024, Path.Combine(folder, "mixamo_front_silhouette.png"));
            SaveSilhouette(f, View.Side, 1024, Path.Combine(folder, "mixamo_side_silhouette.png"));
            return Report(f) + $"  triangles = {f.triangles.Count}\n";
        }
    }
}
