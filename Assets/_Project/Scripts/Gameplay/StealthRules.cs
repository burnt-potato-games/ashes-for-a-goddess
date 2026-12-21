// AI-assisted: Codex, 18.12.2026, crouching reduces guard sight distance. Reviewer: pending.
// AI-assisted: Claude Code, 24.11.2026, plain rules for guard sight and the Suspicion meter (Phase 10; reworked after Merve's playtest 24.11: the meter fills by distance and movement, a close catch is quick). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>How Sahra moves while a guard sees her.</summary>
    public enum SahraMotion { Standing, Walking, Running }

    /// <summary>
    /// Guard sight: a 70° cone (35° half-angle), 9 m. Suspicion fills while a guard sees her: faster the closer
    /// she is and the faster she moves (walking at mid range ≈ 3.3 s to full, running ≈ 2 s, standing ≈ 6.5 s),
    /// ×1.5 in a restricted room, and within 1.2 m about 0.75 s. Out of sight it falls 8 per second. Caught at 100.
    /// </summary>
    public static class StealthRules
    {
        public const float ViewRange = 9f;
        public static float SightRange(bool crouching) => crouching ? ViewRange * 0.65f : ViewRange;
        public const float ViewHalfAngle = 35f;
        public const float Max = 100f;
        public const float Decay = 8f;
        public const float StandingRate = 15f;
        public const float WalkingRate = 30f;
        public const float RunningRate = 50f;
        public const float NearFactor = 1.6f;
        public const float FarFactor = 0.5f;
        public const float RestrictedFactor = 1.5f;
        public const float CloseRange = 1.2f;
        public const float CloseCatchSeconds = 0.75f;
        public const float WalkSpeed = 0.2f;
        public const float RunSpeed = 3.2f;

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

        /// <summary>Standing, walking or running from her speed (m/s) and the run button.</summary>
        public static SahraMotion MotionFrom(float speed, bool runHeld)
        {
            if (speed < WalkSpeed) return SahraMotion.Standing;
            return runHeld || speed >= RunSpeed ? SahraMotion.Running : SahraMotion.Walking;
        }

        /// <summary>Suspicion per second while a guard sees Sahra at this distance.</summary>
        public static float RateWhileSeen(float distance, SahraMotion motion, bool trespassing)
        {
            if (distance <= CloseRange) return Max / CloseCatchSeconds;
            float baseRate = motion == SahraMotion.Running ? RunningRate : motion == SahraMotion.Walking ? WalkingRate : StandingRate;
            float factor = Mathf.Lerp(NearFactor, FarFactor, Mathf.InverseLerp(CloseRange, ViewRange, distance));
            return baseRate * factor * (trespassing ? RestrictedFactor : 1f);
        }

        /// <summary>One tick of the meter: rises while seen, falls otherwise; 0..100.</summary>
        public static float Step(float value, bool seen, float rate, float seconds)
        {
            float next = seen ? value + rate * seconds : value - Decay * seconds;
            return Mathf.Clamp(next, 0f, Max);
        }

        public static bool IsCaught(float value) => value >= Max;

        /// <summary>A chapter guard is on duty in his chapter (0 = every chapter) until his off-duty flag is set.</summary>
        public static bool OnDuty(int onlyChapter, int chapter, bool offDutyFlagSet) => (onlyChapter == 0 || onlyChapter == chapter) && !offDutyFlagSet && chapter != GhostChapter;

        /// <summary>Chapter 7 is the ghost palace: no guards at all (level-design §10).</summary>
        public const int GhostChapter = 7;

        /// <summary>True when b is within radius of a on the ground plane (height ignored).</summary>
        public static bool WithinRadius(Vector3 a, Vector3 b, float radius)
        {
            a.y = 0f;
            b.y = 0f;
            return (a - b).sqrMagnitude <= radius * radius;
        }

        /// <summary>
        /// Guards watch by day and after the dance (KeyScene). From nightfall until the dance is over Sahra is
        /// expected at the Throne Hall, so the stealth pauses; during the ending too (Merve 24.11).
        /// </summary>
        public static bool GuardsActive(Ashes.Core.DayPhase phase) => phase == Ashes.Core.DayPhase.Day || phase == Ashes.Core.DayPhase.KeyScene;

        /// <summary>Caught by day: back to the Dancers' Quarters. Caught after the dance: back to just after the dance.</summary>
        /// <summary>Level-design §9–10: Chapter 6 has no fail state and Chapter 7 no guards, so Suspicion only counts before them.</summary>
        public static bool SuspicionOn(int chapter) => chapter < 6;

        public static bool CaughtRestartsTheDay(Ashes.Core.DayPhase phase) => phase == Ashes.Core.DayPhase.Day;

        /// <summary>
        /// Merve 25.11: caught by day only sends Sahra back to her room; the day's progress (Nura met, clues, talks,
        /// values) is kept, so the quest goes on from where it was. The chapter is never restarted by a guard.
        /// </summary>
        public static bool CaughtByDayKeepsProgress(Ashes.Core.DayPhase phase) => phase == Ashes.Core.DayPhase.Day;
    }
}
