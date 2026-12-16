// AI-assisted: Claude Code, 17.11.2026, wires the built-in model (or an optional external endpoint) and the offline provider into one LLMClient (Phase 3; fallback lines Phase 4). Reviewed by: pending.
// AI-assisted: Claude Code, 16.12.2026, the words limit comes from AISettings.WordsLimitFor (never shorter than the hard limit). Reviewed by Merve Özal.
using System.Collections.Generic;
using Ashes.Data;
using UnityEngine;

namespace Ashes.Dialogue
{
    /// <summary>Builds the LLMClient the game uses.</summary>
    public static class LLMClientFactory
    {
        public static LLMClient Create(LocalModelService service, IReadOnlyList<FallbackLine> fallbackLines = null)
        {
            AISettings settings = service != null ? service.Settings : null;
            var offline = new OfflineLLMProvider(fallbackLines);
            if (settings == null)
            {
                return new LLMClient(null, offline, 6f) { Mode = AIMode.Offline };
            }

            float hardLimit = settings.HardLimitFor(Application.isEditor);
            ILLMProvider online;
            if (!string.IsNullOrWhiteSpace(settings.ExternalBaseUrl))
            {
                string url = settings.ExternalBaseUrl.Trim();
                online = new OpenAICompatibleLLMProvider(() => url, () => true, settings.ExternalModel, hardLimit, settings.WordsLimitFor(Application.isEditor));
            }
            else
            {
                online = new OpenAICompatibleLLMProvider(
                    () => service.BaseUrl,
                    () => service.State == LocalModelState.Ready,
                    settings.ModelAlias,
                    hardLimit,
                    settings.WordsLimitFor(Application.isEditor));
            }
            return new LLMClient(online, offline, settings.SoftLimitSeconds);
        }
    }
}
