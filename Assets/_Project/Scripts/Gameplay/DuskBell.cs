// AI-assisted: Claude Code, 25.11.2026, Chapter 3 Do 2: the dusk bell at Sahra's 2nd clue sends Ilyas back to the temple; catch him on the roof before it (Phase 13). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
using System.Collections;
using Ashes.Core;
using Ashes.Data;
using Ashes.UI;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>P_DuskBell (one in Palace).</summary>
    public class DuskBell : MonoBehaviour
    {
        [SerializeField] private TalkableNPC _ilyas;
        [SerializeField] private AudioSource _bell;

        private GameManager _game;

        private IEnumerator Start()
        {
            while (GameManager.Instance == null) yield return null;
            _game = GameManager.Instance;
            _game.Journal.ClueAdded += OnClueAdded;
            _game.Flow.PhaseChanged += OnPhaseChanged;
        }

        private void OnDestroy()
        {
            if (_game == null) return;
            _game.Journal.ClueAdded -= OnClueAdded;
            _game.Flow.PhaseChanged -= OnPhaseChanged;
        }

        private void OnClueAdded(ClueData clue)
        {
            if (!_game.Flow.IsRunning || _game.Flow.Phase != DayPhase.Day) return;
            if (!Chapter3Rules.DuskBellDue(_game.Flow.Chapter, _game.Journal.CountIn(_game.Flow.Chapter), _game.HasFlag(Chapter3Rules.IlyasGoneFlag))) return;
            _game.SetFlag(Chapter3Rules.IlyasGoneFlag);
            Ashes.Audio.Sfx.PlayOn(_bell, Ashes.Audio.SoundIds.BellDusk);
            ToastView.Show(Chapter3Rules.DuskBellLine);
            if (_ilyas != null && !_ilyas.InConversation) _ilyas.gameObject.SetActive(false);
            Debug.Log("[Ashes Ch3] Dusk bell: Ilyas gone.");
        }

        // Ilyas is back in his place from nightfall on (the day/night manager places him again).
        private void OnPhaseChanged(DayPhase old, DayPhase phase)
        {
            // Only after the Chapter 3 dusk bell hid him (Chapter 7: nobody is in the ghost palace).
            GameManager game = GameManager.Instance;
            if (phase != DayPhase.Day && _ilyas != null && game != null && game.Flow.Chapter == 3) _ilyas.gameObject.SetActive(true);
        }
    }
}
