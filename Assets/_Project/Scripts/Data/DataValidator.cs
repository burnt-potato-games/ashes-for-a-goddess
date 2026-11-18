// AI-assisted: Claude Code, 17.11.2026, data check: duplicate ids, references to missing rows and empty required fields (Phase 4, menu Ashes > Data > Validate; beat turns, nudge notes and offline tree paths Phase 7, 18.11.2026). Reviewed by: pending.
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
            string loreBible,
            IReadOnlyList<OfflineNode> offlineTrees = null)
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
                    if (beat.FromTurn > scene.TurnLimit || beat.ForceAtTurn > scene.TurnLimit)
                    {
                        Error(issues, "SceneBeats", scene.Id + "." + beat.Id, "FromTurn / ForceAtTurn is past the turn limit " + scene.TurnLimit);
                    }
                }
                if (scene.Beats.Any(b => b.Required) && string.IsNullOrWhiteSpace(scene.NudgeNote))
                {
                    Warning(issues, "Scenes", scene.Id, "no NudgeNote (the Nudge state only names the next beat)");
                }
            }

            CheckOfflineTrees(issues, offlineTrees ?? new List<OfflineNode>(), scenes, characters);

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

        /// <summary>Node links, beats, emotions, value names, and that every path of a key-scene tree reaches its required beats.</summary>
        private static void CheckOfflineTrees(List<DataIssue> issues, IReadOnlyList<OfflineNode> nodes, IReadOnlyList<SceneCard> scenes,
            IReadOnlyList<CharacterCard> characters)
        {
            foreach (IGrouping<string, OfflineNode> tree in nodes.GroupBy(n => n.Scene, StringComparer.OrdinalIgnoreCase))
            {
                SceneCard scene = scenes.FirstOrDefault(s => Same(s.Id, tree.Key));
                if (scene == null)
                {
                    Error(issues, "OfflineTrees", tree.Key, "scene has no row in Scenes");
                    continue;
                }
                CharacterCard card = scene.Characters.Count > 0 ? FindCharacter(characters, scene.Characters[0]) : null;
                List<OfflineNode> list = tree.ToList();
                foreach (OfflineNode node in list)
                {
                    string where = scene.Id + " node " + node.NodeId;
                    if (node.Replies.Count != 3)
                    {
                        Warning(issues, "OfflineTrees", where, node.Replies.Count + " replies (3 expected)");
                    }
                    foreach (OfflineReply reply in node.Replies)
                    {
                        Required(issues, "OfflineTrees", where, ("Sahra", reply.Text));
                        if (string.IsNullOrWhiteSpace(reply.Answer) && reply.Closing == OfflineClosing.None)
                        {
                            Error(issues, "OfflineTrees", where, "reply '" + reply.Text + "' has no Answer and no Closing");
                        }
                        string next = (reply.NextNode ?? "").Trim();
                        if (next.Length > 0 && !Same(next, "end") && !list.Any(n => Same(n.NodeId, next)))
                        {
                            Error(issues, "OfflineTrees", where, "Next '" + next + "' is not a node of this tree");
                        }
                        foreach (string beat in reply.Beats.Where(b => !scene.Beats.Any(d => Same(d.Id, b))))
                        {
                            Error(issues, "OfflineTrees", where, "beat '" + beat + "' is not a beat of " + scene.Id);
                        }
                        if (card != null && card.Emotions.Count > 0 && !card.Emotions.Contains(reply.Emotion))
                        {
                            Error(issues, "OfflineTrees", where, "emotion '" + reply.Emotion + "' is not one of " + card.Id + "'s emotions");
                        }
                        foreach (string name in ChangeNames(reply.ValueChanges))
                        {
                            if (card != null && !card.Values.Any(v => Same(v.Name, name)))
                            {
                                Error(issues, "OfflineTrees", where, "value '" + name + "' is not one of " + card.Id + "'s values");
                            }
                        }
                    }
                }
                foreach (string missing in PathsMissingBeats(list, scene))
                {
                    Error(issues, "OfflineTrees", scene.Id, "a path ends without required beats: " + missing);
                }
            }
        }

        /// <summary>Walks every path from the first node; returns a description of each path that misses a required beat.</summary>
        public static List<string> PathsMissingBeats(IReadOnlyList<OfflineNode> nodes, SceneCard scene)
        {
            var problems = new List<string>();
            List<string> required = scene.Beats.Where(b => b.Required).Select(b => b.Id).ToList();
            if (nodes.Count == 0 || required.Count == 0)
            {
                return problems;
            }
            void Walk(OfflineNode node, HashSet<string> beats, List<string> path, int depth)
            {
                for (int i = 0; i < node.Replies.Count; i++)
                {
                    OfflineReply reply = node.Replies[i];
                    var nextBeats = new HashSet<string>(beats, StringComparer.OrdinalIgnoreCase);
                    nextBeats.UnionWith(reply.Beats);
                    var nextPath = new List<string>(path) { node.NodeId + "." + (i + 1) };
                    string next = (reply.NextNode ?? "").Trim();
                    OfflineNode nextNode = reply.Closing != OfflineClosing.None || next.Length == 0 || Same(next, "end")
                        ? null
                        : nodes.FirstOrDefault(n => Same(n.NodeId, next));
                    if (nextNode == null || depth > 50)
                    {
                        List<string> missing = required.Where(b => !nextBeats.Contains(b)).ToList();
                        if (missing.Count > 0)
                        {
                            problems.Add(string.Join(" > ", nextPath) + " misses " + string.Join(", ", missing));
                        }
                        continue;
                    }
                    Walk(nextNode, nextBeats, nextPath, depth + 1);
                }
            }
            Walk(nodes[0], new HashSet<string>(StringComparer.OrdinalIgnoreCase), new List<string>(), 0);
            return problems;
        }

        private static IEnumerable<string> ChangeNames(string changes)
        {
            foreach (string part in (changes ?? "").Replace(',', '|').Split('|'))
            {
                string name = new string(part.Trim().TakeWhile(char.IsLetter).ToArray());
                if (name.Length > 0)
                {
                    switch (name.ToLowerInvariant())
                    {
                        case "t": yield return "trust"; break;
                        case "a": yield return "affection"; break;
                        case "f": yield return "favor"; break;
                        case "s": yield return "suspicion"; break;
                        default: yield return name.ToLowerInvariant(); break;
                    }
                }
            }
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
