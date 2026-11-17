// AI-assisted: Claude Code, 17.11.2026, data check: duplicate ids, references to missing rows and empty required fields (Phase 4, menu Ashes > Data > Validate). Reviewed by: pending.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Ashes.Data
{
    public enum DataIssueSeverity
    {
        Warning,
        Error,
    }

    public sealed class DataIssue
    {
        public DataIssue(DataIssueSeverity severity, string table, string rowId, string message)
        {
            Severity = severity;
            Table = table;
            RowId = rowId;
            Message = message;
        }

        public DataIssueSeverity Severity { get; }
        public string Table { get; }
        public string RowId { get; }
        public string Message { get; }

        public override string ToString() => Severity + " " + Table + " [" + RowId + "]: " + Message;
    }

    /// <summary>
    /// Errors break the game (fix before committing). Warnings are rows that point at cards
    /// not written yet (e.g. Nura's clue before Nura's card exists).
    /// </summary>
    public static class DataValidator
    {
        public static List<DataIssue> Check(
            IReadOnlyList<CharacterCard> characters,
            IReadOnlyList<SceneCard> scenes,
            IReadOnlyList<ClueData> clues,
            IReadOnlyList<FallbackLine> fallbackLines,
            string loreBible)
        {
            characters = characters ?? new List<CharacterCard>();
            scenes = scenes ?? new List<SceneCard>();
            clues = clues ?? new List<ClueData>();
            fallbackLines = fallbackLines ?? new List<FallbackLine>();
            var issues = new List<DataIssue>();

            if (string.IsNullOrWhiteSpace(loreBible))
            {
                issues.Add(new DataIssue(DataIssueSeverity.Error, "LoreBible", "-", "lore bible text is empty"));
            }

            Duplicates(issues, "Characters", characters.Select(c => c.Id));
            Duplicates(issues, "Scenes", scenes.Select(s => s.Id));
            Duplicates(issues, "Clues", clues.Select(c => c.Id));
            Duplicates(issues, "FallbackLines", fallbackLines.Select(f => f.Id));

            foreach (CharacterCard card in characters)
            {
                Required(issues, "Characters", card.Id, ("Id", card.Id), ("DisplayName", card.DisplayName), ("Pronouns", card.Pronouns));
                if (card.UsesLLM)
                {
                    Required(issues, "Characters", card.Id, ("Voice", card.Voice), ("SpeechRules", card.SpeechRules), ("MustNotSay", card.MustNotSay));
                    if (card.Emotions.Count == 0)
                    {
                        Error(issues, "Characters", card.Id, "Emotions is empty");
                    }
                    else if (!card.Emotions.Contains(card.FallbackEmotion))
                    {
                        Error(issues, "Characters", card.Id, "FallbackEmotion '" + card.FallbackEmotion + "' is not in Emotions");
                    }
                }
                Duplicates(issues, "CharacterValues", card.Values.Select(v => card.Id + "." + v.Name));
                foreach (RelationshipValueDef value in card.Values)
                {
                    if (value.Start < 0 || value.Start > 100 || value.MaxIncrease < 0 || value.MaxDecrease < 0)
                    {
                        Error(issues, "CharacterValues", card.Id, value.Name + ": start must be 0-100 and limits 0 or more");
                    }
                }
                foreach (ChapterSecret secret in card.Secrets)
                {
                    if (secret.Chapter < 1 || secret.Chapter > 7 || string.IsNullOrWhiteSpace(secret.Text))
                    {
                        Error(issues, "CharacterSecrets", card.Id, "secret needs chapter 1-7 and text");
                    }
                }
                foreach (SpoilerKeyword spoiler in card.SpoilerKeywords)
                {
                    if (string.IsNullOrWhiteSpace(spoiler.Keyword) || spoiler.UnlockChapter < 0 || spoiler.UnlockChapter > 7)
                    {
                        Error(issues, "SpoilerKeywords", card.Id, "keyword needs text and UnlockChapter 0-7 (0 = never)");
                    }
                }
            }

            foreach (SceneCard scene in scenes)
            {
                Required(issues, "Scenes", scene.Id, ("Id", scene.Id), ("Place", scene.Place), ("GoalText", scene.GoalText), ("Opener", scene.Opener));
                if (scene.Characters.Count == 0)
                {
                    Error(issues, "Scenes", scene.Id, "Characters is empty");
                }
                foreach (string who in scene.Characters)
                {
                    if (FindCharacter(characters, who) == null)
                    {
                        Error(issues, "Scenes", scene.Id, "character '" + who + "' has no row in Characters");
                    }
                }
                if (scene.TurnLimit < 1)
                {
                    Error(issues, "Scenes", scene.Id, "TurnLimit must be 1 or more");
                }
                Duplicates(issues, "SceneBeats", scene.Beats.Select(b => scene.Id + "." + b.Id));
                foreach (BeatDef beat in scene.Beats)
                {
                    Required(issues, "SceneBeats", scene.Id + "." + beat.Id, ("Id", beat.Id), ("Rule", beat.Rule));
                }
            }

            foreach (ClueData clue in clues)
            {
                Required(issues, "Clues", clue.Id, ("Id", clue.Id), ("Holder", clue.Holder), ("JournalText", clue.JournalText), ("Topic", clue.Topic));
                if (clue.Source == ClueSource.Talk)
                {
                    if (FindCharacter(characters, clue.Holder) == null)
                    {
                        Warning(issues, "Clues", clue.Id, "holder '" + clue.Holder + "' has no character card yet");
                    }
                    if (string.IsNullOrWhiteSpace(clue.PromptHint))
                    {
                        Error(issues, "Clues", clue.Id, "talk clue needs a PromptHint");
                    }
                }
                if (!string.IsNullOrEmpty(clue.RequiresClue) && clue.RequiresClue != ClueData.AnyOtherClue
                    && !clues.Any(c => Same(c.Id, clue.RequiresClue)))
                {
                    Error(issues, "Clues", clue.Id, "RequiresClue '" + clue.RequiresClue + "' has no row in Clues");
                }
            }

            foreach (FallbackLine line in fallbackLines)
            {
                Required(issues, "FallbackLines", line.Id, ("Id", line.Id), ("Character", line.Character), ("Line", line.Line));
                CharacterCard card = FindCharacter(characters, line.Character);
                if (card == null)
                {
                    Warning(issues, "FallbackLines", line.Id, "character '" + line.Character + "' has no character card yet");
                }
                else if (card.Emotions.Count > 0 && !card.Emotions.Contains(line.Emotion))
                {
                    Error(issues, "FallbackLines", line.Id, "emotion '" + line.Emotion + "' is not one of " + card.Id + "'s emotions");
                }

                if (line.Scene != FallbackLine.Any)
                {
                    SceneCard scene = scenes.FirstOrDefault(s => Same(s.Id, line.Scene));
                    if (scene == null)
                    {
                        Error(issues, "FallbackLines", line.Id, "scene '" + line.Scene + "' has no row in Scenes");
                    }
                    else if (line.Beat != FallbackLine.Any && !scene.Beats.Any(b => Same(b.Id, line.Beat)))
                    {
                        Error(issues, "FallbackLines", line.Id, "beat '" + line.Beat + "' is not a beat of " + scene.Id);
                    }
                }
                if (!string.IsNullOrEmpty(line.Clue) && !clues.Any(c => Same(c.Id, line.Clue)))
                {
                    Error(issues, "FallbackLines", line.Id, "clue '" + line.Clue + "' has no row in Clues");
                }
            }

            return issues;
        }

        private static CharacterCard FindCharacter(IReadOnlyList<CharacterCard> characters, string id)
        {
            return characters.FirstOrDefault(c => Same(c.Id, id));
        }

        private static void Duplicates(List<DataIssue> issues, string table, IEnumerable<string> ids)
        {
            foreach (IGrouping<string, string> group in ids.Where(id => !string.IsNullOrEmpty(id)).GroupBy(id => id, StringComparer.OrdinalIgnoreCase))
            {
                if (group.Count() > 1)
                {
                    Error(issues, table, group.Key, "id used " + group.Count() + " times");
                }
            }
        }

        private static void Required(List<DataIssue> issues, string table, string rowId, params (string name, string value)[] fields)
        {
            foreach ((string name, string value) in fields)
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    Error(issues, table, string.IsNullOrEmpty(rowId) ? "(no id)" : rowId, name + " is empty");
                }
            }
        }

        private static void Error(List<DataIssue> issues, string table, string rowId, string message)
        {
            issues.Add(new DataIssue(DataIssueSeverity.Error, table, rowId, message));
        }

        private static void Warning(List<DataIssue> issues, string table, string rowId, string message)
        {
            issues.Add(new DataIssue(DataIssueSeverity.Warning, table, rowId, message));
        }

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
