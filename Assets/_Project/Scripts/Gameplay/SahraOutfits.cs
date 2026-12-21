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

        /// <summary>The king's gift dress (the third outfit) is hers from Omar's visit in Chapter 4 on.</summary>
        public const int DressesAtStart = 2;
        public const string SilksFlag = "anklet_on"; // the visit's story flag (its old name, kept for saves)

        public static int Owned(int count, bool hasSilks) => hasSilks ? count : System.Math.Min(count, DressesAtStart);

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

        private void Awake()
        {
#if UNITY_EDITOR
            RestoreBodies();
#endif
            foreach (GameObject outfit in _outfits)
                if (outfit != null && outfit.GetComponent<Characters.GownWalk>() != null)
                    outfit.AddComponent<SahraGown>();
        }

#if UNITY_EDITOR
        // AI-assisted: Codex, 19.12.2026, restore original VRM triangles on play and build copies. Reviewer: pending.

        public void RestoreBodies()
        {
            foreach (GameObject outfit in _outfits)
            {
                if (outfit == null) continue;
                foreach (var renderer in outfit.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    Mesh cut = renderer.sharedMesh;
                    if (cut == null || !cut.name.EndsWith("_LegsHidden")) continue;
                    string path = UnityEditor.AssetDatabase.GetAssetPath(cut).Replace("_LegsHidden.asset", ".vrm");
                    var source = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (source == null) throw new System.InvalidOperationException("Missing original outfit " + path);
                    foreach (var part in source.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        Mesh full = part.sharedMesh;
                        if (part.name != renderer.name || full == null || full.vertexCount != cut.vertexCount ||
                            full.subMeshCount != cut.subMeshCount || full.bindposeCount != cut.bindposeCount) continue;
                        renderer.sharedMesh = full;
                        Debug.Log("[Ashes Outfit] Restored " + path + " on " + outfit.name);
                        break;
                    }
                    if (renderer.sharedMesh == cut)
                        throw new System.InvalidOperationException("No matching body mesh in " + path);
                }
            }
        }
#endif

        /// <summary>Outfits she owns now.</summary>
        public int OwnedNow
        {
            get
            {
                GameManager game = GameManager.Instance;
                return OutfitRules.Owned(Count, game != null && (game.HasFlag(OutfitRules.SilksFlag) || (game.Flow.IsRunning && game.Flow.Chapter > 4)));
            }
        }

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
            // Shows in the Console during Play which body is worn.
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

#if UNITY_EDITOR
    // The callback modifies only Unity's temporary scene copy, so the original meshes ship in the player.
    public sealed class SahraBodyBuildProcessor : UnityEditor.Build.IProcessSceneWithReport
    {
        public int callbackOrder => 0;
        public void OnProcessScene(UnityEngine.SceneManagement.Scene scene, UnityEditor.Build.Reporting.BuildReport report)
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var outfits in root.GetComponentsInChildren<SahraOutfits>(true))
                    outfits.RestoreBodies();
        }
    }
#endif
}
