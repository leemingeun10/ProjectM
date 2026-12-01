using Game.Client.Character;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    // The lobby's two-handed hold: the left fist is put on the grip below the right one by a
    // two-bone IK after the animation (LeftHandOnGrip).
    public class TwoHandGripTests
    {
        private GameObject root;
        private Transform upper, lower, hand;

        [SetUp]
        public void BuildArm()
        {
            // A bent arm: shoulder at the origin, elbow 0.3 m out, hand 0.28 m further, bent 40°.
            root = new GameObject("ArmTest");
            upper = new GameObject("Upper").transform;
            upper.SetParent(root.transform, false);
            lower = new GameObject("Lower").transform;
            lower.SetParent(upper, false);
            lower.localPosition = new Vector3(-0.30f, 0f, 0f);
            hand = new GameObject("Hand").transform;
            hand.SetParent(lower, false);
            hand.localPosition = Quaternion.Euler(0f, 40f, 0f) * new Vector3(-0.28f, 0f, 0f);
        }

        [TearDown]
        public void Clean() => Object.DestroyImmediate(root);

        [TestCase(-0.35f, -0.20f, 0.20f)]
        [TestCase(-0.20f, -0.30f, 0.25f)]
        [TestCase(0.05f, -0.40f, 0.30f)]
        [TestCase(-0.45f, 0.05f, 0.10f)]
        public void Solve_PutsTheHandOnAReachableTarget_AndKeepsTheBoneLengths(float x, float y, float z)
        {
            var target = new Vector3(x, y, z);
            TwoBoneIK.Solve(upper, lower, hand, target, Vector3.up);
            Assert.Less(Vector3.Distance(hand.position, target), 0.001f);
            Assert.AreEqual(0.30f, Vector3.Distance(upper.position, lower.position), 1e-4f);
            Assert.AreEqual(0.28f, Vector3.Distance(lower.position, hand.position), 1e-4f);
        }

        [Test]
        public void Solve_ReachesAsFarAsTheArmGoes_ForATargetOutOfReach()
        {
            var target = new Vector3(-2f, 0f, 0f);
            TwoBoneIK.Solve(upper, lower, hand, target, Vector3.up);
            Assert.AreEqual(0.58f, Vector3.Distance(upper.position, hand.position), 0.002f);
            Assert.Less(Vector3.Angle(hand.position - upper.position, target - upper.position), 0.5f);
        }

        [Test]
        public void LeftGripPoint_IsOnTheBladeLine_BelowTheRightFist()
        {
            Vector3 right = new Vector3(0.1f, 1.0f, 0.6f);
            Vector3 blade = new Vector3(0.18f, 0.96f, 0.19f);
            Vector3 left = LeftHandOnGrip.LeftGripPoint(right, blade, 0.10f);
            Assert.AreEqual(0.10f, Vector3.Distance(left, right), 1e-5f);
            Assert.Less(Vector3.Angle(right - left, blade), 0.01f);
        }
    }
}
