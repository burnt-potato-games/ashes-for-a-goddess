// AI-assisted: Codex, 20.12.2026, Chapter 1 Zafir greeting before Nura. Reviewed by pending.
// AI-assisted: Claude Code, 07.12.2026, the story steps between the big scenes (Merve 06.12: "gameplay to flow better, bind all the story together"): which step comes next, its goal line, and when the night has to wait. Plain C#, Edit Mode testable. Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, the Chapter 7 pyre goal and the "Rise Again" prompt (polish list C5). Reviewed by: pending.
// AI-assisted: Claude Code, 16.12.2026, Chapter 3 night: after the audience, talk to Nura in the Throne Hall; she brings the king's summons (Merve 16.12). Reviewed by Merve Özal.
using System;
using System.Collections.Generic;

namespace Ashes.Core
{
    public static class QuestRules
    {
        /// <summary>Chapter 1, the road from the carriage: the ways asked (or found without asking), then the palace reached.</summary>
        public static readonly string[] Way = { "ch1_way_1", "ch1_way_2", "ch1_way_3" };
        public const string AtPalace = "ch1_at_palace";

        /// <summary>Sahra still has to find the palace (a new game starts at the carriage).</summary>
        public static bool OnTheRoad(int chapter, DayPhase phase, Func<string, bool> flag, bool introPending)
            => chapter == 1 && phase == DayPhase.Day && introPending && !flag(AtPalace);

        public const string MetZafir = "ch1_met_zafir";
        // AI-assisted: Codex, 21.12.2026, introduce the stranger at the gate before naming him. Reviewer pending.
        public const string Stranger = "Mysterious Stranger";

        public static bool MeetingZafir(int chapter, DayPhase phase, Func<string, bool> flag, bool introPending)
            => chapter == 1 && phase == DayPhase.Day && introPending && !flag(MetZafir)
               && (flag(Way[2]) || flag(AtPalace));

        public static readonly string[] FirstMeeting =
        {
            "Sahra: Excuse me. Could you tell me how to get to the Hall of Dancers?",
            Stranger + ": Of all the people at the gate, why ask me?",
            "Sahra: You stand like a dancer. Even at rest, your feet are turned out.",
            Stranger + ": And you took those stairs in counts of eight. You must be Sahra.",
            "Sahra: That's hardly fair. I only got as far as 'dancer'.",
            Stranger + ": I'm Zafir. Nura sent me to look for you.",
            "Zafir: First left through the gate. Follow the music. Nura's waiting in the hall."
        };

        private static readonly string[] WayGoals =
        {
            "Find the palace. Ask the driver the way.",
            "Follow the old stones to the water temple on your right. Ask the pilgrim inside for directions.",
            "Go past the water temple and up to the palace. Ask where the dancers are.",
        };

        public const string HeardLetters = "ch4_heard_letters";
        /// <summary>Chapter 3 night: the audience is over (ConversationController.NightSceneFlag(3)); then Nura brings the king's summons.</summary>
        public const string AudienceDone = "night_scene_done_ch3", KingSummons = "ch3_nura_summons";

        /// <summary>Nura in the Throne Hall after the audience (Merve 16.12): the king sends for Sahra while he goes up to his chamber.</summary>
        public static string[] SummonsLines(bool invitedByHim) => invitedByHim
            ? new[] { "Nura: The king was pleased with you. He summons you to dance for him in his chamber, tonight.", "Nura: He has gone up already. Do not keep him waiting." }
            : new[] { "Nura: The king will see you dance in his chamber after all.", "Nura: He has gone up already. Go, and don't make me regret it." };
        public const string LetterSeen = "tail_done_ch4";

        // Merve 14.12: "after we pick all 6 we should not teleport into palace gates, and lets update the quest so it says something
        // like go to the Crimson Zenith, your body lies in the temples fire ... an interaction with the flame. Rise Again."
        public const string PyreGoal = "Go to the Crimson Zenith. Your body lies in the temple's fire.";
        public const string RiseAgain = "Rise Again";
        /// <summary>How long the night takes to lift into day after "Rise Again", before the Epilogue.</summary>
        public const float DawnSeconds = 6f;
        public const string Ambush = "ch4_ambush";
        public const string DuetTalk = "ch5_duet_talk";
        public const string Plan = "ch6_plan";
        public const string Report = "ch6_report";

        /// <summary>The three checks of the plan (any one clue of a check is enough) and what the goal line says for each.</summary>
        public static readonly (string Todo, string[] Clues)[] Checks =
        {
            ("the servants' passage (King's Chamber)", new[] { "ch6_passage_unlocked" }),
            ("the City Gate (hide by the palace entrance and listen to the guards)", new[] { "ch6_guards_gate_carts" }),
            ("tonight's guards (ask Nura)", new[] { "ch6_nura_guards_dismissed", "ch6_tariq_idris_called" }),
        };

        public static List<string> OpenChecks(Func<string, bool> clue)
        {
            var open = new List<string>();
            foreach ((string todo, string[] clues) in Checks)
                if (!Array.Exists(clues, c => clue(c))) open.Add(todo);
            return open;
        }

