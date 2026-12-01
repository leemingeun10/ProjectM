using UnityEngine;

namespace Game.Client.Character
{
    // Two-bone IK (upper arm, forearm, hand) on plain transforms, after the animation: bends
    // the elbow in the plane the animation already has, so the hand reaches `target` and the
    // bone lengths stay as they are. Used to put the left hand on the sword's grip below the
    // right one (the lobby's two-handed stance, LeftHandOnGrip).
    public static class TwoBoneIK
    {
        private const float Eps = 1e-4f;

        public static void Solve(Transform upper, Transform lower, Transform hand, Vector3 target, Vector3 fallbackBendAxis)
        {
            Vector3 a = upper.position, b = lower.position, c = hand.position;
            float lab = (b - a).magnitude, lcb = (c - b).magnitude;
            if (lab < Eps || lcb < Eps)
                return;
            float lat = Mathf.Clamp((target - a).magnitude, Eps, lab + lcb - Eps);

            // 1. Open or close the elbow so the shoulder-to-hand distance becomes lat.
            float acAb = AngleRad(c - a, b - a);
            float baBc = AngleRad(a - b, c - b);
            float acAb1 = Mathf.Acos(Mathf.Clamp((lcb * lcb - lab * lab - lat * lat) / (-2f * lab * lat), -1f, 1f));
            float baBc1 = Mathf.Acos(Mathf.Clamp((lat * lat - lab * lab - lcb * lcb) / (-2f * lab * lcb), -1f, 1f));
            Vector3 axis = Vector3.Cross(c - a, b - a);
            if (axis.sqrMagnitude < Eps * Eps)
                axis = fallbackBendAxis;
            axis.Normalize();
            upper.rotation = Quaternion.AngleAxis((acAb1 - acAb) * Mathf.Rad2Deg, axis) * upper.rotation;
            lower.rotation = Quaternion.AngleAxis((baBc1 - baBc) * Mathf.Rad2Deg, axis) * lower.rotation;

            // 2. Swing the whole arm so the hand lies on the line to the target.
            upper.rotation = Quaternion.FromToRotation(hand.position - a, target - a) * upper.rotation;
        }

        private static float AngleRad(Vector3 u, Vector3 v) => Vector3.Angle(u, v) * Mathf.Deg2Rad;
    }

    // Puts the left fist on the sword's grip below the right one (a two-handed hold), after the
    // animation each frame. The model needs a SwordSocket under the right hand (the grip, blade
    // along its forward axis) and a SwordSocketL under the left hand (the left fist's grip
    // centre, its forward along that fist's grip axis). The left fist is turned the least it
    // takes to lie along the blade, then the arm reaches so its grip centre is `spacing` metres
    // below the right one on the blade's line.
    public sealed class LeftHandOnGrip : MonoBehaviour
    {
        public const string LeftSocketName = "SwordSocketL";

        [Tooltip("Centre-to-centre distance of the two fists along the grip, metres.")]
        public float spacing = 0.10f;
        [Range(0f, 1f)] public float weight = 1f;

        private Transform upper, lower, hand, rightSocket, leftSocket;

        public bool Ready => upper != null && rightSocket != null && leftSocket != null;

        public void Bind(Animator animator, string rightSocketName)
        {
            upper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            lower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            rightSocket = rightHand != null ? rightHand.Find(rightSocketName) : null;
            leftSocket = hand != null ? hand.Find(LeftSocketName) : null;
        }

        // Where the left fist's grip centre goes: on the blade's line, below the right one.
        public static Vector3 LeftGripPoint(Vector3 rightGrip, Vector3 bladeForward, float spacing)
            => rightGrip - bladeForward.normalized * spacing;

        private void LateUpdate()
        {
            if (!Ready || weight <= 0f)
                return;
            Vector3 blade = rightSocket.forward;
            Vector3 gripTarget = LeftGripPoint(rightSocket.position, blade, spacing);

            // The fist's turn onto the blade, and where the wrist has to be for it.
            Quaternion turn = Quaternion.FromToRotation(leftSocket.forward, blade);
            Quaternion handRotation = Quaternion.Slerp(hand.rotation, turn * hand.rotation, weight);
            Vector3 socketOffset = handRotation * Quaternion.Inverse(hand.rotation) * (leftSocket.position - hand.position);
            Vector3 wristTarget = Vector3.Lerp(hand.position, gripTarget - socketOffset, weight);

            TwoBoneIK.Solve(upper, lower, hand, wristTarget, transform.up);
            hand.rotation = handRotation;
        }
    }
}
