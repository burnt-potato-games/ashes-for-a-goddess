// AI-assisted: Claude Code, 17.11.2026, Scene Director: opener, turns, validated replies, beats, values, closing line (Phase 5; stock suggestions, warm-up when ready, offline flag: Phase 6 fixes 4, 6, 7; state machine, NPCBrain, nudge, forced beats, offline trees: Phase 7, 18.11.2026; emotion and choices shown while the reply streams: Phase 7 playtest fix; journal clues known from the start, ClueFound, clue topics as suggestions: Phase 9, 23.11.2026; own clue topic as a choice and the authored clue answer, online and offline: Phase 9 fix, 23.11.2026; side characters give clues only from written lines, clue questions locked until the chapter intro: Phase 9 playtest fix, 23.11.2026). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, never without choices: general lines when the model and the scene have none left. Reviewed by: pending.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ashes.Data;

namespace Ashes.Dialogue
{
    /// <summary>The Director's states (technical_design.md: DirectorState).</summary>
    public enum DirectorState
    {
        Intro,
        FreeTalk,
        Nudge,
        Resolve,
        ForcedClose,
        Caught,
        NextChapter,
    }

    /// <summary>How a scene ended.</summary>
    public enum SceneOutcome
    {
        None,

        /// <summary>Every required beat was met: full (or romance) closing line.</summary>
        Resolved,

        /// <summary>Turn limit or Leave after talking: weaker closing line; the Director sets the required beats so the story goes on.</summary>
        ForcedClose,

        /// <summary>Suspicion reached 100: the chapter restarts.</summary>
        Caught,

        /// <summary>Leave before the first turn: nothing happened, the scene can start again.</summary>
        Left,
    }

    /// <summary>
    /// One conversation scene as plain C# (Edit Mode testable). ConversationController hosts it and
    /// ConversationView shows it. States: Intro (opener) → FreeTalk → Nudge (2 turns left or 3 stalled turns:
    /// a steering note goes into the prompt) → FreeTalk; all required beats → Resolve → NextChapter;
    /// turn limit → ForcedClose → NextChapter; Suspicion 100 → Caught.
    /// While the model is offline and the scene has an offline tree, the tree gives the choices and answers.
    /// </summary>
    public sealed class SceneDirector
    {
        public const int NudgeTurnsLeft = 2;
        public const int StalledTurns = 3;

        private readonly LLMClient _client;
        private readonly CharacterCard _card;
        private readonly SceneCard _scene;
        private readonly string _lore;
        private readonly IReadOnlyList<ClueData> _clues;
        private readonly NPCBrain _brain;
        private readonly OfflineTreeWalker _tree;
        private readonly List<ConversationTurn> _history = new List<ConversationTurn>();
        private readonly HashSet<string> _foundClues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly StreamingReplyReader _stream = new StreamingReplyReader();
        private CancellationTokenSource _cancel;
        private string _streamedEmotion = "";
        private int _streamedSuggestions;

        public SceneDirector(LLMClient client, CharacterCard card, SceneCard scene, string loreBible, IReadOnlyList<ClueData> clues,
            NPCBrain brain = null, IEnumerable<OfflineNode> offlineTree = null, IEnumerable<string> knownClueIds = null)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _card = card ?? throw new ArgumentNullException(nameof(card));
            _scene = scene ?? throw new ArgumentNullException(nameof(scene));
            _lore = loreBible ?? "";
            _clues = clues ?? new List<ClueData>();
            _brain = brain ?? new NPCBrain(card);
            _tree = new OfflineTreeWalker(offlineTree);
            _brain.HintShown += OnHint;
            _brain.ThresholdReached += OnThreshold;
            if (knownClueIds != null)
            {
                foreach (string id in knownClueIds)
                {
                    if (!string.IsNullOrWhiteSpace(id)) _foundClues.Add(id);
                }
            }
        }

