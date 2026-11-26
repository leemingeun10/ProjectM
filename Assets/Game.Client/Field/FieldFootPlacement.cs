using System;
using UnityEngine;

namespace Game.Client.Field
{
    // Puts a walking figure's feet on what is under them where that is not the plane the body
    // moves on: on a flight of steps the body glides up the slope while each foot belongs on the
    // top of a step, and a foot ahead of the body stands higher up the slope. In the IK pass (the
    // clips run with SetApplyPlayableIK) each foot's goal is raised or lowered by how far the
    // surface under it (the higher of the ankle's and the toes' spots, so toes on the next step up
    // do not sink into it) lies from that plane, and the body drops if a foot has to reach down.
    // On level ground the difference is 0 and the clips play untouched (weight 0).
    [DisallowMultipleComponent]
    public sealed class FieldFootPlacement : MonoBehaviour
    {
        // Differences smaller than this fade the IK out, so level ground is left to the clip.
        public const float FadeBelow = 0.02f;

        private Animator animator;
        // Local (parent frame) x, z -> the surface's height in that frame.
        private Func<float, float, float> surface;
        // The plane the body was put on this frame, in the parent frame.
        private float planeY;
        // Ankle to toe joint, along the foot (measured from the model in its bind pose).
        private float toeReach;

        // Last IK pass, for checks: how far each foot was moved (metres, + up).
        public float LeftShift { get; private set; }
        public float RightShift { get; private set; }

        public bool Enabled { get; set; } = true;

        // A foot came down while walking (in the parent frame): footsteps are timed by the walk
        // clip itself. Walking is set by FieldFigure while the walk is mostly in.
        public event Action<Vector3> Footfall;
        public bool Walking { get; set; }
        public int Footfalls { get; private set; }

        // A foot counts as down when its ankle is within ContactAbove of its standing height, and
        // must rise past RearmAbove before it can come down again.
        public const float ContactAbove = 0.02f;
        public const float RearmAbove = 0.05f;
        private Transform leftFoot, rightFoot;
        private float ankleHeight;
        private readonly bool[] armed = new bool[2];

        public void Init(Animator target, Func<float, float, float> surfaceHeight)
        {
            animator = target;
            surface = surfaceHeight;
            Transform foot = target.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform toes = target.GetBoneTransform(HumanBodyBones.LeftToes);
            toeReach = foot != null && toes != null ? Vector3.Distance(foot.position, toes.position) : 0.12f;
            leftFoot = foot;
            rightFoot = target.GetBoneTransform(HumanBodyBones.RightFoot);
            // The model still stands in its bind pose here: the ankle's height over the soles.
            ankleHeight = foot != null ? foot.position.y - target.transform.position.y : 0.1f;
        }

        // After the pose (and the IK) of this frame.
        private void LateUpdate()
        {
            if (surface == null || leftFoot == null || rightFoot == null)
                return;
            Transform frame = transform.parent;
            Step(0, leftFoot, frame);
            Step(1, rightFoot, frame);
        }

        private void Step(int i, Transform foot, Transform frame)
        {
            Vector3 local = frame != null ? frame.InverseTransformPoint(foot.position) : foot.position;
            float above = local.y - surface(local.x, local.z) - ankleHeight;
            if (above > RearmAbove)
            {
                armed[i] = true;
                return;
            }
            if (armed[i] && above < ContactAbove)
            {
                armed[i] = false;
                if (Walking)
                {
                    Footfalls++;
                    Footfall?.Invoke(local);
                }
            }
        }

        public void SetPlane(float y) => planeY = y;

        private void OnAnimatorIK(int layerIndex)
        {
            if (animator == null || surface == null || !Enabled)
            {
                LeftShift = RightShift = 0f;
                return;
            }
            Transform frame = transform.parent;
            float left = Shift(AvatarIKGoal.LeftFoot, frame);
            float right = Shift(AvatarIKGoal.RightFoot, frame);
            float down = Mathf.Min(0f, Mathf.Min(left, right));
            if (down < 0f)
                animator.bodyPosition += Vector3.up * down;
            Apply(AvatarIKGoal.LeftFoot, left);
            Apply(AvatarIKGoal.RightFoot, right);
            LeftShift = left;
            RightShift = right;
        }

        // How far the surface under the foot is from the plane, in world metres (the map frame is
        // not scaled).
        private float Shift(AvatarIKGoal goal, Transform frame)
        {
            Vector3 ankle = animator.GetIKPosition(goal);
            Vector3 along = animator.GetIKRotation(goal) * Vector3.forward;
            along.y = 0f;
            Vector3 toe = along.sqrMagnitude > 1e-6f ? ankle + along.normalized * toeReach : ankle;
            return Mathf.Max(SurfaceUnder(ankle, frame), SurfaceUnder(toe, frame)) - planeY;
        }

        private float SurfaceUnder(Vector3 world, Transform frame)
        {
            Vector3 local = frame != null ? frame.InverseTransformPoint(world) : world;
            return surface(local.x, local.z);
        }

        private void Apply(AvatarIKGoal goal, float shift)
        {
            float weight = Mathf.Clamp01(Mathf.Abs(shift) / FadeBelow);
            if (weight <= 0f)
            {
                animator.SetIKPositionWeight(goal, 0f);
                return;
            }
            animator.SetIKPosition(goal, animator.GetIKPosition(goal) + Vector3.up * shift);
            animator.SetIKPositionWeight(goal, weight);
        }
    }
}
