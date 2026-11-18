// AI-assisted: Claude Code, 17.11.2026, character card for the prompt and the validator (Phase 4; fields from the UE era FCharacterCardRow; value unlocks and hint lines Phase 7, 18.11.2026). Reviewed by: pending.
using System;
using System.Collections.Generic;

namespace Ashes.Data
{
    /// <summary>A secret the model may use from its chapter on.</summary>
    [Serializable]
    public class ChapterSecret
    {
        public int Chapter;
        public string Text = "";
    }

    /// <summary>Reaching At (or more) unlocks Id once, e.g. Trust 30 → one_true_thing.</summary>
    [Serializable]
    public class ValueUnlock
    {
        public int At;
        public string Id = "";
    }

    /// <summary>Trust, Affection, Favor or Suspicion with its start, per-turn limits, unlocks and hint lines.</summary>
    [Serializable]
    public class RelationshipValueDef
    {
        public string Name = "";
        public int Start;
        public int MaxIncrease = 8;
        public int MaxDecrease = 8;
        public List<ValueUnlock> Unlocks = new List<ValueUnlock>();

        /// <summary>Shown instead of a number when the value rises clearly (GDD: hints instead of numbers).</summary>
        public string HintUp = "";

        /// <summary>Shown instead of a number when the value drops clearly.</summary>
        public string HintDown = "";
    }

    /// <summary>A word the character must not say before UnlockChapter (0 = never).</summary>
    [Serializable]
    public class SpoilerKeyword
    {
        public string Keyword = "";
        public int UnlockChapter;
    }

    /// <summary>One LLM character (Zafir, Vashir, Nura, Idris, Omar, Ilyas, Tariq, Aisha) or the king's servant.</summary>
    [Serializable]
    public class CharacterCard
    {
        public string Id = "";
        public string DisplayName = "";
        public string Pronouns = "";
        public string Voice = "";
        public string Wants = "";
        public string Fears = "";
        public string SpeechRules = "";
        public string Knows = "";
        public string MustNotSay = "";
        public List<ChapterSecret> Secrets = new List<ChapterSecret>();
        public List<string> Emotions = new List<string>();
        public string FallbackEmotion = "neutral";
        public int TurnLimit = 5;
        public List<RelationshipValueDef> Values = new List<RelationshipValueDef>();
        public List<SpoilerKeyword> SpoilerKeywords = new List<SpoilerKeyword>();
        public bool UsesLLM = true;
    }
}
