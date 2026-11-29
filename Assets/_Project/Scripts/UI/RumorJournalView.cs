// AI-assisted: Claude Code, 23.11.2026, Rumor Journal (Tab): chapter question, found clues with who said them, "?" slots for the missing ones (Phase 9; toast hidden while open: Phase 9 fix). Reviewed by: pending.
using System.Collections.Generic;
using System.Text;
using Ashes.Core;
using Ashes.Data;
using Ashes.Player;
using TMPro;
using UnityEngine;

namespace Ashes.UI
{
    /// <summary>
    /// UI_RumorJournal (placeholder layout; Tuana styles it per design.md). Tab in exploration opens and
    /// closes it; Sahra stands still while it is open. Shows the chapter question, the clues found this
    /// chapter (journal text, who said it) and a "?" slot for each clue still missing, plus how many the key
    /// scene needs. The conversation log and memories come with Phase 16.
    /// </summary>
    public class RumorJournalView : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _questionText;
        [SerializeField] private TMP_Text _cluesText;
        [SerializeField] private TMP_Text _footerText;

        private PlayerInputRouter _input;
        private PlayerMovement _player;
        private ClueJournal _journal;

        public bool IsOpen => _panel != null && _panel.activeSelf;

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
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (_panel == null || (_input != null && _input.Mode != InputMode.Exploration)) return;
            Refresh();
            _panel.SetActive(true);
            if (ToastView.Instance != null) ToastView.Instance.Suspend(true);
            if (_player != null) _player.SetGameplayInputEnabled(false);
        }

        public void Close()
        {
            if (_panel == null || !IsOpen) return;
            _panel.SetActive(false);
            if (ToastView.Instance != null) ToastView.Instance.Suspend(false);
            if (_player != null) _player.SetGameplayInputEnabled(true);
        }

        private void OnJournalChanged(ClueData clue)
        {
            if (IsOpen) Refresh();
        }

        public void Refresh()
        {
            GameManager game = GameManager.Instance;
            if (game == null) return;
            ChapterInfo info = game.Flow.Info;
            int chapter = game.Flow.Chapter < ChapterDefaults.FirstChapter ? ChapterDefaults.FirstChapter : game.Flow.Chapter;
            if (_titleText != null) _titleText.text = "Rumor Journal · " + info.Heading;
            if (_questionText != null) _questionText.text = info.Question;
            if (_cluesText != null) _cluesText.text = Describe(game.Journal, chapter);
            if (_footerText != null) _footerText.text = Footer(game.Journal, chapter, info.RequiredClues);
        }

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
