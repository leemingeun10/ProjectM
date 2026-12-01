using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CharacterPipeline
{
    // Builds the player's Humanoid prefab from a Tripo-rigged GLB (the rigging service returns a
    // GLB when the input was a prefab, and a GLB has no ModelImporter, so the FBX steps of the
    // pipeline cannot run on it). Same results as HumanoidSetup + TPoseSolver + MaterialStandard
    // + HemWeights(weld) + BattlePrefab, done on an instance:
    //   - the rig's 1 m normalisation is undone by scaling bones and mesh (no root scale), so the
    //     shoulder line sits at the height measured on the fitted mesh (HeroFit),
    //   - origin at the soles, centred, facing +Z,
    //   - seam weights welded, bones put into an exact T-pose,
    //   - an Avatar built with AvatarBuilder from that T-pose (mapping as for the Tripo enemies),
    //   - a matte material with island-padded copies of the generated textures (1024 / ASTC),
    //   - a SwordSocket at the palm (the hands are open, so no fist hole to measure).
    public static class HeroRig
    {
        public const string RoninFbx = "Assets/CharacterArt/Generated/Ronin_V2/Ronin_V2_Assets/selected.fbx";
        public const string ControllerPath = "Assets/CharacterArt/CharacterAnimator.controller";

        public sealed class Settings
        {
            public string glbPath;
            public string outputFolder;
            public string outputName = "Hero";
            public string colorSource;   // 2048 colour texture of the generated mesh
            public string normalSource;  // 2048 normal map
            public float targetShoulderY = 1.437f; // Mixamo arm centre height (HeroFrame landmarks)
            public float smoothness = 0.15f;
            public int maxTextureSize = 1024;
        }

        public static string PrefabPath(Settings s) => $"{s.outputFolder}/{s.outputName}_Player.prefab";

        public static string Build(Settings s)
        {
            var report = new StringBuilder("HeroRig:\n");
            var glbRoot = AssetDatabase.LoadAssetAtPath<GameObject>(s.glbPath);
            GameObject source = Object.Instantiate(glbRoot);
            source.hideFlags = HideFlags.HideAndDontSave;
            var root = new GameObject(s.outputName) { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                source.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var smr = source.GetComponentInChildren<SkinnedMeshRenderer>(true);
                // GLB layout: selected / scene / Armature / { Body (skinned mesh), Root / Hip / ... }
                Transform armature = source.GetComponentsInChildren<Transform>(true).First(t => t.name == "Armature");
                // Re-home: root / Armature(the bone tree top) and root / Body (the skinned mesh).
                armature.SetParent(root.transform, true);
                smr.transform.SetParent(root.transform, true);
                smr.transform.localPosition = Vector3.zero;
                smr.transform.localRotation = Quaternion.identity;
                smr.transform.localScale = Vector3.one;
                smr.name = "Body";
                report.Append($" bones {smr.bones.Length}, top bone '{armature.name}', mesh {smr.sharedMesh.vertexCount} verts / {smr.sharedMesh.triangles.Length / 3} tris\n");

                // Bake whatever world transform the armature top had into its children so the
                // armature top is identity (no hidden rotation or scale above the hips).
                BakeTopTransform(armature);

                // Mesh copy in the Body's space from the current (bind) pose.
                UnityEngine.Mesh mesh = Object.Instantiate(smr.sharedMesh);
                mesh.name = s.outputName + "_Mesh";
                smr.sharedMesh = mesh;
                // The Body moved to the root (its old parent was rotated): re-express the skinned
                // shape in its new space and rebind (scale 1 = no size change).
                ScaleSkinned(root.transform, smr, 1f);

                // Scale: the shoulder line (landmark) to the target height.
                HeroFrame.Frame frame = HeroFrame.Measure(root, "rigged (raw)");
                HeroFrame.Landmarks lm = HeroFrame.MeasureLandmarks(frame);
                float armY = (lm.armYL + lm.armYR) * 0.5f;
                float scale = s.targetShoulderY / armY;
                report.Append($" rigged mesh: height {lm.height:F3}, shoulder line {armY:F3} -> scale {scale:F4}\n");
                ScaleSkinned(root.transform, smr, scale);
                frame = HeroFrame.Measure(root, "scaled");
                Vector3 shift = new Vector3(-(frame.meshMin.x + frame.meshMax.x) * 0.5f, -frame.meshMin.y, 0f);
                // Moving the bones moves the skinned mesh with them (bind poses unchanged).
                armature.position += shift;

                // Seam weights.
                BoneWeight[] weights = mesh.boneWeights;
                int welded = HemWeights.WeldSeams(mesh.vertices, weights);
                mesh.boneWeights = weights;
                report.Append($" seam weld: {welded} positions averaged\n");

                // Humanoid mapping (same Tripo bone names as the enemies).
                Avatar ronin = HumanoidSetup.LoadAvatar(RoninFbx);
                HumanDescription template = ronin.humanDescription;
                var byName = root.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
                HumanBone[] human = template.human.Where(h => byName.ContainsKey(h.boneName)).ToArray();
                Func<string, Transform> bone = HumanoidSetup.HumanLookup(human, byName);
                Dictionary<string, float> before = TPoseSolver.Measure(bone);
                TPoseSolver.Solve(bone);
                Dictionary<string, float> after = TPoseSolver.Measure(bone);
                report.Append(" T-pose (angle from target, before -> after):\n").Append(TPoseSolver.Format(before, after));

                // Soles back on the floor after the T-pose (legs straightened).
                frame = HeroFrame.Measure(root, "t-posed");
                armature.position += new Vector3(0f, -frame.meshMin.y, 0f);
                // Origin straight under the hips, as on the Mixamo character (hips at x 0, z 0).
                Vector3 hipsAt = bone("Hips").position;
                armature.position += new Vector3(-hipsAt.x, 0f, -hipsAt.z);
                report.Append($" origin moved under the hips by ({-hipsAt.x:F4}, 0, {-hipsAt.z:F4})\n");

                // Joint heights as on the Mixamo character: the Tripo rig puts the hip joints at the
                // pelvis top and the ankles at the soles. Make the T-pose the bind pose, then move
                // those joints (children stay where they are; the mesh does not move).
                ScaleSkinned(root.transform, smr, 1f);
                float hipsY = bone("Hips").position.y;
                foreach (string side in new[] { "Left", "Right" })
                {
                    Transform thigh = bone(side + "UpperLeg"), calf = bone(side + "LowerLeg"), foot = bone(side + "Foot");
                    Vector3 thighBefore = thigh.position, footBefore = foot.position;
                    MoveJoint(thigh, new Vector3(thigh.position.x, hipsY * MixamoThighOfHips, thigh.position.z));
                    MoveJoint(foot, new Vector3(calf.position.x, hipsY * MixamoAnkleOfHips, calf.position.z));
                    report.Append($" {side} hip joint {thighBefore.y:F3} -> {thigh.position.y:F3} m, ankle {footBefore.y:F3} -> {foot.position.y:F3} m\n");
                }
                RebindFromCurrentPose(smr);
                after = TPoseSolver.Measure(bone);
                report.Append(" after moving the joints: " + string.Join(", ", after.Select(kv => $"{kv.Key} {kv.Value:F2}°")) + "\n");

                var description = template;
                description.human = human;
                description.skeleton = root.GetComponentsInChildren<Transform>(true).Select(t => new SkeletonBone
                {
                    name = t.name,
                    position = t.localPosition,
                    rotation = t.localRotation,
                    scale = t.localScale,
                }).ToArray();
                Avatar avatar = AvatarBuilder.BuildHumanAvatar(root, description);
                avatar.name = s.outputName + "Avatar";
                report.Append($" avatar valid={avatar.isValid} human={avatar.isHuman}, mapped {human.Length} bones\n");
                if (!avatar.isValid || !avatar.isHuman)
                    throw new InvalidOperationException("Avatar build failed:\n" + report);

                // Assets.
                Directory.CreateDirectory(s.outputFolder);
                string meshPath = $"{s.outputFolder}/{s.outputName}_SkinMesh.asset";
                string avatarPath = $"{s.outputFolder}/{s.outputName}_Avatar.asset";
                SaveOrReplace(mesh, meshPath);
                SaveOrReplace(avatar, avatarPath);
                mesh = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(meshPath);
                avatar = AssetDatabase.LoadAssetAtPath<Avatar>(avatarPath);
                smr.sharedMesh = mesh;

                Material material = BuildMaterial(s, smr, report);
                smr.sharedMaterial = material;
                Transform hips = bone("Hips");
                smr.rootBone = hips;
                smr.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.6f);
                smr.updateWhenOffscreen = false;

                var animator = root.AddComponent<Animator>();
                animator.avatar = avatar;
                // The model's own override controller (grounded Idle / Guard, its hit clips) once it exists.
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{s.outputFolder}/{s.outputName}_Animator.overrideController")
                                                     ?? AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
                animator.applyRootMotion = false;

                report.Append(PlaceSocket(smr, bone("RightHand"), bone("RightLowerArm"), root.transform));

                root.hideFlags = HideFlags.None;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    t.gameObject.hideFlags = HideFlags.None;
                string prefabPath = PrefabPath(s);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                report.Append($" saved {prefabPath} ({meshPath}, {avatarPath})\n");
                AssetDatabase.SaveAssets();
                return report.ToString();
            }
            finally
            {
                Object.DestroyImmediate(source);
                Object.DestroyImmediate(root);
            }
        }

        // Makes `top` identity in its parent by pushing its world rotation/scale into its children.
        static void BakeTopTransform(Transform top)
        {
            var children = top.Cast<Transform>().ToList();
            var world = children.Select(c => (c, c.position, c.rotation)).ToList();
            top.localPosition = Vector3.zero;
            top.localRotation = Quaternion.identity;
            top.localScale = Vector3.one;
            foreach (var (c, p, r) in world)
            {
                c.SetPositionAndRotation(p, r);
                c.localScale = Vector3.one;
            }
        }

        // Bind poses from where the bones are now (the mesh must already look right in this pose,
        // which holds for the unposed import and after a uniform scale of bones + vertices).
        static void RebindFromCurrentPose(SkinnedMeshRenderer smr)
        {
            Matrix4x4 meshToWorld = smr.transform.localToWorldMatrix;
            smr.sharedMesh.bindposes = smr.bones.Select(b => b.worldToLocalMatrix * meshToWorld).ToArray();
        }

        static void ScaleSkinned(Transform root, SkinnedMeshRenderer smr, float scale)
        {
            // Vertices: bake the current skinned shape into Body space, scaled.
            var baked = new UnityEngine.Mesh();
            smr.BakeMesh(baked, true);
            UnityEngine.Mesh mesh = smr.sharedMesh;
            mesh.vertices = baked.vertices.Select(v => v * scale).ToArray();
            mesh.normals = baked.normals;
            if (baked.tangents.Length == mesh.vertexCount)
                mesh.tangents = baked.tangents;
            Object.DestroyImmediate(baked);
            // Bones: every local position below the root scales (the root itself stays at the origin).
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == root || t == smr.transform)
                    continue;
                t.localPosition *= scale;
            }
            RebindFromCurrentPose(smr);
            mesh.RecalculateBounds();
        }

        // Mixamo Character_TPose bind pose: hip joints (UpperLeg) at 0.931 m and ankles (Foot) at
        // 0.105 m with the hips at 0.998 m (HeroFrame step 1).
        const float MixamoThighOfHips = 0.931f / 0.998f;
        const float MixamoAnkleOfHips = 0.105f / 0.998f;

        static void MoveJoint(Transform joint, Vector3 position)
        {
            var children = joint.Cast<Transform>().Select(c => (c, c.position, c.rotation)).ToList();
            joint.position = position;
            foreach (var (c, p, r) in children)
                c.SetPositionAndRotation(p, r);
        }

        static void SaveOrReplace(Object asset, string path)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
        }

        static Material BuildMaterial(Settings s, SkinnedMeshRenderer smr, StringBuilder report)
        {
            string colorOut = $"{s.outputFolder}/{s.outputName}_Color.png";
            string normalOut = $"{s.outputFolder}/{s.outputName}_Normal.png";
            UnityEngine.Mesh mesh = smr.sharedMesh;
            Vector2[] uv = mesh.uv;
            int[] tris = mesh.triangles;
            foreach (var (src, dst, normal) in new[] { (s.colorSource, colorOut, false), (s.normalSource, normalOut, true) })
            {
                Texture2D tex = BindMesh.ReadPixelsFromFile(src);
                int w = tex.width, h = tex.height;
                var covered = new bool[w * h];
                var bm = new BindMesh { uv = uv, triangles = tris };
                for (int t = 0; t < tris.Length / 3; t++)
                    bm.RasterizeTriangle(t, w, h, 0, (x, y) => covered[y * w + x] = true);
                int pad = Mathf.Max(4, w / 128);
                int filled = MaterialStandard.Dilate(tex, covered, pad);
                tex.Apply();
                File.WriteAllBytes(Path.GetFullPath(dst), tex.EncodeToPNG());
                report.Append($" {dst}: {w}x{h} source, island padding {pad} px ({filled} texels)\n");
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(dst);
                MaterialStandard.ApplyImportSettings(dst, s.maxTextureSize, normal ? TextureImporterFormatSetting.ASTC_4x4 : TextureImporterFormatSetting.ASTC_6x6, normal);
            }

            string matPath = $"{s.outputFolder}/{s.outputName}_Player.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, matPath);
            }
            var color = AssetDatabase.LoadAssetAtPath<Texture2D>(colorOut);
            material.SetTexture("_BaseMap", color);
            material.SetTexture("_MainTex", color);
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalOut));
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Smoothness", s.smoothness);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            report.Append($" {matPath}: URP Lit, smoothness {s.smoothness}, textures {s.maxTextureSize} (ASTC 6x6 / 4x4)\n");
            return material;
        }

        // The palm centre on the hand's axis, the same place the Mixamo TempSword grip has
        // (0.43 of wrist-to-fingertip), blade along the body's forward axis.
        static string PlaceSocket(SkinnedMeshRenderer smr, Transform hand, Transform lowerArm, Transform body)
        {
            Vector3 axis = (hand.position - lowerArm.position).normalized;
            var handSet = new HashSet<Transform>(hand.GetComponentsInChildren<Transform>(true));
            var baked = new UnityEngine.Mesh();
            smr.BakeMesh(baked, true);
            Matrix4x4 m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
            BoneWeight[] bw = smr.sharedMesh.boneWeights;
            Transform[] bones = smr.bones;
            float reach = 0f;
            Vector3 sum = Vector3.zero;
            int count = 0;
            Vector3[] verts = baked.vertices;
            for (int i = 0; i < verts.Length; i++)
            {
                if (!handSet.Contains(bones[bw[i].boneIndex0]) || bw[i].weight0 < 0.5f)
                    continue;
                Vector3 p = m.MultiplyPoint3x4(verts[i]);
                reach = Mathf.Max(reach, Vector3.Dot(p - hand.position, axis));
                sum += p;
                count++;
            }
            Object.DestroyImmediate(baked);
            Transform old = hand.Find(BattlePrefab.SocketName);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var socket = new GameObject(BattlePrefab.SocketName).transform;
            socket.SetParent(hand, false);
            Vector3 grip = hand.position + axis * reach * 0.43f;
            socket.SetPositionAndRotation(grip, Quaternion.LookRotation(body.forward, body.up));
            return $" SwordSocket: wrist-to-fingertip {reach * 100f:F1} cm ({count} hand vertices), grip at 43% -> local {socket.localPosition.ToString("F4")}\n";
        }

        // Sole heights (cm, lowest..highest over 8 samples) of any Humanoid model asset playing one
        // state of the battle controller. For comparing a new model with the Mixamo character.
        public static string SoleRange(string assetPath, string state)
        {
            var inst = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(assetPath));
            inst.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var animator = inst.GetComponent<Animator>();
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
                animator.applyRootMotion = false;
                var smr = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(r => r.sharedMesh.vertexCount).First();
                animator.Rebind();
                float lMin = 99f, lMax = -99f, rMin = 99f, rMax = -99f;
                for (int k = 0; k < 8; k++)
                {
                    animator.Play(state, 0, k / 8f);
                    animator.Update(0f);
                    BattlePrefab.SoleHeights(smr, animator, out float l, out float r);
                    lMin = Mathf.Min(lMin, l); lMax = Mathf.Max(lMax, l);
                    rMin = Mathf.Min(rMin, r); rMax = Mathf.Max(rMax, r);
                }
                return $"{Path.GetFileName(assetPath)} {state}: left {lMin * 100f:F1}..{lMax * 100f:F1} cm, right {rMin * 100f:F1}..{rMax * 100f:F1} cm";
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        // Lowest soles while Idle plays (8 samples): the height offset that stands the model on the floor.
        public static string MeasureIdle(string prefabPath, string state, out float offset)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var instance = Object.Instantiate(prefab);
            instance.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var animator = instance.GetComponent<Animator>();
                var smr = instance.GetComponentInChildren<SkinnedMeshRenderer>(true);
                float left = float.MaxValue, right = float.MaxValue;
                animator.Rebind();
                for (int k = 0; k < 8; k++)
                {
                    animator.Play(state, 0, k / 8f);
                    animator.Update(0f);
                    BattlePrefab.SoleHeights(smr, animator, out float l, out float r);
                    left = Mathf.Min(left, l);
                    right = Mathf.Min(right, r);
                }
                offset = PipelineMath.GroundOffset(left, right);
                return $"{state} soles (lowest over 8 samples): left {left * 100f:F1} cm, right {right * 100f:F1} cm -> offset {offset * 100f:F1} cm";
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
