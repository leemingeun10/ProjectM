using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CharacterPipeline
{
    // Fits a freshly generated (unrigged) character mesh onto the Mixamo Character_TPose frame
    // before rigging: the root's axis fix is baked into the vertices, the mesh is scaled so its
    // shoulder line (arm centre height) sits where Mixamo's does, the legs are stretched a little
    // so the crotch sits at Mixamo's height too (the torso takes up the difference, nothing above
    // the shoulders moves), the feet are centred on the origin, and the result is saved as one
    // mesh + one material in a plain prefab facing +Z. Also reports flipped faces and loose pieces.
    public static class HeroFit
    {
        public sealed class Result
        {
            public string prefabPath, meshPath;
            public float scale, legStretch, torsoSquash;
            public Vector3 offset;
            public string report;
        }

        static float FeetMeanZ(HeroFrame.Frame f, float below)
        {
            float sum = 0f;
            int count = 0;
            foreach (Vector3[] t in f.triangles)
                foreach (Vector3 v in t)
                    if (v.y - f.meshMin.y < below) { sum += v.z; count++; }
            return count > 0 ? sum / count : 0f;
        }

        public static Result Fit(string sourcePrefabPath, string outputFolder, string outputName)
        {
            var report = new StringBuilder();
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePrefabPath);
            var renderers = source.GetComponentsInChildren<MeshRenderer>(true);
            var filters = source.GetComponentsInChildren<MeshFilter>(true);
            report.Append($"source {sourcePrefabPath}: {filters.Length} mesh(es), {renderers.Sum(r => r.sharedMaterials.Length)} material slot(s)\n");

            HeroFrame.Frame mixamo = HeroFrame.MeasureMixamo();
            HeroFrame.Landmarks target = HeroFrame.MeasureLandmarks(mixamo);
            HeroFrame.Frame raw = HeroFrame.MeasureAsset(source, "raw");
            HeroFrame.Landmarks before = HeroFrame.MeasureLandmarks(raw);
            report.Append(target.Format("Mixamo")).Append('\n').Append(before.Format("raw")).Append('\n');

            // Merge every mesh under the prefab into one, in the prefab root's space (root at origin,
            // with its own rotation, as HeroFrame measured it).
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var tangents = new List<Vector4>();
            var uvs = new List<Vector2>();
            var indices = new List<int>();
            Matrix4x4 rootRotation = Matrix4x4.Rotate(source.transform.rotation);
            foreach (MeshFilter filter in filters)
            {
                UnityEngine.Mesh m = filter.sharedMesh;
                Matrix4x4 toRoot = rootRotation * source.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                int baseIndex = positions.Count;
                positions.AddRange(m.vertices.Select(v => toRoot.MultiplyPoint3x4(v)));
                normals.AddRange(m.normals.Select(n => toRoot.MultiplyVector(n).normalized));
                Vector4[] tg = m.tangents;
                tangents.AddRange(tg.Length == m.vertexCount
                    ? tg.Select(t => { Vector3 d = toRoot.MultiplyVector(new Vector3(t.x, t.y, t.z)).normalized; return new Vector4(d.x, d.y, d.z, t.w); })
                    : Enumerable.Repeat(new Vector4(1, 0, 0, 1), m.vertexCount));
                uvs.AddRange(m.uv.Length == m.vertexCount ? m.uv : new Vector2[m.vertexCount]);
                indices.AddRange(m.triangles.Select(i => i + baseIndex));
            }

            // Uniform scale on the shoulder line, then the leg stretch.
            float rawArm = (before.armYL + before.armYR) * 0.5f;
            float targetArm = (target.armYL + target.armYR) * 0.5f;
            float scale = targetArm / rawArm;
            float floor = raw.meshMin.y;
            float crotchScaled = before.crotchY * scale;
            float legStretch = target.crotchY / crotchScaled;
            float torsoSquash = (targetArm - target.crotchY) / (targetArm - crotchScaled);
            float MapY(float y)
            {
                if (y <= crotchScaled) return y * legStretch;
                if (y < targetArm) return target.crotchY + (y - crotchScaled) * torsoSquash;
                return y;
            }
            for (int i = 0; i < positions.Count; i++)
            {
                Vector3 p = positions[i];
                p = new Vector3(p.x * scale, (p.y - floor) * scale, p.z * scale);
                p.y = MapY(p.y);
                positions[i] = p;
            }

            // Centre: x on the mesh's left/right middle; z so the feet sit where Mixamo's do.
            var tmpFrame = new HeroFrame.Frame { name = "scaled" };
            for (int t = 0; t < indices.Count; t += 3)
                tmpFrame.triangles.Add(new[] { positions[indices[t]], positions[indices[t + 1]], positions[indices[t + 2]] });
            tmpFrame.meshMin = new Vector3(positions.Min(p => p.x), positions.Min(p => p.y), positions.Min(p => p.z));
            tmpFrame.meshMax = new Vector3(positions.Max(p => p.x), positions.Max(p => p.y), positions.Max(p => p.z));
            float dx = -(tmpFrame.meshMin.x + tmpFrame.meshMax.x) * 0.5f;
            float dz = FeetMeanZ(mixamo, 0.12f) - FeetMeanZ(tmpFrame, 0.12f);
            float dy = -tmpFrame.meshMin.y;
            var offset = new Vector3(dx, dy, dz);
            for (int i = 0; i < positions.Count; i++)
                positions[i] += offset;

            // Flipped faces: winding normal against the stored vertex normals.
            int flipped = 0;
            for (int t = 0; t < indices.Count; t += 3)
            {
                Vector3 a = positions[indices[t]], b = positions[indices[t + 1]], c = positions[indices[t + 2]];
                Vector3 face = Vector3.Cross(b - a, c - a);
                Vector3 vn = normals[indices[t]] + normals[indices[t + 1]] + normals[indices[t + 2]];
                if (face.sqrMagnitude > 1e-14f && Vector3.Dot(face, vn) < 0f)
                    flipped++;
            }
            // Loose pieces: connected by triangles or by shared positions (UV seams split vertices).
            int pieces = CountPieces(positions, indices, out List<int> pieceSizes);

            var mesh = new UnityEngine.Mesh { name = outputName + "_Mesh" };
            mesh.indexFormat = positions.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();

            Directory.CreateDirectory(outputFolder);
            string meshPath = outputFolder + "/" + outputName + "_Mesh.asset";
            AssetDatabase.CreateAsset(mesh, meshPath);

            Material material = renderers.SelectMany(r => r.sharedMaterials).FirstOrDefault(mt => mt != null);
            var go = new GameObject(outputName);
            try
            {
                var body = new GameObject("Body");
                body.transform.SetParent(go.transform, false);
                body.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(meshPath);
                body.AddComponent<MeshRenderer>().sharedMaterial = material;
                string prefabPath = outputFolder + "/" + outputName + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(go, prefabPath);

                HeroFrame.Frame fitted = HeroFrame.MeasureAsset(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath), "fitted");
                HeroFrame.Landmarks after = HeroFrame.MeasureLandmarks(fitted);
                report.Append($"scale {scale:F4}, leg stretch {legStretch:F4}, torso squash {torsoSquash:F4}, offset {offset.ToString("F4")}\n");
                report.Append(after.Format("fitted")).Append('\n');
                report.Append($"triangles {indices.Count / 3}, vertices {positions.Count}, flipped faces {flipped}, pieces {pieces} (largest {string.Join(",", pieceSizes.Take(5))})\n");
                report.Append($"material {(material != null ? material.name : "none")}\n");
                return new Result { prefabPath = prefabPath, meshPath = meshPath, scale = scale, legStretch = legStretch, torsoSquash = torsoSquash, offset = offset, report = report.ToString() };
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        static int CountPieces(List<Vector3> positions, List<int> indices, out List<int> sizes)
        {
            var parent = Enumerable.Range(0, positions.Count).ToArray();
            int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
            void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }
            var byPosition = new Dictionary<Vector3, int>();
            for (int i = 0; i < positions.Count; i++)
            {
                if (byPosition.TryGetValue(positions[i], out int other)) Union(i, other);
                else byPosition[positions[i]] = i;
            }
            for (int t = 0; t < indices.Count; t += 3)
            {
                Union(indices[t], indices[t + 1]);
                Union(indices[t], indices[t + 2]);
            }
            sizes = Enumerable.Range(0, positions.Count).GroupBy(Find).Select(g => g.Count()).OrderByDescending(c => c).ToList();
            return sizes.Count;
        }

        // Front and side overlays of a model on the Mixamo character, each standing on the floor.
        public static void WriteOverlays(GameObject model, string folder, string prefix)
        {
            HeroFrame.Frame mixamo = HeroFrame.MeasureMixamo();
            HeroFrame.Frame hero = HeroFrame.MeasureAsset(model, prefix);
            HeroFrame.SaveOverlay(mixamo, hero, HeroFrame.View.Front, 1024, Path.Combine(folder, prefix + "_vs_mixamo_front.png"));
            HeroFrame.SaveOverlay(mixamo, hero, HeroFrame.View.Side, 1024, Path.Combine(folder, prefix + "_vs_mixamo_side.png"));
        }
    }
}
