// AI-assisted: Claude Code, 18.11.2026, walks a key-scene offline tree: 3 choices per node, answer, values, beats, next node (Phase 7). Reviewed by: pending.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Ashes.Data;

namespace Ashes.Dialogue
{
    /// <summary>What one picked tree reply does.</summary>
    public sealed class OfflineStep
    {
        public LLMResponse Response = new LLMResponse();
        public OfflineClosing Closing = OfflineClosing.None;
        public bool Ends;
    }

    /// <summary>
    /// Offline mode for key scenes (Master Lore, Offline Trees): the character spoke the opener, each node offers
    /// Sahra 3 replies, each reply gives the answer, value changes and beats and moves to the next node; the last
    /// node ends with the closing line. Plain C#: SceneDirector uses it while the model is offline.
    /// </summary>
    public sealed class OfflineTreeWalker
    {
        public const string EndNode = "end";
        private static readonly Regex ChangePattern = new Regex(@"^\s*([A-Za-z]+)\s*([+\-−]\s*\d+)\s*$");
        private readonly List<OfflineNode> _nodes;

        public OfflineTreeWalker(IEnumerable<OfflineNode> nodes)
        {
            _nodes = (nodes ?? Enumerable.Empty<OfflineNode>()).Where(n => n != null && n.Replies.Count > 0).ToList();
            Current = _nodes.FirstOrDefault();
        }

        public bool HasTree => _nodes.Count > 0;

        public OfflineNode Current { get; private set; }

        public bool IsFinished => Current == null;

        /// <summary>Sahra's choices at the current node (empty when finished).</summary>
        public IReadOnlyList<string> Choices => Current != null ? Current.Replies.Select(r => r.Text).ToList() : new List<string>();

        /// <summary>Index of a choice with this text, or -1.</summary>
        public int IndexOf(string text)
        {
            if (Current == null)
            {
                return -1;
            }
            string wanted = (text ?? "").Trim();
            return Current.Replies.FindIndex(r => string.Equals(r.Text.Trim(), wanted, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Picks choice index (0-based) and moves on; null when the index is wrong or the tree is finished.</summary>
        public OfflineStep Pick(int index)
        {
            if (Current == null || index < 0 || index >= Current.Replies.Count)
            {
                return null;
            }
            OfflineReply reply = Current.Replies[index];
            var step = new OfflineStep { Closing = reply.Closing };
            OfflineLLMProvider.SplitGesture(reply.Answer, out string text, out string gesture);
            step.Response.Reply = text;
            step.Response.Gesture = gesture;
            step.Response.Emotion = string.IsNullOrWhiteSpace(reply.Emotion) ? "neutral" : reply.Emotion.ToLowerInvariant();
            step.Response.Beats.AddRange(reply.Beats);
            step.Response.Clues.AddRange(reply.Clues);
            foreach (KeyValuePair<string, int> change in ParseChanges(reply.ValueChanges))
            {
                step.Response.Deltas[change.Key] = change.Value;
            }

            string next = (reply.NextNode ?? "").Trim();
            Current = next.Length == 0 || string.Equals(next, EndNode, StringComparison.OrdinalIgnoreCase)
                ? null
                : _nodes.FirstOrDefault(n => string.Equals(n.NodeId, next, StringComparison.OrdinalIgnoreCase));
            step.Ends = Current == null || reply.Closing != OfflineClosing.None;
            if (reply.Closing != OfflineClosing.None)
            {
                Current = null;
            }
            return step;
        }

        /// <summary>"trust+2|affection+3" (also "T +2", "A −2") → trust 2, affection 3. Unknown parts are skipped.</summary>
        public static Dictionary<string, int> ParseChanges(string text)
        {
            var changes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (string part in DataImport.SplitList((text ?? "").Replace(',', '|')))
            {
                Match match = ChangePattern.Match(part);
                if (!match.Success)
                {
                    continue;
                }
                string name = ExpandShortName(match.Groups[1].Value);
                string number = match.Groups[2].Value.Replace(" ", "").Replace('−', '-');
                if (int.TryParse(number, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int value))
                {
                    changes[name] = changes.TryGetValue(name, out int earlier) ? earlier + value : value;
                }
            }
            return changes;
        }

        /// <summary>T, A, F, S (Master Lore shorthand) → trust, affection, favor, suspicion.</summary>
        public static string ExpandShortName(string name)
        {
            switch ((name ?? "").Trim().ToLowerInvariant())
            {
                case "t": return NPCBrain.Trust;
                case "a": return NPCBrain.Affection;
                case "f": return NPCBrain.Favor;
                case "s": return NPCBrain.Suspicion;
                default: return (name ?? "").Trim().ToLowerInvariant();
            }
        }
    }
}
