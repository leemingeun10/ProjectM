using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace CharacterPipeline
{
    // Per-model clips for the player model, as the enemies got (EnemyFootFix): the shared Mixamo
    // clips retargeted onto the Tripo rig leave one sole several cm in the air in Idle and Guard.
    // A clip is re-baked for the model by evaluating it with Foot IK on (the clip's own foot goals,
    // which keep the Mixamo feet on the floor) and then setting the body down so the lower sole
    // touches the floor; the resulting Humanoid pose is keyed as muscles + body transform, with
    // everything baked into the pose (no root motion), so the battle's Animator, the lobby's
    // PlayableGraph and the training stage all show the same grounded pose without Foot IK.
    public static class HeroClips
    {
        const float FrameRate = 30f;

        public static GameObject HiddenInstance(string prefabPath)
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));
            instance.hideFlags = HideFlags.HideAndDontSave;
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var animator = instance.GetComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return instance;
        }

        // Evaluates `clip` at `time` on the instance like the battle does (root motion off).
        public static void Evaluate(Animator animator, AnimationClip clip, float time, bool footIK)
        {
            animator.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            PlayableGraph graph = PlayableGraph.Create("HeroClips");
            try
            {
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var output = AnimationPlayableOutput.Create(graph, "pose", animator);
                var playable = AnimationClipPlayable.Create(graph, clip);
                playable.SetApplyFootIK(footIK);
                output.SetSourcePlayable(playable);
                playable.SetTime(time);
                playable.SetTime(time);
                graph.Evaluate(0f);
            }
            finally
            {
                graph.Destroy();
            }
        }

        public static void Soles(GameObject instance, out float left, out float right)
        {
            var animator = instance.GetComponent<Animator>();
            var smr = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(r => r.sharedMesh.vertexCount).First();
            BattlePrefab.SoleHeights(smr, animator, out left, out right);
        }

        static readonly string[] RootNames = { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };

        // Muscle names as clip attributes (body muscles only: the Tripo rig has no fingers).
        static IEnumerable<(int index, string attribute)> BodyMuscles()
        {
            for (int i = 0; i < HumanTrait.MuscleCount; i++)
            {
                string n = HumanTrait.MuscleName[i];
                if (n.Contains("Thumb") || n.Contains("Index") || n.Contains("Middle") || n.Contains("Ring") || n.Contains("Little"))
                    continue;
                yield return (i, n);
            }
        }

        // Writes a grounded copy of `source` for the model. Returns a report line.
        public static string BakeGrounded(string prefabPath, AnimationClip source, string outPath, bool loop)
        {
            GameObject instance = HiddenInstance(prefabPath);
            var report = new StringBuilder();
            try
            {
                var animator = instance.GetComponent<Animator>();
                var handler = new HumanPoseHandler(animator.avatar, instance.transform);
                var pose = new HumanPose();
                int frames = Mathf.Max(2, Mathf.RoundToInt(source.length * FrameRate) + 1);
                var muscles = BodyMuscles().ToList();
                var rootCurves = RootNames.Select(_ => new AnimationCurve()).ToArray();
                var muscleCurves = muscles.Select(_ => new AnimationCurve()).ToArray();
                float worstBefore = 0f, worstAfter = 0f, maxGap = 0f;
                for (int f = 0; f < frames; f++)
                {
                    float t = source.length * f / (frames - 1);
                    Evaluate(animator, source, t, false);
                    Soles(instance, out float l0, out float r0);
                    worstBefore = Mathf.Max(worstBefore, Mathf.Max(Mathf.Abs(l0), Mathf.Abs(r0)));

                    Evaluate(animator, source, t, true);
                    handler.GetHumanPose(ref pose);
                    // Set the body down (or up) so the lower sole is on the floor: measure, move the
                    // body by the error, measure again (the body position unit is found on the way).
                    Soles(instance, out float l, out float r);
                    float error = Mathf.Min(l, r);
                    Vector3 body = pose.bodyPosition;
                    pose.bodyPosition = body - new Vector3(0f, error, 0f);
                    handler.SetHumanPose(ref pose);
                    Soles(instance, out float l2, out float r2);
                    float moved = error - Mathf.Min(l2, r2);
                    if (Mathf.Abs(moved) > 1e-5f)
                    {
                        float unit = moved / error; // metres per body-position unit
                        pose.bodyPosition = body - new Vector3(0f, error / unit, 0f);
                        handler.SetHumanPose(ref pose);
                    }
                    handler.GetHumanPose(ref pose);
                    Soles(instance, out float l3, out float r3);
                    worstAfter = Mathf.Max(worstAfter, Mathf.Abs(Mathf.Min(l3, r3)));
                    maxGap = Mathf.Max(maxGap, Mathf.Abs(l3 - r3));

                    float[] root = { pose.bodyPosition.x, pose.bodyPosition.y, pose.bodyPosition.z, pose.bodyRotation.x, pose.bodyRotation.y, pose.bodyRotation.z, pose.bodyRotation.w };
                    for (int i = 0; i < root.Length; i++)
                        rootCurves[i].AddKey(new Keyframe(t, root[i]));
                    for (int m = 0; m < muscles.Count; m++)
                        muscleCurves[m].AddKey(new Keyframe(t, pose.muscles[muscles[m].index]));
                }
                handler.Dispose();

                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(outPath);
                if (clip == null)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(outPath));
                    clip = new AnimationClip { frameRate = FrameRate };
                    AssetDatabase.CreateAsset(clip, outPath);
                }
                clip.ClearCurves();
                clip.frameRate = FrameRate;
                var bindings = new List<EditorCurveBinding>();
                var curves = new List<AnimationCurve>();
                for (int i = 0; i < RootNames.Length; i++)
                {
                    bindings.Add(EditorCurveBinding.FloatCurve("", typeof(Animator), RootNames[i]));
                    curves.Add(rootCurves[i]);
                }
                for (int m = 0; m < muscles.Count; m++)
                {
                    bindings.Add(EditorCurveBinding.FloatCurve("", typeof(Animator), muscles[m].attribute));
                    curves.Add(muscleCurves[m]);
                }
                AnimationUtility.SetEditorCurves(clip, bindings.ToArray(), curves.ToArray());
                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = loop;
                settings.loopBlendOrientation = true;
                settings.loopBlendPositionY = true;
                settings.loopBlendPositionXZ = true;
                settings.keepOriginalOrientation = true;
                settings.keepOriginalPositionY = true;
                settings.keepOriginalPositionXZ = true;
                settings.heightFromFeet = false;
                settings.level = 0f;
                settings.orientationOffsetY = 0f;
                settings.startTime = 0f;
                settings.stopTime = source.length;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                EditorUtility.SetDirty(clip);
                AssetDatabase.SaveAssets();

                // Check: the written clip, played without Foot IK.
                float checkWorst = 0f, checkGap = 0f;
                for (int f = 0; f < frames; f += Mathf.Max(1, frames / 12))
                {
                    Evaluate(animator, clip, source.length * f / (frames - 1), false);
                    Soles(instance, out float l, out float r);
                    checkWorst = Mathf.Max(checkWorst, Mathf.Abs(Mathf.Min(l, r)));
                    checkGap = Mathf.Max(checkGap, Mathf.Abs(l - r));
                }
                report.Append($"{outPath}: {frames} frames from {AssetDatabase.GetAssetPath(source)}; original: worst sole {worstBefore * 100f:F1} cm; " +
                              $"baked: lower sole off the floor at most {worstAfter * 100f:F2} cm, feet height gap at most {maxGap * 100f:F1} cm; " +
                              $"replayed: lower sole {checkWorst * 100f:F2} cm, gap {checkGap * 100f:F1} cm");
                return report.ToString();
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        // Override controller for the player model: the given clips replace the base controller's.
        public static string WriteOverride(string path, Dictionary<string, AnimationClip> byState)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(HeroRig.ControllerPath);
            var overrides = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            if (overrides == null)
            {
                overrides = new AnimatorOverrideController(controller);
                AssetDatabase.CreateAsset(overrides, path);
            }
            overrides.runtimeAnimatorController = controller;
            var sb = new StringBuilder(path + ":");
            foreach (ChildAnimatorState state in controller.layers[0].stateMachine.states)
            {
                if (!byState.TryGetValue(state.state.name, out AnimationClip clip) || !(state.state.motion is AnimationClip original))
                    continue;
                overrides[original] = clip;
                sb.Append($" {state.state.name} -> {clip.name};");
            }
            EditorUtility.SetDirty(overrides);
            AssetDatabase.SaveAssets();
            return sb.ToString();
        }

        // ---- checking motions ----

        // How close the hands and forearms come to the inside of the torso over the clip: the
        // smallest horizontal distance from the spine axis (hips -> neck), for points between hip
        // and shoulder height. Below ~0.10 m the arm is inside a body of this build.
        public static string ArmClearance(GameObject instance, AnimationClip clip, bool footIK, out float worst)
        {
            var animator = instance.GetComponent<Animator>();
            worst = float.MaxValue;
            string where = "";
            int frames = Mathf.Max(2, Mathf.RoundToInt(clip.length * 30f) + 1);
            for (int f = 0; f < frames; f++)
            {
                float t = clip.length * f / (frames - 1);
                Evaluate(animator, clip, t, footIK);
                Vector3 hips = animator.GetBoneTransform(HumanBodyBones.Hips).position;
                Vector3 neck = animator.GetBoneTransform(HumanBodyBones.Neck).position;
                foreach (var (label, a, b) in new[]
                         {
                             ("L hand", HumanBodyBones.LeftHand, HumanBodyBones.LeftHand), ("R hand", HumanBodyBones.RightHand, HumanBodyBones.RightHand),
                             ("L forearm", HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand), ("R forearm", HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand),
                         })
                {
                    Vector3 p = (animator.GetBoneTransform(a).position + animator.GetBoneTransform(b).position) * 0.5f;
                    Vector3 axis = neck - hips;
                    float s = Vector3.Dot(p - hips, axis) / axis.sqrMagnitude;
                    if (s < 0.1f || s > 0.9f)
                        continue;
                    float d = Vector3.Distance(p, hips + axis * s);
                    if (d < worst)
                    {
                        worst = d;
                        where = $"{label} at {t:F2} s";
                    }
                }
            }
            return worst == float.MaxValue ? "arms never level with the torso" : $"closest to the spine axis {worst * 100f:F1} cm ({where})";
        }

        // Walk clip in place: how fast the planted (lower) foot moves backward under the body, in
        // humanoid units per second at rate 1 (what StoryFieldController.walkClipSpeed must be for
        // the foot to stay put), plus the planted foot's sole height.
        public static string PlantedFootSpeed(GameObject instance, AnimationClip walk, out float unitsPerSecond)
        {
            var animator = instance.GetComponent<Animator>();
            Transform lf = animator.GetBoneTransform(HumanBodyBones.LeftFoot), rf = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            int frames = Mathf.RoundToInt(walk.length * 60f);
            float dt = walk.length / frames, travelled = 0f, planted = 0f, soleSum = 0f;
            Vector3? lastL = null, lastR = null;
            int lastLower = -1;
            for (int f = 0; f <= frames; f++)
            {
                Evaluate(animator, walk, f * dt, false);
                // The planted foot = the lower ankle (mesh soles are not reliable on every rig).
                Vector3 pl = lf.position, pr = rf.position;
                float l = pl.y, r = pr.y;
                int lower = l < r ? 0 : 1;
                if (lastL.HasValue && lower == lastLower)
                {
                    Vector3 d = lower == 0 ? pl - lastL.Value : pr - lastR.Value;
                    travelled += -d.z; // backward along the walking direction (+Z)
                    planted += dt;
                    soleSum += Mathf.Min(l, r) * dt;
                }
                lastL = pl;
                lastR = pr;
                lastLower = lower;
            }
            float metres = planted > 0f ? travelled / planted : 0f;
            unitsPerSecond = metres / animator.humanScale;
            return $"planted foot moves back {metres:F3} m/s = {unitsPerSecond:F3} humanoid units/s (humanScale {animator.humanScale:F3}); mean planted ankle height {(planted > 0f ? soleSum / planted : 0f) * 100f:F1} cm";
        }

        // A grey 5 x 5 x 80 cm box like the scene's TempSword at the model's SwordSocket (the blade
        // centre 0.4 m along it), parented to the socket so it follows the hand.
        public static GameObject AddSword(GameObject instance)
        {
            var animator = instance.GetComponent<Animator>();
            Transform socket = animator.GetBoneTransform(HumanBodyBones.RightHand).Find(BattlePrefab.SocketName);
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "CheckSword";
            box.hideFlags = HideFlags.HideAndDontSave;
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.transform.SetParent(socket, false);
            box.transform.localPosition = Vector3.forward * 0.4f;
            box.transform.localRotation = Quaternion.identity;
            Vector3 s = socket.lossyScale;
            box.transform.localScale = new Vector3(0.05f / s.x, 0.05f / s.x, 0.8f / s.x);
            return box;
        }

        // Frames of `clip` where the blade (socket + 8..80 cm along it) goes into the body: a blade
        // sample counts as inside when it is within 4 cm of a body vertex and behind that vertex's
        // normal. The right hand and forearm (what holds the sword) are left out.
        public static string BladeIntoBody(GameObject instance, AnimationClip clip, bool footIK, out int badFrames, out int frames)
        {
            var animator = instance.GetComponent<Animator>();
            var smr = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(r => r.sharedMesh.vertexCount).First();
            Transform socket = animator.GetBoneTransform(HumanBodyBones.RightHand).Find(BattlePrefab.SocketName);
            var skip = new HashSet<Transform>(animator.GetBoneTransform(HumanBodyBones.RightLowerArm).GetComponentsInChildren<Transform>(true));
            BoneWeight[] bw = smr.sharedMesh.boneWeights;
            Transform[] bones = smr.bones;
            var keep = Enumerable.Range(0, bw.Length).Where(i => !skip.Contains(bones[bw[i].boneIndex0])).ToArray();
            frames = Mathf.Max(2, Mathf.RoundToInt(clip.length * 30f) + 1);
            badFrames = 0;
            var baked = new UnityEngine.Mesh();
            var bad = new List<string>();
            float deepest = 0f;
            for (int f = 0; f < frames; f++)
            {
                float t = clip.length * f / (frames - 1);
                Evaluate(animator, clip, t, footIK);
                smr.BakeMesh(baked, true);
                Matrix4x4 m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                Vector3[] v = baked.vertices;
                Vector3[] n = baked.normals;
                bool hit = false;
                for (float d = 0.08f; d <= 0.80f && !hit; d += 0.04f)
                {
                    Vector3 p = socket.position + socket.forward * d;
                    float best = 0.04f * 0.04f;
                    int nearest = -1;
                    foreach (int i in keep)
                    {
                        Vector3 w = m.MultiplyPoint3x4(v[i]);
                        float sq = (w - p).sqrMagnitude;
                        if (sq < best)
                        {
                            best = sq;
                            nearest = i;
                        }
                    }
                    if (nearest >= 0 && Vector3.Dot(p - m.MultiplyPoint3x4(v[nearest]), m.MultiplyVector(n[nearest])) < 0f)
                    {
                        hit = true;
                        deepest = Mathf.Max(deepest, Mathf.Sqrt(best));
                        bad.Add($"{t:F2}s@{d * 100f:F0}cm({bones[bw[nearest].boneIndex0].name})");
                    }
                }
                if (hit)
                    badFrames++;
            }
            Object.DestroyImmediate(baked);
            return $"{clip.name}: {badFrames}/{frames} frames with the blade in the body" + (bad.Count > 0 ? ": " + string.Join(", ", bad.Take(8)) + (bad.Count > 8 ? " …" : "") : "");
        }

        // Contact sheet: `columns` evenly spaced frames per clip, one row per clip, fixed camera
        // (3/4 front view), same scale for every model.
        public static void RenderSheet(string prefabPath, IList<(string label, AnimationClip clip, bool footIK)> rows, string outPath, int columns = 6, int cell = 220, bool withSword = false, float orthoSize = 1.25f, Vector3? lookAt = null, float yaw = 35f)
        {
            GameObject instance = HiddenInstance(prefabPath);
            if (withSword)
                AddSword(instance);
            var camGo = new GameObject("SheetCam") { hideFlags = HideFlags.HideAndDontSave };
            var lightGo = new GameObject("SheetLight") { hideFlags = HideFlags.HideAndDontSave };
            Vector3 away = new Vector3(5000f, 0f, -5000f);
            var rt = new RenderTexture(cell, cell * 3 / 2, 24) { antiAliasing = 4 };
            var sheet = new Texture2D(cell * columns, rt.height * rows.Count, TextureFormat.RGBA32, false);
            var frameTex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            try
            {
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                lightGo.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = orthoSize;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.87f, 0.87f, 0.85f);
                cam.targetTexture = rt;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 30f;
                Quaternion view = Quaternion.Euler(8f, 180f + yaw, 0f);
                var animator = instance.GetComponent<Animator>();
                for (int r = 0; r < rows.Count; r++)
                {
                    for (int c = 0; c < columns; c++)
                    {
                        float t = rows[r].clip.length * c / (columns - 1);
                        Evaluate(animator, rows[r].clip, t, rows[r].footIK);
                        instance.transform.position = away;
                        camGo.transform.SetPositionAndRotation(away + (lookAt ?? new Vector3(0f, 1.0f, 0f)) - view * Vector3.forward * 10f, view);
                        var standIns = HeroGrip.BakeStandIns(instance);
                        cam.Render();
                        HeroGrip.RestoreStandIns(instance, standIns);
                        RenderTexture.active = rt;
                        frameTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                        frameTex.Apply();
                        RenderTexture.active = null;
                        sheet.SetPixels(c * rt.width, (rows.Count - 1 - r) * rt.height, rt.width, rt.height, frameTex.GetPixels());
                    }
                }
                sheet.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
                File.WriteAllBytes(Path.GetFullPath(outPath), sheet.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(instance);
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(lightGo);
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(sheet);
                Object.DestroyImmediate(frameTex);
            }
        }

        public static AnimationClip StateClip(string stateName)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(HeroRig.ControllerPath);
            return controller.layers[0].stateMachine.states.First(s => s.state.name == stateName).state.motion as AnimationClip;
        }
    }
}