        /// <summary>The story step's goal line; null = the chapter's own goal.</summary>
        public static string Goal(int chapter, DayPhase phase, Func<string, bool> flag, Func<string, bool> clue, int cluesMissing, bool introPending)
        {
            if (MeetingZafir(chapter, phase, flag, introPending))
                return "Ask the mysterious stranger at the gate for directions to the Hall of Dancers.";
            if (OnTheRoad(chapter, phase, flag, introPending))
            {
                for (int i = 0; i < Way.Length; i++) if (!flag(Way[i])) return WayGoals[i];
                return "Climb the long stairs to the palace gate.";
            }
            if (phase == DayPhase.Day && introPending) return null;
            if (chapter == 3 && phase == DayPhase.Night && flag(AudienceDone)) return flag(KingSummons) ? "Dance for the king in his chamber." : "Talk to Nura in the Throne Hall.";
            if (chapter == 4 && phase == DayPhase.Day && !flag(HeardLetters)) return "Show Nura the king's silks. She is in the Hall of Dancers.";
            if (chapter == 4 && phase == DayPhase.KeyScene && flag(LetterSeen)) return flag(Ambush) ? "Make Zafir talk." : "Hide in Zafir's room, across from yours, before he comes back.";
            if (chapter == 5 && phase == DayPhase.Day && cluesMissing <= 0 && !flag(DuetTalk)) return "Find Zafir in the practice room before tonight's duet.";
            if (chapter == 6 && phase == DayPhase.Day)
            {
                if (!flag(Plan)) return "Zafir is waiting outside your room.";
                List<string> open = OpenChecks(clue);
                if (open.Count > 0) return "Check " + string.Join(", ", open) + ".";
                if (!flag(Report)) return "Tell Zafir what you found. He is in his room, across from yours.";
            }
            if (chapter == 6 && phase == DayPhase.KeyScene) return "They have Zafir. Face the king.";
            return null;
        }

        /// <summary>The day goes on until this chapter's story steps are done, even with enough clues.</summary>
        public static bool HoldsNight(int chapter, Func<string, bool> flag)
        {
            switch (chapter)
            {
                case 4: return !flag(HeardLetters);
                case 5: return !flag(DuetTalk);
                case 6: return !flag(Report);
                default: return false;
            }
        }

        /// <summary>Who can't be talked to yet: their moment in the story comes first.</summary>
        public static bool BlocksTalk(string characterId, int chapter, DayPhase phase, Func<string, bool> flag, bool introPending)
        {
            bool zafir = string.Equals(characterId, "Zafir", StringComparison.OrdinalIgnoreCase);
            if (chapter == 4 && phase == DayPhase.Day) return !introPending && !flag(HeardLetters);
            if (chapter == 4 && phase == DayPhase.KeyScene) return zafir && !flag(Ambush);
            if (chapter == 5 && phase == DayPhase.Day) return zafir;
            return chapter == 6 && zafir;
        }

        /// <summary>What Sahra makes of her clues once she has enough ("acts and reactions"); null = nothing.</summary>
        public static string EnoughClues(int chapter)
        {
            switch (chapter)
            {
                case 1: return "Sahra: I've heard enough about Zafir. Tonight, after the dance, I follow him.";
                case 2: return "Sahra: They're hunting for a blade, and I'm the one hiding it. Tonight Zafir owes me an answer.";
                case 3: return "Sahra: Now I know what the king wants to see. Tonight I show it to him.";
                case 4: return "Sahra: Whatever Zafir is hiding, it happens at night. After the dance, I follow him.";
                case 5: return "Sahra: The king watches my every step, and tonight we dance the duet for him. I have to talk to Zafir first.";
                default: return null;
            }
        }

        /// <summary>The line of LettersTalk at which Nura turns to Sahra.</summary>
        public const int LettersTurn = 3;

        public static readonly string[] LettersTalk =
        {
            "Aisha: Zafir's candle burned until dawn again. He was writing.",
            "Nura: Letters? To whom? He told me he has nobody.",
            "Aisha: Nobody knows. He seals them and lets no one near.",
            "Nura: Hush. Sahra! Turn around, let me see the silks. Oh, the king has taste.",
            "Sahra: Letters nobody may read... Omar runs every errand in this palace. Someone must know.",
        };

        public static readonly string[] LetterSeenTalk =
        {
            "Sahra: A royal rider. Zafir writes to the king?",
            "Sahra: I have his knife, and I know where he sleeps. I'll be waiting in his room when he comes back.",
        };

        public static readonly string[] DuetTalkLines =
        {
            "Zafir: All those rehearsals, and tonight the whole court watches. Ready, Little Ember?",
            "Sahra: Someone follows me everywhere. The king knows something.",
            "Zafir: Then give him a duet and nothing else. Eyes on me, not on the throne.",
            "Zafir: And after the dance, come up to the rooftop. I have something of yours.",
        };

        public const string NotWhileWatched = "Zafir: Not with the king's eyes on you. Lose him first.";

        public static readonly string[] PlanTalk =
        {
            "Zafir: Tonight he sees you alone, with my knife under your silks. I want no surprises.",
            "Zafir: Three things. The servants' passage behind his curtain. The City Gate. And where his guards will be.",
            "Sahra: I'll look at every one myself. And you?",
            "Zafir: The king's servant has vanished. I don't like it. Find me in my room when you know.",
        };

        public static readonly string[] ReportTalk =
        {
            "Sahra: The passage is open. The gate opens before dawn. His guards are sent away.",
            "Zafir: All of it? Nothing in this palace is ever that easy.",
            "Sahra: We won't get another night.",
            "Zafir: No. Then I'll be in that passage, right behind his curtain. Come back out, Little Ember.",
        };

        public static readonly string[] TrapTalk =
        {
            "Zafir: Sahra! They knew. They were waiting in the passage.",
            "Vashir: Let her look at him. Then bring her eyes back to me.",
        };
    }
}
