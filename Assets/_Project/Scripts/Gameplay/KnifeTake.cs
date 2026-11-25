// AI-assisted: Claude Code, 24.11.2026, "E: Take his knife" on Zafir's back at the fountain (Chapter 1 Do 2, Phase 12); added at runtime by ZafirTail. Reviewed by: pending.
using Ashes.Player;
using UnityEngine;

namespace Ashes.Gameplay
{
    public class KnifeTake : MonoBehaviour, IInteractable
    {
        public ZafirTail Owner { get; set; }

        public Vector3 PromptPosition => transform.position + Vector3.up * 0.8f;

        public string GetInteractPrompt() => "Take his knife";

        public bool CanInteract(GameObject interactor) => Owner != null && ZafirTail.AtFountain && !ConversationController.AnyOpen;

        public void Interact(GameObject interactor)
        {
            if (CanInteract(interactor)) Owner.TakeKnife();
        }

        public void SetInteractionFocus(bool focused) { }
    }
}
