// AI-assisted: Claude Code, 17.11.2026, the only way game code reaches a language model (Phase 3). Reviewed by: pending.
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Ashes.Dialogue
{
    /// <summary>
    /// Game code reaches the LLM only through this interface (CLAUDE.md); every reply then passes ResponseValidator.
    /// </summary>
    public interface ILLMProvider
    {
        /// <summary>Short name for logs, e.g. "built-in", "offline".</summary>
        string Name { get; }

        /// <summary>True when a request can be sent now.</summary>
        bool IsReady { get; }

        /// <summary>
        /// Sends the request. onToken gets the text as it streams in (may be null).
        /// Never throws for network problems; returns a failed LLMResult instead.
        /// </summary>
        Task<LLMResult> SendAsync(LLMRequest request, Action<string> onToken, CancellationToken cancellationToken);
    }
}
