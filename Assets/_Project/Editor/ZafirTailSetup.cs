// AI-assisted: Claude Code, 24.11.2026, places the Chapter 1 Zafir tail in Palace: starts by the dance floor, ends at Zafir's night spot by the fountain (Phase 12). Reviewed by: pending.
using Ashes.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>Ashes &gt; Level &gt; Add Zafir Tail (Palace). Run after Add Dance Stage. Safe to run again.</summary>
    public static class ZafirTailSetup
    {
        private const string PalacePath = "Assets/_Project/Scenes/Palace.unity";

        [MenuItem("Ashes/Level/Add Zafir Tail (Palace)")]
        public static void Run()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != PalacePath)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(PalacePath);
            }
            TalkableNPC zafir = null;
            foreach (TalkableNPC npc in Object.FindObjectsByType<TalkableNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (npc.CharacterId == "Zafir") { zafir = npc; break; }
            if (zafir == null) { Debug.LogError("[Ashes Tail] No Zafir (TalkableNPC with id Zafir) in Palace."); return; }
            DanceStage stage = Object.FindFirstObjectByType<DanceStage>();
            if (stage == null) Debug.LogWarning("[Ashes Tail] No DanceStage yet (run Ashes > Level > Add Dance Stage first); the start is placed at Zafir.");

            GameObject old = GameObject.Find("ZafirTail");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("ZafirTail");
            var start = new GameObject("TailStart").transform;
            start.SetParent(root.transform, false);
            Vector3 p = stage != null ? stage.transform.position + stage.transform.right * 3f : zafir.transform.position;
            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 4f, NavMesh.AllAreas)) p = hit.position;
            start.position = p;

            ZafirTail tail = root.AddComponent<ZafirTail>();
            var so = new SerializedObject(tail);
            so.FindProperty("_zafir").objectReferenceValue = zafir;
            so.FindProperty("_start").objectReferenceValue = start;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = root;
            Debug.Log("[Ashes Tail] ZafirTail placed: he starts at TailStart (by the dance floor) and walks to his night spot by the fountain.");
        }
    }
}
