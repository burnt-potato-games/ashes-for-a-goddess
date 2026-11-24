// AI-assisted: Claude Code, 24.11.2026, hiding spots (curtain, lattice screen, alcove): E to hide and E to leave; hidden, the guards don't see Sahra (Phase 10). Reviewed by: pending.
using System;
using Ashes.Player;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>
    /// P_HidingSpot. E: Hide moves Sahra to the hide point and stops her moving; E: Leave puts her back where
    /// she stood. While she hides, guards don't see her (GuardAI) and an EavesdropSpot next to it can play.
    /// </summary>
    public class HidingSpot : MonoBehaviour, IInteractable
    {
        [Tooltip("Where Sahra stands while hidden (behind the screen). Empty = this object.")]
        [SerializeField] private Transform _hidePoint;

        [SerializeField] private string _prompt = "Hide";

        private PlayerMovement _player;
        private Vector3 _returnPosition;
        private Quaternion _returnRotation;

        /// <summary>The spot Sahra hides in now, or null.</summary>
        public static HidingSpot Current { get; private set; }

        public static bool SahraHidden => Current != null;

        /// <summary>(spot, hidden) when Sahra enters or leaves a spot.</summary>
        public static event Action<HidingSpot, bool> HiddenChanged;

        public Vector3 PromptPosition => transform.position + Vector3.up * 1.4f;

        public string GetInteractPrompt() => Current == this ? "Leave" : _prompt;

        public bool CanInteract(GameObject interactor)
        {
            return isActiveAndEnabled && (Current == null || Current == this) && !ConversationController.AnyOpen;
        }

        public void Interact(GameObject interactor)
        {
            if (Current == this) Leave();
            else if (Current == null) Enter(interactor);
        }

        public void SetInteractionFocus(bool focused) { }

        /// <summary>Takes Sahra out of whatever spot she is in (caught, chapter restart).</summary>
        public static void ReleaseAny()
        {
            if (Current != null) Current.Leave();
        }

        private void Enter(GameObject interactor)
        {
            _player = interactor != null ? interactor.GetComponentInParent<PlayerMovement>() : null;
            if (_player == null) return;
            _returnPosition = _player.transform.position;
            _returnRotation = _player.transform.rotation;
            Transform point = _hidePoint != null ? _hidePoint : transform;
            Vector3 look = transform.position - point.position;
            look.y = 0f;
            Move(point.position, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : point.rotation);
            _player.SetGameplayInputEnabled(false);
            Current = this;
            HiddenChanged?.Invoke(this, true);
        }

        private void Leave()
        {
            if (Current != this) return;
            Current = null;
            if (_player != null)
            {
                Move(_returnPosition, _returnRotation);
                _player.SetGameplayInputEnabled(true);
            }
            _player = null;
            HiddenChanged?.Invoke(this, false);
        }

        private void Move(Vector3 position, Quaternion rotation)
        {
            var controller = _player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            _player.transform.SetPositionAndRotation(position, rotation);
            if (controller != null) controller.enabled = true;
        }

        private void OnDisable()
        {
            if (Current == this) Leave();
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.79f, 0.64f, 0.36f, 0.6f); // Old gold
            Gizmos.DrawWireCube(transform.position + Vector3.up * 1f, new Vector3(1.2f, 2f, 0.3f));
            if (_hidePoint != null) Gizmos.DrawLine(transform.position, _hidePoint.position);
        }
    }
}
