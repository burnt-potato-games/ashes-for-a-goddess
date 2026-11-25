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

        [Tooltip("After the dance Sahra may stay around the floor (she just performed): guards ignore her within this radius.")]
        [SerializeField, Min(0f)] private float _safeRadius = 14f;

        [Tooltip("Seconds after the dance before any guard watches again.")]
        [SerializeField, Min(0f)] private float _graceSeconds = 4f;

        private static DanceStage _instance;
        private static float _graceUntil;

        public Vector3 PromptPosition => transform.position + Vector3.up * 1.6f;

        /// <summary>
        /// Merve 24.11: after the dance the throne guard caught her at once. Right after the dance, and while she stays
        /// near the floor, the guards leave the dancer alone; she is only watched once she slips away (to tail Zafir).
        /// </summary>
        public static bool PerformerExcused(Vector3 sahra, Vector3 guard)
        {
            if (Time.time < _graceUntil) return true;
            if (_instance == null) return false;
            Vector3 floor = _instance.transform.position;
            // Guards of the Throne Hall never hunt the King's dancer at night; she is also free near the floor.
            return StealthRules.WithinRadius(floor, guard, _instance._safeRadius) || StealthRules.WithinRadius(floor, sahra, _instance._safeRadius);
        }

        private void OnEnable()
        {
            _instance = this;
            DanceMinigame.Finished += OnDanceFinished;
        }

        private void OnDisable()
        {
            DanceMinigame.Finished -= OnDanceFinished;
            if (_instance == this) _instance = null;
        }

        private void OnDanceFinished(DanceOutcome outcome) => _graceUntil = Time.time + _graceSeconds;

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
