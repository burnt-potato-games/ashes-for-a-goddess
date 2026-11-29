// AI-assisted: Claude Code, 25.11.2026, Chapter 3 Do 1: the King's Chamber door trigger; Zafir's scripted save and the door clue (Phase 13). Reviewed by: pending.
using System.Linq;
using Ashes.Core;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>P_DoorScout: a trigger at the King's Chamber door.</summary>
    [RequireComponent(typeof(Collider))]
    public class DoorScout : MonoBehaviour
    {
        [SerializeField] private string _holder = "The King's Chamber door";

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerMovement>() == null) return;
            GameManager game = GameManager.Instance;
            if (game == null || !game.Flow.IsRunning) return;
            if (!Chapter3Rules.ScoutDue(game.Flow.Chapter, game.Flow.Phase == DayPhase.Day, game.Journal.FoundIds.Contains(Chapter3Rules.DoorClue))) return;
            // Zafir's scripted save: nobody sees her for a moment, the meter is cleared.
            GuardAI.IgnoreSahraFor(6f);
            if (SuspicionMeter.Instance != null) SuspicionMeter.Instance.ResetMeter();
            ToastView.Show(Chapter3Rules.SaveLine);
            game.AddClue(Chapter3Rules.DoorClue, _holder);
            Debug.Log("[Ashes Ch3] Door scouted (Zafir's save).");
        }
    }
}
