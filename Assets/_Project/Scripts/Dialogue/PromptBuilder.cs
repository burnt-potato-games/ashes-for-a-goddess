// AI-assisted: Claude Code, 17.11.2026, builds the model request from card, lore, scene, state, clue hints and the last 8 turns (Phase 4; ported from the UE era PromptBuilder of 11.–12.11.2026). Reviewed by: pending.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Ashes.Data;

namespace Ashes.Dialogue
{
    /// <summary>One line in the conversation history.</summary>
    public sealed class ConversationTurn
    {
        public ConversationTurn(bool fromPlayer, string text)
        {
            FromPlayer = fromPlayer;
            Text = text ?? "";
        }

        public bool FromPlayer { get; }
        public string Text { get; }
    }

    /// <summary>What changes during play: values, memories, found clues and the hints this character may give.</summary>
    public sealed class PromptState
    {
        public Dictionary<string, int> Values { get; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public List<string> Memories { get; } = new List<string>();

        /// <summary>Journal texts of clues Sahra has found.</summary>
        public List<string> KnownClues { get; } = new List<string>();

        /// <summary>Prompt hints of the talk clues this character holds that Sahra has not found yet and may now get.</summary>
        public static List<string> ClueHintsFor(string characterId, int chapter, IEnumerable<ClueData> clues, ICollection<string> foundClueIds)
        {
            return AvailableTalkClues(characterId, chapter, clues, foundClueIds).Select(c => c.PromptHint).ToList();
        }

        /// <summary>Talk clues this character can give now (their ids are the only ones the validator accepts in "clues").</summary>
        public static List<ClueData> AvailableTalkClues(string characterId, int chapter, IEnumerable<ClueData> clues, ICollection<string> foundClueIds)
        {
            var available = new List<ClueData>();
            if (clues == null)
            {
                return available;
            }
            foundClueIds = foundClueIds ?? new List<string>();
            foreach (ClueData clue in clues)
            {
                if (clue.Chapter != chapter || clue.Source != ClueSource.Talk || string.IsNullOrWhiteSpace(clue.PromptHint)
                    || !string.Equals(clue.Holder, characterId, StringComparison.OrdinalIgnoreCase)
                    || foundClueIds.Contains(clue.Id))
                {
                    continue;
                }
                bool unlocked = string.IsNullOrEmpty(clue.RequiresClue)
                    || (clue.RequiresClue == ClueData.AnyOtherClue ? foundClueIds.Any(id => id != clue.Id) : foundClueIds.Contains(clue.RequiresClue));
                if (unlocked)
                {
                    available.Add(clue);
                }
            }
            return available;
        }

        /// <summary>"he/him" → "his", "she/her" → "her", anything else → "their".</summary>
        public static string PossessiveFromPronouns(string pronouns)
        {
            string p = (pronouns ?? "").Trim().ToLowerInvariant();
            if (p.StartsWith("he")) return "his";
            if (p.StartsWith("she")) return "her";
            return "their";
        }

        private static string ReplyFormat(CharacterCard card, SceneCard scene)
        {
            var deltas = new StringBuilder();
            foreach (RelationshipValueDef def in card.Values)
            {
                deltas.Append('"').Append(def.Name).Append("_delta\" (integer from -").Append(def.MaxDecrease).Append(" to ").Append(def.MaxIncrease).Append("), ");
            }
            string beatIds = scene.Beats.Count > 0 ? string.Join(", ", scene.Beats.Select(b => b.Id)) : "none";

            // Gesture uses the character's own pronouns (the model once wrote "her lips" for Zafir).
            string pronounUse = string.IsNullOrWhiteSpace(card.Pronouns) ? "" : ", using " + card.Pronouns;
            string gesture = "\"gesture\" (a few words about what " + card.DisplayName + " does, third person" + pronounUse +
                             ", e.g. tilts " + PossessiveFromPronouns(card.Pronouns) + " head, smiling; never describe Sahra), ";

            return "## Reply format\n" +
                   "Answer in 1-4 sentences, at most " + ResponseValidator.MaxWords + " words, plain text without * or _ markup. " +
                   "Reply ONLY with one JSON object, and write \"reply\" first. Keys: " +
                   "\"reply\" (what you say), \"emotion\" (one of: " + string.Join(", ", card.Emotions) + "), " + gesture + deltas +
                   "\"beats\" (array; only these ids: " + beatIds + "; usually empty), " +
                   "\"suggestions\" (array of exactly 3 short things Sahra could say next), " +
                   "\"off_topic\" (true if Sahra talks about things outside this world), " +
                   "\"clues\" (array; usually empty).\n\n";
        }

        private static void AddSection(StringBuilder sb, string title, string body)
        {
            if (!string.IsNullOrWhiteSpace(body))
            {
                sb.Append("## ").Append(title).Append('\n').Append(body.Trim()).Append("\n\n");
            }
        }
    }
}
