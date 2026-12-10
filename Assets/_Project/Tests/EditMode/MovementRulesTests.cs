// AI-assisted: Claude Code, 17.11.2026, Edit Mode tests for the Phase 1 movement and camera rules. Reviewed by: pending.
using Ashes.Player;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class MovementRulesTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void NoInput_GivesZeroSpeed()
        {
            Assert.AreEqual(0f, MovementRules.TargetSpeed(Vector2.zero, true), Tolerance);
        }

        [Test]
        public void Walk_Is2Point75_AndRun_Is5Point6()
        {
            Assert.AreEqual(2.75f, MovementRules.TargetSpeed(Vector2.up, false), Tolerance);
            Assert.AreEqual(5.6f, MovementRules.TargetSpeed(Vector2.up, true), Tolerance);
        }

        [Test]
        public void Diagonal_IsNotFaster()
        {
            Vector2 diagonal = new Vector2(1f, 1f); // raw W + D before normalisation
            Assert.AreEqual(2.75f, MovementRules.TargetSpeed(diagonal, false), Tolerance);
            Assert.AreEqual(1f, MovementRules.CameraRelativeDirection(diagonal, 0f).magnitude, Tolerance);
        }

        [Test]
        public void Forward_FollowsCameraYaw()
        {
            Vector3 north = MovementRules.CameraRelativeDirection(Vector2.up, 0f);
            Vector3 east = MovementRules.CameraRelativeDirection(Vector2.up, 90f);
            Assert.AreEqual(1f, north.z, Tolerance);
            Assert.AreEqual(1f, east.x, Tolerance);
            Assert.AreEqual(0f, east.y, Tolerance);
        }

        [Test]
        public void Pitch_IsClamped_MinusTwentyFiveToSixty()
        {
            Assert.AreEqual(-25f, MovementRules.ApplyPitch(0f, 10000f, 1f), Tolerance); // mouse far up = look up, stops at 25°
            Assert.AreEqual(60f, MovementRules.ApplyPitch(0f, -10000f, 1f), Tolerance); // mouse far down = look down, stops at 60°
        }

        [Test]
        public void MouseUp_LooksUp()
        {
            Assert.Less(MovementRules.ApplyPitch(10f, 5f, 1f), 10f);
        }
    }
}
