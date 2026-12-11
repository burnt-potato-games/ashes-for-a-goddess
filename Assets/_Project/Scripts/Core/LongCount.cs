// AI-assisted: Claude Code, 04.12.2026, the Long Count: which of the 30 nights before the Festival of the Long Flame each chapter is, and its moon (from Docs/Design/level-design.md), for the Celestial astrolabe and Night Survived (Phase 15 Celestial step 6a). Reviewed by: pending.
namespace Ashes.Core
{
    /// <summary>
    /// Sahra arrives at Sama'zar 30 nights before the Festival of the Long Flame (gdd.md, level-design.md). The
    /// chapters' "nights to the festival" in level-design.md give each chapter its night of the Long Count:
    /// Ch1 30 to go (night I), Ch2 22 (IX), Ch3 15 (XVI), Ch4 8 (XXIII), Ch5 3 (XXVIII), Ch6 the night before (XXIX),
    /// Ch7 the festival (XXX). Moons: full, waning half, dark, waxing half, almost full, almost full, full.
    /// Moon phase index follows the Celestial astrolabe's L4 layers: 0 new, 1 waxing crescent, 2 first quarter,
    /// 3 waxing gibbous, 4 full, 5 waning gibbous, 6 last quarter, 7 waning crescent.
    /// </summary>
    public static class LongCount
    {
        public const int Nights = 30;

        private static readonly int[] NightByChapter = { 1, 9, 16, 23, 28, 29, 30 };
        private static readonly int[] ToGoByChapter = { 30, 22, 15, 8, 3, 1, 0 }; // level-design.md, word for word
        private static readonly int[] MoonByChapter = { 4, 6, 0, 2, 3, 3, 4 };
        private static readonly string[] MoonNames =
        {
            "Dark moon", "Waxing crescent", "Waxing half moon", "Waxing gibbous",
            "Full moon", "Waning gibbous", "Waning half moon", "Waning crescent",
        };

        private static int Index(int chapter) => chapter < 1 ? 0 : chapter > NightByChapter.Length ? NightByChapter.Length - 1 : chapter - 1;

        /// <summary>The chapter's night of the Long Count (1..30).</summary>
        public static int NightOf(int chapter) => NightByChapter[Index(chapter)];

        /// <summary>Nights left before the festival (0 on the festival night).</summary>
        public static int NightsToFestival(int chapter) => ToGoByChapter[Index(chapter)];

        /// <summary>The chapter's moon phase index (0..7, the astrolabe's order).</summary>
        public static int MoonOf(int chapter) => MoonByChapter[Index(chapter)];

        public static string MoonName(int phase) => MoonNames[((phase % 8) + 8) % 8];

        /// <summary>The astrolabe's four watches (its word ring: Dawn, Zenith, Dusk, Ash) for a phase of the day.</summary>
        public static string WatchOf(DayPhase phase)
        {
            switch (phase)
            {
                case DayPhase.Day: return "the Zenith watch";
                case DayPhase.Night: return "the Dusk watch";
                default: return "the Ash watch";
            }
        }

        /// <summary>"22 nights to the Long Flame", "The night before the Long Flame", "The Long Flame is lit tonight".</summary>
        public static string Remaining(int chapter)
        {
            int left = NightsToFestival(chapter);
            if (left <= 0) return "The Long Flame is lit tonight";
            if (left == 1) return "The night before the Long Flame";
            return left + " nights to the Long Flame";
        }
    }
}
