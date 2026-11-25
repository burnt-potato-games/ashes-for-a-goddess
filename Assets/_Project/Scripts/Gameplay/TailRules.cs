// AI-assisted: Claude Code, 24.11.2026, plain rules for tailing Zafir after the dance (Chapter 1 Do 2, level-design.md): he waits if Sahra falls far behind, glances back now and then, too close counts as seen; the knife lines (Phase 12). Reviewed by: pending.
namespace Ashes.Gameplay
{
    public static class TailRules
    {
        public const float FarBehind = 25f;
        public const float TooClose = 2.5f;
        public const float GlanceEvery = 7f;
        public const float GlanceSeconds = 1.5f;
        public const string KnifeFlag = "knife_taken";

        public const string CleanLine = "Zafir turns, sash in hand. \"Careful, Little Ember. Blades that small cut their owners first.\"";
        public const string SeenLine = "Zafir catches your wrist, then lets go. \"Sloppy, Little Ember. Keep it. You clearly need the practice.\"";

        /// <summary>He stops and waits when she is too far behind (she can't lose him, only be seen).</summary>
        public static bool ShouldWait(float distanceToSahra) => distanceToSahra > FarBehind;

        /// <summary>Walking right on his heels counts as being seen.</summary>
        public static bool IsTooClose(float distanceToSahra) => distanceToSahra < TooClose;

        /// <summary>Time for a glance back over his shoulder.</summary>
        public static bool GlanceDue(float secondsSinceLastGlance) => secondsSinceLastGlance >= GlanceEvery;

        /// <summary>What he says when she lifts the knife: clean, or he noticed her on the way.</summary>
        public static string KnifeLine(bool seenByZafir) => seenByZafir ? SeenLine : CleanLine;
    }
}