        /// <summary>A clue id came in a validated reply or an offline answer (the journal checks and keeps it).</summary>
        public event Action<string> ClueFound;

        /// <summary>
        /// Side characters (set before Start): clues only from the clue question with the written line. The model gets
        /// no clue hints, is told not to invent facts, and model-flagged clue ids are ignored (Merve's 23.11 playtest:
        /// a small model rephrased a hint into the wrong fact). Key scenes keep the model / offline tree path.
        /// </summary>
        public bool AuthoredCluesOnly { get; set; }

        /// <summary>
        /// Set before Start while the chapter intro is not done (Chapter 1: Sahra has not met Nura yet): this character
        /// keeps the clue question back and gives no clue; they just chat.
        /// </summary>
        public bool CluesLocked { get; set; }

        private bool _givingTopicClue;

        public CharacterCard Card => _card;
        public SceneCard Scene => _scene;
        public NPCBrain Brain => _brain;
        public DirectorState State { get; private set; } = DirectorState.Intro;
        public SceneOutcome Outcome { get; private set; } = SceneOutcome.None;
        public int TurnLimit => Math.Max(1, _scene.TurnLimit);
        public int TurnsUsed { get; private set; }
        public int TurnsLeft => Math.Max(0, TurnLimit - TurnsUsed);

