// AI-assisted: Claude Code, 17.11.2026, small Zafir card, scene and clues for the Phase 4 Edit Mode tests. Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Data;

namespace Ashes.Tests
{
    internal static class TestData
    {
        public static CharacterCard Zafir()
        {
            return new CharacterCard
            {
                Id = "Zafir",
                DisplayName = "Zafir",
                Pronouns = "he/him",
                Voice = "Light and teasing.",
                Wants = "Vashir dead.",
                Fears = "Fire.",
                SpeechRules = "Tease first.",
                Knows = "The troupe.",
                MustNotSay = "Never that Sahra is the phoenix.",
                Secrets = new List<ChapterSecret>
                {
                    new ChapterSecret { Chapter = 1, Text = "SECRET_CH1 you are an ash-walker" },
                    new ChapterSecret { Chapter = 4, Text = "SECRET_CH4 you are here to kill Vashir" },
                },
                Emotions = new List<string> { "neutral", "teasing", "tender", "jealous", "cold", "angry" },
                FallbackEmotion = "neutral",
                TurnLimit = 11,
                Values = new List<RelationshipValueDef>
                {
                    new RelationshipValueDef { Name = "trust", Start = 20, MaxIncrease = 8, MaxDecrease = 8 },
                    new RelationshipValueDef { Name = "affection", Start = 10, MaxIncrease = 8, MaxDecrease = 8 },
                },
                SpoilerKeywords = new List<SpoilerKeyword>
                {
                    new SpoilerKeyword { Keyword = "contract", UnlockChapter = 7 },
                    new SpoilerKeyword { Keyword = "kill Vashir", UnlockChapter = 4 },
                    new SpoilerKeyword { Keyword = "you are the phoenix", UnlockChapter = 0 },
                },
            };
        }

        public static SceneCard Ch1Scene(int chapter = 1)
        {
            return new SceneCard
            {
                Id = "Ch1_ZafirKeyScene",
                Chapter = chapter,
                Place = "Garden of Dusk",
                Time = "Night",
                GoalText = "Sahra asks about the blade.",
                Beats = new List<BeatDef>
                {
                    new BeatDef { Id = "sahra_confronts_blade", Rule = "Sahra asks about the blade.", Required = true },
                    new BeatDef { Id = "uneasy_truce", Rule = "Both agree to keep quiet.", Required = true },
                },
                TurnLimit = 11,
                Characters = new List<string> { "Zafir" },
                Opener = "Following me after the dance, Little Ember?",
                ClosingFull = "Then we have a bargain.",
                ClosingWeaker = "Say nothing about me.",
            };
        }

        public static List<ClueData> Clues()
        {
            return new List<ClueData>
            {
                new ClueData { Id = "ch1_nura_disappears", Chapter = 1, Holder = "Nura", Source = ClueSource.Talk, JournalText = "j1", Topic = "t1", PromptHint = "HINT_DISAPPEARS" },
                new ClueData { Id = "ch1_nura_lantern_house", Chapter = 1, Holder = "Nura", Source = ClueSource.Talk, JournalText = "j2", Topic = "t2", PromptHint = "HINT_LANTERN", RequiresClue = ClueData.AnyOtherClue },
                new ClueData { Id = "ch1_guards_blade", Chapter = 1, Holder = "Guards", Source = ClueSource.Eavesdrop, JournalText = "j3", Topic = "t3" },
                new ClueData { Id = "ch2_nura_other", Chapter = 2, Holder = "Nura", Source = ClueSource.Talk, JournalText = "j4", Topic = "t4", PromptHint = "HINT_CH2" },
            };
        }
    }
}
