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
        public static void Run() => Run(2);

        [MenuItem("Ashes/Level/Copy Chapter 1 Spots To Chapter 3 (Palace)")]
        public static void Run3() => Run(3);

        [MenuItem("Ashes/Level/Copy Chapter 1 Spots To Chapter 4 (Palace)")]
        public static void Run4() => Run(4);

        public static void Run(int chapter)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != PalacePath)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(PalacePath);
            }
            GameObject old = GameObject.Find("Chapter" + chapter + "Spots");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("Chapter" + chapter + "Spots").transform;

            GameObject tailGo = GameObject.Find("ZafirTail");
            ZafirTail tail = tailGo != null ? tailGo.GetComponent<ZafirTail>() : null;
            GameObject zafir = null;
            foreach (TalkableNPC npc in Object.FindObjectsByType<TalkableNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (npc.CharacterId == "Zafir") zafir = npc.gameObject;

            int copied = 0;
            var points = new List<NPCSpawnPoint>(Object.FindObjectsByType<NPCSpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            foreach (NPCSpawnPoint point in points)
            {
                if (point.Character == null || point.Character == zafir || point.FromChapter > 1 || point.ToChapter != 1) continue;
                Add(root, point.Character, point.transform.position, point.transform.rotation, point.Phases, "Ch" + chapter + "_" + point.name, chapter);
                copied++;
            }

            // Zafir in Chapter 2: practice room by day and for the rehearsal (key scene), the dance floor at night.
            if (zafir != null && tail != null)
            {
                Transform practice = tail.transform.Find("Zafir_Practice");
                Transform floor = tail.transform.Find("Zafir_DanceFloor");
                Transform fountain = tail.transform.Find("Zafir_Fountain");
                // Chapter 2: the rehearsal is in the practice room; Chapter 3: late night by the fountain.
                Transform late = chapter == 3 ? fountain : practice;
                if (practice != null) Add(root, zafir, practice.position, practice.rotation, DayPhaseMask.Day, "Ch" + chapter + "_Zafir_PracticeRoom", chapter);
                if (floor != null) Add(root, zafir, floor.position, floor.rotation, DayPhaseMask.Night, "Ch" + chapter + "_Zafir_DanceFloor", chapter);
                if (late != null) Add(root, zafir, late.position, late.rotation, DayPhaseMask.KeyScene | DayPhaseMask.Ending, "Ch" + chapter + "_Zafir_KeyScene", chapter);
            }
            else Debug.LogWarning("[Ashes Spots] Run Ashes > Level > Add Zafir Schedule first for Zafir's Chapter 2 spots.");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = root.gameObject;
            Debug.Log("[Ashes Spots] Copied " + copied + " Chapter 1 spawn points to Chapter " + chapter + " and added Zafir's spots.");
        }

        private static void Add(Transform root, GameObject character, Vector3 position, Quaternion rotation, DayPhaseMask phases, string name, int chapter)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.AddComponent<NPCSpawnPoint>().Configure(character, chapter, chapter, phases);
        }
    }
}
