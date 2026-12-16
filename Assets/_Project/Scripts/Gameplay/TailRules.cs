// AI-assisted: Claude Code, 24.11.2026, plain rules for Zafir's Chapter 1 schedule and tailing him after the dance (Chapter 1 Do 2, level-design.md; schedule by Merve 25.11): practice area → fountain → dance floor → the knife spot (Phase 12). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, the Chapter 4 tail goes on out of the palace to the Temple of the Last Spring, where Zafir meets the king's rider (polish list C2). Reviewed by: pending.
using Ashes.Core;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>Where Zafir should be in Chapter 1.</summary>
    public enum ZafirSpot { Practice, Fountain, DanceFloor, TailEnd }

    public static class TailRules
    {
        public const float FarBehind = 25f;
        public const float TooClose = 2.5f;
        public const float GlanceEvery = 7f;
        public const float GlanceSeconds = 1f;
        /// <summary>Merve 06.12 "he sees me in the first 5 seconds": he doesn't watch for Sahra right after the tail starts.</summary>
        public const float HeadStartSeconds = 8f; // Merve 25.11: shorter look-backs
        /// <summary>Merve 25.11 "it takes too long for him to reach the waterfall": he walks this much faster on a tail.</summary>
        public const float TailSpeedScale = 1.5f;
        public const string SeenFailLine = "Zafir spins around. \"Following me, Little Ember?\" Try again, and stay out of his sight.";
        public const string KnifeFlag = "knife_taken";

        // Merve 14.12: "in the chapter 4 where we follow zafir, we should follow him out of palace maybe until the temple of
        // the last spring. thats where he will talk with other npc."
        /// <summary>Merve's MAP marker for the temple; Zafir meets the king's rider there.</summary>
        public const string SpringMarker = "TEMPLE OF THE LAST SPRING";
        /// <summary>The marker's place, for a level without MAP markers.</summary>
        public static readonly Vector3 SpringSpot = new Vector3(-8.46f, -75.5f, -153.4f);
        /// <summary>How far in front of Zafir the rider stands.</summary>
        public const float RiderGap = 1.4f;
        public const string SpringArriveLine = "At the Temple of the Last Spring, Zafir hands a sealed letter to the king's rider.";
        public static readonly string[] RiderTalk =
        {
            "Rider: Royal wax again. Whose hand writes these, dancer?",
            "Zafir: Not yours to ask. Ride before the bell, and you never met me.",
        };

        public const string CleanLine = "Zafir turns, sash in hand. \"Careful, Little Ember. Blades that small cut their owners first.\"";
        public const string SeenLine = "Zafir catches your wrist, then lets go. \"Sloppy, Little Ember. Keep it. You clearly need the practice.\"";

        /// <summary>
        /// Merve 25.11: by day he practises with Nura and Aisha until Sahra has met Nura, then walks to the fountain;
        /// at nightfall to the dance floor; after the dance (and after the knife) at the spot Merve placed for the tail.
        /// </summary>
        public static ZafirSpot SpotFor(DayPhase phase, bool introDone)
        {
            switch (phase)
            {
                case DayPhase.Day: return introDone ? ZafirSpot.Fountain : ZafirSpot.Practice;
                case DayPhase.Night: return ZafirSpot.DanceFloor;
                default: return ZafirSpot.TailEnd;
            }
        }

        /// <summary>True during the head start (no 'too close', no look-back).</summary>
        public static bool InHeadStart(float secondsSinceStart) => secondsSinceStart < HeadStartSeconds;

        /// <summary>He stops and waits when she is too far behind (she can't lose him, only be seen).</summary>
        public static bool ShouldWait(float distanceToSahra) => distanceToSahra > FarBehind;

        /// <summary>Walking right on his heels counts as being seen.</summary>
        public static bool IsTooClose(float distanceToSahra) => distanceToSahra < TooClose;

        /// <summary>Time for a glance back over his shoulder.</summary>
        public static bool GlanceDue(float secondsSinceLastGlance) => secondsSinceLastGlance >= GlanceEvery;

        /// <summary>Merve 25.11: on every tail, being seen by Zafir (his look-back, or walking on his heels) ends the tail unless she is hidden.</summary>
        public static bool FailsTail(bool seenOrTooClose, bool sahraHidden) => seenOrTooClose && !sahraHidden;

        /// <summary>What he says when she lifts the knife: clean, or he noticed her on the way.</summary>
        public static string KnifeLine(bool seenByZafir) => seenByZafir ? SeenLine : CleanLine;
    }
}
