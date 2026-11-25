// AI-assisted: Claude Code, 25.11.2026, Chapter 3's two "do" objectives (level-design §6): scouting the King's Chamber door with Zafir's scripted save (Do 1, ch3_door_scouted) and Ilyas leaving at the dusk bell (Do 2) (Phase 13). Reviewed by: pending.
using System.Linq;
using Ashes.Core;
using Ashes.Data;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;

namespace Ashes.Gameplay
{
    public static class Chapter3Rules
    {
        public const int Chapter = 3;
        public const string DoorClue = "ch3_door_scouted";
        public const string IlyasGoneFlag = "ch3_ilyas_gone";
        public const int CluesBeforeDuskBell = 2;

        public const string SaveLine = "The door guard turns your way. Zafir steps between you: \"Captain wants the duty roster, friend.\" The guard's eyes leave you.";
        public const string DuskBellLine = "The dusk bell. Up on the roof, Ilyas banks the flame and goes back to the temple.";

        /// <summary>Do 1 fires once, by day in Chapter 3, the first time Sahra reaches the door.</summary>
        public static bool ScoutDue(int chapter, bool isDay, bool alreadyScouted) => chapter == Chapter && isDay && !alreadyScouted;

        /// <summary>Do 2: the dusk bell rings at Sahra's 2nd clue of the day; Ilyas is gone after it.</summary>
        public static bool DuskBellDue(int chapter, int cluesFound, bool ilyasGone) => chapter == Chapter && !ilyasGone && cluesFound >= CluesBeforeDuskBell;
    }
}
