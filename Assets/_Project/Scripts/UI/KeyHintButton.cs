// AI-assisted: Claude Code, 24.11.2026, small HUD key hint (book icon with "Tab" under it) that also opens the Rumor Journal when clicked (otome-style hints, Merve 24.11). Reviewed by: pending.
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>
    /// On a HUD key hint. Clicking it does what the key does; for now the one action is the Rumor Journal (Tab).
    /// The HUD hides during conversations, and the hint with it.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class KeyHintButton : MonoBehaviour
    {
        private RumorJournalView _journal;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(OpenJournal);
        }

        private void OpenJournal()
        {
            if (_journal == null) _journal = FindAnyObjectByType<RumorJournalView>(FindObjectsInactive.Include);
            if (_journal != null) _journal.Toggle();
        }
    }
}
