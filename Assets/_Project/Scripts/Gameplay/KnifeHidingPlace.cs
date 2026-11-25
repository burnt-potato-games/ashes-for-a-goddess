// AI-assisted: Claude Code, 25.11.2026, Chapter 2 Do 1: a place in the Dancers' Quarters where Sahra can hide Zafir's knife before the afternoon-bell search (P_KnifeHidingPlace, Phase 13). Reviewed by: pending.
using Ashes.Core;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;

namespace Ashes.Gameplay
{
    public class KnifeHidingPlace : MonoBehaviour, IInteractable
    {
        [SerializeField] private HidingRank _rank = HidingRank.Fair;
        [Tooltip("Shown in the prompt and the search line, e.g. \"loose tile\".")]
        [SerializeField] private string _placeName = "loose tile";

        public Vector3 PromptPosition => transform.position + Vector3.up * 1.2f;

        public string GetInteractPrompt() => "Hide the knife (" + _placeName + ")";

        public bool CanInteract(GameObject interactor)
        {
            GameManager game = GameManager.Instance;
            if (!isActiveAndEnabled || game == null || !game.Flow.IsRunning || ConversationController.AnyOpen) return false;
            // Merve 25.11: only once Nura has told Sahra about the search (the chapter intro is done).
            return KnifeRules.CanHide(game.Flow.Chapter, game.Flow.Phase == DayPhase.Day, game.HasFlag(game.Flow.Info.IntroFlag),
                                      game.HasFlag(KnifeRules.SearchFlag), !string.IsNullOrEmpty(game.State.Ch2HidingPlace));
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;
            GameManager game = GameManager.Instance;
            game.State.Ch2HidingPlace = _rank + ":" + _placeName;
            ToastView.Show("You hide Zafir's knife in the " + _placeName + ". Now act natural.");
            Debug.Log("[Ashes Knife] Hidden: " + _rank + " (" + _placeName + ")");
        }

        public void SetInteractionFocus(bool focused) { }

        private void OnDrawGizmos()
        {
            Gizmos.color = _rank == HidingRank.Best ? new Color(0.4f, 0.8f, 0.4f) : _rank == HidingRank.Fair ? new Color(0.9f, 0.8f, 0.3f) : new Color(0.9f, 0.4f, 0.3f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.3f, new Vector3(0.6f, 0.6f, 0.6f));
        }
    }
}
