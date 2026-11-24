// AI-assisted: Claude Code, 24.11.2026, the dance floor in front of the throne: at night, E: Dance starts the nightly dance (Phase 11). Reviewed by: pending.
using Ashes.Core;
using Ashes.Player;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>P_DanceStage. Only at night (before the dance) and outside conversations.</summary>
    public class DanceStage : MonoBehaviour, IInteractable
    {
        [SerializeField] private DanceMinigame _dance;

        public Vector3 PromptPosition => transform.position + Vector3.up * 1.6f;

        public string GetInteractPrompt() => "Dance";

        public bool CanInteract(GameObject interactor)
        {
            GameManager game = GameManager.Instance;
            bool night = game == null || !game.Flow.IsRunning || game.Flow.Phase == DayPhase.Night;
            return isActiveAndEnabled && _dance != null && night && !DanceMinigame.Dancing && !ConversationController.AnyOpen;
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;
            _dance.Begin(interactor != null ? interactor.GetComponentInParent<PlayerMovement>() : null);
        }

        public void SetInteractionFocus(bool focused) { }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.79f, 0.64f, 0.36f, 0.5f); // Old gold
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.05f, new Vector3(4f, 0.1f, 4f));
        }
    }
}
