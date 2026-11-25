// AI-assisted: Claude Code, 25.11.2026, places Chapter 2's 3 knife hiding places in the Dancers' Quarters (costume chest = obvious, loose tile = fair, brazier screen = best, level-design §5) and the search object (Phase 13; placeholders Merve moves). Reviewed by: pending.
using Ashes.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>Ashes &gt; Level &gt; Add Chapter 2 Knife Hiding Places (Palace). Safe to run again (replaces "Chapter2Knife").</summary>
    public static class KnifeSetup
    {
        private const string PalacePath = "Assets/_Project/Scenes/Palace.unity";

        [MenuItem("Ashes/Level/Add Chapter 2 Knife Hiding Places (Palace)")]
        public static void Run()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != PalacePath)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(PalacePath);
            }
            ZafirTail tail = Object.FindFirstObjectByType<ZafirTail>();
            Transform practice = tail != null ? tail.transform.Find("Zafir_Practice") : null;
            if (practice == null) { Debug.LogError("[Ashes Knife] Run Ashes > Level > Add Zafir Schedule first (the practice room spot)."); return; }

            GameObject old = GameObject.Find("Chapter2Knife");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("Chapter2Knife").transform;
            Vector3 c = practice.position;
            Place(root, "P_KnifeHidingPlace_Chest", c + practice.right * 2.5f, HidingRank.Obvious, "costume chest");
            Place(root, "P_KnifeHidingPlace_Tile", c - practice.right * 2.5f, HidingRank.Fair, "loose tile");
            Place(root, "P_KnifeHidingPlace_Brazier", c - practice.forward * 3f, HidingRank.Best, "brazier screen");
            var search = new GameObject("P_KnifeSearch");
            search.transform.SetParent(root, false);
            search.AddComponent<KnifeSearch>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = root.gameObject;
            Debug.Log("[Ashes Knife] 3 hiding places placed around the practice room spot (under Chapter2Knife); move them onto real props.");
        }

        private static void Place(Transform root, string name, Vector3 position, HidingRank rank, string placeName)
        {
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas)) position = hit.position;
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = position;
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.5f, 0f);
            trigger.size = new Vector3(1.2f, 1f, 1.2f);
            KnifeHidingPlace place = go.AddComponent<KnifeHidingPlace>();
            var so = new SerializedObject(place);
            so.FindProperty("_rank").enumValueIndex = (int)rank;
            so.FindProperty("_placeName").stringValue = placeName;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
