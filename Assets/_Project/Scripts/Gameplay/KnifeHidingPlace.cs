// AI-assisted: Claude Code, 25.11.2026, Chapter 2 Do 1: a place in the Dancers' Quarters where Sahra can hide Zafir's knife before the afternoon-bell search (P_KnifeHidingPlace, Phase 13). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, the prompt reads "Hide The Knife" (polish list B7). Reviewed by: pending.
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

        public string GetInteractPrompt() => CanCheckNow(GameManager.Instance) ? "Check the " + _placeName : "Hide The Knife"; // Merve 14.12: without the place in brackets

        private bool IsHerPlace(GameManager game) => game != null && game.State.Ch2HidingPlace == _rank + ":" + _placeName;

        // After the search: Sahra checks her own hiding place once (Merve 25.11).
        private bool CanCheckNow(GameManager game)
        {
            return game != null && game.Flow.IsRunning && game.Flow.Chapter == KnifeRules.Chapter && game.Flow.Phase == DayPhase.Day
                   && KnifeRules.CanCheck(game.HasFlag(KnifeRules.SearchFlag), IsHerPlace(game), game.HasFlag(KnifeRules.CheckedFlag));
        }

        public bool CanInteract(GameObject interactor)
        {
            GameManager game = GameManager.Instance;
            if (!isActiveAndEnabled || game == null || !game.Flow.IsRunning || ConversationController.AnyOpen) return false;
            if (CanCheckNow(game)) return true;
            // Merve 25.11: only once Nura has told Sahra about the search (the chapter intro is done).
            return KnifeRules.CanHide(game.Flow.Chapter, game.Flow.Phase == DayPhase.Day, game.HasFlag(game.Flow.Info.IntroFlag),
                                      game.HasFlag(KnifeRules.SearchFlag), !string.IsNullOrEmpty(game.State.Ch2HidingPlace));
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;
            GameManager game = GameManager.Instance;
            if (CanCheckNow(game))
            {
                game.SetFlag(KnifeRules.CheckedFlag);
                ToastView.Show(KnifeRules.EmptyLine);
                if (DayNightManager.Instance != null) DayNightManager.Instance.SetGoalOverride(KnifeRules.AfterCheckGoal);
                return;
            }
            game.State.Ch2HidingPlace = _rank + ":" + _placeName;
            Ashes.Audio.Sfx.At(Ashes.Audio.SoundIds.KnifeHide, transform.position);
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
