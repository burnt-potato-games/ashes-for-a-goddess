// AI-assisted: Claude Code, 15.12.2026, clues from random people (Merve 14.12: "maybe some random npcs can give clues while we play the game not only the main cast so its easier to find some"; polish list D2). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, no gossip before the chapter's clue hunt has begun (Merve 15.12). Reviewed by: pending.
using System;
using System.Collections.Generic;
using Ashes.Core;
using Ashes.Data;

namespace Ashes.Gameplay
{
    /// <summary>
    /// Every third random person (servants, guards on duty, villagers, the people outside and at the temples) ends their
    /// talk by day with a piece of gossip. A clue that was overheard (eavesdrop) and is still missing in this chapter is
    /// retold and goes into the journal; when none is left, they point Sahra to a cast member who still holds a clue.
    /// The cast's own talks and the objects, dances and key scenes keep their clues.
    /// </summary>
    public static class Gossip
    {
        public const int OneIn = 3;

        /// <summary>Does this person gossip in this chapter? Different people in different chapters.</summary>
        public static bool Gossips(int who, int chapter) => ((who + chapter) % OneIn + OneIn) % OneIn == 0;

        /// <summary>Overheard clues, as a servant or a noble would pass them on.</summary>
        public static readonly Dictionary<string, string> Retold = new Dictionary<string, string>
        {
            { "ch1_guards_blade", "The guards by the lattice screen swear someone saw a blade under Zafir's silks. A dancer with a knife. Imagine." },
            { "ch2_guards_search_hour", "The search starts at the afternoon bell, they say. The dancers' rooms first. Hide your good earrings." },
            { "ch3_guards_sent_away", "The chamber guards talk, you know. The king sends them away whenever a dancer comes up to him alone." },
            { "ch4_guards_dance_houses", "Three dance houses have lost dancers before a festival. Gone, just like that. The guards won't say it loudly." },
            { "ch5_nobles_desert_weave", "The nobles whisper that the dancers who vanished all wore cords of the old desert weave. Like yours." },
            { "ch5_guards_servant_beaten", "Somebody beat the king's servant in the night and took something off him. The guards are furious." },
            { "ch6_guards_gate_carts", "The City Gate opens before dawn for the temple carts. And nobody ever checks the carts." },
        };

        /// <summary>Where to go when no overheard clue is left: the cast member who still holds one.</summary>
        public static readonly Dictionary<string, string> Pointer = new Dictionary<string, string>
        {
            { "Nura", "Nura watches everyone at the dances. Ask her what she has seen." },
            { "Omar", "Omar hears every door in this palace. Ask him, if you can catch him alone." },
            { "Tariq", "Tariq sells gossip for a cup of wine. Buy one." },
            { "Idris", "Captain Idris says more than he means when he's tired. And he's always tired." },
            { "Aisha", "Aisha has been very quiet lately. Quiet people know things." },
            { "Ilyas", "Ilyas sees more from the temple steps than you'd think. Go and ask him." },
        };

        /// <summary>The one gossip line for this chapter, or null; clueId is the clue it gives (null for a pointer).</summary>
        public static string Pick(ClueJournal journal, int chapter, out string clueId)
        {
            clueId = null;
            if (journal == null) return null;
            ClueData pointTo = null;
            foreach (ClueData clue in journal.CluesIn(chapter))
            {
                if (journal.Has(clue.Id) || !journal.IsUnlocked(clue)) continue;
                if (clue.Source == ClueSource.Eavesdrop && Retold.TryGetValue(clue.Id, out string retold)) { clueId = clue.Id; return retold; }
                if (pointTo == null && clue.Source == ClueSource.Talk && Pointer.ContainsKey(clue.Holder)) pointTo = clue;
            }
            return pointTo != null ? Pointer[pointTo.Holder] : null;
        }

        /// <summary>The speaker's name of a talk: the first line that is not Sahra's.</summary>
        public static string Speaker(string[] lines)
        {
            if (lines != null)
                foreach (string line in lines)
                {
                    int colon = line.IndexOf(':');
                    if (colon > 0 && !line.StartsWith("Sahra:")) return line.Substring(0, colon);
                }
            return "Servant";
        }

        /// <summary>Merve 15.12: "if i dont start the mission, the npc's should not give me any clue": nothing, not even a hint,
        /// before the chapter's clue hunt has begun (its intro talk is done and the goal shows the clue count).</summary>
        public static bool MissionStarted(bool introPending, bool chapterHasIntro, int requiredClues) => requiredClues > 0 && !(introPending && chapterHasIntro);

        /// <summary>The talk with the gossip line added (by day, in Chapters 1-6), and the clue to add when it ends.</summary>
        public static string[] Add(string[] lines, int who, out string clueId)
        {
            clueId = null;
            GameManager game = GameManager.Instance;
            if (game == null || !game.Flow.IsRunning || game.Flow.Phase != DayPhase.Day || game.Flow.Chapter >= 7 || !Gossips(who, game.Flow.Chapter)) return lines;
            if (!MissionStarted(game.IntroPending, game.Flow.Info.HasIntro, game.Flow.Info.RequiredClues)) return lines;
            string gossip = Pick(game.Journal, game.Flow.Chapter, out clueId);
            if (gossip == null) return lines;
            var all = new List<string>(lines ?? Array.Empty<string>()) { Speaker(lines) + ": " + gossip };
            return all.ToArray();
        }

        /// <summary>Plays a random person's talk, with gossip when it is their turn. False if no talk could start.</summary>
        public static bool Chat(UnityEngine.Transform person, string[] lines, int who)
        {
            if (StoryQuests.Instance == null) return false;
            string[] told = Add(lines, who, out string clueId);
            return StoryQuests.Instance.Chat(person, told, null, clueId == null ? (Action)null : () => { if (GameManager.Instance != null) GameManager.Instance.AddClue(clueId); });
        }
    }
}
