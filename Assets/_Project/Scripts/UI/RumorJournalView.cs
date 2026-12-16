// AI-assisted: Claude Code, 23.11.2026, Rumor Journal (Tab): chapter question, found clues with who said them, "?" slots for the missing ones (Phase 9; toast hidden while open: Phase 9 fix; the Celestial Relic Viewer: each found clue as a torn letter, turned with A / D, arrows or the mouse: Phase 15 step 6b, 04.12.2026; the kit journal book with tabs, scrolling and NEW clues: Phase 15 step 9). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Ashes.Audio;
using Ashes.Core;
using Ashes.Data;
using Ashes.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>
    /// UI_RumorJournal. Tab in exploration opens and closes it; Sahra stands still while it is open. Shows the chapter
    /// question and the clues of this chapter. With the Celestial Relic Viewer pieces set (Phase 15) each found clue is
    /// a torn parchment letter (the clue's words, signed by who said it), turned with A / D, ← / → or the arrows; a row of
    /// diamonds shows found and missing clues and "n of m found" the count. Without them it is the plain list.
    /// The conversation log and memories come with Phase 16.
    /// </summary>
    public class RumorJournalView : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _questionText;
        [SerializeField] private TMP_Text _cluesText;
        [SerializeField] private TMP_Text _footerText;

        [Header("Celestial Relic Viewer (optional)")]
        [SerializeField] private RectTransform _letter;
        [SerializeField] private CanvasGroup _letterGroup;
        [SerializeField] private TMP_Text _letterText;
        [SerializeField] private TMP_Text _signatureText;
        [SerializeField] private TMP_Text _countText;
        [SerializeField] private TMP_Text _pipsText;
        [SerializeField] private Button _prevButton;
        [SerializeField] private Button _nextButton;

        [Header("Celestial journal book (optional, Phase 15 step 9)")]
        [Tooltip("The kit's \"What I have learned\" book. When set it replaces the letters: A / D change the tab, W / S scroll.")]
        [SerializeField] private JournalBookView _book;

        private PlayerInputRouter _input;
        private PlayerMovement _player;
        private ClueJournal _journal;
        private InputAction _prev;
        private InputAction _next;
        private InputAction _up;
        private InputAction _down;
        private readonly HashSet<string> _seen = new HashSet<string>();
        private int _index;
        private Coroutine _turning;
        private Vector2 _letterRest;
        private bool _restRead;

        public bool IsOpen => _panel != null && _panel.activeSelf;

        /// <summary>The letter on show (0 = the first clue found this chapter), for tests.</summary>
        public int LetterIndex => _index;

        private bool Relics => _letterText != null;

        private bool Book => _book != null;

        /// <summary>Clue ids already looked at in the journal (the book marks the others NEW).</summary>
        public IReadOnlyCollection<string> Seen => _seen;

        private void Awake()
        {
            _prev = new InputAction("JournalPrevious", InputActionType.Button);
            _prev.AddBinding("<Keyboard>/a");
            _prev.AddBinding("<Keyboard>/leftArrow");
            _next = new InputAction("JournalNext", InputActionType.Button);
            _next.AddBinding("<Keyboard>/d");
            _next.AddBinding("<Keyboard>/rightArrow");
            _prev.performed += _ => Turn(-1);
            _next.performed += _ => Turn(1);
            _up = new InputAction("JournalUp", InputActionType.Button);
            _up.AddBinding("<Keyboard>/w");
            _up.AddBinding("<Keyboard>/upArrow");
            _down = new InputAction("JournalDown", InputActionType.Button);
            _down.AddBinding("<Keyboard>/s");
            _down.AddBinding("<Keyboard>/downArrow");
            _up.performed += _ => Scroll(-1);
            _down.performed += _ => Scroll(1);
            if (_prevButton != null) _prevButton.onClick.AddListener(() => Turn(-1));
            if (_nextButton != null) _nextButton.onClick.AddListener(() => Turn(1));
        }

        private void Start()
        {
            if (_panel != null) _panel.SetActive(false);
            _input = FindAnyObjectByType<PlayerInputRouter>();
            _player = FindAnyObjectByType<PlayerMovement>();
            if (_input != null) _input.JournalPressed += Toggle;
            if (GameManager.Instance != null)
            {
                _journal = GameManager.Instance.Journal;
                _journal.ClueAdded += OnJournalChanged;
                _journal.Reloaded += Refresh;
            }
        }

        private void OnDestroy()
        {
            if (_input != null) _input.JournalPressed -= Toggle;
            if (_journal != null)
            {
                _journal.ClueAdded -= OnJournalChanged;
                _journal.Reloaded -= Refresh;
            }
            _prev?.Dispose();
            _next?.Dispose();
            _up?.Dispose();
            _down?.Dispose();
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (_panel == null || (_input != null && _input.Mode != InputMode.Exploration)) return;
            _index = int.MaxValue; // the newest letter first
            Refresh();
            _panel.SetActive(true);
            Sfx.Ui(SoundIds.JournalOpen);
            if (Relics || Book) { _prev.Enable(); _next.Enable(); }
            if (Book) { _up.Enable(); _down.Enable(); _book.PlayOpen(); }
            if (ToastView.Instance != null) ToastView.Instance.Suspend(true);
            if (_player != null) _player.SetGameplayInputEnabled(false);
        }

        public void Close()
        {
            if (_panel == null || !IsOpen) return;
            Sfx.Ui(SoundIds.JournalClose);
            _panel.SetActive(false);
            _prev.Disable();
            _next.Disable();
            _up.Disable();
            _down.Disable();
            MarkSeen();
            if (ToastView.Instance != null) ToastView.Instance.Suspend(false);
            if (_player != null) _player.SetGameplayInputEnabled(true);
        }

        private void OnJournalChanged(ClueData clue)
        {
            _index = int.MaxValue; // a new clue: show its letter
            if (IsOpen) Refresh();
        }

        public void Refresh()
        {
            GameManager game = GameManager.Instance;
            if (game == null) return;
            ChapterInfo info = game.Flow.Info;
            int chapter = game.Flow.Chapter < ChapterDefaults.FirstChapter ? ChapterDefaults.FirstChapter : game.Flow.Chapter;
            if (_titleText != null) _titleText.text = Relics ? "RUMOR JOURNAL · CHAPTER " + CrescentLayout.Roman(chapter) : "Rumor Journal · " + info.Heading;
            if (_questionText != null) _questionText.text = info.Question;
            if (_cluesText != null) _cluesText.text = Describe(game.Journal, chapter);
            if (_footerText != null)
            {
                string footer = Footer(game.Journal, chapter, info.RequiredClues);
                // The relic page has its own key hints (A · D turn, Tab close).
                if (Relics) footer = footer.Replace(" · Tab: close", "").Replace(" Tab: close", "").Replace("Tab: close", "");
                _footerText.text = footer;
            }
            if (Relics) ShowLetter(game.Journal, chapter);
            if (Book) _book.Show(game.Journal, info, chapter, _seen);
        }

        // ------------------------------------------------------------------ the letters

        private void ShowLetter(ClueJournal journal, int chapter)
        {
            List<ClueData> found = journal.FoundIn(chapter);
            int total = journal.CluesIn(chapter).Count;
            _index = found.Count == 0 ? 0 : Mathf.Clamp(_index, 0, found.Count - 1);
            if (found.Count == 0)
            {
                _letterText.text = "No rumors yet. Listen to the palace: its people, its guards, its walls.";
                if (_signatureText != null) _signatureText.text = "";
            }
            else
            {
                (string body, string signer) = LetterParts(found[_index]);
                _letterText.text = body;
                if (_signatureText != null) _signatureText.text = string.IsNullOrEmpty(signer) ? "" : "— " + signer;
            }
            if (_countText != null) _countText.text = found.Count + " of " + total + " found";
            if (_pipsText != null) _pipsText.text = Pips(found.Count, total, _index);
            if (_prevButton != null) _prevButton.interactable = _index > 0;
            if (_nextButton != null) _nextButton.interactable = _index < found.Count - 1;
        }

        /// <summary>
        /// A clue as a letter: "Nura: Zafir never misses a dance…" → body "Zafir never misses a dance…", signed "Nura".
        /// Without a short "Speaker:" opening the holder signs it.
        /// </summary>
        public static (string body, string signer) LetterParts(ClueData clue)
        {
            if (clue == null) return ("", "");
            string text = (clue.JournalText ?? "").Trim();
            int colon = text.IndexOf(": ");
            if (colon > 0 && colon <= 40)
            {
                string body = text.Substring(colon + 2).Trim();
                if (body.Length > 0) body = char.ToUpperInvariant(body[0]) + body.Substring(1); // a letter starts with a capital
                return (body, text.Substring(0, colon).Trim());
            }
            return (text, (clue.Holder ?? "").Trim());
        }

        /// <summary>One diamond per clue of the chapter: found ◆ (the open letter in gold), missing ◇.</summary>
        public static string Pips(int found, int total, int open)
        {
            var text = new StringBuilder();
            for (int i = 0; i < Mathf.Max(total, found); i++)
            {
                if (i > 0) text.Append("  ");
                if (i >= found) text.Append("<color=#6E6258>◇</color>");
                else if (i == open) text.Append("<color=#FBE6A8>◆</color>");
                else text.Append("<color=#BFAE8E>◆</color>");
            }
            return text.ToString();
        }

        /// <summary>Turns to the previous (−1) or next (+1) letter with the kit's slide.</summary>
        public void Turn(int direction)
        {
            if (!IsOpen || GameManager.Instance == null) return;
            if (Book) { _book.ChangeFilter(direction); return; }
            if (!Relics) return;
            int chapter = Mathf.Max(ChapterDefaults.FirstChapter, GameManager.Instance.Flow.Chapter);
            int count = GameManager.Instance.Journal.CountIn(chapter);
            int target = Mathf.Clamp(_index + direction, 0, Mathf.Max(0, count - 1));
            if (target == _index) return;
            Sfx.Ui(SoundIds.JournalLetter);
            if (_turning != null) StopCoroutine(_turning);
            _turning = StartCoroutine(TurnRoutine(target, direction));
        }

        private IEnumerator TurnRoutine(int target, int direction)
        {
            if (!_restRead && _letter != null) { _restRead = true; _letterRest = _letter.anchoredPosition; }
            const float half = 0.18f;
            for (float t = 0f; t < half; t += Time.unscaledDeltaTime) { SetLetter(1f - t / half, -direction * 60f * (t / half)); yield return null; }
            _index = target;
            Refresh();
            for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
            {
                float k = CelestialEase.Celestial.Evaluate(t / half);
                SetLetter(k, direction * 60f * (1f - k));
                yield return null;
            }
            SetLetter(1f, 0f);
            _turning = null;
        }

        private void SetLetter(float alpha, float x)
        {
            if (_letterGroup != null) _letterGroup.alpha = alpha;
            if (_letter != null) _letter.anchoredPosition = _letterRest + new Vector2(x, 0f);
        }

        /// <summary>Book: scrolls the clue list up (−1) or down (+1).</summary>
        public void Scroll(int direction)
        {
            if (IsOpen && Book) _book.Scroll(direction);
        }

        // The clues on show have been read: they lose their NEW tag next time.
        private void MarkSeen()
        {
            GameManager game = GameManager.Instance;
            if (game == null) return;
            foreach (string id in game.Journal.FoundIds) _seen.Add(id);
        }

        // ------------------------------------------------------------------ the plain list (no Celestial pieces)

        /// <summary>The clue list as text: found clues with who said them, then one "?" per missing clue.</summary>
        public static string Describe(ClueJournal journal, int chapter)
        {
            var text = new StringBuilder();
            List<ClueData> found = journal.FoundIn(chapter);
            foreach (ClueData clue in found)
            {
                text.Append("• ").Append(clue.JournalText);
                if (!string.IsNullOrWhiteSpace(clue.Holder) && !clue.JournalText.StartsWith(clue.Holder))
                {
                    text.Append("  <i>(").Append(clue.Holder).Append(")</i>");
                }
                text.Append('\n');
            }
            int missing = journal.CluesIn(chapter).Count - found.Count;
            for (int i = 0; i < missing; i++) text.Append("• ?\n");
            return text.ToString().TrimEnd('\n');
        }

        public static string Footer(ClueJournal journal, int chapter, int required)
        {
            int count = journal.CountIn(chapter);
            if (required <= 0) return "Tab: close";
            return count >= required
                ? "You know enough. Tab: close"
                : count + " of " + required + " clues needed · Tab: close";
        }
    }
}
