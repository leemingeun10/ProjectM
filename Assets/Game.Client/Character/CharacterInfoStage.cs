using System;
using Game.Client.Battle;
using Game.Client.Cultivation;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Game.Client.Character
{
    // The 3D part of the character screen: a private rig far from the battle stage with its own
    // copy of the character model, a camera rendering into a RenderTexture (shown by a RawImage)
    // and the 수련장 set. Nothing here touches the battle fighters or the battle camera.
    //
    // The Animator is driven by a PlayableGraph (no controller asset): a looping idle, and
    // one-shot training motions that cross-fade in and back out to it. The model can be swapped
    // (appearances) and tinted through MaterialPropertyBlocks, which leave the material assets alone.
    public class CharacterInfoStage
    {
        private static readonly Vector3 Origin = new Vector3(300f, 0f, 300f);
        private const float FadeSeconds = 0.25f;
        private static readonly Quaternion CameraYaw = Quaternion.Euler(0f, 30f, 0f);
        private static readonly Vector3 Focus = Origin + new Vector3(0f, 1.0f, 0f);
        private static readonly Vector3 CameraOffset = new Vector3(0f, 0.3f, 4.6f);
        // The blade the battle model carries (the scene's TempSword), in metres.
        private static readonly Vector3 SwordSize = new Vector3(0.05f, 0.05f, 0.8f);
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly GameObject root;
        private readonly Camera camera;
        private readonly PlayableGraph graph;
        private readonly AnimationMixerPlayable mixer;
        private AnimationPlayableOutput output;

        private GameObject model;
        private GameObject modelPrefab;
        private Animator animator;

        private AnimationClipPlayable action;
        private AnimationClip actionClip;
        private Action actionDone;
        private bool actionActive;
        private bool actionRepeats;
        private float actionSeconds;
        private float actionElapsed;
        private float actionWeight;

        public RenderTexture Texture { get; }
        public bool IsPlayingAction => actionActive || actionWeight > 0f;

        public CharacterInfoStage(AnimationClip idleClip, Color background, int textureWidth, int textureHeight)
        {
            root = new GameObject("CharacterInfoStage");
            root.transform.position = Origin;

            TrainingGround.Create(root.transform, CameraYaw);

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
            camera.transform.position = Focus + CameraYaw * CameraOffset;
            camera.transform.LookAt(Focus);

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
                // Still in the bind T-pose: the graph has not evaluated this Animator yet.
                AttachSword(animator, model.transform);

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

        // Plays a training motion for `seconds`, then fades back to the idle and calls onDone once
        // the idle is fully back. A clip shorter than that either repeats or holds its last pose.
        public void PlayAction(AnimationClip clip, float seconds, bool repeat, Action onDone)
        {
            CancelAction();
            action = AnimationClipPlayable.Create(graph, clip);
            action.SetApplyFootIK(false);
            graph.Connect(action, 0, mixer, 1);
            actionClip = clip;
            actionDone = onDone;
            actionActive = true;
            actionRepeats = repeat;
            actionSeconds = seconds;
            actionElapsed = 0f;
            actionWeight = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (!action.IsValid())
                return;

            if (actionActive)
            {
                actionElapsed += deltaTime;
                if (actionRepeats && actionClip.length > 0f && action.GetTime() >= actionClip.length)
                    action.SetTime(action.GetTime() - actionClip.length);
                if (actionElapsed >= actionSeconds)
                    actionActive = false;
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

        public void Dispose()
        {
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
        private static void AttachSword(Animator target, Transform body)
        {
            Transform hand = target.GetBoneTransform(HumanBodyBones.RightHand);
            if (hand == null)
                return;

            GameObject sword = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sword.name = "InfoSword";
            UnityEngine.Object.Destroy(sword.GetComponent<Collider>());

            Transform socket = hand.Find(CharacterModelSwitcher.SwordSocketName);
            Transform parent = socket != null ? socket : hand;
            sword.transform.SetParent(parent, true);
            if (socket != null)
                sword.transform.SetPositionAndRotation(socket.position + socket.forward * SwordForwardOffset, socket.rotation);
            else
                sword.transform.SetPositionAndRotation(
                    hand.position + body.right * SwordRightOffset + body.forward * SwordForwardOffset,
                    Quaternion.LookRotation(body.forward, body.up));
            float parentScale = parent.lossyScale.x;
            sword.transform.localScale = SwordSize / parentScale;
        }

        // Same figures as CharacterModelSwitcher's private ones.
        private const float SwordRightOffset = 0.0767f;
        private const float SwordForwardOffset = 0.4f;

        private void CancelAction()
        {
            actionActive = false;
            actionDone = null;
            actionWeight = 0f;
            if (action.IsValid())
                DisconnectAction();
            mixer.SetInputWeight(0, 1f);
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
