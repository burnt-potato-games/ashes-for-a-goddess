// AI-assisted: Claude Code, 07.12.2026, who walks when, which acts fit which job, and what a marker's name means ("Spot_Nura_Sit_1_Ch5"). Plain C#, Edit Mode testable. Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, the nobles outside do not visit the palace rooms. Reviewed by: pending.
using System;

namespace Ashes.Core
{
    public static class LifeRules
    {
        public enum Job { Dancer, Courtier, King, Guard, Servant, Villager }

        // AI-assisted: Codex, 21.12.2026, ambient greeting eligibility. Reviewer pending.
        public static bool CanGreetNeighbour(Job job, float now, float readyAt) =>
            job != Job.Guard && job != Job.King && now >= readyAt;

        public struct Spot
        {
            public string Who, What;
            public int Chapter; // 0 = every chapter

            public bool For(string id, int chapter) => (Chapter == 0 || Chapter == chapter) && string.Equals(Who, id, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>"Spot_Nura_Sit_1" or "Spot_Nura_Sit_1_Ch5"; Unity's own " (1)" endings are fine.</summary>
        public static bool TryParse(string name, out Spot spot)
        {
            spot = default;
            string[] parts = (name ?? "").Split(new[] { '_', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3 || !string.Equals(parts[0], "Spot", StringComparison.OrdinalIgnoreCase)) return false;
            spot.Who = parts[1];
            spot.What = parts[2];
            foreach (string part in parts)
                if (part.Length > 2 && part.StartsWith("Ch", StringComparison.OrdinalIgnoreCase) && int.TryParse(part.Substring(2), out int chapter)) spot.Chapter = chapter;
            return true;
        }

        public static Job JobOf(string id)
        {
            switch ((id ?? "").ToLowerInvariant())
            {
                case "nura": case "aisha": case "zafir": return Job.Dancer;
                case "vashir": return Job.King;
                case "tariq": case "idris": return Job.Guard;
                case "villager": return Job.Villager;
                default: return Job.Courtier;
            }
        }

        /// <summary>The story moves Zafir and the king keeps to his throne; everybody else walks about by day.</summary>
        public static bool Walks(string id, int chapter, DayPhase phase)
        {
            if (phase != DayPhase.Day) return false;
            return !string.Equals(id, "Zafir", StringComparison.OrdinalIgnoreCase) && JobOf(id) != Job.King;
        }

        /// <summary>Where a person goes when the night's dance is over; null = stays (the story, or still on duty). In Chapter 6 nobody goes home.</summary>
        public static string AfterDance(string id, int chapter)
        {
            if (chapter >= 6) return null;
            switch ((id ?? "").ToLowerInvariant())
            {
                case "nura": return "Room_DancersQuarters";
                case "aisha": return chapter % 2 == 1 ? "Room_DancersQuarters_Corridor" : "Garden";
                case "omar": return "Room_DancersQuarters_Corridor";
                case "ilyas": return "Garden";
                case "idris": return "Courtyard";
                default: return null;
            }
        }

        private static readonly string[] Dancer = { "Dance1", "Dance2", "LookAround", "TouchCheek", "Dance3", "Laugh1" };
        private static readonly string[] Courtier = { "LookLeft", "LookRight", "ScratchHead", "Shift", "LookAround" };
        private static readonly string[] Guard = { "LookAround", "LookLeft", "LookRight", "Yawn" };
        private static readonly string[] Servant = { "Kneel", "LookAround", "Shift", "Yawn", "FootTap" };
        private static readonly string[] Villager = { "Kneel", "LookAround", "SitGround2", "Shift", "ScratchHead" };
        private static readonly string[] King = { "LookLeft", "LookRight" };

        public static string ActFor(Job job, int roll)
        {
            string[] acts = job == Job.Dancer ? Dancer : job == Job.Guard ? Guard : job == Job.Servant ? Servant : job == Job.King ? King : job == Job.Villager ? Villager : Courtier;
            return acts[Math.Abs(roll) % acts.Length];
        }

        /// <summary>The act at a marker; null = none of its own.</summary>
        public static string ActAt(string what)
        {
            switch ((what ?? "").ToLowerInvariant())
            {
                case "sit": return "SitGround";
                case "work": case "pray": return "Kneel";
                case "dance": return "Dance1";
                case "talk": return "TalkCalm";
                case "stand": return "LookAround";
                default: return null;
            }
        }

        private static readonly string[] DancerRooms = { "Room_HallOfDancers", "Room_DancersQuarters", "Fountain", "Room_DancersQuarters_Corridor", "Garden" };
        private static readonly string[] GuardRooms = { "Courtyard", "Entrance", "Fountain", "Room_DancersQuarters_Corridor", "Throne" };
        private static readonly string[] ServantRooms = { "Room_ServantsPassage", "Room_DancersQuarters_Corridor", "Fountain", "Throne", "Room_HallOfDancers", "Entrance", "Garden", "Room_DancersQuarters", "Courtyard", "Room_ServantsPassage_Entrance" };
        private static readonly string[] CourtRooms = { "Throne", "Garden", "Fountain", "Entrance", "Courtyard" };

        /// <summary>The rooms this person visits in this chapter, best first (Merve's "Room_..." markers and the palace's shared places).</summary>
        public static string[] RoomsFor(string id, Job job, int chapter, int number)
        {
            if (string.Equals(id, "Noble", StringComparison.OrdinalIgnoreCase)) return new string[0]; // the nobles outside stay outside
            string[] all = string.Equals(id, "Omar", StringComparison.OrdinalIgnoreCase) ? ServantRooms
                : job == Job.Dancer ? DancerRooms : job == Job.Guard ? GuardRooms : job == Job.Servant ? ServantRooms : job == Job.Villager ? new string[0] : CourtRooms;
            var rooms = new string[all.Length];
            int start = Seed(id, chapter) + number;
            for (int i = 0; i < all.Length; i++) rooms[i] = all[(start + i) % all.Length];
            return rooms;
        }

        /// <summary>Where a person's day starts in a chapter; null = where the level put them (the story needs them there).</summary>
        public static string HomeOf(string id, int chapter)
        {
            string[] homes;
            switch ((id ?? "").ToLowerInvariant())
            {
                case "nura": return "Room_HallOfDancers";
                case "aisha": homes = new[] { "Room_HallOfDancers", "Fountain", "Garden", "Room_HallOfDancers", "Room_DancersQuarters_Corridor", null }; break;
                case "omar": homes = new[] { "Throne", "Fountain", "Room_DancersQuarters_Corridor", "Courtyard", "Entrance", "Garden" }; break;
                case "tariq": homes = new[] { "Entrance", "Courtyard", "Garden", "Entrance", "Fountain", "Courtyard" }; break;
                case "idris": homes = new[] { "Courtyard", "Entrance", "Throne", "Entrance", "Room_DancersQuarters_Corridor", null }; break;
                case "ilyas": homes = new[] { "Garden", "Fountain", "Garden", "Throne", "Fountain", "Throne" }; break;
                default: return null;
            }
            return chapter >= 1 && chapter <= homes.Length ? homes[chapter - 1] : null;
        }

        /// <summary>The same person goes to another place every chapter.</summary>
        public static int Seed(string id, int chapter)
        {
            int sum = chapter;
            foreach (char c in id ?? "") sum += char.ToLowerInvariant(c);
            return sum;
        }
    }
}
