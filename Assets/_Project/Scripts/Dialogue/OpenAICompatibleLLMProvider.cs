// AI-assisted: Claude Code, 17.11.2026, streamed UnityWebRequest provider for OpenAI-compatible endpoints (built-in llama-server, Ollama, cloud) with a hard time limit (Phase 3; separate limit once words flow, Phase 6 fix 8). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, once the words and choices are there the hidden rest gets 5 s, then the talk goes on without it. Reviewed by: pending.
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Ashes.Dialogue
{
    /// <summary>
    /// POSTs to &lt;BaseUrl&gt;/chat/completions with stream = true and reads the answer as it arrives.
    /// On the hard limit (20 s in a build, 60 s in the editor) or cancellation it aborts the request,
    /// so llama-server stops writing. Runs on the main thread through async/await; never blocks it.
    /// </summary>
    public class OpenAICompatibleLLMProvider : ILLMProvider
    {
        private readonly Func<string> _baseUrl;
        private readonly Func<bool> _isReady;
        private readonly string _model;
        private readonly float _hardLimitSeconds;
        private readonly float _wordsLimitSeconds;

        /// <summary>The whole reply is on screen: choices, values and beats may take this much longer (Merve 14.12: "the talk keeps getting stuck"); what is missing then comes from the written choices.</summary>
        public const float TailSeconds = 7f;

        /// <param name="baseUrl">Read on every request, e.g. http://127.0.0.1:8731/v1 (the port can change on restart).</param>
        /// <param name="isReady">True when the endpoint can answer.</param>
        /// <param name="hardLimitSeconds">No words by then → abort (timeout).</param>
        /// <param name="wordsLimitSeconds">Once words flow (shown word by word), the reply may take this long after the first word (13.11 playtest fix 8); 0 = same as the hard limit.</param>
        public OpenAICompatibleLLMProvider(Func<string> baseUrl, Func<bool> isReady, string model, float hardLimitSeconds, float wordsLimitSeconds = 0f)
        {
            _wordsLimitSeconds = wordsLimitSeconds > 0f ? wordsLimitSeconds : hardLimitSeconds;
            _baseUrl = baseUrl;
            _isReady = isReady;
            _model = model;
            _hardLimitSeconds = hardLimitSeconds;
        }

        public string Name => "built-in";

        public bool IsReady => _isReady() && !string.IsNullOrEmpty(_baseUrl());

        public async Task<LLMResult> SendAsync(LLMRequest request, Action<string> onToken, CancellationToken cancellationToken)
        {
            if (!IsReady)
            {
                return LLMResult.Fail(LLMFailure.NotReady, "Model not ready");
            }

            float started = Time.realtimeSinceStartup;
            float firstToken = -1f;
            var parser = new ServerSentEventsParser();
            bool jsonDone = false;
            bool tail = false;
            TaskCompletionSource<bool> finishedEarly = null;
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
            var handler = new StreamHandler(parser, piece =>
            {
                if (firstToken < 0f)
                {
                    firstToken = Time.realtimeSinceStartup - started;
                    // Words are on screen now: give the rest of the reply its own time limit.
                    try
                    {
                        if (!timeout.IsCancellationRequested)
                        {
                            timeout.CancelAfter(TimeSpan.FromSeconds(_wordsLimitSeconds));
                        }
                    }
                    catch (ObjectDisposedException)
                    {
                        // A late piece after the request finished; nothing to extend.
                    }
                }
                onToken?.Invoke(piece);
                if (!tail && PartialReply.ReplyDone(parser.Text))
                {
                    tail = true;
                    try { if (!timeout.IsCancellationRequested) timeout.CancelAfter(TimeSpan.FromSeconds(TailSeconds)); }
                    catch (ObjectDisposedException) { }
                }
                // The JSON reply is complete: stop here instead of waiting for the model to stop writing.
                if (!jsonDone && PartialReply.IsCompleteObject(parser.Text))
                {
                    jsonDone = true;
                    finishedEarly?.TrySetResult(true);
                }
            });

            string body = ChatRequestBody.Build(request, _model);
            using (var web = new UnityWebRequest(_baseUrl().TrimEnd('/') + "/chat/completions", UnityWebRequest.kHttpVerbPOST))
            {
                web.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(body)) { contentType = "application/json" };
                web.downloadHandler = handler;
                web.SetRequestHeader("Content-Type", "application/json");
                web.SetRequestHeader("Accept", "text/event-stream");
                string key = ReadOptionalApiKey();
                if (!string.IsNullOrEmpty(key))
                {
                    web.SetRequestHeader("Authorization", "Bearer " + key);
                }

                timeout.CancelAfter(TimeSpan.FromSeconds(_hardLimitSeconds));
                // Continuations must not run inside the download handler's callback: ending the request there
                // (Abort + Dispose while UnityWebRequest is still calling us) crashed the editor (Merve 25.11).
                var finished = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                finishedEarly = finished;
                UnityWebRequestAsyncOperation operation = web.SendWebRequest();
                operation.completed += _ => finished.TrySetResult(true);
                using (timeout.Token.Register(() => finished.TrySetResult(false)))
                {
                    bool completed = await finished.Task;
                    float total = Time.realtimeSinceStartup - started;
                    if (jsonDone && !web.isDone)
                    {
                        web.Abort(); // the reply is whole; llama-server stops generating
                        return new LLMResult { Success = true, Text = parser.Text, FirstTokenSeconds = firstToken, TotalSeconds = total };
                    }
                    if (!completed)
                    {
                        web.Abort(); // closes the connection, so llama-server stops generating
                        bool userCancelled = cancellationToken.IsCancellationRequested;
                        LLMResult cut = LLMResult.Fail(userCancelled ? LLMFailure.Cancelled : LLMFailure.Timeout,
                            userCancelled ? "Cancelled" : (firstToken < 0f ? "No words within " + _hardLimitSeconds + " s" : "Reply not finished " + _wordsLimitSeconds + " s after the first words"));
                        cut.Text = parser.Text;
                        cut.FirstTokenSeconds = firstToken;
                        cut.TotalSeconds = total;
                        return cut;
                    }
                    if (web.result != UnityWebRequest.Result.Success)
                    {
                        LLMResult failed = LLMResult.Fail(LLMFailure.Http, web.error + " " + parser.ServerError);
                        failed.Text = parser.Text; // words already on screen are kept
                        failed.TotalSeconds = total;
                        return failed;
                    }

                    string text = parser.Text;
                    if (string.IsNullOrEmpty(text) && !parser.Done)
                    {
                        // An endpoint that ignored "stream" answers with one plain JSON body.
                        text = handler.RawText;
                    }
                    if (string.IsNullOrWhiteSpace(text))
                    {
                        LLMResult empty = LLMResult.Fail(LLMFailure.Empty, "Empty reply " + parser.ServerError);
                        empty.TotalSeconds = total;
                        return empty;
                    }
                    return new LLMResult
                    {
                        Success = true,
                        Text = text,
                        FirstTokenSeconds = firstToken,
                        TotalSeconds = total,
                    };
                }
            }
            }
        }

        /// <summary>Only for an optional external endpoint; never stored in the project (CLAUDE.md).</summary>
        private static string ReadOptionalApiKey()
        {
            string key = Environment.GetEnvironmentVariable("ASHES_LLM_API_KEY");
            if (!string.IsNullOrWhiteSpace(key))
            {
                return key.Trim();
            }
            string file = Path.Combine(Directory.GetCurrentDirectory(), "Secrets", "llm_key.txt");
            return File.Exists(file) ? File.ReadAllText(file).Trim() : "";
        }

        /// <summary>Receives the body piece by piece on the main thread.</summary>
        private sealed class StreamHandler : DownloadHandlerScript
        {
            private readonly ServerSentEventsParser _parser;
            private readonly Action<string> _onPiece;
            private readonly System.Text.StringBuilder _raw = new System.Text.StringBuilder();

            public StreamHandler(ServerSentEventsParser parser, Action<string> onPiece) : base(new byte[4096])
            {
                _parser = parser;
                _onPiece = onPiece;
            }

            public string RawText => _raw.ToString();

            protected override bool ReceiveData(byte[] data, int dataLength)
            {
                if (data == null || dataLength <= 0)
                {
                    return true;
                }
                string chunk = System.Text.Encoding.UTF8.GetString(data, 0, dataLength);
                _raw.Append(chunk);
                foreach (string piece in _parser.Feed(chunk))
                {
                    _onPiece(piece);
                }
                return true;
            }
        }
    }
}
