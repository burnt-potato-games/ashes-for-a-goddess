// AI-assisted: Claude Code, 17.11.2026, clue rows for the journal and the prompt hints (Phase 4). Reviewed by: pending.
using System;

namespace Ashes.Data
{
    [Serializable]
    public class ClueData
    {
        /// <summary>Wildcard for RequiresClue: any other clue of the same chapter.</summary>
        public const string AnyOtherClue = "any";

        public string Id = "";
        public int Chapter = 1;

        /// <summary>Character id (talk clues) or a source description (eavesdrop, dance, object).</summary>
        public string Holder = "";
        public ClueSource Source;
        public string JournalText = "";

        /// <summary>Suggested reply that opens the topic.</summary>
        public string Topic = "";

        /// <summary>Added to the holder's prompt; empty for clues not given in talk.</summary>
        public string PromptHint = "";

        /// <summary>Clue id needed first, "any" for any other clue, or empty.</summary>
        public string RequiresClue = "";

        /// <summary>Character the clue is about (Chapter 1: Zafir), or empty.</summary>
        public string Subject = "";

        /// <summary>The topic said to the subject's face, in the second person ("Where do you go after the dance?"). Merve 24.11.</summary>
        public string ToSubject = "";

        /// <summary>The topic as Sahra says it to this character: the "you" line when talking to the subject.</summary>
        public string TopicFor(string characterId)
        {
            bool toSubject = !string.IsNullOrWhiteSpace(ToSubject) && !string.IsNullOrWhiteSpace(Subject)
                             && string.Equals(Subject.Trim(), (characterId ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
            return toSubject ? ToSubject.Trim() : Topic;
        }
    }
}
