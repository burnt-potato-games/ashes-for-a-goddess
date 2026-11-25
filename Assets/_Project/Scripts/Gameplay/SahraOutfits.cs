// AI-assisted: Claude Code, 25.11.2026, Sahra's outfits (Merve 25.11: two dresses from Tuana, a wardrobe in her room): the outfit models on the player, the one shown follows the save; the wardrobe changes it (Phase 13). Reviewed by: pending.
using System.Collections;
using Ashes.Core;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;

namespace Ashes.Gameplay
{
    public static class OutfitRules
    {
        /// <summary>The next outfit in the list (wraps around).</summary>
        public static int Next(int current, int count) => count <= 0 ? 0 : (Mathf.Clamp(current, 0, count - 1) + 1) % count;

        /// <summary>An outfit index the player has (a broken save falls back to the first dress).</summary>
        public static int Valid(int index, int count) => index >= 0 && index < count ? index : 0;

        /// <summary>Changing clothes only when nothing is chasing her: no Suspicion, no tail, no dance, no conversation.</summary>
        public static bool CanChange(float suspicion, bool tailActive, bool dancing, bool talking) => suspicion <= 0f && !tailActive && !dancing && !talking;
    }

    /// <summary>On P_Sahra: one child model per outfit (Model = dress 1, Model_Dress2 = dress 2...).</summary>
    public class SahraOutfits : MonoBehaviour
    {
        [SerializeField] private GameObject[] _outfits = new GameObject[0];
        [SerializeField] private string[] _names = { "first dress", "second dress" };

        public int Count => _outfits.Length;

        public string NameOf(int index) => index >= 0 && index < _names.Length ? _names[index] : "dress " + (index + 1);

        private IEnumerator Start()
        {
            while (GameManager.Instance == null) yield return null;
            GameManager.Instance.Flow.ChapterStarted += _ => Show(GameManager.Instance.State.Outfit);
            Show(GameManager.Instance.State.Outfit);
        }

        /// <summary>Shows one outfit and points the movement, talk and grounding at its body.</summary>
        public void Show(int index)
        {
            if (_outfits.Length == 0) return;
            index = OutfitRules.Valid(index, _outfits.Length);
            for (int i = 0; i < _outfits.Length; i++) if (_outfits[i] != null) _outfits[i].SetActive(i == index);
            GameObject body = _outfits[index];
            if (body == null) return;
            // Shows in the Console during Play which body is worn (the long dress uses a mesh with the legs hidden).
            foreach (SkinnedMeshRenderer smr in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr.name.StartsWith("Body") && smr.sharedMesh != null)
                    Debug.Log("[Ashes Outfit] Wearing " + NameOf(index) + " (" + body.name + "), body mesh " + smr.sharedMesh.name +
                              (smr.sharedMesh.name.EndsWith("_LegsHidden") ? ": legs hidden under the dress" : ""));
            Animator animator = body.GetComponent<Animator>();
            if (TryGetComponent(out PlayerMovement movement)) movement.SetAnimator(animator);
            if (TryGetComponent(out CharacterTalkAnimation talk)) talk.SetAnimator(animator);
            if (TryGetComponent(out StepSmoothing steps)) steps.SetGroundedModel(body.transform);
        }
    }
}
