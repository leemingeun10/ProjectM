using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CharacterPipeline
{
    // Closes the player model's right hand around the sword's grip without adding bones: the
    // Tripo rig has no finger bones and the generated hand is a flat paddle with the four fingers
    // fused, so the fingers can be bent as one piece. Works on the bind pose (= the T-pose: the
    // hand points +X, palm down, the thumb hangs below the palm on the index side, +Z):
    //   - fingers (past the knuckle line) are wrapped around a circle whose axis runs along Z
    //     under the knuckles (the grip's axis: the blade points along the body's forward axis):
    //     each point keeps its distance along the finger as arc length, so the finger surface
    //     is not stretched along its middle; normals and tangents turn with it,
    //   - the thumb turns about its base so its tip closes under the grip from the index side,
    //     blending in from the base so the web between thumb and palm does not tear,
    //   - weights are untouched (everything here follows R_Hand only).
    // The result is a new mesh asset; the SwordSocket is moved onto the grip's axis.
    public static class HeroGrip
    {
        public const string Folder = "Assets/CharacterArt/Generated/Hero";
        public const string SourceMesh = Folder + "/Hero_SkinMesh.asset";
        public const string GripMesh = Folder + "/Hero_SkinMesh_Grip.asset";

        public class Settings
        {
            // Bind-pose model space, metres.
            public float knuckleX = 0.895f;     // fingers start here
            public float fingerMidY = 1.450f;   // middle of the finger slab
            public float fingerHalf = 0.0155f;  // half its thickness
            public float handleRadius = 0.026f; // radius the inside of the fingers wraps (the grip)
            public float handleDrop = 0.006f;   // grip centre further below the palm (room for the palm)
            public float bendGain = 1.0f;       // > 1 curls further than the arc length alone
            public float maxAngle = 200f;       // degrees: no finger point turns further than this
            // Thumb: below the palm, from the wrist side to the knuckles, on the index side.
            public float thumbMinX = 0.755f, thumbMaxX = 0.905f, thumbMaxY = 1.428f, thumbMinZ = -0.035f;
            public Vector3 thumbTipTarget = new Vector3(0.888f, 1.352f, 0.004f); // where the tip goes
            public float thumbBlend = 0.35f;    // fraction of the thumb length over which the turn blends in
        }

        public sealed class Result
        {
            public Vector3 handleCentre;
            public int fingerVerts, thumbVerts;
            public float maxFingerAngle;
            public string report;
        }

        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        public static Vector3 HandleCentre(Settings s) =>
            new Vector3(s.knuckleX, s.fingerMidY - (s.handleRadius + s.fingerHalf + s.handleDrop), 0f);

        public static Result Bend(Settings s, UnityEngine.Mesh source, UnityEngine.Mesh target, int handBone)
        {
            var r = new Result();
            Vector3[] v = source.vertices;
            Vector3[] n = source.normals;
            Vector4[] tg = source.tangents;
            BoneWeight[] bw = source.boneWeights;
            Vector3 c = HandleCentre(s);
            r.handleCentre = c;
            float rm = s.handleRadius + s.fingerHalf; // radius of the finger slab's middle surface
            float maxPhi = s.maxAngle * Mathf.Deg2Rad;

            bool OnHand(int i) => bw[i].boneIndex0 == handBone && bw[i].weight0 > 0.98f;

            // Thumb pivot and tip.
            var thumb = Enumerable.Range(0, v.Length).Where(i => OnHand(i) && v[i].x > s.thumbMinX && v[i].x < s.thumbMaxX && v[i].y < s.thumbMaxY && v[i].z > s.thumbMinZ).ToList();
            Vector3 tip = thumb.Count > 0 ? v[thumb.OrderBy(i => v[i].y).First()] : Vector3.zero;
            var top = thumb.Where(i => v[i].y > s.thumbMaxY - 0.012f).ToList();
            Vector3 pivot = top.Count > 0 ? top.Aggregate(Vector3.zero, (a, i) => a + v[i]) / top.Count : tip;
            Vector3 thumbAxis = tip - pivot;
            float thumbLen = thumbAxis.magnitude;
            Quaternion thumbTurn = Quaternion.FromToRotation(thumbAxis, (s.thumbTipTarget - pivot).normalized * thumbLen);

            var outV = (Vector3[])v.Clone();
            var outN = (Vector3[])n.Clone();
            var outT = (Vector4[])tg.Clone();
            for (int i = 0; i < v.Length; i++)
            {
                if (!OnHand(i))
                    continue;
                Vector3 p = v[i];
                if (p.x > s.knuckleX && p.y > s.fingerMidY - 0.045f && p.y < s.fingerMidY + 0.045f)
                {
                    // Wrap: arc length along the finger -> angle around the grip.
                    float along = p.x - s.knuckleX;
                    float t = p.y - s.fingerMidY;
                    float phi = Mathf.Min(along / rm * s.bendGain, maxPhi);
                    float rad = rm + t;
                    // Past maxAngle the rest of the finger continues straight along the tangent.
                    float extra = Mathf.Max(0f, along - maxPhi * rm / s.bendGain);
                    Vector3 radial = new Vector3(Mathf.Sin(phi), Mathf.Cos(phi), 0f);
                    Vector3 tangent = new Vector3(Mathf.Cos(phi), -Mathf.Sin(phi), 0f);
                    outV[i] = new Vector3(c.x + radial.x * rad + tangent.x * extra, c.y + radial.y * rad + tangent.y * extra, p.z);
                    Quaternion turn = Quaternion.AngleAxis(-phi * Mathf.Rad2Deg, Vector3.forward);
                    outN[i] = turn * n[i];
                    if (tg.Length == v.Length)
                    {
                        Vector3 d = turn * new Vector3(tg[i].x, tg[i].y, tg[i].z);
                        outT[i] = new Vector4(d.x, d.y, d.z, tg[i].w);
                    }
                    r.fingerVerts++;
                    r.maxFingerAngle = Mathf.Max(r.maxFingerAngle, phi * Mathf.Rad2Deg);
                }
                else if (thumb.Contains(i))
                {
                    float u = thumbLen > 0f ? Vector3.Dot(p - pivot, thumbAxis) / (thumbLen * thumbLen) : 0f;
                    float w = Smooth(0f, s.thumbBlend, u);
                    Quaternion q = Quaternion.Slerp(Quaternion.identity, thumbTurn, w);
                    outV[i] = pivot + q * (p - pivot);
                    outN[i] = q * n[i];
                    if (tg.Length == v.Length)
                    {
                        Vector3 d = q * new Vector3(tg[i].x, tg[i].y, tg[i].z);
                        outT[i] = new Vector4(d.x, d.y, d.z, tg[i].w);
                    }
                    r.thumbVerts++;
                }
            }
            target.vertices = outV;
            target.normals = outN;
            if (tg.Length == v.Length)
                target.tangents = outT;
            target.RecalculateBounds();
            r.report = $"fingers {r.fingerVerts} verts (curl up to {r.maxFingerAngle:F0}°), thumb {r.thumbVerts} verts (pivot {pivot.ToString("F3")}, tip {tip.ToString("F3")} -> {(pivot + thumbTurn * thumbAxis).ToString("F3")}, turned {Quaternion.Angle(Quaternion.identity, thumbTurn):F0}°), grip centre {c.ToString("F3")}, grip radius {s.handleRadius * 100f:F1} cm";
            return r;
        }

        // Edge stretch: for every triangle edge with a moved vertex, new length / old length.
        public static string StretchReport(UnityEngine.Mesh before, UnityEngine.Mesh after)
        {
            Vector3[] a = before.vertices, b = after.vertices;
            int[] t = before.triangles;
            var ratios = new List<float>();
            for (int k = 0; k < t.Length; k += 3)
            {
                for (int e = 0; e < 3; e++)
                {
                    int i = t[k + e], j = t[k + (e + 1) % 3];
                    if (a[i] == b[i] && a[j] == b[j])
                        continue;
                    float l0 = Vector3.Distance(a[i], a[j]);
                    if (l0 < 1e-6f)
                        continue;
                    ratios.Add(Vector3.Distance(b[i], b[j]) / l0);
                }
            }
            if (ratios.Count == 0)
                return "no edges moved";
            ratios.Sort();
            return $"{ratios.Count} edges changed: length ratio min {ratios[0]:F2}, 5% {ratios[ratios.Count / 20]:F2}, median {ratios[ratios.Count / 2]:F2}, 95% {ratios[ratios.Count * 19 / 20]:F2}, max {ratios[ratios.Count - 1]:F2}";
        }

        // Points of the grip box (the TempSword's last 12 cm) inside the closed hand: how many
        // finger/thumb vertices sit inside the sword's box (penetration), and the nearest gap.
        public static string ClearanceReport(UnityEngine.Mesh mesh, Settings s, Vector3 swordHalfExtents, int handBone)
        {
            Vector3[] v = mesh.vertices;
            BoneWeight[] bw = mesh.boneWeights;
            Vector3 c = HandleCentre(s);
            int inside = 0;
            float nearest = float.MaxValue;
            for (int i = 0; i < v.Length; i++)
            {
                if (!(bw[i].boneIndex0 == handBone && bw[i].weight0 > 0.98f))
                    continue;
                Vector3 d = v[i] - c;
                float dx = Mathf.Abs(d.x) - swordHalfExtents.x, dy = Mathf.Abs(d.y) - swordHalfExtents.y;
                if (dx < 0f && dy < 0f)
                    inside++;
                else
                    nearest = Mathf.Min(nearest, new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude);
            }
            return $"hand vertices inside the grip box ({swordHalfExtents.x * 200f:F1} x {swordHalfExtents.y * 200f:F1} cm): {inside}; nearest outside {nearest * 100f:F2} cm";
        }

        // Builds the grip mesh asset from the source mesh (the source is not modified).
        public static Result MakeMesh(Settings s, out UnityEngine.Mesh mesh)
        {
            var source = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(SourceMesh);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Hero_Player.prefab");
            var smr = prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
            int hand = System.Array.FindIndex(smr.bones, b => b.name == "R_Hand");
            mesh = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(GripMesh);
            bool fresh = mesh == null;
            if (fresh)
                mesh = Object.Instantiate(source);
            else
            {
                // Rewrite in place (same GUID): start again from the source.
                mesh.Clear();
                mesh.vertices = source.vertices;
                mesh.normals = source.normals;
                mesh.tangents = source.tangents;
                mesh.uv = source.uv;
                mesh.boneWeights = source.boneWeights;
                mesh.bindposes = source.bindposes;
                mesh.subMeshCount = source.subMeshCount;
                for (int k = 0; k < source.subMeshCount; k++)
                    mesh.SetTriangles(source.GetTriangles(k), k);
            }
            mesh.name = "Hero_SkinMesh_Grip";
            Result r = Bend(s, source, mesh, hand);
            if (fresh)
                AssetDatabase.CreateAsset(mesh, GripMesh);
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();
            r.report += "\n" + StretchReport(source, mesh) + "\n" + ClearanceReport(mesh, s, new Vector3(0.025f, 0.025f, 0f), hand);
            return r;
        }

        // The chosen values (2026-12-02): see Docs/Art/HeroModel/grip/Grip.md.
        public static Settings Chosen() => new Settings
        {
            bendGain = 1.3f,
            handleRadius = 0.027f,
            handleDrop = 0.006f,
            thumbTipTarget = new Vector3(0.89f, 1.345f, 0.004f),
        };

        // Builds the grip mesh and puts it on the player prefab (its chapter variants inherit it)
        // with the SwordSocket on the grip's axis, then does the same on the open scene's
        // CharacterA and re-seats its sword (CharacterModelSwitcher's rule: blade centre 0.4 m
        // along the socket). Returns a report.
        public static string Apply(Settings s)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return "Not in Play mode, please.";
            var report = new StringBuilder("Grip:\n");
            Result r = MakeMesh(s, out UnityEngine.Mesh mesh);
            report.Append(" ").Append(r.report.Replace("\n", "\n ")).Append('\n');

            string prefabPath = Folder + "/Hero_Player.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            Vector3 local;
            try
            {
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                root.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh = mesh;
                Transform socket = root.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightHand).Find(BattlePrefab.SocketName);
                Vector3 before = socket.localPosition;
                socket.position = r.handleCentre; // the prefab is saved in its bind T-pose
                local = socket.localPosition;
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                report.Append($" {prefabPath}: Body mesh -> {mesh.name}; SwordSocket local {before.ToString("F4")} -> {local.ToString("F4")}\n");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            GameObject a = GameObject.Find("CharacterA");
            if (a != null && a.transform.Find("Body") != null)
            {
                var body = a.transform.Find("Body").GetComponent<SkinnedMeshRenderer>();
                body.sharedMesh = mesh;
                var animator = a.GetComponent<Animator>();
                Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                Transform socket = hand.Find(BattlePrefab.SocketName);
                socket.localPosition = local;
                Transform sword = socket.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "TempSword");
                if (sword != null)
                {
                    Vector3 world = sword.lossyScale;
                    sword.SetPositionAndRotation(socket.position + socket.forward * 0.4f, socket.rotation);
                    Vector3 ps = socket.lossyScale;
                    sword.localScale = new Vector3(world.x / ps.x, world.y / ps.x, world.z / ps.x);
                }
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(a.scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(a.scene);
                report.Append($" scene CharacterA: Body mesh -> {mesh.name}, SwordSocket local {local.ToString("F4")}, TempSword re-seated; saved {a.scene.path}\n");
            }
            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        // ---- close-ups ----

        // A hidden edit-mode instance's SkinnedMeshRenderer can draw the pose of an earlier
        // evaluation (its skinning is not refreshed for a manual Render), while plain meshes
        // follow the bones at once. For captures, each skinned mesh is drawn as a mesh baked in
        // the current pose instead.
        public static List<GameObject> BakeStandIns(GameObject instance)
        {
            var list = new List<GameObject>();
            foreach (SkinnedMeshRenderer smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var baked = new UnityEngine.Mesh();
                smr.BakeMesh(baked, true);
                var go = new GameObject("StandIn") { hideFlags = HideFlags.HideAndDontSave };
                go.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                go.AddComponent<MeshFilter>().sharedMesh = baked;
                go.AddComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials;
                smr.forceRenderingOff = true;
                list.Add(go);
            }
            return list;
        }

        public static void RestoreStandIns(GameObject instance, List<GameObject> standIns)
        {
            if (standIns == null)
                return;
            foreach (GameObject go in standIns)
            {
                Object.DestroyImmediate(go.GetComponent<MeshFilter>().sharedMesh);
                Object.DestroyImmediate(go);
            }
            foreach (SkinnedMeshRenderer smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.forceRenderingOff = false;
        }

        // Renders the model (bind pose) and a grey box standing in for the sword around the right
        // hand, orthographic, from `viewDir`, `halfSize` metres around `centre`.
        public static void RenderHand(GameObject instance, Vector3 centre, Vector3 viewDir, float halfSize, Transform socket, string path, int size = 768)
        {
            Vector3 away = new Vector3(-5000f, 0f, 5000f);
            instance.transform.position += away;
            var camGo = new GameObject("GripCam") { hideFlags = HideFlags.HideAndDontSave };
            var lightGo = new GameObject("GripLight") { hideFlags = HideFlags.HideAndDontSave };
            GameObject box = null;
            List<GameObject> standIns = null;
            var rt = new RenderTexture(size, size, 24) { antiAliasing = 4 };
            try
            {
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                lightGo.transform.rotation = Quaternion.LookRotation(viewDir + Vector3.down * 0.6f + Vector3.right * 0.3f);
                if (socket != null)
                {
                    box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    box.hideFlags = HideFlags.HideAndDontSave;
                    Object.DestroyImmediate(box.GetComponent<Collider>());
                    box.transform.SetPositionAndRotation(socket.position + socket.forward * 0.4f, socket.rotation);
                    box.transform.localScale = new Vector3(0.05f, 0.05f, 0.8f);
                    var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    mat.SetColor("_BaseColor", new Color(0.45f, 0.45f, 0.5f));
                    box.GetComponent<MeshRenderer>().sharedMaterial = mat;
                }
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = halfSize;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.86f, 0.86f, 0.84f);
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = 10f;
                cam.targetTexture = rt;
                Vector3 up = Mathf.Abs(Vector3.Dot(viewDir.normalized, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
                camGo.transform.SetPositionAndRotation(centre + away - viewDir.normalized * 3f, Quaternion.LookRotation(viewDir, up));
                standIns = BakeStandIns(instance);
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                File.WriteAllBytes(Path.GetFullPath(path), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            finally
            {
                RestoreStandIns(instance, standIns);
                instance.transform.position -= away;
                if (box != null)
                {
                    Object.DestroyImmediate(box.GetComponent<MeshRenderer>().sharedMaterial);
                    Object.DestroyImmediate(box);
                }
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(lightGo);
                Object.DestroyImmediate(rt);
            }
        }
    }
}
