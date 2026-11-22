// AI-assisted: Claude Code, 17.11.2026, builds the OpenAI-compatible request body (streamed, prompt cache, JSON mode, thinking off) (Phase 3). Reviewed by: pending.
using Newtonsoft.Json.Linq;

namespace Ashes.Dialogue
{
    /// <summary>Plain C#: turns an LLMRequest into the JSON that llama-server (or Ollama, or a cloud endpoint) expects.</summary>
    public static class ChatRequestBody
    {
        public static string Build(LLMRequest request, string model)
        {
            var messages = new JArray();
            foreach (LLMMessage message in request.Messages)
            {
                messages.Add(new JObject { ["role"] = message.Role, ["content"] = message.Content });
            }
            var root = new JObject
            {
                ["model"] = model,
                ["messages"] = messages,
                ["temperature"] = request.Temperature,
                ["max_tokens"] = request.MaxTokens,
                // Streamed: closing the connection on a timeout makes llama-server stop writing at once
                // (it serves one request at a time; lesson of 11.11.2026).
                ["stream"] = true,
                // Reuse the unchanged start of the prompt between turns (llama-server).
                ["cache_prompt"] = true,
                // Qwen3.5: no hidden "thinking" before the answer.
                ["chat_template_kwargs"] = new JObject { ["enable_thinking"] = false },
            };
            if (request.JsonMode)
            {
                root["response_format"] = new JObject { ["type"] = "json_object" };
            }
            return root.ToString(Newtonsoft.Json.Formatting.None);
        }
    }
}
