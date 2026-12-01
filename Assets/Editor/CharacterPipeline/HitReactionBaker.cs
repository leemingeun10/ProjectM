using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace CharacterPipeline
{
    // Bakes the clips a fighter plays when it is hit in battle, for the player model and every
    // enemy look: Battle_Ready (the stance it waits in), Hit_Light and Hit_Heavy.
    //
    // The stance is the last pose of that model's own Guard clip as the battle shows it, set down
    // so the lower sole is as high as it is in Idle (the player's Guard ends 17 cm in the air, see
    // below; the enemy looks' Guard clips are already grounded). The hit clips start and end in
    // that stance, so they follow it without a jump. In between only the upper body
    // moves: the spine bends the head back (away from the opponent), the neck throws the head
    // further back a moment later, and the arms trail behind the torso. The pelvis is pinned to
    // where Guard has it on every frame (humanoid clips place the body by its centre of mass, so
    // bending the spine alone would swing the legs), and the leg muscles are untouched: the feet
    // stay exactly where the stance has them. The fighter being shoved back by a heavy hit is done in
    // code (CharacterMotionPlayer), not in the clip.
    //
    // Which muscles bend "back" depends on how the guard pose is turned, so nothing is hard-coded:
    // the muscle offsets are found by sampling the model and following the measured gradient until
    // the head has moved and tilted by the target amount.
    //
    // Poses are sampled through a PlayableGraph on a hidden copy of the model with Apply Root
    // Motion off, the way the battle's Animator evaluates them. That matters for the guard pose:
    // the Guard clips do not bake their root transform into the pose, so in battle the body stays
    // where the clip started instead of following the curves (the player's Guard ends 17 cm above
    // where its curves put it). The hit clips are matched to that pose as it is shown, and bake
    // everything into the pose themselves, so what is keyed is what plays.
    //
    // Menu: Tools/Character Pipeline/Bake Battle Hit Reactions. Re-running rewrites the same .anim
    // assets in place and only adds what is missing to the controllers. Existing clips, their
    // import settings and the Guard / Idle states are not touched.
    public static class HitReactionBaker
    {
        public const string ControllerPath = "Assets/CharacterArt/CharacterAnimator.controller";
        public const string OutputRoot = "Assets/CharacterArt/HitReactions";
        public const string ReadyName = "Battle_Ready";
        public const float ReadyLength = 0.5f;
        public const string LightName = "Hit_Light";
        public const string HeavyName = "Hit_Heavy";
        const float FrameRate = 60f;

        public struct Spec
        {
            public string name;
            public float length;      // seconds
            public float headBack;    // metres the head travels back at the peak
            public float headTilt;    // degrees the head is thrown back at the peak
            public float rise;        // seconds from the start to the peak
            public float hold;        // seconds held at the peak
            public float recover;     // seconds from the peak back to the guard pose
            public float armTrail;    // 0..1: how far the hands stay behind the torso
        }

        public static readonly Spec Light = new Spec { name = LightName, length = 0.55f, headBack = 0.07f, headTilt = 14f, rise = 0.10f, hold = 0.05f, recover = 0.34f, armTrail = 0.4f };
        public static readonly Spec Heavy = new Spec { name = HeavyName, length = 0.70f, headBack = 0.17f, headTilt = 32f, rise = 0.12f, hold = 0.16f, recover = 0.36f, armTrail = 0.6f };

        static readonly string[] SpineMuscles =
        {
            "Spine Front-Back", "Spine Left-Right", "Chest Front-Back", "Chest Left-Right", "UpperChest Front-Back", "UpperChest Left-Right",
        };
        static readonly string[] HeadMuscles = { "Neck Nod Down-Up", "Head Nod Down-Up" };
        static readonly string[][] ArmMuscles =
        {
            new[] { "Left Arm Down-Up", "Left Arm Front-Back", "Left Forearm Stretch" },
            new[] { "Right Arm Down-Up", "Right Arm Front-Back", "Right Forearm Stretch" },
        };

        struct Pose
        {
            public Vector3 hips, head, leftFoot, rightFoot, leftHand, rightHand;
            public Quaternion hipsRot, headRot;
        }

        // One model being baked: the curve bindings of its Guard clip and a way to sample a pose.
        class Rig
        {
            public GameObject go;
            public Animator animator;
            public EditorCurveBinding[] bindings;
            public Dictionary<string, int> index = new Dictionary<string, int>();
            public AnimationClipSettings settings;
            public AnimationClip scratch;
            public AnimationCurve[] scratchCurves;
            public float rootScale;   // metres per unit of RootT
            public Pose reference;
            public int samples;

            // Lowest vertex among those that follow a foot, in the pose the copy was last sampled in.
            public float LowestSole()
            {
                Transform left = animator.GetBoneTransform(HumanBodyBones.LeftFoot), right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                float lowest = float.MaxValue;
                var mesh = new Mesh();
                foreach (SkinnedMeshRenderer renderer in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (renderer.sharedMesh == null)
                        continue;
                    Transform[] bones = renderer.bones;
                    var onFoot = new bool[bones.Length];
                    bool any = false;
                    for (int i = 0; i < bones.Length; i++)
                    {
                        onFoot[i] = bones[i] != null && (bones[i] == left || bones[i].IsChildOf(left) || bones[i] == right || bones[i].IsChildOf(right));
                        any |= onFoot[i];
                    }
                    if (!any)
                        continue;
                    renderer.BakeMesh(mesh, false);
                    Vector3[] vertices = mesh.vertices;
                    BoneWeight[] weights = renderer.sharedMesh.boneWeights;
                    Matrix4x4 toWorld = Matrix4x4.TRS(renderer.transform.position, renderer.transform.rotation, Vector3.one);
                    for (int v = 0; v < vertices.Length; v++)
                    {
                        if (onFoot[weights[v].boneIndex0])
                            lowest = Mathf.Min(lowest, toWorld.MultiplyPoint3x4(vertices[v]).y);
                    }
                }
                UnityEngine.Object.DestroyImmediate(mesh);
                return lowest;
            }

            public int I(string property) => index[property];

            public Pose Sample(float[] values)
            {
                for (int i = 0; i < values.Length; i++)
                    scratchCurves[i] = AnimationCurve.Constant(0f, 1f, values[i]);
                scratch.ClearCurves();
                AnimationUtility.SetEditorCurves(scratch, bindings, scratchCurves);
                AnimationUtility.SetAnimationClipSettings(scratch, settings);
                return SampleClip(scratch, 0.5f);
            }

            // Evaluates the clip at one time the way an Animator without root motion shows it.
            public Pose SampleClip(AnimationClip clip, float time)
            {
                samples++;
                Transform root = go.transform;
                root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                PlayableGraph graph = PlayableGraph.Create("HitReactionBaker");
                try
                {
                    graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "pose", animator);
                    AnimationClipPlayable playable = AnimationClipPlayable.Create(graph, clip);
                    playable.SetApplyFootIK(false);
                    output.SetSourcePlayable(playable);
                    playable.SetTime(time);
                    playable.SetTime(time);
                    graph.Evaluate(0f);
                }
                finally
                {
                    graph.Destroy();
                }

                Quaternion inverse = Quaternion.Inverse(root.rotation);
                Func<HumanBodyBones, Vector3> at = bone => inverse * (animator.GetBoneTransform(bone).position - root.position);
                return new Pose
                {
                    hips = at(HumanBodyBones.Hips),
                    head = at(HumanBodyBones.Head),
                    leftFoot = at(HumanBodyBones.LeftFoot),
                    rightFoot = at(HumanBodyBones.RightFoot),
                    leftHand = at(HumanBodyBones.LeftHand),
                    rightHand = at(HumanBodyBones.RightHand),
                    hipsRot = inverse * animator.GetBoneTransform(HumanBodyBones.Hips).rotation,
                    headRot = inverse * animator.GetBoneTransform(HumanBodyBones.Head).rotation,
                };
            }

            // Turns and moves the whole body (RootQ / RootT) until the pelvis sits where the guard
            // pose has it. Returns the pose reached.
            public Pose Pin(float[] v)
            {
                int qx = I("RootQ.x"), qy = I("RootQ.y"), qz = I("RootQ.z"), qw = I("RootQ.w");
                int tx = I("RootT.x"), ty = I("RootT.y"), tz = I("RootT.z");
                Pose pose = Sample(v);
                for (int pass = 0; pass < 3; pass++)
                {
                    Quaternion error = reference.hipsRot * Quaternion.Inverse(pose.hipsRot);
                    Quaternion q = (error * new Quaternion(v[qx], v[qy], v[qz], v[qw])).normalized;
                    v[qx] = q.x; v[qy] = q.y; v[qz] = q.z; v[qw] = q.w;
                    pose = Sample(v);
                    Vector3 offset = (reference.hips - pose.hips) / rootScale;
                    v[tx] += offset.x; v[ty] += offset.y; v[tz] += offset.z;
                    pose = Sample(v);
                    if ((pose.hips - reference.hips).magnitude < 1e-5f && Quaternion.Angle(pose.hipsRot, reference.hipsRot) < 0.01f)
                        break;
                }
                return pose;
            }
        }

        [MenuItem("Tools/Character Pipeline/Bake Battle Hit Reactions")]
        static void MenuBake() => Debug.Log("[HitReactionBaker]\n" + BakeAll());

        // Bakes both clips for the player model (the scene's CharacterA) and for every look on
        // CharacterB's model switcher, then adds the two states to the battle controller and the
        // look clips to each look's override controller. Returns a report.
        public static string BakeAll()
        {
            var report = new StringBuilder();
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return "Not in Play mode, please.";

            GameObject player = GameObject.Find("CharacterA");
            GameObject enemy = GameObject.Find("CharacterB");
            if (player == null || enemy == null)
                return "CharacterA / CharacterB not found in the open scene.";

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            AnimationClip playerGuard = StateClip(controller, "Guard");
            AnimationClip playerIdle = StateClip(controller, "Idle");
            AnimationClip[] playerClips;
            GameObject playerCopy = HiddenCopy(player);
            try
            {
                playerClips = BakeModel(playerCopy, playerGuard, playerIdle, OutputRoot + "/Player", "Player", report);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(playerCopy);
            }

            EnsureState(controller, ReadyName, playerClips[0], report);
            EnsureState(controller, LightName, playerClips[1], report);
            EnsureState(controller, HeavyName, playerClips[2], report);

            Component switcher = enemy.GetComponent("CharacterModelSwitcher");
            var serialized = new SerializedObject(switcher);
            SerializedProperty models = serialized.FindProperty("models");
            for (int i = 0; i < models.arraySize; i++)
            {
                SerializedProperty model = models.GetArrayElementAtIndex(i);
                var prefab = model.FindPropertyRelative("prefab").objectReferenceValue as GameObject;
                var overrides = model.FindPropertyRelative("controller").objectReferenceValue as AnimatorOverrideController;
                SerializedProperty look = model.FindPropertyRelative("look");
                string lookName = look.enumNames[look.enumValueIndex];
                if (prefab == null)
                    continue;

                // The look's own Guard and Idle clips (grounded per look), or the player's when it has none.
                AnimationClip guard = playerGuard, idle = playerIdle;
                if (overrides != null && overrides[playerGuard] != null)
                    guard = overrides[playerGuard];
                if (overrides != null && overrides[playerIdle] != null)
                    idle = overrides[playerIdle];

                GameObject instance = HiddenCopy(prefab);
                try
                {
                    AnimationClip[] clips = BakeModel(instance, guard, idle, OutputRoot + "/" + lookName, lookName, report);
                    if (overrides != null)
                    {
                        for (int c = 0; c < clips.Length; c++)
                            overrides[playerClips[c]] = clips[c];
                        EditorUtility.SetDirty(overrides);
                        report.AppendLine("  " + AssetDatabase.GetAssetPath(overrides) + ": Battle_Ready / Hit_Light / Hit_Heavy overridden");
                    }
                    else
                    {
                        report.AppendLine("  " + lookName + " has no override controller: it will play the player's hit clips.");
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        // Bakes the three clips for one model prefab only (e.g. the player model, with its own
        // grounded Guard / Idle), into `folder`. Controllers are not touched. Returns a report.
        public static string BakePrefab(GameObject prefab, AnimationClip guard, AnimationClip idle, string folder, string label, out AnimationClip[] clips)
        {
            var report = new StringBuilder();
            GameObject copy = HiddenCopy(prefab);
            try
            {
                clips = BakeModel(copy, guard, idle, folder, label, report);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(copy);
            }
            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        // A copy nothing in the scene refers to: sampling poses it, and the scene must not change.
        static GameObject HiddenCopy(GameObject source)
        {
            GameObject copy = UnityEngine.Object.Instantiate(source);
            copy.hideFlags = HideFlags.HideAndDontSave;
            copy.transform.SetParent(null, false);
            copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            copy.SetActive(true);
            var animator = copy.GetComponent<Animator>();
            animator.enabled = true;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return copy;
        }

        static AnimationClip StateClip(AnimatorController controller, string stateName)
        {
            foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
            {
                if (child.state.name == stateName)
                    return child.state.motion as AnimationClip;
            }
            return null;
        }

        static void EnsureState(AnimatorController controller, string stateName, AnimationClip clip, StringBuilder report)
        {
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in machine.states)
            {
                if (child.state.name != stateName)
                    continue;
                if (child.state.motion != clip)
                {
                    child.state.motion = clip;
                    EditorUtility.SetDirty(controller);
                }
                return;
            }

            AnimatorState state = machine.AddState(stateName);
            state.motion = clip;
            state.writeDefaultValues = machine.defaultState != null ? machine.defaultState.writeDefaultValues : true;
            EditorUtility.SetDirty(controller);
            report.AppendLine("  controller: added state " + stateName);
        }

        static AnimationClip[] BakeModel(GameObject go, AnimationClip guard, AnimationClip idle, string folder, string label, StringBuilder report)
        {
            var rig = new Rig { go = go, animator = go.GetComponent<Animator>() };
            rig.bindings = AnimationUtility.GetCurveBindings(guard);
            // Everything baked into the pose, on the original reference: the keyed body transform
            // is what plays, with nothing left over as (discarded) root motion.
            AnimationClipSettings baked = AnimationUtility.GetAnimationClipSettings(guard);
            baked.loopBlendOrientation = true;
            baked.loopBlendPositionY = true;
            baked.loopBlendPositionXZ = true;
            baked.keepOriginalOrientation = true;
            baked.keepOriginalPositionY = true;
            baked.keepOriginalPositionXZ = true;
            baked.heightFromFeet = false;
            baked.level = 0f;
            baked.orientationOffsetY = 0f;
            baked.loopTime = false;
            rig.settings = baked;
            rig.scratch = new AnimationClip { frameRate = FrameRate, hideFlags = HideFlags.HideAndDontSave };
            rig.scratchCurves = new AnimationCurve[rig.bindings.Length];
            var guardEnd = new float[rig.bindings.Length];
            for (int i = 0; i < rig.bindings.Length; i++)
            {
                rig.index[rig.bindings[i].propertyName] = i;
                guardEnd[i] = AnimationUtility.GetEditorCurve(guard, rig.bindings[i]).Evaluate(guard.length);
            }

            report.AppendLine(label + " (guard: " + AssetDatabase.GetAssetPath(guard) + ")");
            var clips = new AnimationClip[3];
            try
            {
                // The guard stance as the battle shows it at the end of the Guard clip, set down so
                // its lower sole is where Idle's lower sole is.
                rig.SampleClip(idle, 0f);
                float idleSole = rig.LowestSole();
                rig.reference = rig.SampleClip(guard, guard.length);
                float guardSole = rig.LowestSole();
                float drop = idleSole - guardSole;
                Pose shown = rig.reference;
                rig.reference.hips.y += drop;
                rig.reference.head.y += drop;
                rig.reference.leftFoot.y += drop;
                rig.reference.rightFoot.y += drop;
                rig.reference.leftHand.y += drop;
                rig.reference.rightHand.y += drop;

                Pose keyed = rig.Sample(guardEnd);
                float[] probe = (float[])guardEnd.Clone();
                probe[rig.I("RootT.z")] += 0.1f;
                rig.rootScale = (rig.Sample(probe).hips.z - keyed.hips.z) / 0.1f;
                report.AppendLine("  guard end as shown: hips " + shown.hips.ToString("F3") + ", lowest sole " + (guardSole * 100f).ToString("F1") + " cm (Idle: " + (idleSole * 100f).ToString("F1")
                    + " cm) -> stance set " + (drop * 100f).ToString("F1") + " cm " + (drop < 0f ? "lower" : "higher"));

                // Start from the guard's keyed values with the body moved onto the stance.
                rig.Pin(guardEnd);
                Pose start = rig.Sample(guardEnd);
                float stanceSole = rig.LowestSole();
                report.AppendLine("  stance off the grounded guard pose by: hips " + ((start.hips - rig.reference.hips).magnitude * 1000f).ToString("F2") + " mm, left foot "
                    + ((start.leftFoot - rig.reference.leftFoot).magnitude * 1000f).ToString("F2") + " mm, right foot " + ((start.rightFoot - rig.reference.rightFoot).magnitude * 1000f).ToString("F2")
                    + " mm, head " + ((start.head - rig.reference.head).magnitude * 1000f).ToString("F2") + " mm, hand L " + ((start.leftHand - rig.reference.leftHand).magnitude * 1000f).ToString("F2")
                    + " R " + ((start.rightHand - rig.reference.rightHand).magnitude * 1000f).ToString("F2") + " mm; lowest sole " + (stanceSole * 100f).ToString("F1") + " cm");

                clips[0] = WriteClip(rig, folder, ReadyName, ReadyLength, HeldPose(rig, guardEnd, ReadyLength));
                report.AppendLine("  " + folder + "/" + ReadyName + ".anim: " + ReadyLength.ToString("F2") + " s, the stance held");
                clips[1] = BakeClip(rig, guardEnd, Light, folder, report);
                clips[2] = BakeClip(rig, guardEnd, Heavy, folder, report);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(rig.scratch);
            }
            report.AppendLine("  samples taken: " + rig.samples + ", RootT scale " + rig.rootScale.ToString("F3"));
            return clips;
        }

        static AnimationClip BakeClip(Rig rig, float[] guardEnd, Spec spec, string folder, StringBuilder report)
        {
            int count = guardEnd.Length;

            // 1. Spine: follow the gradient of the head's forward position until it is headBack behind.
            float[] spine = Solve(rig, guardEnd, SpineMuscles, pose => pose.head.z, -spec.headBack, 1.4f);
            float[] bent = Add(guardEnd, spine, 1f);
            Pose bentPose = rig.Pin(bent);

            // 2. Neck and head: tilt the head's up axis back by headTilt in all.
            Func<Pose, float> tilt = pose => (pose.headRot * Quaternion.Inverse(rig.reference.headRot) * Vector3.up).z;
            float wanted = -Mathf.Sin(spec.headTilt * Mathf.Deg2Rad) - tilt(bentPose);
            float[] head = Solve(rig, bent, HeadMuscles, tilt, wanted, 1.2f);
            float[] thrown = Add(bent, head, 1f);
            Pose thrownPose = rig.Pin(thrown);

            // 3. Arms: the hands stay part of the way behind the torso (one linear step per arm).
            var arms = new float[count];
            for (int side = 0; side < 2; side++)
            {
                Func<Pose, float> handZ = side == 0 ? (Func<Pose, float>)(pose => pose.leftHand.z) : (pose => pose.rightHand.z);
                float moved = handZ(thrownPose) - handZ(rig.reference);
                float[] arm = Solve(rig, thrown, ArmMuscles[side], handZ, -spec.armTrail * moved, 0.8f);
                for (int i = 0; i < count; i++)
                    arms[i] += arm[i];
            }

            // 4. Every frame: guard pose + weighted offsets, pelvis pinned.
            int frames = Mathf.RoundToInt(spec.length * FrameRate);
            var keys = new float[frames + 1][];
            for (int f = 0; f <= frames; f++)
            {
                float t = f / FrameRate;
                float[] v = (float[])guardEnd.Clone();
                float ws = Weight(t, spec), wh = Weight(t - 0.03f, spec), wa = Weight(t - 0.05f, spec);
                for (int i = 0; i < count; i++)
                    v[i] += ws * spine[i] + wh * head[i] + wa * arms[i];
                if (ws > 0f || wh > 0f || wa > 0f)
                    rig.Pin(v);
                keys[f] = v;
            }
            // The clip ends exactly in the guard pose it started from.
            keys[frames] = (float[])guardEnd.Clone();

            // Keep the root quaternion on one side of the sphere from frame to frame.
            int qx = rig.I("RootQ.x"), qy = rig.I("RootQ.y"), qz = rig.I("RootQ.z"), qw = rig.I("RootQ.w");
            for (int f = 1; f <= frames; f++)
            {
                float dot = keys[f][qx] * keys[f - 1][qx] + keys[f][qy] * keys[f - 1][qy] + keys[f][qz] * keys[f - 1][qz] + keys[f][qw] * keys[f - 1][qw];
                if (dot < 0f)
                {
                    keys[f][qx] = -keys[f][qx]; keys[f][qy] = -keys[f][qy]; keys[f][qz] = -keys[f][qz]; keys[f][qw] = -keys[f][qw];
                }
            }

            var curves = new AnimationCurve[count];
            for (int i = 0; i < count; i++)
            {
                bool varies = false;
                for (int f = 1; f <= frames && !varies; f++)
                    varies = Mathf.Abs(keys[f][i] - keys[0][i]) > 1e-6f;
                if (!varies)
                {
                    curves[i] = AnimationCurve.Constant(0f, spec.length, keys[0][i]);
                    continue;
                }
                var frameKeys = new Keyframe[frames + 1];
                for (int f = 0; f <= frames; f++)
                    frameKeys[f] = new Keyframe(f / FrameRate, keys[f][i]);
                var curve = new AnimationCurve(frameKeys);
                for (int f = 0; f <= frames; f++)
                    curve.SmoothTangents(f, 0f);
                curves[i] = curve;
            }

            string path = folder + "/" + spec.name + ".anim";
            AnimationClip clip = WriteClip(rig, folder, spec.name, spec.length, curves);

            // 5. Check the baked asset frame by frame against the guard pose.
            float hipsOff = 0f, leftOff = 0f, rightOff = 0f, back = 0f, tilted = 0f, step = 0f;
            Pose previous = rig.reference;
            for (int f = 0; f <= frames; f++)
            {
                Pose pose = rig.SampleClip(clip, f / FrameRate);
                hipsOff = Mathf.Max(hipsOff, (pose.hips - rig.reference.hips).magnitude);
                leftOff = Mathf.Max(leftOff, (pose.leftFoot - rig.reference.leftFoot).magnitude);
                rightOff = Mathf.Max(rightOff, (pose.rightFoot - rig.reference.rightFoot).magnitude);
                back = Mathf.Min(back, pose.head.z - rig.reference.head.z);
                tilted = Mathf.Min(tilted, tilt(pose));
                step = Mathf.Max(step, (pose.head - previous.head).magnitude);
                previous = pose;
            }
            report.AppendLine("  " + path + ": " + spec.length.ToString("F2") + " s, " + (frames + 1) + " frames; head back " + (-back * 100f).ToString("F1") + " cm, tilt "
                + (Mathf.Asin(Mathf.Clamp01(-tilted)) * Mathf.Rad2Deg).ToString("F1") + " deg, fastest head step " + (step * 100f).ToString("F1") + " cm/frame; max drift from the stance: hips "
                + (hipsOff * 1000f).ToString("F2") + " mm, left foot " + (leftOff * 1000f).ToString("F2") + " mm, right foot " + (rightOff * 1000f).ToString("F2") + " mm");
            return clip;
        }

        static AnimationCurve[] HeldPose(Rig rig, float[] values, float length)
        {
            var curves = new AnimationCurve[values.Length];
            for (int i = 0; i < values.Length; i++)
                curves[i] = AnimationCurve.Constant(0f, length, values[i]);
            return curves;
        }

        // Creates the .anim, or rewrites its curves in place when it exists (same GUID).
        static AnimationClip WriteClip(Rig rig, string folder, string clipName, float length, AnimationCurve[] curves)
        {
            string path = folder + "/" + clipName + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                EnsureFolder(folder);
                clip = new AnimationClip { frameRate = FrameRate };
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.ClearCurves();
            clip.frameRate = FrameRate;
            AnimationUtility.SetEditorCurves(clip, rig.bindings, curves);
            AnimationClipSettings settings = rig.settings;
            settings.startTime = 0f;
            settings.stopTime = length;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        // Offsets for the given muscles that change metric(pose) by `change`, found along the
        // measured gradient (two refinements). No single muscle is pushed further than `limit`.
        static float[] Solve(Rig rig, float[] from, string[] muscles, Func<Pose, float> metric, float change, float limit)
        {
            const float probeStep = 0.15f;
            float[] start = (float[])from.Clone();
            float m0 = metric(rig.Pin(start));
            var gradient = new float[muscles.Length];
            float squared = 0f;
            for (int m = 0; m < muscles.Length; m++)
            {
                float[] probe = (float[])start.Clone();
                probe[rig.I(muscles[m])] += probeStep;
                gradient[m] = (metric(rig.Pin(probe)) - m0) / probeStep;
                squared += gradient[m] * gradient[m];
            }

            var offsets = new float[from.Length];
            if (squared < 1e-10f || Mathf.Abs(change) < 1e-6f)
                return offsets;

            float scale = change / squared;
            for (int pass = 0; pass < 3; pass++)
            {
                float[] trial = (float[])start.Clone();
                for (int m = 0; m < muscles.Length; m++)
                    trial[rig.I(muscles[m])] += Mathf.Clamp(gradient[m] * scale, -limit, limit);
                float reached = metric(rig.Pin(trial)) - m0;
                if (pass == 2 || Mathf.Abs(reached) < 1e-6f || Mathf.Abs(reached - change) < Mathf.Abs(change) * 0.03f)
                    break;
                scale *= change / reached;
            }

            for (int m = 0; m < muscles.Length; m++)
                offsets[rig.I(muscles[m])] = Mathf.Clamp(gradient[m] * scale, -limit, limit);
            return offsets;
        }

        static float[] Add(float[] a, float[] b, float weight)
        {
            var sum = new float[a.Length];
            for (int i = 0; i < a.Length; i++)
                sum[i] = a[i] + b[i] * weight;
            return sum;
        }

        // 0 -> 1 fast (the blow), held, then eased back to 0.
        static float Weight(float t, Spec spec)
        {
            if (t <= 0f)
                return 0f;
            if (t < spec.rise)
            {
                float u = 1f - t / spec.rise;
                return 1f - u * u * u;
            }
            if (t < spec.rise + spec.hold)
                return 1f;
            float back = (t - spec.rise - spec.hold) / spec.recover;
            return back >= 1f ? 0f : 1f - Mathf.SmoothStep(0f, 1f, back);
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;
            int slash = folder.LastIndexOf('/');
            string parent = folder.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1));
        }
    }
}