        /// <summary>Counted turns since the last new beat (3 = stalled → Nudge).</summary>
        public int TurnsWithoutBeat { get; private set; }
        public bool IsThinking { get; private set; }
        public bool IsEnded { get; private set; }
        public string Emotion { get; private set; } = "";
        public IReadOnlyList<string> Suggestions { get; private set; } = new List<string>();
        public IReadOnlyDictionary<string, int> Values => _brain.Values;
        public HashSet<string> BeatsMet { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Required beats the Director set itself (forced at a turn, or at a forced close).</summary>
        public HashSet<string> BeatsForced { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public IReadOnlyCollection<string> FoundClues => _foundClues;
        public IReadOnlyList<ConversationTurn> History => _history;

        /// <summary>True while the offline tree answers (model offline and the scene has a tree).</summary>
        public bool UsingOfflineTree => !_client.WillUseModel && _tree.HasTree && !_tree.IsFinished;

        /// <summary>A line to show: speaker is the display name or "Sahra".</summary>
        public event Action<string, string> LinePosted;

        /// <summary>The reply so far while the model writes it (word by word).</summary>
        public event Action<string> ReplyStreaming;

        /// <summary>The emotion as soon as the model has written it (before the reply is finished).</summary>
        public event Action<string> EmotionStreaming;

        /// <summary>The choices written so far while the model is still finishing (not clickable yet).</summary>
        public event Action<IReadOnlyList<string>> SuggestionsStreaming;

        /// <summary>The checked reply of a turn.</summary>
        public event Action<TurnReply> ReplyReady;

        public event Action<bool> ThinkingChanged;

        /// <summary>No words after the soft limit: "&lt;name&gt; hesitates...".</summary>
        public event Action Hesitating;

        public event Action<int> TurnsChanged;

        /// <summary>The 3 reply choices changed (after the opener and after every reply).</summary>
        public event Action<IReadOnlyList<string>> SuggestionsChanged;

        public event Action<DirectorState> StateChanged;

        /// <summary>A hint line instead of numbers, e.g. "Zafir looks at you a moment too long."</summary>
        public event Action<string> HintShown;

        /// <summary>An unlock id was reached during this scene (e.g. one_true_thing).</summary>
        public event Action<string> ThresholdReached;

        /// <summary>True while replies come from the model; false = offline lines, so the screen shows choices only (fix 7).</summary>
        public bool ModelOnline => _client.WillUseModel;

        /// <summary>The scene ended, with how it ended.</summary>
        public event Action<SceneOutcome> SceneEnded;

        /// <summary>Posts the opener, goes to FreeTalk and warms up the model with the static prompt.</summary>
        public void Start()
        {
            SetState(DirectorState.Intro);
            Emotion = _card.FallbackEmotion;
            _history.Add(new ConversationTurn(false, _scene.Opener));
            LinePosted?.Invoke(_card.DisplayName, _scene.Opener);
            TurnsChanged?.Invoke(TurnsLeft);
            SetState(DirectorState.FreeTalk);
            RefreshSuggestions();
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
                _ = _client.WarmUpAsync(PromptBuilder.Build(_card, _lore, _scene, BuildState(), _history, "...", AuthoredCluesOnly));
            }
        }

        /// <summary>Shows the right choices again, e.g. after the model went online or offline mid-scene.</summary>
        public void RefreshSuggestions()
        {
            SetSuggestions(new List<string>());
        }

        /// <summary>Sends Sahra's line; returns null when the scene is ended or busy.</summary>
        public async Task<TurnReply> SubmitAsync(string text)
        {
            string line = PromptBuilder.CutInput(text).Trim();
            if (IsEnded || IsThinking || line.Length == 0)
            {
                return null;
            }
            if (UsingOfflineTree)
            {
                int choice = _tree.IndexOf(line);
                if (choice >= 0)
                {
                    return PickTreeReply(choice);
                }
            }
            ClueData topicClue = TopicClueFor(line);
            if (topicClue != null)
            {
                return GiveTopicClue(line, topicClue);
            }

            LinePosted?.Invoke("Sahra", line);
            SetThinking(true);
            _stream.Reset();
            _streamedEmotion = "";
            _streamedSuggestions = 0;
            _cancel = new CancellationTokenSource();

            List<ClueData> available = AuthoredCluesOnly
                ? new List<ClueData>()
                : PromptBuilder.AvailableTalkClues(_card.Id, _scene.Chapter, _clues, _foundClues);
            LLMRequest request = PromptBuilder.Build(_card, _lore, _scene, BuildState(), _history, line, AuthoredCluesOnly);
            request.CurrentEmotion = Emotion;
            request.PushedBeat = NextRequiredBeat()?.Id ?? "";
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

            if (IsEnded)
            {
                SetThinking(false);
                return null; // Leave was pressed while the model wrote
            }
            Apply(line, reply);
            SetThinking(false);
            ReplyReady?.Invoke(reply);
            AfterTurn(OfflineClosing.None, false);
            return reply;
        }

        /// <summary>Picks suggestion 1–3 (index 0–2).</summary>
        public Task<TurnReply> PickSuggestionAsync(int index)
        {
            if (index < 0 || index >= Suggestions.Count)
            {
                return Task.FromResult<TurnReply>(null);
            }
            if (UsingOfflineTree && !IsEnded && !IsThinking)
            {
                return Task.FromResult(PickTreeReply(index));
            }
            return SubmitAsync(Suggestions[index]);
        }

        /// <summary>Leave: before the first turn nothing happened (Left); after talking it is a forced close.</summary>
        public void End()
        {
            Finish(TurnsUsed > 0 ? SceneOutcome.ForcedClose : SceneOutcome.Left, OfflineClosing.None);
        }

        /// <summary>True when every required beat was met (or the scene has none).</summary>
        public bool RequiredBeatsMet()
        {
            return _scene.Beats.Where(b => b.Required).All(b => BeatsMet.Contains(b.Id));
        }

        /// <summary>The note the prompt gets in the Nudge state: the scene's note plus the next required beat.</summary>
        public string NudgeText()
        {
            BeatDef next = NextRequiredBeat();
            string note = (_scene.NudgeNote ?? "").Trim();
            if (next != null && !string.IsNullOrWhiteSpace(next.Rule))
            {
                note = (note.Length > 0 ? note + " " : "") + "Move toward this now: " + next.Rule.Trim();
            }
            return note;
        }

        // ---------------------------------------------------------------- clue topics (Phase 9 fix, 23.11.2026)
        private static readonly HashSet<string> TopicStopWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "what", "when", "where", "which", "while", "does", "doesn", "have", "been", "seen", "your", "about", "tell", "know",
            "there", "this", "that", "with", "from", "would", "could", "should", "they", "them", "their", "like", "into", "were",
            "will", "just", "some", "anything", "something", "ever", "very", "really",
        };

