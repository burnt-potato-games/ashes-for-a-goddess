// AI-assisted: Claude Code, 17.11.2026, offline answers in the same JSON shape as the model (Phase 3 canned line; trees and fallback tables come in Phases 4–7). Reviewed by: pending.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace Ashes.Dialogue
{
    /// <summary>
    /// Always ready, needs no model and no internet. Phase 3 returns a short canned line per character;
    /// Phase 5 swaps in SO_FallbackLines with the pick order, Phase 7 the offline trees.
    /// </summary>
    public class OfflineLLMProvider : ILLMProvider
    {
        private static readonly Dictionary<string, string[]> Lines = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            // Placeholders until the Master Lore fallback lines are imported (Phase 4).
            ["Zafir"] = new[]
            {
                "[tilts his head] Ask me something easier, Little Ember.",
                "Not tonight. The walls in this palace listen.",
                "[smiles without warmth] You'll have to earn that answer.",
            },
        };

        private const string AnyCharacterLine = "[looks away] Another time.";
        private int _next;

        public string Name => "offline";

        public bool IsReady => true;

        public Task<LLMResult> SendAsync(LLMRequest request, Action<string> onToken, CancellationToken cancellationToken)
        {
            string line = PickLine(request.CharacterId);
            string json = BuildJson(line, "neutral");
            onToken?.Invoke(json);
            return Task.FromResult(new LLMResult { Success = true, Text = json, FromOffline = true, FirstTokenSeconds = 0f });
        }

        /// <summary>Same fields the model writes (technical_design.md 2.2 LLMResponse).</summary>
        public static string BuildJson(string reply, string emotion)
        {
            var json = new JObject
            {
                ["reply"] = reply,
                ["emotion"] = emotion,
                ["gesture"] = "",
                ["beats"] = new JArray(),
                ["suggestions"] = new JArray(),
                ["off_topic"] = false,
                ["clues"] = new JArray(),
            };
            return json.ToString(Newtonsoft.Json.Formatting.None);
        }

        private string PickLine(string characterId)
        {
            if (characterId != null && Lines.TryGetValue(characterId, out string[] lines) && lines.Length > 0)
            {
                string line = lines[_next % lines.Length];
                _next++; // never the same line twice in a row
                return line;
            }
            return AnyCharacterLine;
        }
    }
}
