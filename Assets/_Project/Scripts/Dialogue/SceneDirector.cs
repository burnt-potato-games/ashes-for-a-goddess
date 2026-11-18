// AI-assisted: Claude Code, 17.11.2026, minimal Scene Director: opener, turns, validated replies, beats, values, closing line (Phase 5; stock suggestions, warm-up when ready, offline flag: Phase 6 fixes 4, 6, 7; full state machine in Phase 7). Reviewed by: pending.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ashes.Data;

namespace Ashes.Dialogue
{
    /// <summary>
    /// One conversation scene as plain C# (Edit Mode testable). ConversationController hosts it and
    /// ConversationView shows it. Flow: Start → opener; Submit(line) → reply (streamed) → beats, values,
    /// turns; at the turn limit or Leave → closing line → Ended.
    /// </summary>
    public sealed class SceneDirector
    {
        private readonly LLMClient _client;
        private readonly CharacterCard _card;
        private readonly SceneCard _scene;
        private readonly string _lore;
        private readonly IReadOnlyList<ClueData> _clues;
        private readonly List<ConversationTurn> _history = new List<ConversationTurn>();
        private readonly HashSet<string> _foundClues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly StreamingReplyReader _stream = new StreamingReplyReader();
        private CancellationTokenSource _cancel;

        public SceneDirector(LLMClient client, CharacterCard card, SceneCard scene, string loreBible, IReadOnlyList<ClueData> clues)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _card = card ?? throw new ArgumentNullException(nameof(card));
            _scene = scene ?? throw new ArgumentNullException(nameof(scene));
            _lore = loreBible ?? "";
            _clues = clues ?? new List<ClueData>();
            foreach (RelationshipValueDef def in card.Values)
            {
                Values[def.Name] = def.Start;
            }
        }