        /// <summary>
        /// The talk clues this character can give now (their own, this chapter, not found yet, unlocked), each with a topic.
        /// Their topics come first in the reply choices, so a clue never depends on the model flagging it.
        /// </summary>
        public List<ClueData> HeldTopicClues()
        {
            if (CluesLocked) return new List<ClueData>();
            return PromptBuilder.AvailableTalkClues(_card.Id, _scene.Chapter, _clues, _foundClues)
                .Where(c => !string.IsNullOrWhiteSpace(c.Topic))
                .ToList();
        }

        /// <summary>
        /// The held clue Sahra's line asks about: the topic itself (a picked choice), or a typed line with the
        /// topic's key words (two of them, or the only one). Null = a normal turn for the model or the offline line.
        /// </summary>
        public ClueData TopicClueFor(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return null;
            string said = Normalise(line);
            List<string> words = Words(line);
            foreach (ClueData clue in HeldTopicClues())
            {
                if (Normalise(clue.Topic) == said || Normalise(clue.TopicFor(_card.Id)) == said) return clue;
                List<string> keys = Words(clue.Topic).Where(w => w.Length >= 4 && !TopicStopWords.Contains(w)).Distinct().ToList();
                if (keys.Count == 0) continue;
                int hits = keys.Count(k => words.Any(w => w.StartsWith(k.Substring(0, Math.Min(k.Length, 5)), StringComparison.Ordinal)));
                if (hits >= Math.Min(2, keys.Count)) return clue;
            }
            return null;
        }

