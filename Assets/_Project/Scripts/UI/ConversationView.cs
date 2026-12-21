// AI-assisted: Claude Code, 17.11.2026, conversation screen logic: log, word-by-word reply, thinking line, portrait by emotion, 3 replies, 200-character input, Send, Leave (Phase 5; choices only offline, replies kept at 3: Phase 6 fixes 4 and 7; mood hint line and scene outcome: Phase 7, 18.11.2026; portrait and choices while the reply streams: Phase 7 playtest fix; only the character's latest line on screen, the whole talk in a History panel, UI kit: 23.11.2026). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, the goodbye line is spoken too. Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, Sahra speaks too; no borrowed laugh or sigh for people with their own voice lines. Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, Tuana's conversation sounds: open and close, Send, typing, the thinking loop, a tick per streamed word, the character's voice murmur and laugh or sigh by emotion (Phase 19 Audio pass, part 1). Reviewed by: pending.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Ashes.Audio;
using Ashes.Dialogue;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>
    /// UI_Conversation (uGUI + TextMeshPro, tokens from Docs/Design/design.md). Shows one SceneDirector.
    /// Typing 1, 2 or 3 into the empty box picks that reply; Enter or Send sends; Leave ends the scene,
    /// then Close hides the screen.
    /// </summary>
    public class ConversationView : MonoBehaviour
    {
        /// <summary>The box the character's line stands in (SpeechView wears the same frame).</summary>
        public Image DialogueBox => _lineText != null ? _lineText.GetComponentInParent<Image>(true) : null;

        // AI-assisted: Codex, 18.12.2026, reduce artificial reply delay. Reviewer: pending.
        private const float MinThinkingSeconds = 0.15f;

        [Header("Screen")]
        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _goalText;
        [SerializeField] private TMP_Text _turnsText;
        [SerializeField] private TMP_Text _nameText;

        [Header("Dialogue")]
        [Tooltip("History panel: the whole conversation (scrolls).")]
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private TMP_Text _dialogueText;
        [SerializeField] private TMP_Text _thinkingText;

        [Tooltip("Main box: only the character's latest line (word by word while the model writes). Empty = the old full log on screen.")]
        [SerializeField] private TMP_Text _lineText;
        [Tooltip("Quiet italic hint line (e.g. \"Zafir looks at you a moment too long.\").")]
        [SerializeField] private TMP_Text _hintText;

        [Header("History")]
        [SerializeField] private GameObject _historyPanel;
        [SerializeField] private Button _historyButton;
        [SerializeField] private Button _historyCloseButton;

        [Header("Portrait")]
        [SerializeField] private Image _portrait;
        [SerializeField] private TMP_Text _emotionText;
        [Tooltip("T_Portrait_<Name>_<Emotion> sprites; a missing one shows a placeholder colour.")]
        [SerializeField] private List<Sprite> _portraits = new List<Sprite>();

        [Header("Replies and input")]
        [SerializeField] private Button[] _replyButtons = new Button[3];
        [SerializeField] private TMP_Text[] _replyLabels = new TMP_Text[3];
        [SerializeField] private TMP_InputField _input;
        [SerializeField] private TMP_Text _inputCounter;
        [SerializeField] private Button _sendButton;
        [SerializeField] private Button _leaveButton;
        [SerializeField] private TMP_Text _leaveLabel;

        // Tokens from Docs/Design/design.md 1.1.
        private static readonly Color CoreText = new Color32(0xF1, 0xE3, 0xC8, 0xFF);   // Token: Core_Text (Moon cream)
        private static readonly Color SemDanger = new Color32(0x9E, 0x1B, 0x32, 0xFF);  // Token: Sem_Danger (Rose red)
        private const string SahraHex = "#CF9478"; // Char_Sahra softened for small text (Merve 06.12: "less orange, its too bright")
        private const string ZafirHex = "#C9A25B"; // Token: Char_Zafir (Old gold)
        private const string HintHex = "#F1E3C8"; // Token: Sem_Hint (Moon cream, italic)
        private const string HintSpeaker = "\u0001hint"; // not a real speaker name

        // History is shown on parchment (UI kit 23.11), so it uses dark ink colours instead of the light screen ones.
        private const string HistoryNpcHex = "#6B1E2E"; // Token: Core_Secondary (Burgundy)
        private const string HistorySahraHex = "#7A3B12"; // dark copper: Sahra's name on parchment (Merve 07.12: "too bright, not visible")
        private const string HistoryHintHex = "#5A4636"; // dark ink, italic

        private static readonly Dictionary<string, Color> PlaceholderColours = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase)
        {
            ["neutral"] = new Color32(0x6B, 0x1E, 0x2E, 0xFF),  // Core_Secondary (Burgundy)
            ["teasing"] = new Color32(0xC9, 0xA2, 0x5B, 0xFF),  // Core_Primary (Old gold)
            ["tender"] = new Color32(0xE8, 0x9A, 0x6C, 0xFF),
            ["jealous"] = new Color32(0x4E, 0x7A, 0x3A, 0xFF),
            ["cold"] = new Color32(0x4A, 0x5D, 0x8A, 0xFF),
            ["angry"] = new Color32(0x9E, 0x1B, 0x32, 0xFF),    // Sem_Danger (Rose red)
        };

        private readonly StringBuilder _log = new StringBuilder();
        private SceneDirector _director;
        private string _live = "";
        private string _lastLine = "";

        /// <summary>The text in the main box (the character's latest line), for tests and checks.</summary>
        public string CurrentLine => _lineText != null ? _lineText.text : "";
        private float _thinkingSince;
        private bool _ended;
        private string _previousInput = "";
        private Coroutine _pendingReply;
        private readonly Queue<KeyValuePair<string, string>> _queued = new Queue<KeyValuePair<string, string>>();

        /// <summary>Close was pressed after the scene ended (or Leave before any turn).</summary>
        public event Action Closed;

        /// <summary>A talk screen is on the screen now.</summary>
        public static bool AnyShown { get; private set; }

        private void LateUpdate() => AnyShown = IsOpen;

        private void OnDestroy() => AnyShown = false;

        public bool IsOpen => _root != null && _root.activeSelf;

        private void Awake()
        {
            for (int i = 0; i < _replyButtons.Length; i++)
            {
                int index = i;
                if (_replyButtons[i] != null)
                {
                    _replyButtons[i].onClick.AddListener(() => Pick(index));
                }
            }
            if (_sendButton != null) _sendButton.onClick.AddListener(SendTyped);
            // Send and the replies play S_UI_Send themselves (also for Enter and the 1-3 keys); Leave plays the close.
            if (_sendButton != null) UISoundHook.Set(_sendButton, SoundIds.UiHover, null);
            foreach (Button b in _replyButtons) if (b != null) UISoundHook.Set(b, SoundIds.UiHover, null);
            if (_leaveButton != null) UISoundHook.Set(_leaveButton, SoundIds.UiHover, null);
            if (_historyButton != null) _historyButton.onClick.AddListener(ToggleHistory);
            if (_historyCloseButton != null) _historyCloseButton.onClick.AddListener(() => SetHistoryOpen(false));
            if (_historyPanel != null) _historyPanel.SetActive(false);
            if (_leaveButton != null) _leaveButton.onClick.AddListener(Leave);
            if (_input != null)
            {
                _input.characterLimit = PromptBuilder.MaxInputCharacters;
                _input.onSubmit.AddListener(_ => SendTyped());
                _input.onValueChanged.AddListener(OnInputChanged);
            }
            if (_root != null && _director == null)
            {
                _root.SetActive(false);
            }
        }

        public void Show(SceneDirector director, string title, string goal)
        {
            Unbind();
            _director = director;
            _log.Clear();
            _live = "";
            _lastLine = "";
            _ended = false;
            _voicedTurn = false;
            _streamedWords = 0;
            _lastEmotion = null;
            _root.SetActive(true);
            Sfx.Ui(SoundIds.ConversationOpen);
            MusicDirector.TalkingTo = _director != null ? _director.Card.Id : "";
            SetHistoryOpen(false);
            if (_hintText != null) _hintText.text = "";
            if (_titleText != null) _titleText.text = title;
            if (_goalText != null) _goalText.text = goal;
            if (_nameText != null) _nameText.text = director.Card.DisplayName;
            if (_leaveLabel != null) _leaveLabel.text = "Leave";
            SetThinkingLine("");
            ShowSuggestions(new List<string>());

            director.LinePosted += OnLinePosted;
            director.ReplyStreaming += OnReplyStreaming;
            director.ThinkingChanged += OnThinkingChanged;
            director.Hesitating += OnHesitating;
            director.TurnsChanged += OnTurnsChanged;
            director.ReplyReady += OnReplyReady;
            director.SceneEnded += OnSceneEnded;
            director.HintShown += OnHintShown;
            director.EmotionStreaming += OnEmotionStreaming;
            director.SuggestionsStreaming += OnSuggestionsStreaming;
            director.SuggestionsChanged += ShowSuggestions;

            director.Start();
            ShowPortrait(director.Emotion);
            RefreshInput();
            FocusInput();
        }

        /// <summary>Re-checks typing vs choices only (e.g. the model became ready mid-scene).</summary>
        public void Refresh()
        {
            RefreshInput();
            FocusInput();
        }

        public void Hide()
        {
            Unbind();
            Sfx.StopLoop(ThinkingLoopKey);
            Sfx.StopMurmur();
            MusicDirector.TalkingTo = null;
            if (_root != null)
            {
                if (_root.activeSelf) Sfx.Ui(SoundIds.ConversationClose);
                _root.SetActive(false);
            }
        }

        // ------------------------------------------------------------------ sounds (Phase 19)

        private const string ThinkingLoopKey = "conversation-thinking";
        private const float WordTickGap = 0.14f, TypingGap = 0.05f;
        private bool _voicedTurn;
        private string _lastEmotion;
        private int _streamedWords;
        private float _wordTickAt, _typingAt;

        private bool CharacterIsFemale => _director != null &&
            ((_director.Card.Pronouns ?? "").Trim().ToLowerInvariant().StartsWith("she") || AudioRules.IsFemale(_director.Card.Id));

        // The first words of each reply: the character's murmur; then a soft tick per new word (not more often than 60 ms).
        private void ReplySounds(string partial)
        {
            // The character murmurs as long as the words keep coming (Merve 11.12: "I cannot hear murmurs").
            if (_director != null)
            {
                _voicedTurn = true;
                Sfx.Murmur(AudioRules.VoiceFor(_director.Card.Id, CharacterIsFemale), _director.Card.Id, 0.9f);
            }
            int words = CountWords(partial);
            if (words > _streamedWords && Time.unscaledTime >= _wordTickAt)
            {
                _wordTickAt = Time.unscaledTime + WordTickGap;
                Sfx.Ui(SoundIds.ReplyWord, 0.2f);
            }
            _streamedWords = words;
        }

        private static int CountWords(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int n = 0;
            bool inWord = false;
            foreach (char c in s)
            {
                bool space = char.IsWhiteSpace(c);
                if (!space && !inWord) n++;
                inWord = !space;
            }
            return n;
        }

        private void Unbind()
        {
            if (_pendingReply != null)
            {
                StopCoroutine(_pendingReply);
                _pendingReply = null;
            }
            _queued.Clear();
            if (_director == null)
            {
                return;
            }
            _director.LinePosted -= OnLinePosted;
            _director.ReplyStreaming -= OnReplyStreaming;
            _director.ThinkingChanged -= OnThinkingChanged;
            _director.Hesitating -= OnHesitating;
            _director.TurnsChanged -= OnTurnsChanged;
            _director.ReplyReady -= OnReplyReady;
            _director.SceneEnded -= OnSceneEnded;
            _director.HintShown -= OnHintShown;
            _director.EmotionStreaming -= OnEmotionStreaming;
            _director.SuggestionsStreaming -= OnSuggestionsStreaming;
            _director.SuggestionsChanged -= ShowSuggestions;
            _director = null;
        }

        private void OnLinePosted(string speaker, string line)
        {
            if (_pendingReply != null)
            {
                _queued.Enqueue(new KeyValuePair<string, string>(speaker, line)); // keep the order (e.g. reply, then closing line)
                return;
            }
            bool fromCharacter = speaker != "Sahra" && speaker != HintSpeaker;
            float waited = Time.unscaledTime - _thinkingSince;
            if (fromCharacter && _director != null && _director.TurnsUsed > 0 && waited < MinThinkingSeconds && _live.Length == 0)
            {
                // Typing indicator shows at least 0.4 s, even for instant offline lines.
                _pendingReply = StartCoroutine(PostLater(speaker, line, MinThinkingSeconds - waited));
                return;
            }
            Append(speaker, line);
        }

        private IEnumerator PostLater(string speaker, string line, float delay)
        {
            SetThinkingLine(_director != null ? _director.Card.DisplayName + " is thinking..." : "");
            yield return new WaitForSecondsRealtime(delay);
            _pendingReply = null;
            Append(speaker, line);
            while (_queued.Count > 0)
            {
                KeyValuePair<string, string> next = _queued.Dequeue();
                Append(next.Key, next.Value);
            }
            SetThinkingLine("");
            RefreshInput();
        }

        // GDD: hints instead of numbers ("Zafir looks at you a moment too long."), shown as a quiet italic line.
        private void OnHintShown(string hint)
        {
            OnLinePosted(HintSpeaker, hint);
        }

        private void Append(string speaker, string line)
        {
            if (speaker == "Sahra" && AudioRules.HasOwnLines("Sahra"))
                Sfx.Murmur(AudioRules.VoiceFor("Sahra", true), "Sahra", Mathf.Clamp(CountWords(line) * 0.28f, 1.2f, 5f));
            if (speaker != "Sahra" && speaker != HintSpeaker && _director != null && (!_voicedTurn || _director.IsEnded)) // the closing line comes after a reply that was voiced already (Merve 14.12)
            {
                // A line that did not stream (offline, the opener): the murmur and the page-turn tick.
                _voicedTurn = true;
                Sfx.Murmur(AudioRules.VoiceFor(_director.Card.Id, CharacterIsFemale), _director.Card.Id,
                    Mathf.Clamp(CountWords(line) * 0.28f, 1.5f, 7f));
                Sfx.Ui(SoundIds.TextAdvance, 0.5f);
            }
            if (speaker == HintSpeaker)
            {
                _live = "";
                _log.Append("<color=").Append(HistoryHintHex).Append("><i>").Append(line).Append("</i></color>\n\n");
                if (_hintText != null) _hintText.text = line;
                RedrawLog();
                return;
            }
            _live = "";
            string colour = speaker == "Sahra" ? HistorySahraHex : HistoryNpcHex;
            _log.Append("<color=").Append(colour).Append("><b>").Append(speaker).Append(":</b></color> ").Append(line).Append("\n\n");
            if (speaker != "Sahra")
            {
                _lastLine = line; // the main box shows only the character's latest line (Merve 23.11)
                if (_hintText != null) _hintText.text = "";
            }
            RedrawLog();
        }

        /// <summary>Opens or closes the History panel (the whole conversation).</summary>
        public void ToggleHistory() => SetHistoryOpen(_historyPanel != null && !_historyPanel.activeSelf);

        public bool HistoryOpen => _historyPanel != null && _historyPanel.activeSelf;

        private void SetHistoryOpen(bool open)
        {
            if (_historyPanel == null) return;
            _historyPanel.SetActive(open);
            if (open) RedrawLog();
        }

        private void OnReplyStreaming(string partial)
        {
            ReplySounds(partial);
            _live = partial;
            SetThinkingLine("");
            RedrawLog();
        }

        private void RedrawLog()
        {
            if (_lineText != null)
            {
                // Main box: the latest character line, or the one being written right now.
                _lineText.text = _live.Length > 0 ? _live : _lastLine;
            }
            string live = _live.Length > 0 && _director != null
                ? "<color=" + HistoryNpcHex + "><b>" + _director.Card.DisplayName + ":</b></color> " + _live
                : "";
            if (_dialogueText != null) _dialogueText.text = _log + live;
            if (_lineText != null && !HistoryOpen) return; // the history is redrawn when it opens
            Canvas.ForceUpdateCanvases();
            if (_scroll != null)
            {
                _scroll.verticalNormalizedPosition = 0f;
            }
        }

        private void OnThinkingChanged(bool thinking)
        {
            if (thinking) Sfx.StartLoop(ThinkingLoopKey, SoundIds.ThinkingLoop, true, 0.35f);
            else Sfx.StopLoop(ThinkingLoopKey);
            if (thinking)
            {
                _voicedTurn = false;
                _streamedWords = 0;
                _thinkingSince = Time.unscaledTime;
                SetThinkingLine(_director.Card.DisplayName + " is thinking...");
                SetRepliesVisible(false);
            }
            else if (_pendingReply == null)
            {
                SetThinkingLine("");
            }
            RefreshInput();
        }

        private void OnHesitating()
        {
            if (_live.Length == 0)
            {
                SetThinkingLine(_director.Card.DisplayName + " hesitates...");
            }
        }

        private void OnTurnsChanged(int left)
        {
            if (_turnsText != null)
            {
                _turnsText.text = "Turns left: " + left;
            }
        }

        private void OnReplyReady(TurnReply reply)
        {
            ShowPortrait(reply.Response.Emotion, reply.Response.Gesture);
            RefreshInput();
            FocusInput();
        }

        private void OnSceneEnded(SceneOutcome outcome)
        {
            _ended = true;
            if (_leaveLabel != null) _leaveLabel.text = "Close";
            SetRepliesVisible(false);
            RefreshInput();
        }

        private void ShowPortrait(string emotion, string gesture = "")
        {
            if (_emotionText != null)
            {
                _emotionText.text = string.IsNullOrEmpty(gesture) ? emotion : emotion + " · " + gesture;
            }
            if (_portrait == null || _director == null)
            {
                return;
            }
            string wanted = "T_Portrait_" + _director.Card.Id + "_" + emotion;
            Sprite sprite = _portraits.Find(s => s != null && string.Equals(s.name, wanted, StringComparison.OrdinalIgnoreCase));
            // Frameless portraits (24.11): a missing emotion falls back to the character's neutral face, then any of theirs, not a colour block.
            string own = "T_Portrait_" + _director.Card.Id + "_";
            if (sprite == null) sprite = _portraits.Find(s => s != null && string.Equals(s.name, own + "neutral", StringComparison.OrdinalIgnoreCase));
            if (sprite == null) sprite = _portraits.Find(s => s != null && s.name.StartsWith(own, StringComparison.OrdinalIgnoreCase));
            _portrait.sprite = sprite;
            _portrait.color = sprite != null
                ? Color.white
                : PlaceholderColours.TryGetValue(emotion ?? "", out Color colour) ? colour : PlaceholderColours["neutral"];
        }

        private void SetRepliesVisible(bool visible)
        {
            foreach (Button button in _replyButtons)
            {
                if (button != null && !visible) button.gameObject.SetActive(false);
            }
        }

        private IReadOnlyList<string> _suggestions = new List<string>();

        private void ShowSuggestions(IReadOnlyList<string> suggestions)
        {
            _suggestions = suggestions ?? new List<string>();
            suggestions = _suggestions;
            bool show = CanSend(); // shown again by RefreshInput once the reply is on screen
            for (int i = 0; i < _replyButtons.Length; i++)
            {
                bool has = show && i < suggestions.Count;
                if (_replyButtons[i] != null) _replyButtons[i].gameObject.SetActive(has);
                if (has && _replyLabels[i] != null) _replyLabels[i].text = (i + 1) + "  " + suggestions[i];
            }
        }

        // Playtest 18.11: the portrait came seconds after Zafir's words. It now changes as soon as the emotion is written.
        private void OnEmotionStreaming(string emotion)
        {
            if (emotion != _lastEmotion)
            {
                _lastEmotion = emotion;
                string voice = AudioRules.EmotionVoice(emotion, CharacterIsFemale);
                // A person with Merve's own voice lines does not laugh or sigh in somebody else's voice.
                if (voice != null && !AudioRules.HasOwnLines(_director != null ? _director.Card.Id : null)) Sfx.Ui(voice, 0.7f);
            }
            ShowPortrait(emotion);
        }

        // The choices appear one by one while the model finishes; they can be clicked once the reply is checked.
        private void OnSuggestionsStreaming(IReadOnlyList<string> early)
        {
            for (int i = 0; i < _replyButtons.Length; i++)
            {
                bool has = i < early.Count;
                if (_replyButtons[i] == null) continue;
                _replyButtons[i].gameObject.SetActive(has);
                _replyButtons[i].interactable = false;
                if (has && _replyLabels[i] != null) _replyLabels[i].text = (i + 1) + "  " + early[i];
            }
        }

        private void OnInputChanged(string text)
        {
            if (_previousInput.Length == 0 && (text == "1" || text == "2" || text == "3"))
            {
                _input.SetTextWithoutNotify("");
                _previousInput = "";
                Pick(text[0] - '1');
                return;
            }
            if (text.Length > _previousInput.Length && Time.unscaledTime >= _typingAt)
            {
                _typingAt = Time.unscaledTime + TypingGap;
                Sfx.Ui(SoundIds.Typing, 0.4f);
            }
            _previousInput = text;
            if (_inputCounter != null)
            {
                bool full = text.Length >= PromptBuilder.MaxInputCharacters;
                _inputCounter.text = full ? "200 characters at most" : text.Length + " / " + PromptBuilder.MaxInputCharacters;
                _inputCounter.color = full ? SemDanger : CoreText;
            }
        }

        private void Pick(int index)
        {
            if (CanSend())
            {
                Sfx.Ui(SoundIds.Send);
                _ = _director.PickSuggestionAsync(index);
            }
        }

        private void SendTyped()
        {
            if (!CanSend() || _input == null || _input.text.Trim().Length == 0)
            {
                return;
            }
            string text = _input.text;
            _input.SetTextWithoutNotify("");
            _previousInput = "";
            OnInputChanged("");
            Sfx.Ui(SoundIds.Send);
            _ = _director.SubmitAsync(text);
        }

        private void Leave()
        {
            if (_director == null)
            {
                Closed?.Invoke();
                return;
            }
            if (!_ended)
            {
                bool hadTurns = _director.TurnsUsed > 0;
                _director.End();
                if (hadTurns)
                {
                    return; // show the closing line; the button now says Close
                }
            }
            Closed?.Invoke();
        }

        private bool CanSend()
        {
            return _director != null && !_ended && !_director.IsThinking && _pendingReply == null;
        }

        private void RefreshInput()
        {
            bool open = CanSend();
            // Offline the lines can't fit typed text, so the screen offers choices only (13.11 playtest fix 7).
            bool typing = _director != null && _director.ModelOnline && !_ended;
            if (_input != null)
            {
                _input.gameObject.SetActive(typing);
                _input.interactable = open;
            }
            if (_inputCounter != null) _inputCounter.gameObject.SetActive(typing);
            if (_sendButton != null)
            {
                _sendButton.gameObject.SetActive(typing);
                _sendButton.interactable = open;
            }
            if (open && !_ended)
            {
                ShowSuggestions(_suggestions);
            }
            foreach (Button button in _replyButtons)
            {
                if (button != null) button.interactable = open;
            }
        }

        private void FocusInput()
        {
            if (_input != null && _input.gameObject.activeInHierarchy && _input.interactable)
            {
                _input.ActivateInputField();
            }
        }

        private void SetThinkingLine(string text)
        {
            if (_thinkingText != null)
            {
                _thinkingText.text = text;
            }
        }
    }
}
