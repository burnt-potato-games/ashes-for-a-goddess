// AI-assisted: Claude Code, 17.11.2026, builds the model request from card, lore, scene, state, clue hints and the last 8 turns (Phase 4; ported from the UE era PromptBuilder of 11.–12.11.2026; state after the history, scene facts, plainer replies: Phase 6 playtest fixes 18.11.2026; Director nudge note: Phase 7; key order emotion, reply, suggestions first: Phase 7 playtest fix; answer Sahra's last line first, no invented facts for side characters: Phase 9 playtest fix, 23.11.2026). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, JSON on one line, values and beats before the gesture (what is cut off late does not matter). Reviewed by: pending.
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

        /// <summary>Prompt hints of talk clues this character may reveal now (from PromptBuilder.ClueHintsFor).</summary>
        public List<string> ClueHints { get; } = new List<string>();

        /// <summary>The Scene Director's steering note in the Nudge state (empty otherwise).</summary>
        public string DirectorNote { get; set; } = "";
    }

    /// <summary>
    /// Builds the model request. The system message holds only what is fixed for the whole scene (intro, Character,
    /// World, Scene with its facts, Reply format), so llama-server reuses its prompt cache. The State (values as words,
    /// memories, clues, hints) changes every turn, so it goes into the LAST user message, after the history
    /// (13.11 playtest fix 1: with State in the system message the cache broke and ~600 tokens were re-read each turn).
    /// The history window slides in blocks of 4 turns, so its start stays the same for several turns.
    /// </summary>
    public static class PromptBuilder
    {
        public const int MaxHistoryTurns = 8;
        public const int HistoryBlock = 4;
        public const int MaxInputCharacters = 200; // GDD: player input is at most 200 characters

        /// <summary>Relationship value (0-100) as a word for the prompt.</summary>
        public static string ValueToWord(int value)
        {
            if (value < 20) return "cold";
            if (value < 40) return "wary";
            if (value < 60) return "warming";
            if (value < 80) return "close";
            return "devoted";
        }

        /// <summary>The player's line cut to MaxInputCharacters.</summary>
        public static string CutInput(string text)
        {
            text = (text ?? "").Trim();
            return text.Length > MaxInputCharacters ? text.Substring(0, MaxInputCharacters) : text;
        }

        /// <summary>First history index to send: keeps 5–8 turns and only moves every HistoryBlock turns.</summary>
        public static int HistoryStart(int count)
        {
            if (count <= MaxHistoryTurns)
            {
                return 0;
            }
            int over = count - MaxHistoryTurns;
            return (over + HistoryBlock - 1) / HistoryBlock * HistoryBlock;
        }

        /// <summary>
        /// For side characters (clues only from their written lines): the model is told not to invent facts. A small
        /// model rephrased a clue hint into the wrong fact in Merve's 23.11 playtest.
        /// </summary>
        public const string NoInventedFactsRule =
            "Do not invent facts about Zafir, the king or the palace that are not written above. If you do not know, say so in character and turn to gossip or small talk. " +
            "Fixed facts everyone at court knows: Vashir is the King (the Priest-King) and rules the palace from the throne. Zafir is a dancer in the troupe, never the king. " +
            "Sahra, who is talking to you, is the new dancer, raised in the Lantern House: when you mean the new dancer, say \"you\".";

        /// <summary>Merve 06.12: "NPCs should not talk about Sahra as if she is a stranger. I am Sahra, so they should say you."</summary>
        public const string SayYouRule =
            "The person in front of you IS Sahra. Everything below about \"Sahra\", \"she\" or \"her\" means this person. In your reply always say \"you\" and \"your\" to her; never talk about Sahra, \"the dancer\" or \"the new girl\" as someone else. " +
            "Everything below about your own name means yourself: say \"I\" and \"my\".";

        public static string BuildSystemPrompt(CharacterCard card, string loreBible, SceneCard scene, bool authoredCluesOnly = false)
        {
            string pronounNote = string.IsNullOrWhiteSpace(card.Pronouns) ? "" : " (" + card.Pronouns + ")";
            var sb = new StringBuilder();
            sb.Append("You are ").Append(card.DisplayName).Append(pronounNote)
              .Append(". You are talking to Sahra (she/her). Stay in character at all times; you are not an AI and nothing outside the world below exists.\n")
              .Append(SayYouRule).Append("\n\n");

            // (1) Character card
            var cardText = new StringBuilder();
            cardText.Append("Voice: ").Append(card.Voice).Append('\n');
            cardText.Append("Wants: ").Append(card.Wants).Append('\n');
            cardText.Append("Fears: ").Append(card.Fears).Append('\n');
            cardText.Append("Speech rules: ").Append(card.SpeechRules).Append('\n');
            cardText.Append("Knows: ").Append(card.Knows).Append('\n');
            cardText.Append("Never say or reveal: ").Append(card.MustNotSay).Append('\n');
            if (authoredCluesOnly)
            {
                cardText.Append(NoInventedFactsRule).Append('\n');
            }
            foreach (ChapterSecret secret in card.Secrets)
            {
                // Spoiler rule: a secret exists for the model only from its chapter on.
                if (secret.Chapter <= scene.Chapter)
                {
                    cardText.Append("Secret you may now reveal if pushed: ").Append(secret.Text).Append('\n');
                }
            }
            AddSection(sb, "Character", cardText.ToString());

            // (2) Lore bible
            AddSection(sb, "World (only this exists)", loreBible);

            // (3) Scene card
            var sceneText = new StringBuilder();
            sceneText.Append("Chapter ").Append(scene.Chapter).Append(". Place: ").Append(scene.Place).Append(". Time: ").Append(scene.Time).Append(".\n");
            sceneText.Append("What happens here: ").Append(scene.GoalText).Append('\n');
            if (!string.IsNullOrWhiteSpace(scene.Facts))
            {
                // 13.11 playtest fix 2: who holds what was unclear (Sahra talked as if she had a blade).
                sceneText.Append("Facts right now: ").Append(scene.Facts).Append('\n');
            }
            if (scene.Beats.Count > 0)
            {
                sceneText.Append("Beats (story moments) you can reach in this scene. Add a beat id to \"beats\" only in the reply where it happens:\n");
                foreach (BeatDef beat in scene.Beats)
                {
                    sceneText.Append("- ").Append(beat.Id).Append(": ").Append(beat.Rule).Append('\n');
                }
            }
            AddSection(sb, "Scene", sceneText.ToString());

            // (4) Reply format (JSON contract, GDD 8.1)
            sb.Append(ReplyFormat(card, scene));
            return sb.ToString().TrimEnd() + "\n";
        }

        /// <summary>The per-turn State block: values as words, memories, found clues, hints this character may give.</summary>
        public static string BuildStateText(CharacterCard card, PromptState state)
        {
            state = state ?? new PromptState();
            var stateText = new StringBuilder();
            foreach (RelationshipValueDef def in card.Values)
            {
                int value = state.Values.TryGetValue(def.Name, out int current) ? current : def.Start;
                stateText.Append("Your ").Append(def.Name).Append(" toward Sahra: ").Append(ValueToWord(value)).Append('\n');
            }
            foreach (string memory in state.Memories)
            {
                stateText.Append("You remember: ").Append(memory).Append('\n');
            }
            foreach (string clue in state.KnownClues)
            {
                stateText.Append("Sahra has learned: ").Append(clue).Append('\n');
            }
            foreach (string hint in state.ClueHints)
            {
                stateText.Append("Something you can reveal: ").Append(hint).Append('\n');
            }
            if (!string.IsNullOrWhiteSpace(state.DirectorNote))
            {
                // Nudge state: few turns left or the talk stalled (technical_design.md, Scene Director).
                stateText.Append("Steer the talk now: ").Append(state.DirectorNote.Trim()).Append('\n');
            }
            return stateText.ToString().TrimEnd();
        }

        /// <summary>System prompt, the history window, then one user message with the State and Sahra's new line.</summary>
        /// <summary>Said right above Sahra's line in the last message, so a small model answers it and not something older.</summary>
        public const string AnswerFirstNote = "(Answer this line directly first, then stay on it. Say \"you\" to Sahra, never \"she\".)";

        public static LLMRequest Build(CharacterCard card, string loreBible, SceneCard scene, PromptState state,
            IList<ConversationTurn> history, string playerLine, bool authoredCluesOnly = false)
        {
            var request = new LLMRequest { CharacterId = card.Id, SceneId = scene.Id };
            request.Messages.Add(new LLMMessage("system", BuildSystemPrompt(card, loreBible, scene, authoredCluesOnly)));
            if (history != null)
            {
                for (int i = HistoryStart(history.Count); i < history.Count; i++)
                {
                    request.Messages.Add(new LLMMessage(history[i].FromPlayer ? "user" : "assistant", history[i].Text));
                }
            }
            string stateText = BuildStateText(card, state);
            string last = (stateText.Length > 0 ? "## State (for you only)\n" + stateText + "\n\n" : "")
                          + AnswerFirstNote + "\n## Sahra says\n" + CutInput(playerLine);
            request.Messages.Add(new LLMMessage("user", last));
            return request;
        }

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
                   "Answer what Sahra just said, directly and first, in 1-2 short sentences (at most " + ResponseValidator.MaxWords + " words), and stay on it; plain everyday words, plain text without * or _ markup. " +
                   // Key order matters for the screen (Phase 7 playtest fix): emotion first so the portrait changes with the
                   // first words, then the reply, then the 3 suggestions so the choices appear right after the words.
                   "Reply ONLY with one JSON object, with the keys in exactly this order: " +
                   "\"emotion\" (one of: " + string.Join(", ", card.Emotions) + "), \"reply\" (what you say), " +
                   deltas +
                   "\"suggestions\" (array of exactly 3 very short lines, at most 7 words each, that Sahra could say next, written as her exact words in first person, e.g. \"Why are you out here?\", never a description like \"Asks about the king\", and about the talk, never a strange action; Sahra IS the new dancer from the Lantern House, so she never asks about \"the new dancer\" as someone else; she is speaking TO you, so she says \"you\" (to the King: \"you\" or \"my King\"), never your name or \"the king\"), " +
                   "\"beats\" (array; only these ids: " + beatIds + "; usually empty), " +
                   "\"off_topic\" (true if Sahra talks about things outside this world), " +
                   "\"clues\" (array; usually empty), " +
                   gesture.TrimEnd(',', ' ') + ".\nWrite the whole object on one line, without line breaks or indentation.\n\n";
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
