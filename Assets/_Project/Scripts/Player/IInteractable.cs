// AI-assisted: Claude Code, 17.11.2026, interface for everything Sahra can use with E (Phase 2). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Player
{
    /// <summary>
    /// Talkable characters, ambient NPCs, hiding spots, knife hiding places, plan-check objects
    /// and soul embers implement this (technical_design.md 1.2).
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Text after "E: ", e.g. "Talk".</summary>
        string GetInteractPrompt();

        /// <summary>False hides the prompt and ignores E.</summary>
        bool CanInteract(GameObject interactor);

        /// <summary>Called when the player presses E while this is the focus.</summary>
        void Interact(GameObject interactor);

        /// <summary>Called when this becomes or stops being the focused target.</summary>
        void SetInteractionFocus(bool focused);

        /// <summary>Where the prompt floats (above the head or the object).</summary>
        Vector3 PromptPosition { get; }
    }
}
