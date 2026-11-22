// AI-assisted: Claude Code, 22.11.2026, chapter facts for the chapter card, goal line and day/night flow until SO_Chapters exists (Phase 8). Reviewed by: pending.
using System;
using System.Collections.Generic;

namespace Ashes.Core
{
    /// <summary>
    /// One chapter's facts (technical_design.md: ChapterData, derived). Kept on DayNightManager in the
    /// inspector until SO_Chapters is imported from CSV; the defaults come from Docs/level-design.md.
    /// </summary>
    [Serializable]
    public class ChapterInfo
    {
        public int Number = 1;
        public string Title = "";

        /// <summary>One line of verse on the chapter card (MISSING: the verses are not written yet).</summary>
        public string Verse = "";

        /// <summary>The main quest, shown on the card and as the goal line by day.</summary>
        public string Question = "";

        /// <summary>Goal line after nightfall.</summary>
        public string NightGoal = "Perform in the Throne Hall";

        /// <summary>Row id in SO_Scenes; resolving it ends the KeyScene phase. Empty = no key scene.</summary>
        public string KeySceneId = "";

        /// <summary>Clues that let night fall by themselves (3 of 6; 0 = only "Go to perform" or a trigger).</summary>
        public int RequiredClues = 3;

        public bool HasDay = true;
        public bool HasNight = true;

        /// <summary>Moon on the HUD tag (proposed: full, waning half, dark, waxing half, almost full).</summary>
        public string Moon = "";

        public bool HasKeyScene => !string.IsNullOrEmpty(KeySceneId);

        /// <summary>"Chapter 1 · The Garden of Dusk".</summary>
        public string Heading => "Chapter " + Number + " · " + Title;

        /// <summary>The first phase the chapter starts in.</summary>
        public DayPhase FirstPhase => HasDay ? DayPhase.Day : HasNight ? DayPhase.Night : HasKeyScene ? DayPhase.KeyScene : DayPhase.Ending;

        public ChapterInfo Copy()
        {
            return (ChapterInfo)MemberwiseClone();
        }
    }

    /// <summary>The 7 chapters as written in Docs/level-design.md sections 4–10.</summary>
    public static class ChapterDefaults
    {
        public const int FirstChapter = 1;
        public const int LastChapter = 7;

        /// <summary>Chapter number after the last chapter: the Epilogue.</summary>
        public const int Epilogue = 8;

        public static List<ChapterInfo> All()
        {
            return new List<ChapterInfo>
            {
                new ChapterInfo { Number = 1, Title = "The Garden of Dusk", Question = "Why does the other dancer carry a blade?", KeySceneId = "Ch1_ZafirKeyScene", Moon = "full" },
                new ChapterInfo { Number = 2, Title = "The Practice Room", Question = "Why are the guards searching the dancers?", KeySceneId = "Ch2_ZafirRehearsal", Moon = "waning half" },
                new ChapterInfo { Number = 3, Title = "The Private Dance", Question = "How does a dancer get a private audience with the king?", NightGoal = "Dance for the king", KeySceneId = "Ch3_ZafirFountain", Moon = "dark" },
                new ChapterInfo { Number = 4, Title = "The King's Favor", Question = "Who is Zafir writing to?", KeySceneId = "Ch4_ZafirKnife", Moon = "waxing half" },
                new ChapterInfo { Number = 5, Title = "Rooftop of Smoke", Question = "Who is watching me?", KeySceneId = "Ch5_ZafirRooftop", Moon = "almost full" },
                new ChapterInfo { Number = 6, Title = "The Trap", Question = "Is everything ready?", NightGoal = "Dance for the king", KeySceneId = "Ch6_VashirTrap", RequiredClues = 0, Moon = "full" },
                new ChapterInfo { Number = 7, Title = "The Pyre", Question = "Gather the six embers of her soul.", NightGoal = "Gather the six embers of her soul.", RequiredClues = 0, HasDay = false, Moon = "full" },
            };
        }
    }
}
