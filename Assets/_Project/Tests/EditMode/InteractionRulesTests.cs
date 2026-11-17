// AI-assisted: Claude Code, 17.11.2026, Edit Mode tests for the Phase 2 target choice. Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Player;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class InteractionRulesTests
    {
        [Test]
        public void NothingInReach_ReturnsMinusOne()
        {
            var far = new List<Vector3> { new Vector3(0f, 0f, 5f) };
            Assert.AreEqual(-1, InteractionRules.PickTarget(Vector3.zero, Vector3.forward, far));
        }

        [Test]
        public void TargetBehind_IsIgnored()
        {
            var behind = new List<Vector3> { new Vector3(0f, 0f, -1f) };
            Assert.AreEqual(-1, InteractionRules.PickTarget(Vector3.zero, Vector3.forward, behind));
        }

        [Test]
        public void NearestInFront_Wins()
        {
            var targets = new List<Vector3>
            {
                new Vector3(0f, 0f, 1.8f),
                new Vector3(0.5f, 0f, 1f),
                new Vector3(0f, 0f, -0.5f),
            };
            Assert.AreEqual(1, InteractionRules.PickTarget(Vector3.zero, Vector3.forward, targets));
        }

        [Test]
        public void HeightDifference_DoesNotCount()
        {
            // A character's pivot may sit lower or higher than Sahra's; only ground distance matters.
            var targets = new List<Vector3> { new Vector3(0f, 1.5f, 1.9f) };
            Assert.AreEqual(0, InteractionRules.PickTarget(Vector3.zero, Vector3.forward, targets));
        }
    }
}
