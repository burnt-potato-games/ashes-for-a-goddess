// AI-assisted: Claude Code, 17.11.2026, one validated reply per turn: ask, validate, 1 silent retry on broken JSON, regenerate once on a spoiler, else a fallback line (Phase 4). Reviewed by: pending.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Ashes.Dialogue
{
    /// <summary>A reply the game can show, with how it was made.</summary>
    public sealed class TurnReply
    {
        public LLMResponse Response = new LLMResponse();

        /// <summary>True when the shown line is a fallback line (offline, or the model failed / was rejected).</summary>
        public bool FromFallback;

        /// <summary>True when the model was online but failed or was rejected: the turn is not counted.</summary>
        public bool TurnNotCounted;

        public int Attempts;
        public float FirstTokenSeconds = -1f;
        public float TotalSeconds;
        public List<string> Notes = new List<string>();
    }

    public static class ReplyPipeline
    {
        /// <summary>
        /// Every reply passes ResponseValidator (CLAUDE.md rule). Broken JSON: 1 silent retry.
        /// Spoiler or unsafe words: regenerate once. Still wrong: the fallback line.
        /// </summary>
        public static async Task<TurnReply> GetReplyAsync(LLMClient client, LLMRequest request, ValidationContext context,
            Action<string> onToken, CancellationToken cancellationToken)
        {
            var turn = new TurnReply();
            bool retried = false;
            bool regenerated = false;

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                turn.Attempts++;
                LLMResult result = await client.RequestReplyAsync(request, onToken, cancellationToken);
                turn.TotalSeconds += result.TotalSeconds;
                if (turn.FirstTokenSeconds < 0f)
                {
                    turn.FirstTokenSeconds = result.FirstTokenSeconds;
                }
                if (!result.Success)
                {
                    turn.Notes.Add("request failed: " + result.Failure + " " + result.Error);
                    break;
                }

                ValidationResult checkedReply = ResponseValidator.Validate(result.Text, context);
                turn.Notes.AddRange(checkedReply.Notes);
                if (!checkedReply.IsOk && !result.FromOffline)
                {
                    // Merve 06.12 "the answers come along fully": the words are already on screen, so keep them
                    // (the good sentences) instead of starting again or going evasive.
                    string kept = PartialReply.KeepGood(result.Text, text => ResponseValidator.Validate(text, context).IsOk);
                    if (kept != null)
                    {
                        turn.Notes.Add("kept the good part of the reply");
                        checkedReply = ResponseValidator.Validate(kept, context);
                    }
                }
                if (!checkedReply.IsOk)
                    UnityEngine.Debug.Log("[Ashes AI] Reply rejected (" + checkedReply.Outcome + "): " + string.Join("; ", checkedReply.Notes));
                if (checkedReply.IsOk)
                {
                    turn.Response = checkedReply.Response;
                    turn.FromFallback = result.FromOffline;
                    // The model was online but failed and an evasive line answered: the turn is not counted.
                    turn.TurnNotCounted = result.FromOffline && result.Failure != LLMFailure.None;
                    return turn;
                }
                if (result.FromOffline)
                {
                    break;
                }
                if (checkedReply.Outcome == ValidationOutcome.RetryBrokenJson && !retried)
                {
                    retried = true;
                    continue;
                }
                if (checkedReply.Outcome == ValidationOutcome.Regenerate && !regenerated)
                {
                    regenerated = true;
                    continue;
                }
                break;
            }

            return await FallbackAsync(client, request, context, turn, cancellationToken);
        }

        private static async Task<TurnReply> FallbackAsync(LLMClient client, LLMRequest request, ValidationContext context,
            TurnReply turn, CancellationToken cancellationToken)
        {
            bool online = client.WillUseModel;
            LLMResult fallback = await client.RequestFallbackAsync(request, cancellationToken);
            ValidationResult checkedFallback = ResponseValidator.Validate(fallback.Text, context);
            turn.Notes.Add("fallback line used");
            turn.FromFallback = true;
            turn.TurnNotCounted = online;
            if (checkedFallback.IsOk)
            {
                turn.Response = checkedFallback.Response;
            }
            else
            {
                turn.Notes.AddRange(checkedFallback.Notes);
                turn.Response = new LLMResponse { Reply = "...", Emotion = context.FallbackEmotion };
            }
            return turn;
        }
    }
}
