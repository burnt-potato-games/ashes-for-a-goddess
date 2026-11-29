// AI-assisted: Claude Code, 17.11.2026, always answers: model reply, or the offline answer when the model is off, too slow or broken (Phase 3; evasive line on online failure Phase 4; warm-up Phase 5). Reviewed by: pending.
using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Ashes.Dialogue
{
    /// <summary>AI mode chosen in Settings.</summary>
    public enum AIMode
    {
        Online,
        Offline,
    }

    /// <summary>
    /// The one entry point for replies (GDD Figure 6, "RequestReply always answers").
    /// Online: tries the model; after the soft limit (6 s) without words it raises Hesitating
    /// ("Zafir hesitates...") and keeps waiting until the hard limit. Any failure → offline answer.
    /// </summary>
    public class LLMClient
    {
        private readonly ILLMProvider _online;
        private readonly ILLMProvider _offline;
        private readonly float _softLimitSeconds;

        public LLMClient(ILLMProvider online, ILLMProvider offline, float softLimitSeconds)
        {
            _online = online;
            _offline = offline;
            _softLimitSeconds = softLimitSeconds;
        }

        public AIMode Mode { get; set; } = AIMode.Online;

        /// <summary>True when the next request will try the model.</summary>
        public bool WillUseModel => Mode == AIMode.Online && _online != null && _online.IsReady;

        /// <summary>No words after the soft limit: show "&lt;name&gt; hesitates...".</summary>
        public event Action Hesitating;

        public async Task<LLMResult> RequestReplyAsync(LLMRequest request, Action<string> onToken, CancellationToken cancellationToken)
        {
            if (!WillUseModel)
            {
                return await _offline.SendAsync(request, onToken, cancellationToken);
            }

            bool gotWords = false;
            using (var soft = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                Task<LLMResult> call = _online.SendAsync(request, piece =>
                {
                    gotWords = true;
                    onToken?.Invoke(piece);
                }, cancellationToken);

                Task softTimer = Task.Delay(TimeSpan.FromSeconds(_softLimitSeconds), soft.Token);
                Task first = await Task.WhenAny(call, softTimer);
                if (first == softTimer && !softTimer.IsCanceled && !gotWords)
                {
                    Hesitating?.Invoke();
                }
                soft.Cancel();

                LLMResult result = await call;
                if (result.Success)
                {
                    return result;
                }
                if (result.Failure == LLMFailure.Cancelled)
                {
                    return result;
                }
                // Merve 25.11: the words were already on screen; keep them (cut at the last full sentence) instead of an evasive line.
                if (result.Failure == LLMFailure.Timeout && gotWords)
                {
                    string kept = PartialReply.Salvage(result.Text);
                    if (kept != null)
                    {
                        Debug.Log("[Ashes AI] Reply cut by the time limit (" + result.Error + "); kept the part already shown.");
                        return new LLMResult { Success = true, Text = kept, FirstTokenSeconds = result.FirstTokenSeconds, TotalSeconds = result.TotalSeconds };
                    }
                }
                Debug.LogWarning("[Ashes AI] Model failed (" + result.Failure + ": " + result.Error + "); evasive line used.");
                LLMResult fallback = await RequestFallbackAsync(request, cancellationToken);
                fallback.Failure = result.Failure;
                fallback.Error = result.Error;
                return fallback;
            }
        }

        /// <summary>
        /// Sends the scene's prompt once with a 1-token answer so llama-server caches the static part
        /// before Sahra's first line (Phase 5 "prompt warm-up"). Does nothing offline; errors are ignored.
        /// </summary>
        public async Task WarmUpAsync(LLMRequest request)
        {
            if (!WillUseModel || request == null)
            {
                return;
            }
            request.MaxTokens = 1;
            request.JsonMode = false;
            try
            {
                await _online.SendAsync(request, null, CancellationToken.None);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Ashes AI] Warm-up failed: " + exception.Message);
            }
        }

        /// <summary>
        /// The offline answer: one evasive line when the model is online but failed (the turn is not counted),
        /// a content line when the game is offline.
        /// </summary>
        public Task<LLMResult> RequestFallbackAsync(LLMRequest request, CancellationToken cancellationToken)
        {
            request.WantsEvasiveLine = WillUseModel;
            return _offline.SendAsync(request, null, cancellationToken);
        }
    }
}
