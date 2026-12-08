// AI-assisted: Claude Code, 22.11.2026, chapter facts for the chapter card, goal line and day/night flow until SO_Chapters exists (Phase 8; intro goal and moment before the chapter question: Phase 9 playtest fix, 23.11.2026). Reviewed by: pending.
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

        /// <summary>
        /// Optional first goal of the day, shown instead of the question until the intro conversation was held
        /// (Chapter 1: meet Nura first; Merve's 23.11 playtest: the day started "so randomly").
        /// </summary>
        public string IntroGoal = "";

        /// <summary>The conversation that ends the intro (any close counts, even without a turn).</summary>
        public string IntroSceneId = "";

        /// <summary>The short moment shown when the intro ends, before the question appears (camera and sound come with the cutscenes).</summary>
        public string IntroMoment = "";

        /// <summary>The in-engine morning moment, shown after the chapter card ("|" between lines); empty = none.</summary>
        public string MorningLines = "";

        /// <summary>Story flag set at the chapter start (Chapter 4: anklet_on, the anklet replaces the cord); empty = none.</summary>
        public string StartFlag = "";

        /// <summary>A conversation held at nightfall before the dance (Chapter 3: Vashir's audience); empty = none.</summary>
        public string NightSceneId = "";

        /// <summary>Goal line after the dance (Chapter 1: tail Zafir and take his knife); empty = the chapter question.</summary>
        public string KeySceneGoal = "";

        /// <summary>The in-engine ending line shown before the next chapter card (Phase 12 placeholder for the cutscene).</summary>
        public string EndingLine = "";

        public bool HasKeyScene => !string.IsNullOrEmpty(KeySceneId);

        public bool HasIntro => !string.IsNullOrEmpty(IntroSceneId);

        /// <summary>Story flag set when the intro is done (saved; New Game and Caught bring it back).</summary>
        public string IntroFlag => "intro_done_ch" + Number;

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

        /// <summary>Level-design §11, until the 2D Epilogue exists (lines to check against the Master Lore).</summary>
        public const string EpilogueLines = "Epilogue · The Long Flame|Sahra rises from the sacred fire, unburned: the phoenix.|She turns its fire on Vashir, and the sun returns.|Somewhere, a stolen knife. \"Careful, Little Ember.\"|The End";

        public static List<ChapterInfo> All()
        {
            return new List<ChapterInfo>
            {
                new ChapterInfo
                {
                    Number = 1, Title = "The Garden of Dusk", Question = "Why does the other dancer carry a blade?", KeySceneId = "Ch1_ZafirKeyScene", Moon = "full",
                    IntroGoal = "Find Nura in the Hall of Dancers, down the left corridor. She shows the new dancers around.",
                    IntroSceneId = "Ch1_NuraDay",
                    IntroMoment = "Zafir brushes past you on his way out. Was that... a blade under his silks?",
                    KeySceneGoal = "Follow Zafir unseen and take his knife. Then face him.",
                    EndingLine = "You walk back to the Dancers' Quarters, his knife warm in your hand.",
                },
                new ChapterInfo
                {
                    Number = 2, Title = "The Practice Room", Question = "Why are the guards searching the dancers?", KeySceneId = "Ch2_ZafirRehearsal", Moon = "waning half",
                    MorningLines = "A week has passed. Zafir knows you have his knife, and he has told no one.",
                    IntroGoal = "Nura is waiting for you in the Hall of Dancers.",
                    IntroSceneId = "Ch2_NuraDay",
                    IntroMoment = "Across the garden, guards gather at the Guard Post. Hide Zafir's knife before the afternoon bell.",
                    KeySceneGoal = "The court sleeps. Rehearse with Zafir in the practice room.",
                    EndingLine = "Alone in the practice room, the knife back in your hand, you watch the lanterns go out one by one.",
                },
                new ChapterInfo
                {
                    Number = 3, Title = "The Private Dance", Question = "How does a dancer get a private audience with the king?", NightGoal = "Seek an audience with the King in the Throne Hall.", KeySceneId = "Ch3_ZafirFountain", Moon = "dark",
                    MorningLines = "The search found nothing. You and Zafir have rehearsed every night since.|Tonight the king holds audience. One dancer will dance for him alone.",
                    NightSceneId = "Ch3_VashirAudience",
                    KeySceneGoal = "Late night. Zafir is waiting by the fountain.",
                    EndingLine = "You walk back through the dark garden, past the fountain where Zafir stood.",
                },
                new ChapterInfo
                {
                    Number = 4, Title = "The King's Favor", Question = "Who is Zafir writing to?", KeySceneId = "Ch4_ZafirKnife", Moon = "waxing half",
                    // Merve 25.11: Omar comes to Sahra's door with the king's silks (Merve 06.12: clothes instead of the anklet) (the intro conversation), then walks back.
                    MorningLines = "You danced for the king alone, and the whole palace knows it.",
                    IntroGoal = "Someone is knocking at your door.",
                    IntroSceneId = "Ch4_OmarMorning",
                    IntroMoment = "Silks like Nura's, in fire colours. She will want to see them.",
                    KeySceneGoal = "At the midnight bell, follow Zafir without being seen.",
                    EndingLine = "The knife lowered, Zafir opens the door for you. Allies, for now. Your own room is only across the hall.",
                },
                new ChapterInfo
                {
                    Number = 5, Title = "Rooftop of Smoke", Question = "Who is watching me?", KeySceneId = "Ch5_ZafirRooftop", Moon = "almost full",
                    NightGoal = "Dance the duet you rehearsed with Zafir, in the Throne Hall.",
                    // Level-design §8 (lines to check against the Master Lore): the cord never came back; the servant follows her.
                    MorningLines = "Three nights to the festival. Your cord never came back from the temple.|The king's servant is waiting outside your door. He follows you wherever you go.|And tonight the king wants the duet you rehearsed with Zafir.",
                    KeySceneGoal = "Zafir is waiting on the Rooftop Terrace.",
                    EndingLine = "On the rooftop, the mended cord back on your ankle, you look out toward the red glow of the Crimson Zenith.|Before dawn the plan is made: his knife, the servants' passage, the City Gate. You end the king and leave together.",
                },
                new ChapterInfo
                {
                    Number = 6, Title = "The Trap", Question = "Is everything ready? Check every part of the plan yourself.", KeySceneId = "Ch6_VashirTrap", Moon = "almost full",
                    NightGoal = "Dance for the king alone in the King's Chamber.",
                    StartFlag = "cord_mended",
                    // Zafir gives her the three checks, she reports back (QuestRules). Level-design §9 (lines to check against the Master Lore). Night falls after 3 clues (Merve 06.12).
                    MorningLines = "The night before the festival. Banners everywhere; the palace is loud.|Tonight you dance for the king alone. Zafir is waiting outside your room.",
                    KeySceneGoal = "The king is waiting in his chamber.",
                    EndingLine = "Vashir: \"Take her. Alive.\"|You fight with Zafir's knife. A guard's blade finds you.|Zafir tears free and catches you as you fall.|Vashir: \"Take her to the temple.\"",
                },
                new ChapterInfo
                {
                    Number = 7, Title = "The Pyre", Question = "Gather the six embers of her soul.", NightGoal = "Gather the six embers of her soul (0 / 6)", RequiredClues = 0, HasDay = false, Moon = "full",
                    // Level-design §10 (lines to check against the Master Lore): the empty ghost palace, the festival fire over the walls.
                    MorningLines = "Festival night. The palace is empty; the court has gone to the Crimson Zenith.|Your body burns on the pyre. Your spirit walks the palace. Gather the six embers of your soul.",
                    EndingLine = "With the last ember, the fire over the walls turns from red to gold.|For one heartbeat, the sky lightens.",
                },
            };
        }
    }
}
