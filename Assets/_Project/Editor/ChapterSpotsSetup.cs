// AI-assisted: Claude Code, 25.11.2026, Phase 13 start: copies every Chapter-1-only NPC spawn point to Chapter 2 and gives Zafir his Chapter 2 spots (practice room by day and for the rehearsal, the dance floor at night), so Chapter 2 is playable before Merve places its own spots. Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Core;
using Ashes.Gameplay;
using Ashes.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>Ashes &gt; Level &gt; Copy Chapter 1 Spots To Chapter 2 (Palace). Safe to run again (replaces "Chapter2Spots").</summary>
    public static class ChapterSpotsSetup
    {
        private const string PalacePath = "Assets/_Project/Scenes/Palace.unity";

        [MenuItem("Ashes/Level/Copy Chapter 1 Spots To Chapter 2 (Palace)")]
        public static void Run()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != PalacePath)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(PalacePath);
            }
            GameObject old = GameObject.Find("Chapter2Spots");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("Chapter2Spots").transform;

            ZafirTail tail = Object.FindFirstObjectByType<ZafirTail>();
            GameObject zafir = null;
            foreach (TalkableNPC npc in Object.FindObjectsByType<TalkableNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (npc.CharacterId == "Zafir") zafir = npc.gameObject;

            int copied = 0;
            var points = new List<NPCSpawnPoint>(Object.FindObjectsByType<NPCSpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            foreach (NPCSpawnPoint point in points)
            {
                if (point.Character == null || point.Character == zafir || point.FromChapter > 1 || point.ToChapter != 1) continue;
                Add(root, point.Character, point.transform.position, point.transform.rotation, point.Phases, "Ch2_" + point.name);
                copied++;
            }

            // Zafir in Chapter 2: practice room by day and for the rehearsal (key scene), the dance floor at night.
            if (zafir != null && tail != null)
            {
                Transform practice = tail.transform.Find("Zafir_Practice");
                Transform floor = tail.transform.Find("Zafir_DanceFloor");
                if (practice != null) Add(root, zafir, practice.position, practice.rotation, DayPhaseMask.Day | DayPhaseMask.KeyScene | DayPhaseMask.Ending, "Ch2_Zafir_PracticeRoom");
                if (floor != null) Add(root, zafir, floor.position, floor.rotation, DayPhaseMask.Night, "Ch2_Zafir_DanceFloor");
            }
            else Debug.LogWarning("[Ashes Spots] Run Ashes > Level > Add Zafir Schedule first for Zafir's Chapter 2 spots.");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = root.gameObject;
            Debug.Log("[Ashes Spots] Copied " + copied + " Chapter 1 spawn points to Chapter 2 (under Chapter2Spots) and added Zafir's Chapter 2 spots.");
        }

        private static void Add(Transform root, GameObject character, Vector3 position, Quaternion rotation, DayPhaseMask phases, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.AddComponent<NPCSpawnPoint>().Configure(character, 2, 2, phases);
        }
    }
}
