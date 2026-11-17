// AI-assisted: Claude Code, 17.11.2026, wires the built-in model (or an optional external endpoint) and the offline provider into one LLMClient (Phase 3). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Dialogue
{
    /// <summary>Builds the LLMClient the game uses.</summary>
    public static class LLMClientFactory
    {
        public static LLMClient Create(LocalModelService service)
        {
            AISettings settings = service != null ? service.Settings : null;
            var offline = new OfflineLLMProvider();
            if (settings == null)
            {
                return new LLMClient(null, offline, 6f) { Mode = AIMode.Offline };
            }

            float hardLimit = settings.HardLimitFor(Application.isEditor);
            ILLMProvider online;
            if (!string.IsNullOrWhiteSpace(settings.ExternalBaseUrl))
            {
                string url = settings.ExternalBaseUrl.Trim();
                online = new OpenAICompatibleLLMProvider(() => url, () => true, settings.ExternalModel, hardLimit);
            }
            else
            {
                online = new OpenAICompatibleLLMProvider(
                    () => service.BaseUrl,
                    () => service.State == LocalModelState.Ready,
                    settings.ModelAlias,
                    hardLimit);
            }
            return new LLMClient(online, offline, settings.SoftLimitSeconds);
        }
    }
}