        public CharacterCard Card => _card;
        public SceneCard Scene => _scene;
        public int TurnLimit => Math.Max(1, _scene.TurnLimit);
        public int TurnsUsed { get; private set; }
        public int TurnsLeft => Math.Max(0, TurnLimit - TurnsUsed);
        public bool IsThinking { get; private set; }
        public bool IsEnded { get; private set; }
        public string Emotion { get; private set; } = "";
        public IReadOnlyList<string> Suggestions { get; private set; } = new List<string>();
        public Dictionary<string, int> Values { get; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> BeatsMet { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public IReadOnlyCollection<string> FoundClues => _foundClues;
        public IReadOnlyList<ConversationTurn> History => _history;

        /// <summary>A line to show: speaker is the display name or "Sahra".</summary>
        public event Action<string, string> LinePosted;

        /// <summary>The reply so far while the model writes it (word by word).</summary>
        public event Action<string> ReplyStreaming;

        /// <summary>The checked reply of a turn.</summary>
        public event Action<TurnReply> ReplyReady;

        public event Action<bool> ThinkingChanged;

        /// <summary>No words after the soft limit: "&lt;name&gt; hesitates...".</summary>
        public event Action Hesitating;

        public event Action<int> TurnsChanged;

        /// <summary>The 3 reply choices changed (after the opener and after every reply).</summary>
        public event Action<IReadOnlyList<string>> SuggestionsChanged;

        /// <summary>True while replies come from the model; false = offline lines, so the screen shows choices only (fix 7).</summary>
        public bool ModelOnline => _client.WillUseModel;

        /// <summary>The scene ended; the argument is true when every required beat was met.</summary>
        public event Action<bool> SceneEnded;

        /// <summary>Posts the opener and warms up the model with the static prompt.</summary>
        public void Start()
        {
            Emotion = _card.FallbackEmotion;
            _history.Add(new ConversationTurn(false, _scene.Opener));
            LinePosted?.Invoke(_card.DisplayName, _scene.Opener);
            TurnsChanged?.Invoke(TurnsLeft);
            SetSuggestions(new List<string>());
            WarmUp();
        }

        /// <summary>
        /// Sends the fixed part of the prompt once so the model caches it. Called at Start and again when the model
        /// becomes ready mid-scene (13.11 playtest fix 6: E pressed while the model loaded gave a 41 s first reply).
        /// </summary>
        public void WarmUp()
        {
            if (!IsEnded && _client.WillUseModel)
            {
                _ = _client.WarmUpAsync(PromptBuilder.Build(_card, _lore, _scene, BuildState(), _history, "..."));
            }
        }

        /// <summary>Sends Sahra's line; returns null when the scene is ended or busy.</summary>
        public async Task<TurnReply> SubmitAsync(string text)
        {
            string line = PromptBuilder.CutInput(text).Trim();
            if (IsEnded || IsThinking || line.Length == 0)
            {
                return null;
            }

            LinePosted?.Invoke("Sahra", line);
            SetThinking(true);
            _stream.Reset();
            _cancel = new CancellationTokenSource();

            List<ClueData> available = PromptBuilder.AvailableTalkClues(_card.Id, _scene.Chapter, _clues, _foundClues);
            LLMRequest request = PromptBuilder.Build(_card, _lore, _scene, BuildState(), _history, line);
            request.CurrentEmotion = Emotion;
            request.PushedBeat = NextRequiredBeat();
            ValidationContext context = ValidationContext.FromCard(_card, _scene, available.Select(c => c.Id));

            void OnHesitating() => Hesitating?.Invoke();
            _client.Hesitating += OnHesitating;
            TurnReply reply;
            try
            {
                reply = await ReplyPipeline.GetReplyAsync(_client, request, context, OnToken, _cancel.Token);
            }
            catch (OperationCanceledException)
            {
                SetThinking(false);
                return null;
            }
            finally
            {
                _client.Hesitating -= OnHesitating;
            }

            Apply(line, reply);
            SetThinking(false);
            ReplyReady?.Invoke(reply);
            if (TurnsUsed >= TurnLimit)
            {
                End();
            }
            return reply;
        }

        /// <summary>Picks suggestion 1–3 (index 0–2).</summary>
        public Task<TurnReply> PickSuggestionAsync(int index)
        {
            if (index < 0 || index >= Suggestions.Count)
            {
                return Task.FromResult<TurnReply>(null);
            }
            return SubmitAsync(Suggestions[index]);
        }

        /// <summary>Leave or the turn limit: closing line (full when every required beat was met), then SceneEnded.</summary>
        public void End()
        {
            if (IsEnded)
            {
                return;
            }
            _cancel?.Cancel();
            IsEnded = true;
            bool full = RequiredBeatsMet();
            string closing = full ? _scene.ClosingFull : _scene.ClosingWeaker;
            if (TurnsUsed > 0 && !string.IsNullOrWhiteSpace(closing))
            {
                LinePosted?.Invoke(_card.DisplayName, closing);
            }
            SetThinking(false);
            SceneEnded?.Invoke(full);
        }

        public bool RequiredBeatsMet()
        {
            return _scene.Beats.Where(b => b.Required).All(b => BeatsMet.Contains(b.Id));
        }

        private void Apply(string line, TurnReply reply)
        {
            LLMResponse r = reply.Response;
            _history.Add(new ConversationTurn(true, line));
            _history.Add(new ConversationTurn(false, r.Reply));
            Emotion = r.Emotion;
            foreach (KeyValuePair<string, int> delta in r.Deltas)
            {
                int current = Values.TryGetValue(delta.Key, out int v) ? v : 0;
                Values[delta.Key] = Math.Max(0, Math.Min(100, current + delta.Value));
            }
            foreach (string beat in r.Beats)
            {
                if (BeatAllowedNow(beat))
                {
                    BeatsMet.Add(beat);
                }
            }
            foreach (string clue in r.Clues)
            {
                _foundClues.Add(clue);
            }
            if (!reply.TurnNotCounted)
            {
                TurnsUsed++;
                TurnsChanged?.Invoke(TurnsLeft);
            }
            LinePosted?.Invoke(_card.DisplayName, r.Reply);
            SetSuggestions(r.Suggestions);
        }

        /// <summary>The model's suggestions topped up to 3 with the scene's stock lines Sahra has not said yet (fix 4).</summary>
        private void SetSuggestions(IEnumerable<string> fromReply)
        {
            var list = new List<string>();
            foreach (string text in fromReply.Concat(_scene.StockSuggestions))
            {
                if (list.Count >= 3)
                {
                    break;
                }
                bool said = _history.Any(t => t.FromPlayer && string.Equals(t.Text, text, StringComparison.OrdinalIgnoreCase));
                if (!string.IsNullOrWhiteSpace(text) && !said && !list.Contains(text, StringComparer.OrdinalIgnoreCase))
                {
                    list.Add(text);
                }
            }
            Suggestions = list;
            SuggestionsChanged?.Invoke(Suggestions);
        }

        /// <summary>Beats in order: a later required beat counts only after the earlier required ones.</summary>
        private bool BeatAllowedNow(string beatId)
        {
            foreach (BeatDef beat in _scene.Beats)
            {
                if (string.Equals(beat.Id, beatId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                if (beat.Required && !BeatsMet.Contains(beat.Id))
                {
                    return false;
                }
            }
            return false;
        }

        private string NextRequiredBeat()
        {
            BeatDef next = _scene.Beats.FirstOrDefault(b => b.Required && !BeatsMet.Contains(b.Id));
            return next != null ? next.Id : "";
        }

        private PromptState BuildState()
        {
            var state = new PromptState();
            foreach (KeyValuePair<string, int> value in Values)
            {
                state.Values[value.Key] = value.Value;
            }
            state.ClueHints.AddRange(PromptBuilder.ClueHintsFor(_card.Id, _scene.Chapter, _clues, _foundClues));
            return state;
        }

        private void OnToken(string piece)
        {
            if (_stream.Feed(piece))
            {
                ReplyStreaming?.Invoke(_stream.Reply);
            }
        }

        private void SetThinking(bool thinking)
        {
            if (IsThinking == thinking)
            {
                return;
            }
            IsThinking = thinking;
            ThinkingChanged?.Invoke(thinking);
        }
    }
}
