// AI-assisted: Claude Code, 19.11.2026, tests for the always-third-person camera math. Reviewed by: pending.
using Ashes.Player;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class CameraAssistTests
    {
        [Test]
        public void CameraPosition_IsBehindAndAboveTheShoulder()
        {
            Vector3 cam = CameraAssistRules.CameraPosition(Vector3.zero, 10f, 0f, new Vector3(0.5f, 0.6f, 0f), 0f, 3.5f, 0f);
            Assert.Less(cam.z, -3f, "behind (yaw 0 looks along +Z)");
            Assert.Greater(cam.y, 0.6f, "a positive pitch lifts the camera above the shoulder");
            Assert.AreEqual(0.5f, cam.x, 1e-4f);
        }

        [Test]
        public void CameraPosition_FollowsYaw()
        {
            Vector3 cam = CameraAssistRules.CameraPosition(Vector3.zero, 0f, 90f, Vector3.zero, 0f, 3f, 0f);
            Assert.AreEqual(-3f, cam.x, 1e-4f, "yaw 90 looks along +X, so the camera sits at -X");
        }

        [Test]
        public void Blocks_IgnoresSmallPropsAndThingsBelowTheFeet()
        {
            var wall = new Bounds(new Vector3(0f, 1.5f, 0f), new Vector3(4f, 3f, 0.3f));
            var vase = new Bounds(new Vector3(0f, 0.4f, 0f), new Vector3(0.4f, 0.8f, 0.4f));
            var lowerStep = new Bounds(new Vector3(0f, 0.5f, 0f), new Vector3(2f, 1f, 1f));
            Assert.IsTrue(CameraAssistRules.Blocks(wall, 0f));
            Assert.IsFalse(CameraAssistRules.Blocks(vase, 0f), "small prop");
            Assert.IsFalse(CameraAssistRules.Blocks(lowerStep, 1.5f), "entirely below her feet");
        }

        [Test]
        public void Approach_MovesInFastAndOutSlowly()
        {
            float vIn = 0f, vOut = 0f;
            float inStep = CameraAssistRules.Approach(3.5f, 1.8f, ref vIn, true, 0.05f);
            float outStep = CameraAssistRules.Approach(1.8f, 3.5f, ref vOut, false, 0.05f);
            Assert.Greater(3.5f - inStep, outStep - 1.8f);
        }

        [Test]
        public void SlopeTilt_LooksDownWhenGoingDownAndUpWhenGoingUp()
        {
            Assert.Greater(CameraAssistRules.SlopeTilt(-1f, 2f), 0f, "going down: look down");
            Assert.Less(CameraAssistRules.SlopeTilt(1f, 2f), 0f, "going up: look up");
            Assert.AreEqual(0f, CameraAssistRules.SlopeTilt(-1f, 0.1f), "standing still: no tilt");
            Assert.LessOrEqual(CameraAssistRules.SlopeTilt(-10f, 1f), 12f);
        }
    }
}
