// AI-assisted: Claude Code, 25.11.2026, a gown walk for the long dress (Merve 25.11: "her legs still poke out when I run or walk"): after the animation each frame the thighs swing at most about 18° forward/back and the knees bend less, so the feet stay under the hem; the skirt then follows these smaller swings (SkirtFollowLegs runs after this). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Characters
{
    [DefaultExecutionOrder(400)]
    public class GownWalk : MonoBehaviour
    {
        public Transform LeftThigh, RightThigh, LeftShin, RightShin, LeftFoot, RightFoot;
        [Range(0f, 60f)] public float MaxThighSwing = 18f;
        [Range(0f, 90f)] public float MaxKneeBend = 30f;
        [Tooltip("Most the whole leg (hip to ankle) may lean away from straight down, measured on the character, not the hips: running leans the hips and kicks the feet back.")]
        [Range(0f, 60f)] public float MaxLegLean = 10f;

        private Quaternion _lt, _rt, _ls, _rs;

        private void Start()
        {
            if (LeftThigh == null || RightThigh == null || LeftShin == null || RightShin == null) { enabled = false; return; }
            _lt = LeftThigh.localRotation; _rt = RightThigh.localRotation; _ls = LeftShin.localRotation; _rs = RightShin.localRotation;
        }

        private void LateUpdate()
        {
            Clamp(LeftThigh, _lt, MaxThighSwing);
            Clamp(RightThigh, _rt, MaxThighSwing);
            Clamp(LeftShin, _ls, MaxKneeBend);
            Clamp(RightShin, _rs, MaxKneeBend);
            Lean(LeftThigh, LeftFoot);
            Lean(RightThigh, RightFoot);
        }

        // Turns the thigh so the ankle stays within MaxLegLean of straight down under the hip.
        private void Lean(Transform thigh, Transform foot)
        {
            if (foot == null) return;
            Vector3 leg = foot.position - thigh.position;
            Vector3 down = -transform.up;
            float angle = Vector3.Angle(down, leg);
            if (angle <= MaxLegLean || angle < 0.001f) return;
            Vector3 limited = Vector3.Slerp(down, leg.normalized, MaxLegLean / angle);
            thigh.rotation = Quaternion.FromToRotation(leg, limited) * thigh.rotation;
        }

        private static void Clamp(Transform bone, Quaternion rest, float maxDegrees)
        {
            Quaternion delta = Quaternion.Inverse(rest) * bone.localRotation;
            bone.localRotation = rest * GownRules.Limit(delta, maxDegrees);
        }
    }

    public static class GownRules
    {
        /// <summary>The same rotation, but never more than maxDegrees away from no rotation.</summary>
        public static Quaternion Limit(Quaternion delta, float maxDegrees)
        {
            float angle = Quaternion.Angle(Quaternion.identity, delta);
            return angle <= maxDegrees || angle < 0.001f ? delta : Quaternion.Slerp(Quaternion.identity, delta, maxDegrees / angle);
        }
    }
}
