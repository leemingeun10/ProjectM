using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CharacterPipeline
{
    // Chapter looks for the textured player model. Multiplying the whole texture by one colour
    // (what the appearance table's tint does) would also darken the skin, hair and headband, so a
    // chapter look is a recoloured copy of the colour texture instead: only the clothes change
    // (low-saturation texels outside the head), keeping their light and shade (the new
    // colour is scaled by each texel's brightness against the clothes' mean). Each look is a
    // material + a prefab variant of the player model; the table rows point at them with a white
    // tint (no change).
    public static class HeroLooks
    {
        public const string Folder = "Assets/CharacterArt/Generated/Hero";

        public static string Make(string suffix, Color clothes)
        {
            string colorSource = Folder + "/Hero_Color.png";
            var mesh = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(Folder + "/Hero_SkinMesh.asset");
            Vector3[] positions = mesh.vertices; // bind pose = the T-pose, model space
            int[] triangles = mesh.triangles;
            var bm = new BindMesh { uv = mesh.uv, triangles = triangles };
            // The head (face, eyes, hair, headband) is left alone: a box above the collar.
            const float headBottom = 1.58f, headHalfWidth = 0.14f;
            Texture2D tex = BindMesh.ReadPixelsFromFile(colorSource);
            int w = tex.width, h = tex.height;
            var body = new bool[w * h];
            for (int t = 0; t < triangles.Length / 3; t++)
            {
                Vector3 c = (positions[triangles[t * 3]] + positions[triangles[t * 3 + 1]] + positions[triangles[t * 3 + 2]]) / 3f;
                if (!(c.y > headBottom && Mathf.Abs(c.x) < headHalfWidth))
                    bm.RasterizeTriangle(t, w, h, 16, (x, y) => body[y * w + x] = true);
            }
            Color[] px = tex.GetPixels();
            var weight = new float[px.Length];
            double lumSum = 0, weightSum = 0;
            for (int i = 0; i < px.Length; i++)
            {
                if (!body[i])
                    continue;
                Color.RGBToHSV(px[i], out _, out float s, out float v);
                // Grey cloth: low saturation and not near-black (no hair below the neck, but dark seams).
                float wgt = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, 0.22f, s))) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.06f, 0.14f, v));
                weight[i] = wgt;
                lumSum += PipelineMath.Luminance(px[i]) * wgt;
                weightSum += wgt;
            }
            float mean = (float)(lumSum / weightSum);
            float target = PipelineMath.Luminance(clothes);
            int changed = 0;
            for (int i = 0; i < px.Length; i++)
            {
                if (weight[i] <= 0f)
                    continue;
                // Light and shade relative to the clothes' mean, softened so a light colour does not clip to white.
                float k = 1f + (PipelineMath.Luminance(px[i]) / mean - 1f) * 0.6f;
                Color recoloured = new Color(Mathf.Clamp01(clothes.r * k), Mathf.Clamp01(clothes.g * k), Mathf.Clamp01(clothes.b * k), px[i].a);
                px[i] = Color.Lerp(px[i], recoloured, weight[i]);
                changed++;
            }
            tex.SetPixels(px);
            tex.Apply();
            string colorOut = $"{Folder}/Hero_Color_{suffix}.png";
            File.WriteAllBytes(Path.GetFullPath(colorOut), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(colorOut);
            MaterialStandard.ApplyImportSettings(colorOut, 1024, TextureImporterFormatSetting.ASTC_6x6, false);

            var baseMat = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Hero_Player.mat");
            string matPath = $"{Folder}/Hero_Player_{suffix}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(baseMat);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
                mat.CopyPropertiesFromMaterial(baseMat);
            var color = AssetDatabase.LoadAssetAtPath<Texture2D>(colorOut);
            mat.SetTexture("_BaseMap", color);
            mat.SetTexture("_MainTex", color);
            EditorUtility.SetDirty(mat);

            string variantPath = $"{Folder}/Hero_Player_{suffix}.prefab";
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Hero_Player.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            try
            {
                instance.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterial = mat;
                PrefabUtility.SaveAsPrefabAsset(instance, variantPath);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
            AssetDatabase.SaveAssets();
            return $"{suffix}: clothes -> #{ColorUtility.ToHtmlStringRGB(clothes)} (luminance {target:F2}; clothes mean was {mean:F2}), {changed} texels recoloured; {colorOut}, {matPath}, {variantPath}\n";
        }
    }
}
