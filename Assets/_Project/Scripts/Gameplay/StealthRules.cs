// AI-assisted: Claude Code, 24.11.2026, plain rules for guard sight and the Suspicion meter (Phase 10; numbers from production_pipeline.md row 10 and level-design.md). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>
    /// Guard sight: a 70° cone (35° half-angle), 9 m. Suspicion: +12/s running in view, +20/s in a restricted
    /// room in view (the higher one counts), −5/s otherwise; Caught at 100.
    /// </summary>
    public static class StealthRules
    {
        public const float ViewRange = 9f;
        public const float ViewHalfAngle = 35f;
        public const float RunInView = 12f;
        public const float RestrictedInView = 20f;
        public const float Decay = 5f;
        public const float Max = 100f;

        /// <summary>True when the target is within range and inside the cone (height ignored).</summary>
        public static bool InViewCone(Vector3 eye, Vector3 forward, Vector3 target, float range = ViewRange, float halfAngle = ViewHalfAngle)
        {
            Vector3 to = target - eye;
            if (to.sqrMagnitude > range * range) return false;
            to.y = 0f;
            forward.y = 0f;
            if (to.sqrMagnitude < 0.0001f) return true;
            return Vector3.Angle(forward, to) <= halfAngle;
        }

        /// <summary>Suspicion per second while a guard sees Sahra (0 = walking where she may be).</summary>
        public static float RateWhileSeen(bool running, bool trespassing)
        {
            return Mathf.Max(running ? RunInView : 0f, trespassing ? RestrictedInView : 0f);
        }

        /// <summary>One tick of the meter: rises while seen doing something suspicious, falls otherwise; 0..100.</summary>
        public static float Step(float value, bool seen, float rate, float seconds)
        {
            float next = seen && rate > 0f ? value + rate * seconds : value - Decay * seconds;
            return Mathf.Clamp(next, 0f, Max);
        }

        public static bool IsCaught(float value) => value >= Max;
    }
}
