using System;
using Game.Client.Battle;
using Game.Client.Cultivation;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Game.Client.Character
{
    // The 3D part of the character screen: a private rig far from the battle stage with its own
    // copy of the character model, a camera rendering into a RenderTexture (shown by a RawImage),
    // the 수련장 set, the 목각인형 prop and the qi effect. Nothing here touches the battle fighters
    // or the battle camera.
    //
    // The Animator is driven by a PlayableGraph (no controller asset): a looping standing idle,
    // and training motions that cross-fade in and back out to it. The model can be swapped
    // (appearances) and tinted through MaterialPropertyBlocks, which leave the material assets
    // alone; the training motions play on that same model, so they keep its appearance.
    public class CharacterInfoStage
    {
        public static readonly Vector3 DefaultOrigin = new Vector3(300f, 0f, 300f);
        // Distance from the camera of the backdrop picture (SetBackdrop); far past the character.
        private const float BackdropDistance = 30f;
        private const float FadeSeconds = CultivationStage.FadeSeconds;
        private static readonly Quaternion CameraYaw = Quaternion.Euler(0f, 30f, 0f);
        // Standing framing; wide enough for every drill (a handstand reaches ~1.9 m).
        private static readonly Vector3 StandingFocus = new Vector3(0f, 1.0f, 0f);
        private static readonly Vector3 StandingOffset = new Vector3(0f, 0.3f, 4.6f);
        // The blade the battle model carries (the scene's TempSword), in metres.
        private static readonly Vector3 SwordSize = new Vector3(0.05f, 0.05f, 0.8f);
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly GameObject root;
        private readonly Vector3 Origin;
        private GameObject backdrop;
        private Material backdropMaterial;
        private readonly Camera camera;
        private readonly PlayableGraph graph;
        private readonly AnimationMixerPlayable mixer;
        private readonly GameObject dummy;
        private AnimationPlayableOutput output;

        private GameObject model;
        private GameObject modelPrefab;
        private Animator animator;
        private Transform hips;
        private Transform sword;
        private Vector3 swordScale;
        // Two-handed hold (the lobby): the blade reaches gripBack metres below the right fist as a
        // hilt and the left fist holds it there (LeftHandOnGrip).
        private bool twoHanded;
        private float gripBack;
        private float gripSpacing;
        private LeftHandOnGrip leftGrip;

        private AnimationClipPlayable action;
        private AnimationClip actionClip;
        private Action actionDone;
        private bool actionActive;
        private bool actionRepeats;
        private bool actionSeated;
        private float actionSeconds;
        private float actionElapsed;
        private float actionWeight;
        // Drills turn the body side-on to the camera (blended with the fade) so push-ups and
        // strikes read in profile instead of foreshortened.
        private Quaternion actionFacing = Quaternion.identity;
        private float shake;

        public RenderTexture Texture { get; }
        public QiAuraEffect Qi { get; }
        public bool IsPlayingAction => actionActive || actionWeight > 0f;

        // origin: where the rig stands (each stage needs its own spot); trainingSet: the 수련장
        // around the character (the lobby shows a picture behind it instead, SetBackdrop).
        public CharacterInfoStage(AnimationClip idleClip, Color background, int textureWidth, int textureHeight,
            Vector3? origin = null, bool trainingSet = true, string name = "CharacterInfoStage")
        {
            Origin = origin ?? DefaultOrigin;
            root = new GameObject(name);
            root.transform.position = Origin;

            if (trainingSet)
                TrainingGround.Create(root.transform, CameraYaw);

            dummy = WoodenDummy.Create(root.transform, new Vector3(0f, 0f, CultivationStage.DummyDistance));
            dummy.SetActive(false);
            Qi = QiAuraEffect.Create(root.transform, CultivationStage.QiOffset);

            Texture = new RenderTexture(textureWidth, textureHeight, 24) { antiAliasing = 4, name = "CharacterInfoRT" };
            var camGo = new GameObject("CharacterInfoCamera");
            camGo.transform.SetParent(root.transform, false);
            camera = camGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.fieldOfView = 36f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 50f;
            camera.targetTexture = Texture;
            PlaceCamera(0f, Vector3.zero);

            graph = PlayableGraph.Create("CharacterInfo");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            AnimationClipPlayable idle = AnimationClipPlayable.Create(graph, idleClip);
            // As in battle, where the states play without foot IK.
            idle.SetApplyFootIK(false);
            graph.Connect(idle, 0, mixer, 0);
            mixer.SetInputWeight(0, 1f);

            SetActive(false);
        }

        // Shows this model recoloured with tint. The same prefab is kept and only
        // re-tinted; a different one replaces the model. A motion in progress is dropped.
        public void SetModel(GameObject prefab, Color tint)
        {
            if (prefab == null)
            {
                Debug.LogWarning("[CharacterInfo] 외형에 모델이 지정되지 않았습니다.");
                return;
            }

            if (prefab != modelPrefab)
            {
                CancelAction();
                if (model != null)
                    UnityEngine.Object.Destroy(model);

                model = UnityEngine.Object.Instantiate(prefab, Origin, Quaternion.identity, root.transform);
                model.name = prefab.name;
                modelPrefab = prefab;
                animator = model.GetComponent<Animator>();
                animator.runtimeAnimatorController = null;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                // Still in the bind T-pose: the graph has not evaluated this Animator yet.
                AttachSword(animator, model.transform);
                leftGrip = null;
                if (twoHanded)
                    AddLeftGrip();

                if (output.IsOutputValid())
                {
                    output.SetTarget(animator);
                }
                else
                {
                    output = AnimationPlayableOutput.Create(graph, "Animation", animator);
                    output.SetSourcePlayable(mixer);
                }
            }

            ApplyTint(tint);
        }

        public void SetActive(bool active)
        {
            // On scene unload (e.g. leaving Play mode) the rig can be destroyed before the screen's OnDisable.
            if (root == null)
                return;
            root.SetActive(active);
            if (active)
            {
                graph.Play();
            }
            else
            {
                graph.Stop();
                CancelAction();
            }
        }

        // 외공 drill: plays the clip once, then fades back to the idle and calls onDone once the
        // idle is fully back. facingYaw turns the body for the drill (degrees, + = clockwise seen
        // from above); the dummy, when shown, stands in front of the turned body. footIK must be
        // false for clips without IK goal curves (the hand-keyed drills).
        public void PlayDrill(AnimationClip clip, float facingYaw, bool footIK, bool showDummy, Action onDone)
        {
            Begin(clip, clip.length, repeat: false, seated: false, footIK, onDone);
            actionFacing = Quaternion.Euler(0f, facingYaw, 0f);
            dummy.transform.localPosition = actionFacing * new Vector3(0f, 0f, CultivationStage.DummyDistance);
            dummy.transform.localRotation = actionFacing;
            dummy.SetActive(showDummy);
        }

        // 내공: sits in the looping seated clip for `seconds` facing the camera (the camera moves
        // in to the seated framing), then stands back up into the idle and calls onDone.
        public void PlaySeated(AnimationClip clip, float seconds, Action onDone)
        {
            // The seated clip is an AI-generated one: it carries IK goal curves.
            Begin(clip, seconds, repeat: true, seated: true, footIK: true, onDone);
            actionFacing = Quaternion.identity;
        }

        private void Begin(AnimationClip clip, float seconds, bool repeat, bool seated, bool footIK, Action onDone)
        {
            CancelAction();
            action = AnimationClipPlayable.Create(graph, clip);
            action.SetApplyFootIK(footIK);
            graph.Connect(action, 0, mixer, 1);
            actionClip = clip;
            actionDone = onDone;
            actionActive = true;
            actionRepeats = repeat;
            actionSeated = seated;
            actionSeconds = seconds;
            actionElapsed = 0f;
            actionWeight = 0f;
        }

        // Hold the sword in both hands (the lobby). gripBack: how far the blade reaches below the
        // right fist (metres, its hilt); spacing: the two fists' centre-to-centre distance on it.
        // Models without a left-hand socket keep the one-handed hold.
        public void UseTwoHandedGrip(float hiltBelowRightFist, float spacing)
        {
            twoHanded = true;
            gripBack = hiltBelowRightFist;
            gripSpacing = spacing;
            if (animator != null)
            {
                if (sword != null)
                    UnityEngine.Object.Destroy(sword.gameObject);
                AttachSword(animator, model.transform);
                AddLeftGrip();
            }
        }

        public bool HoldsWithBothHands => leftGrip != null && leftGrip.Ready;

        private void AddLeftGrip()
        {
            leftGrip = model.GetComponent<LeftHandOnGrip>();
            if (leftGrip == null)
                leftGrip = model.AddComponent<LeftHandOnGrip>();
            leftGrip.spacing = gripSpacing;
            leftGrip.Bind(animator, CharacterModelSwitcher.SwordSocketName);
            if (!leftGrip.Ready)
            {
                UnityEngine.Object.Destroy(leftGrip);
                leftGrip = null;
            }
        }

        // Brief camera shake, e.g. on the tier-3 qi burst.
        public void Shake(float strength) => shake = Mathf.Max(shake, strength);

        public void Tick(float deltaTime)
        {
            if (action.IsValid())
            {
                if (actionActive)
                {
                    actionElapsed += deltaTime;
                    if (actionRepeats && actionClip.length > 0f && action.GetTime() >= actionClip.length)
                        action.SetTime(action.GetTime() - actionClip.length);
                    if (actionElapsed >= actionSeconds)
                    {
                        actionActive = false;
                        dummy.SetActive(false);
                    }
                }

                actionWeight = Mathf.MoveTowards(actionWeight, actionActive ? 1f : 0f, deltaTime / FadeSeconds);
                mixer.SetInputWeight(0, 1f - actionWeight);
                mixer.SetInputWeight(1, actionWeight);

                if (!actionActive && actionWeight <= 0f)
                {
                    DisconnectAction();
                    Action done = actionDone;
                    actionDone = null;
                    done?.Invoke();
                }
            }

            // The blade is put away for the training motions (hands on the floor, seated).
            if (sword != null)
                sword.localScale = swordScale * (1f - Mathf.SmoothStep(0f, 1f, actionWeight));
            if (leftGrip != null)
                leftGrip.weight = 1f - Mathf.SmoothStep(0f, 1f, actionWeight);

            shake = Mathf.MoveTowards(shake, 0f, deltaTime * 1.5f);
            PlaceCamera(actionSeated ? Mathf.SmoothStep(0f, 1f, actionWeight) : 0f,
                shake > 0f ? UnityEngine.Random.insideUnitSphere * shake * 0.08f : Vector3.zero);
        }

        // Three-quarter front view; t blends from the standing framing (0) to the seated one (1).
        private void PlaceCamera(float t, Vector3 jitter)
        {
            Vector3 focus = Origin + Vector3.Lerp(StandingFocus, CultivationStage.SeatedFocusOffset, t);
            camera.transform.position = focus + CameraYaw * Vector3.Lerp(StandingOffset, CultivationStage.SeatedOffset, t) + jitter;
            camera.transform.LookAt(focus);
        }

        // Call from LateUpdate: turns the body for a drill and keeps the hips over the mat so
        // drills that travel (the clips have root motion baked into the pose) stay in frame.
        // Display only.
        public void ApplyLock()
        {
            if (model == null)
                return;
            float w = Mathf.SmoothStep(0f, 1f, actionWeight);
            model.transform.rotation = Quaternion.Slerp(Quaternion.identity, actionFacing, w);
            if (hips == null)
                return;
            Vector3 drift = hips.position - model.transform.position;
            drift.y = 0f;
            model.transform.position = Origin - drift * actionWeight;
        }

        // A flat picture behind the character, filling the camera's view (the lobby's map).
        public void SetBackdrop(Texture texture)
        {
            if (backdrop == null)
            {
                backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
                backdrop.name = "Backdrop";
                UnityEngine.Object.Destroy(backdrop.GetComponent<Collider>());
                backdrop.transform.SetParent(camera.transform, false);
                backdropMaterial = new Material(Shader.Find("Sprites/Default")) { name = "StageBackdrop" };
                var renderer = backdrop.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = backdropMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                float height = 2f * BackdropDistance * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
                float width = height * Texture.width / Texture.height;
                backdrop.transform.localPosition = new Vector3(0f, 0f, BackdropDistance);
                backdrop.transform.localRotation = Quaternion.identity;
                backdrop.transform.localScale = new Vector3(width * 1.02f, height * 1.02f, 1f);
                camera.farClipPlane = BackdropDistance + 5f;
            }
            backdropMaterial.mainTexture = texture;
            backdrop.SetActive(texture != null);
        }

        // Renders one frame now (the camera also renders every frame while the rig is active).
        public void RenderNow() => camera.Render();

        public void Dispose()
        {
            if (backdropMaterial != null)
                UnityEngine.Object.Destroy(backdropMaterial);
            if (graph.IsValid())
                graph.Destroy();
            if (camera != null)
                camera.targetTexture = null;
            if (Texture != null)
            {
                Texture.Release();
                UnityEngine.Object.Destroy(Texture);
            }
            if (root != null)
                UnityEngine.Object.Destroy(root);
        }

        // Recolours the model without touching its material assets: every material slot gets the
        // tint through a MaterialPropertyBlock, scaled by how bright that material is next to the
        // model's brightest one, so darker parts (joints, trim) stay darker.
        private void ApplyTint(Color tint)
        {
            if (model == null)
                return;

            SkinnedMeshRenderer[] renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            float brightest = 0f;
            foreach (SkinnedMeshRenderer renderer in renderers)
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material != null && ColorProperty(material) >= 0)
                        brightest = Mathf.Max(brightest, material.GetColor(ColorProperty(material)).grayscale);
                }
            }
            if (brightest <= 0f)
                return;

            var block = new MaterialPropertyBlock();
            foreach (SkinnedMeshRenderer renderer in renderers)
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material material = materials[i];
                    if (material == null)
                        continue;
                    int id = ColorProperty(material);
                    if (id < 0)
                        continue;
                    Color own = material.GetColor(id);
                    float shade = own.grayscale / brightest;
                    block.Clear();
                    block.SetColor(id, new Color(tint.r * shade, tint.g * shade, tint.b * shade, own.a));
                    renderer.SetPropertyBlock(block, i);
                }
            }
        }

        private static int ColorProperty(Material material)
            => material.HasProperty(BaseColorId) ? BaseColorId : material.HasProperty(ColorId) ? ColorId : -1;

        // A plain blade in the right hand, placed by the same rule as the battle models
        // (CharacterModelSwitcher): at the SwordSocket if the model has one, otherwise relative to
        // the hand in the model's frame.
        private void AttachSword(Animator target, Transform body)
        {
            sword = null;
            Transform hand = target.GetBoneTransform(HumanBodyBones.RightHand);
            if (hand == null)
                return;

            GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "InfoSword";
            UnityEngine.Object.Destroy(blade.GetComponent<Collider>());

            Transform socket = hand.Find(CharacterModelSwitcher.SwordSocketName);
            Transform parent = socket != null ? socket : hand;
            blade.transform.SetParent(parent, true);
            if (socket != null)
                blade.transform.SetPositionAndRotation(socket.position + socket.forward * (SwordForwardOffset - (twoHanded ? gripBack : 0f)), socket.rotation);
            else
                blade.transform.SetPositionAndRotation(
                    hand.position + body.right * SwordRightOffset + body.forward * SwordForwardOffset,
                    Quaternion.LookRotation(body.forward, body.up));
            float parentScale = parent.lossyScale.x;
            blade.transform.localScale = SwordSize / parentScale;
            sword = blade.transform;
            swordScale = sword.localScale;
        }

        // Same figures as CharacterModelSwitcher's private ones.
        private const float SwordRightOffset = 0.0767f;
        private const float SwordForwardOffset = 0.4f;

        private void CancelAction()
        {
            actionActive = false;
            actionDone = null;
            actionWeight = 0f;
            actionSeated = false;
            shake = 0f;
            if (dummy != null)
                dummy.SetActive(false);
            if (action.IsValid())
                DisconnectAction();
            mixer.SetInputWeight(0, 1f);
            if (Qi != null)
                Qi.Stop();
            if (sword != null)
                sword.localScale = swordScale;
        }

        private void DisconnectAction()
        {
            graph.Disconnect(mixer, 1);
            action.Destroy();
            action = default;
            mixer.SetInputWeight(0, 1f);
            mixer.SetInputWeight(1, 0f);
        }
    }
}
