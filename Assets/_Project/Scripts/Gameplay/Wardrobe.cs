// AI-assisted: Claude Code, 25.11.2026, the wardrobe in Sahra's room (Merve 25.11): E: Change clothes opens the choose screen (08.12) and swaps the dress behind a short fade, saved in the save file, any time she is not being chased (Phase 13). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
using System.Collections;
using Ashes.Core;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.Gameplay
{
    /// <summary>P_Wardrobe in the Dancers' Quarters.</summary>
    public class Wardrobe : MonoBehaviour, IInteractable
    {
        private bool _changing;
        private Image _black;

        public Vector3 PromptPosition => transform.position + Vector3.up * 1.8f;

        public string GetInteractPrompt() => "Change clothes";

        public bool CanInteract(GameObject interactor)
        {
            if (!isActiveAndEnabled || _changing) return false;
            SahraOutfits outfits = interactor != null ? interactor.GetComponentInParent<SahraOutfits>() : null;
            if (outfits == null || outfits.OwnedNow < 2) return false;
            float suspicion = SuspicionMeter.Instance != null ? SuspicionMeter.Instance.Value : 0f;
            return OutfitRules.CanChange(suspicion, ZafirTail.Active, DanceMinigame.Dancing, ConversationController.AnyOpen);
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;
            StartCoroutine(Change(interactor.GetComponentInParent<SahraOutfits>(), interactor.GetComponentInParent<PlayerMovement>()));
        }

        public void SetInteractionFocus(bool focused) { }

        private IEnumerator Change(SahraOutfits outfits, PlayerMovement player)
        {
            _changing = true;
            if (player != null) player.SetGameplayInputEnabled(false);
            GameManager game = GameManager.Instance;
            int wearing = game != null ? game.State.Outfit : 0, next = -2;
            PlayerInputRouter router = FindFirstObjectByType<PlayerInputRouter>();
            InputMode before = router != null ? router.Mode : InputMode.Exploration;
            if (router != null) router.SetMode(InputMode.None); // the mouse is free, Esc is the screen's
            var names = new string[outfits.Count];
            for (int i = 0; i < names.Length; i++) names[i] = outfits.NameOf(i);
            Ashes.Audio.Sfx.At(Ashes.Audio.SoundIds.WardrobeOpen, transform.position);
            WardrobeView.Open(names, outfits.OwnedNow, wearing, choice => next = choice);
            while (next == -2)
            {
                if (!WardrobeView.IsOpen) next = -1;
                yield return null;
            }
            Ashes.Audio.Sfx.At(Ashes.Audio.SoundIds.WardrobeClose, transform.position);
            if (next < 0 || next == wearing)
            {
                yield return new WaitForSecondsRealtime(0.15f); // the same key doesn't also open the pause menu or the wardrobe again
                if (router != null) router.SetMode(before);
                if (player != null) player.SetGameplayInputEnabled(true);
                _changing = false;
                yield break;
            }
            yield return Fade(0f, 1f, 0.35f);
            if (router != null) router.SetMode(before);
            if (player != null) player.SetGameplayInputEnabled(false);
            if (game != null) game.State.Outfit = next;
            outfits.Show(next);
            Ashes.Audio.Sfx.Play(Ashes.Audio.SoundIds.OutfitChange);
            yield return new WaitForSeconds(0.3f);
            yield return Fade(1f, 0f, 0.35f);
            ToastView.Show("You put on " + outfits.NameOf(next) + ".");
            if (player != null) player.SetGameplayInputEnabled(true);
            _changing = false;
        }

        private IEnumerator Fade(float from, float to, float seconds)
        {
            if (_black == null)
            {
                var go = new GameObject("WardrobeFade", typeof(RectTransform), typeof(Canvas), typeof(Image));
                go.transform.SetParent(transform, false);
                var canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 50;
                _black = go.GetComponent<Image>();
                _black.raycastTarget = false;
            }
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                _black.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            _black.color = new Color(0f, 0f, 0f, to);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.79f, 0.64f, 0.36f, 0.6f);
            Gizmos.DrawWireCube(transform.position + Vector3.up, new Vector3(1.2f, 2f, 0.6f));
        }
    }
}
