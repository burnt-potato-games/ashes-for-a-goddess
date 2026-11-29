// AI-assisted: Claude Code, 25.11.2026, Chapter 4 in Palace (level-design §7): the midnight tail from the Dancers' Quarters to the City Gate (being seen restarts it), the practice room meeting for the knife scene, and the night guard at the City Gate (Phase 13). Reviewed by: pending.
using Ashes.Gameplay;
using Ashes.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>Ashes &gt; Level &gt; Set Up Chapter 4 (Palace). Run after Add Zafir Schedule. Safe to run again (replaces "ZafirTail_Ch4").</summary>
    public static class Chapter4Setup
    {
        private const string PalacePath = "Assets/_Project/Scenes/Palace.unity";

        [MenuItem("Ashes/Level/Set Up Chapter 4 (Palace)")]
        public static void Run()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != PalacePath)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(PalacePath);
            }
            ZafirTail first = null;
            foreach (ZafirTail t in Object.FindObjectsByType<ZafirTail>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == "ZafirTail") first = t;
            Transform practice = first != null ? first.transform.Find("Zafir_Practice") : null;
            if (practice == null) { Debug.LogError("[Ashes Ch4] Run Ashes > Level > Add Zafir Schedule first (the practice room spot)."); return; }
            TalkableNPC zafir = (TalkableNPC)new SerializedObject(first).FindProperty("_zafir").objectReferenceValue;

            // The City Gate: a locked door named like a gate, else past Captain Idris.
            Vector3 gate = practice.position + Vector3.forward * 30f;
            foreach (LockedDoor door in Object.FindObjectsByType<LockedDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (door.name.ToLowerInvariant().Contains("gate")) { gate = door.transform.position; break; }
            GameObject idris = GameObject.Find("P_Idris");
            if (idris != null && gate == practice.position + Vector3.forward * 30f) gate = idris.transform.position + idris.transform.forward * 8f;
            if (NavMesh.SamplePosition(gate, out NavMeshHit hit, 8f, NavMesh.AllAreas)) gate = hit.position;

            GameObject old = GameObject.Find("ZafirTail_Ch4");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("ZafirTail_Ch4");
            root.transform.position = gate; // the tail ends here: the king's rider at the City Gate
            Transform start = Child(root.transform, "TailStart_DancersQuarters", practice.position, practice.rotation);
            Transform meetZafir = Child(root.transform, "Meet_Zafir_PracticeRoom", practice.position, practice.rotation);
            Transform meetSahra = Child(root.transform, "Meet_Sahra_PracticeRoom", practice.position + practice.forward * 1.4f,
                Quaternion.LookRotation(-practice.forward));

            ZafirTail tail = root.AddComponent<ZafirTail>();
            var so = new SerializedObject(tail);
            so.FindProperty("_zafir").objectReferenceValue = zafir;
            so.FindProperty("_start").objectReferenceValue = start;
            so.FindProperty("_chapter").intValue = 4;
            so.FindProperty("_takeKnife").boolValue = false;
            so.FindProperty("_seenFails").boolValue = true;
            so.FindProperty("_startLine").stringValue = "The midnight bell. Zafir slips out of the Dancers' Quarters. Follow him, unseen.";
            so.FindProperty("_arriveLine").stringValue = "At the City Gate, Zafir hands a sealed letter to the king's rider. Royal wax.";
            so.FindProperty("_meetZafir").objectReferenceValue = meetZafir;
            so.FindProperty("_meetSahra").objectReferenceValue = meetSahra;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Level-design §7: an extra guard at the City Gate at night.
            GameObject template = GameObject.Find("P_Guard_Centre");
            if (template == null) template = GameObject.Find("P_Guard_Throne");
            if (template != null)
            {
                GameObject guard = Object.Instantiate(template, root.transform);
                guard.name = "P_Guard_Ch4_CityGate";
                Vector3 post = gate + Vector3.right * 2.5f;
                if (NavMesh.SamplePosition(post, out NavMeshHit postHit, 4f, NavMesh.AllAreas)) post = postHit.position;
                Transform postPoint = Child(root.transform, "Post_Ch4_CityGate", post, Quaternion.LookRotation(Vector3.ProjectOnPlane(practice.position - post, Vector3.up).normalized + Vector3.forward * 0.001f));
                guard.transform.SetPositionAndRotation(postPoint.position, postPoint.rotation);
                var gso = new SerializedObject(guard.GetComponent<GuardAI>());
                SerializedProperty route = gso.FindProperty("_route");
                route.arraySize = 1;
                route.GetArrayElementAtIndex(0).FindPropertyRelative("Point").objectReferenceValue = postPoint;
                route.GetArrayElementAtIndex(0).FindPropertyRelative("Wait").floatValue = 0f;
                gso.FindProperty("_onlyChapter").intValue = 4;
                gso.FindProperty("_offDutyFlag").stringValue = "";
                gso.ApplyModifiedPropertiesWithoutUndo();
            }

            // Merve 25.11: Omar's morning visit at Sahra's door (the player's chapter spawn), then back to his place.
            TalkableNPC omar = null;
            foreach (TalkableNPC npc in Object.FindObjectsByType<TalkableNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (npc.CharacterId == "Omar") omar = npc;
            PlayerSpawnPoint room = PlayerSpawnPoint.For(4);
            if (omar != null && room != null)
            {
                Vector3 door = room.transform.position + room.transform.forward * 2f;
                if (NavMesh.SamplePosition(door, out NavMeshHit doorHit, 3f, NavMesh.AllAreas)) door = doorHit.position;
                Transform visitSpot = Child(root.transform, "Ch4_OmarVisit", door, Quaternion.LookRotation(-room.transform.forward));
                NpcVisit visit = visitSpot.gameObject.AddComponent<NpcVisit>();
                var vso = new SerializedObject(visit);
                vso.FindProperty("_visitor").objectReferenceValue = omar;
                vso.FindProperty("_spot").objectReferenceValue = visitSpot;
                vso.ApplyModifiedPropertiesWithoutUndo();
            }
            else Debug.LogWarning("[Ashes Ch4] No Omar or no player spawn point; Omar's morning visit not placed.");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = root;
            Debug.Log("[Ashes Ch4] Chapter 4 tail: Dancers' Quarters → City Gate (ZafirTail_Ch4 = the gate), meeting in the practice room, City Gate night guard.");
        }

        private static Transform Child(Transform parent, string name, Vector3 position, Quaternion rotation)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, true);
            t.SetPositionAndRotation(position, rotation);
            return t;
        }
    }
}