        /// <summary>What the holder says when the clue is given: the journal text without the "Name:" in front.</summary>
        public static string SpokenClueLine(ClueData clue, CharacterCard card)
        {
            string text = (clue.JournalText ?? "").Trim();
            int colon = text.IndexOf(':');
            if (colon > 0 && colon < 30)
            {
                string who = text.Substring(0, colon).Trim();
                if (string.Equals(who, clue.Holder, StringComparison.OrdinalIgnoreCase) || string.Equals(who, card.DisplayName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(who, card.Id, StringComparison.OrdinalIgnoreCase))
                {
                    text = text.Substring(colon + 1).Trim();
                }
            }
            return text;
        }

        // The authored clue answer, the same online and offline; it goes into the journal like a model-flagged clue.
        private TurnReply GiveTopicClue(string line, ClueData clue)
        {
            LinePosted?.Invoke("Sahra", line);
            SetThinking(true);
            var response = new LLMResponse
            {
                Reply = SpokenClueLine(clue, _card),
                Emotion = string.IsNullOrWhiteSpace(Emotion) ? _card.FallbackEmotion : Emotion,
            };
            response.Clues.Add(clue.Id);
            var reply = new TurnReply { Response = response, FromFallback = !_client.WillUseModel, Attempts = 0 };
            reply.Notes.Add("clue topic " + clue.Id);
            _givingTopicClue = true;
            try { Apply(line, reply); }
            finally { _givingTopicClue = false; }
            SetThinking(false);
            ReplyReady?.Invoke(reply);
            AfterTurn(OfflineClosing.None, false);
            return reply;
        }

        private static string Normalise(string text)
        {
            return new string((text ?? "").ToLowerInvariant().Where(ch => char.IsLetterOrDigit(ch) || ch == ' ').ToArray()).Trim();
        }

        private static List<string> Words(string text)
        {
            return Normalise(text).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        }

        private TurnReply PickTreeReply(int index)
        {
            string line = _tree.Choices[index];
            OfflineStep step = _tree.Pick(index);
            if (step == null)
            {
                return null;
            }
            LinePosted?.Invoke("Sahra", line);
            SetThinking(true);
            var reply = new TurnReply { Response = step.Response, FromFallback = true, Attempts = 0 };
            reply.Notes.Add("offline tree");
            Apply(line, reply);
            SetThinking(false);
            ReplyReady?.Invoke(reply);
            AfterTurn(step.Closing, step.Ends);
            return reply;
        }

        private void Apply(string line, TurnReply reply)
        {
            LLMResponse r = reply.Response;
            int thisTurn = TurnsUsed + 1;
            _history.Add(new ConversationTurn(true, line));
            if (!string.IsNullOrWhiteSpace(r.Reply))
            {
                _history.Add(new ConversationTurn(false, r.Reply));
            }
            Emotion = string.IsNullOrWhiteSpace(r.Emotion) ? Emotion : r.Emotion;

            bool newBeat = false;
            foreach (string beat in r.Beats)
            {
                if (!BeatsMet.Contains(beat) && BeatAllowedNow(beat, thisTurn))
                {
                    BeatsMet.Add(beat);
                    newBeat = true;
                }
            }
            if ((!AuthoredCluesOnly || _givingTopicClue) && !CluesLocked)
            {
                foreach (string clue in r.Clues)
                {
                    if (_foundClues.Add(clue)) ClueFound?.Invoke(clue);
                }
            }
            if (!string.IsNullOrWhiteSpace(r.Reply))
            {
                LinePosted?.Invoke(_card.DisplayName, r.Reply);
            }
            // Values after the reply line, so a hint line shows under the words that caused it.
            foreach (KeyValuePair<string, int> delta in r.Deltas)
            {
                _brain.ApplyDelta(delta.Key, delta.Value);
            }
            if (!reply.TurnNotCounted)
            {
                TurnsUsed++;
                TurnsWithoutBeat = newBeat ? 0 : TurnsWithoutBeat + 1;
                ForceBeatsDue();
                TurnsChanged?.Invoke(TurnsLeft);
            }
            SetSuggestions(r.Suggestions);
        }

        /// <summary>Caught → Resolve → ForcedClose at the limit → Nudge or FreeTalk.</summary>
        private void AfterTurn(OfflineClosing treeClosing, bool treeEnds)
        {
            if (IsEnded)
            {
                return;
            }
            if (_brain.IsCaught)
            {
                Finish(SceneOutcome.Caught, OfflineClosing.None);
                return;
            }
            bool hasRequired = _scene.Beats.Any(b => b.Required);
            if (treeEnds)
            {
                Finish(RequiredBeatsMet() ? SceneOutcome.Resolved : SceneOutcome.ForcedClose, treeClosing);
                return;
            }
            if (hasRequired && RequiredBeatsMet())
            {
                Finish(SceneOutcome.Resolved, OfflineClosing.None);
                return;
            }
            if (TurnsUsed >= TurnLimit)
            {
                Finish(SceneOutcome.ForcedClose, OfflineClosing.None);
                return;
            }
            bool nudge = TurnsLeft <= NudgeTurnsLeft || (hasRequired && TurnsWithoutBeat >= StalledTurns);
            SetState(nudge ? DirectorState.Nudge : DirectorState.FreeTalk);
        }

        private void Finish(SceneOutcome outcome, OfflineClosing treeClosing)
        {
            if (IsEnded)
            {
                return;
            }
            _cancel?.Cancel();
            IsEnded = true;
            Outcome = outcome;
            string closing = "";
            switch (outcome)
            {
                case SceneOutcome.Resolved:
                    SetState(DirectorState.Resolve);
                    bool romance = _brain.GetRoute() == Route.Romance && !string.IsNullOrWhiteSpace(_scene.ClosingRomance);
                    closing = treeClosing == OfflineClosing.Weaker ? _scene.ClosingWeaker
                        : romance ? _scene.ClosingRomance
                        : _scene.ClosingFull;
                    break;
                case SceneOutcome.ForcedClose:
                    SetState(DirectorState.ForcedClose);
                    foreach (BeatDef beat in _scene.Beats.Where(b => b.Required && !BeatsMet.Contains(b.Id)))
                    {
                        BeatsMet.Add(beat.Id);
                        BeatsForced.Add(beat.Id);
                    }
                    closing = treeClosing == OfflineClosing.Full ? _scene.ClosingFull : _scene.ClosingWeaker;
                    break;
                case SceneOutcome.Caught:
                    SetState(DirectorState.Caught);
                    break;
            }
            if (!string.IsNullOrWhiteSpace(closing))
            {
                LinePosted?.Invoke(_card.DisplayName, closing);
            }
            SetThinking(false);
            _brain.HintShown -= OnHint;
            _brain.ThresholdReached -= OnThreshold;
            SceneEnded?.Invoke(outcome);
            if (outcome == SceneOutcome.Resolved || outcome == SceneOutcome.ForcedClose)
            {
                SetState(DirectorState.NextChapter);
            }
        }

        /// <summary>Beats with ForceAtTurn (e.g. the Chapter 6 trap) are set by the Director at that turn, in order.</summary>
        private void ForceBeatsDue()
        {
            foreach (BeatDef beat in _scene.Beats)
            {
                if (beat.ForceAtTurn > 0 && TurnsUsed >= beat.ForceAtTurn && BeatsMet.Add(beat.Id))
                {
                    BeatsForced.Add(beat.Id);
                    TurnsWithoutBeat = 0;
                }
            }
        }

        /// <summary>
        /// Model suggestions topped up to 3 with stock lines Sahra has not said yet (fix 4);
        /// with the offline tree the node's 3 choices.
        /// </summary>
        // After everything of the scene has been said (a slow PC cuts the model's own choices off).
        private static readonly string[] GeneralChoices = { "Go on. I am listening.", "Why are you telling me this?", "What do you want from me?", "And if I don't believe you?", "Then what should I do?" };

        private void SetSuggestions(IEnumerable<string> fromReply)
        {
            if (UsingOfflineTree)
            {
                Suggestions = _tree.Choices;
                SuggestionsChanged?.Invoke(Suggestions);
                return;
            }
            var list = new List<string>();
            // Merve 25.11: the model's lines must not name the listener in the third person ("the king" to Vashir).
            List<string> reply = fromReply.Where(t => !ResponseValidator.TalksAboutListener(t, _card.Id)).ToList();
            // Phase 9: this character's own clue topic comes first (picking it gives the clue), then the model's
            // choices, then a topic from a clue someone else gave, then the scene's stock lines.
            // Merve 24.11: at most one clue topic among the 3 choices (Zafir's key scene showed three at once).
            IEnumerable<string> held = HeldTopicClues().Take(1).Select(c => c.TopicFor(_card.Id));
            var topics = new HashSet<string>(held.Concat(ClueTopics()), StringComparer.OrdinalIgnoreCase);
            bool topicShown = false;
            foreach (string text in held.Concat(reply.Take(2)).Concat(ClueTopics()).Concat(reply.Skip(2)).Concat(_scene.StockSuggestions).Concat(GeneralChoices))
            {
                if (list.Count >= 3)
                {
                    break;
                }
                bool said = _history.Any(t => t.FromPlayer && string.Equals(t.Text, text, StringComparison.OrdinalIgnoreCase));
                if (string.IsNullOrWhiteSpace(text) || said || list.Contains(text, StringComparer.OrdinalIgnoreCase)) continue;
                bool isTopic = topics.Contains(text);
                if (isTopic && topicShown) continue;
                list.Add(text);
                if (isTopic) topicShown = true;
            }
            Suggestions = list;
            SuggestionsChanged?.Invoke(Suggestions);
        }

        /// <summary>
        /// Topics of clues found this chapter that another character gave (suggested replies). Said to the subject
        /// of the clue (Zafir), they use the second-person line ("Where do you go after the dance?").
        /// </summary>
        public List<string> ClueTopics()
        {
            return _clues
                .Where(c => c.Chapter == _scene.Chapter && _foundClues.Contains(c.Id) && !string.IsNullOrWhiteSpace(c.Topic)
                            && !string.Equals(c.Holder, _card.Id, StringComparison.OrdinalIgnoreCase)
                            && TopicFits(c))
                .Select(c => c.TopicFor(_card.Id))
                .ToList();
        }

        // Merve 06.12 "why am I asking Vashir if the passage is ready?": the king is only asked what is about him, and a
        // clue about nobody (a passage, a gate) is never brought up with someone else.
        private bool TopicFits(ClueData c)
        {
            if (string.IsNullOrWhiteSpace(c.Subject)) return false;
            return string.Equals(c.Subject, _card.Id, StringComparison.OrdinalIgnoreCase) || !string.Equals(_card.Id, "Vashir", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Beats in order: a later required beat counts only after the earlier required ones,
        /// and only from its FromTurn (e.g. uneasy_truce from turn 4).
        /// </summary>
        private bool BeatAllowedNow(string beatId, int turn)
        {
            foreach (BeatDef beat in _scene.Beats)
            {
                if (string.Equals(beat.Id, beatId, StringComparison.OrdinalIgnoreCase))
                {
                    return turn >= beat.FromTurn;
                }
                if (beat.Required && !BeatsMet.Contains(beat.Id))
                {
                    return false;
                }
            }
            return false;
        }

        private BeatDef NextRequiredBeat()
        {
            return _scene.Beats.FirstOrDefault(b => b.Required && !BeatsMet.Contains(b.Id));
        }

        private PromptState BuildState()
        {
            var state = new PromptState();
            foreach (KeyValuePair<string, int> value in _brain.Values)
            {
                state.Values[value.Key] = value.Value;
            }
            if (!AuthoredCluesOnly)
            {
                state.ClueHints.AddRange(PromptBuilder.ClueHintsFor(_card.Id, _scene.Chapter, _clues, _foundClues));
            }
            foreach (ClueData clue in _clues)
            {
                if (clue.Chapter == _scene.Chapter && _foundClues.Contains(clue.Id) && !string.IsNullOrWhiteSpace(clue.JournalText))
                {
                    state.KnownClues.Add(clue.JournalText);
                }
            }
            if (State == DirectorState.Nudge)
            {
                state.DirectorNote = NudgeText();
            }
            return state;
        }

        private void OnToken(string piece)
        {
            if (_stream.Feed(piece))
            {
                ReplyStreaming?.Invoke(_stream.Reply);
            }
            if (!_stream.ReadExtras())
            {
                return;
            }
            string emotion = _stream.Emotion;
            if (emotion.Length > 0 && emotion != _streamedEmotion && _card.Emotions.Contains(emotion))
            {
                _streamedEmotion = emotion;
                EmotionStreaming?.Invoke(emotion);
            }
            if (_stream.Suggestions.Count > _streamedSuggestions)
            {
                _streamedSuggestions = _stream.Suggestions.Count;
                List<string> early = _stream.Suggestions
                    .Where(t => t.Length > 0 && !ResponseValidator.LooksLikeDescription(t) && !ResponseValidator.AsksAboutHerself(t)
                                && !ResponseValidator.TalksAboutListener(t, _card.Id))
                    .Take(3)
                    .ToList();
                SuggestionsStreaming?.Invoke(early);
            }
        }

        private void OnHint(string hint) => HintShown?.Invoke(hint);

        private void OnThreshold(string id) => ThresholdReached?.Invoke(id);

        private void SetState(DirectorState state)
        {
            if (State == state)
            {
                return;
            }
            State = state;
            StateChanged?.Invoke(state);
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
