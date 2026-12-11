// AI-assisted: Claude Code, 24.11.2026, small HUD key hint (book icon with "Tab" under it) that also opens the Rumor Journal when clicked (otome-style hints, Merve 24.11; Celestial key hints for the journal and the palace map, Phase 15 step 8, 04.12.2026). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>
    /// On a HUD key hint. Clicking it does what the key does: Tab opens the Rumor Journal, M the palace map.
    /// The HUD hides during conversations, and the hint with it.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class KeyHintButton : MonoBehaviour
    {
        public enum HintAction { Journal, Map }

        [SerializeField] private HintAction _action = HintAction.Journal;

        private RumorJournalView _journal;
        private PalaceMapView _map;

        public HintAction Action => _action;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(Use);
            Ashes.Audio.UISoundHook.Set(GetComponent<Button>(), Ashes.Audio.SoundIds.UiHover, Ashes.Audio.SoundIds.KeyHintClick);
        }

        private void Use()
        {
            if (_action == HintAction.Map)
            {
                if (_map == null) _map = FindAnyObjectByType<PalaceMapView>(FindObjectsInactive.Include);
                if (_map != null) _map.Toggle();
                return;
            }
            if (_journal == null) _journal = FindAnyObjectByType<RumorJournalView>(FindObjectsInactive.Include);
            if (_journal != null) _journal.Toggle();
        }
    }
}
