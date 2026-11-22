// AI-assisted: Claude Code, 17.11.2026, offline answers in the same JSON shape as the model, from SO_FallbackLines (Phase 3; fallback table and pick order Phase 4; trees come in Phase 7). Reviewed by: pending.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Ashes.Data;
using Newtonsoft.Json.Linq;

namespace Ashes.Dialogue
{
    /// <summary>
    /// Always ready, needs no model and no internet. Content lines answer offline;
    /// when the model was online but failed (WantsEvasiveLine) it gives one evasive Hesitate line.
    /// </summary>
    public class OfflineLLMProvider : ILLMProvider
    {
        private const string AnyCharacterLine = "[looks away] Another time.";
        private readonly FallbackPicker _picker;

        public OfflineLLMProvider(IReadOnlyList<FallbackLine> lines = null, int? seed = null)
        {
            _picker = new FallbackPicker(lines, seed);
        }

        public string Name => "offline";

        public bool IsReady => true;

        public Task<LLMResult> SendAsync(LLMRequest request, Action<string> onToken, CancellationToken cancellationToken)
        {
            FallbackLine line = PickLine(request);
            string json = line != null
                ? BuildJson(line.Line, line.Emotion)
                : BuildJson(AnyCharacterLine, string.IsNullOrEmpty(request.CurrentEmotion) ? "neutral" : request.CurrentEmotion);
            onToken?.Invoke(json);
            return Task.FromResult(new LLMResult { Success = true, Text = json, FromOffline = true, FirstTokenSeconds = 0f });
        }

        private FallbackLine PickLine(LLMRequest request)
        {
            FallbackType first = request.WantsEvasiveLine ? FallbackType.Hesitate : FallbackType.Content;
            FallbackType second = request.WantsEvasiveLine ? FallbackType.Content : FallbackType.Hesitate;
            return _picker.Pick(request.CharacterId, first, request.SceneId, request.PushedBeat, request.CurrentEmotion)
                   ?? _picker.Pick(request.CharacterId, second, request.SceneId, request.PushedBeat, request.CurrentEmotion);
        }

        /// <summary>Same fields the model writes (technical_design.md 2.2 LLMResponse). A leading [gesture] goes into "gesture".</summary>
        public static string BuildJson(string line, string emotion)
        {
            SplitGesture(line, out string reply, out string gesture);
            var json = new JObject
            {
                ["reply"] = reply,
                ["emotion"] = emotion,
                ["gesture"] = gesture,
                ["beats"] = new JArray(),
                ["suggestions"] = new JArray(),
                ["off_topic"] = false,
                ["clues"] = new JArray(),
            };
            return json.ToString(Newtonsoft.Json.Formatting.None);
        }

        /// <summary>"[He smiles.] Not tonight." → gesture "He smiles.", reply "Not tonight." A line that is only a gesture stays the reply.</summary>
        public static void SplitGesture(string line, out string reply, out string gesture)
        {
            line = (line ?? "").Trim();
            gesture = "";
            reply = line;
            int close = line.IndexOf(']');
            if (line.StartsWith("[") && close > 0)
            {
                string rest = line.Substring(close + 1).Trim();
                if (rest.Length > 0)
                {
                    gesture = line.Substring(1, close - 1).Trim();
                    reply = rest;
                }
            }
        }
    }
}
