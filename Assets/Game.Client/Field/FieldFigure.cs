using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Game.Client.Field
{
    // A humanoid model standing or walking on the map: the protagonist, or the person waiting at
    // a stage. A copy of an existing model, recoloured through MaterialPropertyBlocks (the
    // material assets are not touched) and animated by a PlayableGraph of its own (no controller
    // asset): a standing clip, and, if given, a walk and a jog that are blended in by pace.
    // Without them the standing clip keeps playing while the figure moves, with a slight lean.
    // Nothing here is shared with the battle's fighters.
    public sealed class FieldFigure : IDisposable
    {
        // Metres per second at which the walk and the jog clips are fully blended in.
        private const float WalkSpeed = 1.5f;
        private const float BlendRate = 7f;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly GameObject model;
        private readonly Transform body;
        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private readonly AnimationClipPlayable[] players = new AnimationClipPlayable[3];
        private readonly AnimationClip[] clips = new AnimationClip[3];
        private readonly float[] weights = { 1f, 0f, 0f };
        private readonly float heightOffset;
        private float pace;
        private float stride;

        public Transform Transform => model.transform;
        public Animator Animator { get; }
        public bool HasWalkClips => clips[1] != null || clips[2] != null;

        // stand: the looping standing clip. walk, jog: optional in-place clips.
        public FieldFigure(string name, Transform parent, GameObject prefab, Color tint, float scale, float heightOffset,
            AnimationClip stand, AnimationClip walk = null, AnimationClip jog = null)
        {
            this.heightOffset = heightOffset;
            model = UnityEngine.Object.Instantiate(prefab, parent);
            model.name = name;
            model.transform.localScale = prefab.transform.localScale * scale;
            body = model.transform;

            Animator = model.GetComponent<Animator>();
            if (Animator == null)
                Animator = model.GetComponentInChildren<Animator>();
            Animator.runtimeAnimatorController = null;
            Animator.applyRootMotion = false;
            Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            clips[0] = stand;
            clips[1] = walk;
            clips[2] = jog;
            graph = PlayableGraph.Create($"Field {name}");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(graph, 3);
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] == null)
                    continue;
                players[i] = AnimationClipPlayable.Create(graph, clips[i]);
                // As in battle, where the states play without foot IK.
                players[i].SetApplyFootIK(false);
                graph.Connect(players[i], 0, mixer, i);
            }
            mixer.SetInputWeight(0, 1f);
            AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "Animation", Animator);
            output.SetSourcePlayable(mixer);
            graph.Play();

            Tint(model, tint);
        }

        public void SetActive(bool active)
        {
            if (model == null || model.activeSelf == active)
                return;
            model.SetActive(active);
            if (active)
                graph.Play();
            else
                graph.Stop();
        }

        // position: in the parent's frame (the map's). facing: degrees, 0 = north.
        // pace: 0 standing .. 1 at the map's full speed.
        public void Place(Vector3 position, float facing, float newPace, float deltaTime)
        {
            pace = Mathf.MoveTowards(pace, newPace, BlendRate * deltaTime);
            float speed = pace * FieldTuning.MoveSpeed;

            // Which clips play: standing below a walk, the walk up to walking speed, the jog above.
            float walk = 0f, jog = 0f;
            if (clips[1] != null && clips[2] != null)
            {
                float t = Mathf.InverseLerp(WalkSpeed, FieldTuning.MoveSpeed, speed);
                walk = Mathf.Clamp01(speed / WalkSpeed) * (1f - t);
                jog = t;
            }
            else if (clips[2] != null)
                jog = pace;
            else if (clips[1] != null)
                walk = pace;
            SetWeights(1f - Mathf.Clamp01(walk + jog), walk, jog);
            Loop();

            float lean = 0f, bob = 0f;
            if (!HasWalkClips)
            {
                // No walk clip: the standing pose glides, leaning into the way and bobbing a little.
                stride += deltaTime * (4f + 6f * pace);
                lean = 7f * pace;
                bob = Mathf.Abs(Mathf.Sin(stride)) * 0.035f * pace;
            }
            body.localPosition = position + Vector3.up * (heightOffset + bob);
            body.localRotation = Quaternion.Euler(lean, facing, 0f);
        }

        private void SetWeights(float stand, float walk, float jog)
        {
            weights[0] = stand;
            weights[1] = walk;
            weights[2] = jog;
            for (int i = 0; i < weights.Length; i++)
            {
                if (clips[i] != null)
                    mixer.SetInputWeight(i, weights[i]);
            }
        }

        // The clips are played as loops whatever their import settings say.
        private void Loop()
        {
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] == null || clips[i].length <= 0f)
                    continue;
                double time = players[i].GetTime();
                if (time >= clips[i].length)
                    players[i].SetTime(time % clips[i].length);
            }
        }

        // The bone to hang something on (the headband).
        public Transform Bone(HumanBodyBones bone) => Animator != null && Animator.isHuman ? Animator.GetBoneTransform(bone) : null;

        // Recolours a model without touching its material assets: every material slot gets the
        // tint through a MaterialPropertyBlock, scaled by how bright that material is next to the
        // model's brightest one, so darker parts stay darker. (The rule the character screen uses.)
        public static void Tint(GameObject model, Color tint)
        {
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

        public void Dispose()
        {
            if (graph.IsValid())
                graph.Destroy();
            if (model != null)
            {
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(model);
                else
                    UnityEngine.Object.DestroyImmediate(model);
            }
        }
    }
}
