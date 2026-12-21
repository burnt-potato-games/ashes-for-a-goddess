// AI-assisted: Claude, 21.12.2026, EditMode tests for the court applause rules (Kayra's animation task: crowd reactions after dance night). Reviewed by: pending.
using Ashes.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Crowd.Tests
{
    public class CrowdApplauseRulesTests
    {
        [Test] public void NoCrowdInTheKingsChamber()
        {
            Assert.IsTrue(CrowdApplauseRules.HasCrowd(1));
            Assert.IsTrue(CrowdApplauseRules.HasCrowd(2));
            Assert.IsFalse(CrowdApplauseRules.HasCrowd(3));
            Assert.IsTrue(CrowdApplauseRules.HasCrowd(4));
            Assert.IsTrue(CrowdApplauseRules.HasCrowd(5));
            Assert.IsFalse(CrowdApplauseRules.HasCrowd(6));
            Assert.IsFalse(CrowdApplauseRules.HasCrowd(7));
        }

        [Test] public void NearFloorUsesRadiusAndHeight()
        {
            Assert.IsTrue(CrowdApplauseRules.NearFloor(new Vector3(19f, 1f, 0f), Vector3.zero));
            Assert.IsFalse(CrowdApplauseRules.NearFloor(new Vector3(15f, 0f, 15f), Vector3.zero));
            Assert.IsFalse(CrowdApplauseRules.NearFloor(new Vector3(2f, 6f, 0f), Vector3.zero));
        }

        [Test] public void ShareFollowsOutcome()
        {
            Assert.AreEqual(1f, CrowdApplauseRules.ShareFor(DanceOutcome.Great));
            Assert.AreEqual(0.5f, CrowdApplauseRules.ShareFor(DanceOutcome.Fine));
            Assert.AreEqual(0f, CrowdApplauseRules.ShareFor(DanceOutcome.Poor));
        }

        [Test] public void OnlyAGreatDanceGetsCheers()
        {
            Assert.AreEqual(CrowdApplauseRules.Clapping, CrowdApplauseRules.ClipFor(DanceOutcome.Fine, 0.99f));
            Assert.AreEqual(CrowdApplauseRules.Clapping, CrowdApplauseRules.ClipFor(DanceOutcome.Great, 0.1f));
            Assert.AreEqual(CrowdApplauseRules.CheeringA, CrowdApplauseRules.ClipFor(DanceOutcome.Great, 0.7f));
            Assert.AreEqual(CrowdApplauseRules.CheeringB, CrowdApplauseRules.ClipFor(DanceOutcome.Great, 0.9f));
        }

        [Test] public void WeightFadesInAndOut()
        {
            Assert.AreEqual(0f, CrowdApplauseRules.Weight(-0.1f, 4f));
            Assert.AreEqual(0.5f, CrowdApplauseRules.Weight(0.15f, 4f), 1e-4f);
            Assert.AreEqual(1f, CrowdApplauseRules.Weight(2f, 4f));
            Assert.AreEqual(0.5f, CrowdApplauseRules.Weight(3.7f, 4f), 1e-4f);
            Assert.AreEqual(0f, CrowdApplauseRules.Weight(4f, 4f));
        }

        [Test] public void OnlyArmsAndHalfTheChestTakeTheClip()
        {
            Assert.AreEqual(0f, CrowdApplauseRules.BoneWeight(HumanBodyBones.Hips));
            Assert.AreEqual(0f, CrowdApplauseRules.BoneWeight(HumanBodyBones.Spine));
            Assert.AreEqual(0f, CrowdApplauseRules.BoneWeight(HumanBodyBones.LeftUpperLeg));
            Assert.AreEqual(0f, CrowdApplauseRules.BoneWeight(HumanBodyBones.Head));
            Assert.AreEqual(0f, CrowdApplauseRules.BoneWeight(HumanBodyBones.Neck));
            Assert.AreEqual(0.5f, CrowdApplauseRules.BoneWeight(HumanBodyBones.Chest));
            Assert.AreEqual(1f, CrowdApplauseRules.BoneWeight(HumanBodyBones.RightHand));
            Assert.AreEqual(1f, CrowdApplauseRules.BoneWeight(HumanBodyBones.LeftIndexProximal));
        }

        [Test] public void ApplauseLastsLonger()
        {
            Assert.AreEqual(8f, CrowdApplauseRules.SecondsFor(DanceOutcome.Great).x);
            Assert.AreEqual(4.5f, CrowdApplauseRules.SecondsFor(DanceOutcome.Fine).x);
        }
    }
}
