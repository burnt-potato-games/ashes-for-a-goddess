// AI-assisted: Claude Code, 17.11.2026, request and result types for every LLM call (Phase 3; ported from the Unreal version of 10.–12.11.2026). Reviewed by: pending.
using System.Collections.Generic;

namespace Ashes.Dialogue
{
    /// <summary>One chat message: role is "system", "user" or "assistant".</summary>
    public sealed class LLMMessage
    {
        public LLMMessage(string role, string content)
        {
            Role = role;
            Content = content;
        }

        public string Role { get; }
        public string Content { get; }
    }

    /// <summary>What the game asks the model. Built by the PromptBuilder (Phase 4).</summary>
    public sealed class LLMRequest
    {
        public List<LLMMessage> Messages { get; } = new List<LLMMessage>();
        public float Temperature { get; set; } = 0.6f; // 0.7 → 0.6 after the 13.11 playtest (fewer piled-up images)
        public int MaxTokens { get; set; } = 300;

        /// <summary>Ask for a JSON object reply (response_format json_object).</summary>
        public bool JsonMode { get; set; } = true;

        /// <summary>Character the request is for; the offline provider uses it to pick a line.</summary>
        public string CharacterId { get; set; } = "";

        /// <summary>Scene the request is for; the offline provider uses it to pick a line.</summary>
        public string SceneId { get; set; } = "";

        /// <summary>Beat the scene is pushing toward; the offline provider prefers lines for it.</summary>
        public string PushedBeat { get; set; } = "";

        /// <summary>The character's emotion last turn; the offline provider prefers lines with it.</summary>
        public string CurrentEmotion { get; set; } = "";

        /// <summary>Set when the model was online but failed: the offline provider gives one evasive (Hesitate) line.</summary>
        public bool WantsEvasiveLine { get; set; }
    }

    /// <summary>Why a request did not give a model reply.</summary>
    public enum LLMFailure
    {
        None,
        NotReady,
        Timeout,
        Http,
        Empty,
        Cancelled,
    }

    /// <summary>What came back. Text is the raw model text (JSON); ResponseValidator checks it in Phase 4.</summary>
    public sealed class LLMResult
    {
        public bool Success { get; set; }
        public string Text { get; set; } = "";
        public LLMFailure Failure { get; set; }
        public string Error { get; set; } = "";

        /// <summary>True when the offline provider answered.</summary>
        public bool FromOffline { get; set; }

        /// <summary>Seconds until the first words arrived (GDD 13.5 early warning number); -1 if none.</summary>
        public float FirstTokenSeconds { get; set; } = -1f;

        public float TotalSeconds { get; set; }

        public static LLMResult Fail(LLMFailure failure, string error)
        {
            return new LLMResult { Success = false, Failure = failure, Error = error };
        }
    }
}
