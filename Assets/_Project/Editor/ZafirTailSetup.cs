// AI-assisted: Claude Code, 24.11.2026, sets up Zafir's Chapter 1 schedule in Palace (Merve 25.11): his practice, fountain and dance-floor spots, the knife spot (the ZafirTail object, kept where Merve put it) and the night audience around the dance floor (Phase 12). Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Core;
using Ashes.Gameplay;
using Ashes.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; Level &gt; Add Zafir Schedule (Palace). Run after Add Dance Stage. Safe to run again: keeps the
    /// ZafirTail object where it is (the knife spot) and rebuilds its spots and the "NightAudience" points.
    /// </summary>
    public static class ZafirTailSetup
    {
        private const string PalacePath = "Assets/_Project/Scenes/Palace.unity";
        private static readonly string[] Audience = { "Nura", "Aisha", "Idris", "Tariq" };

        [MenuItem("Ashes/Level/Add Zafir Schedule (Palace)")]
        public static void Run()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != PalacePath)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(PalacePath);
            }
            var npcs = new Dictionary<string, TalkableNPC>();
            foreach (TalkableNPC npc in Object.FindObjectsByType<TalkableNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!npcs.ContainsKey(npc.CharacterId)) npcs[npc.CharacterId] = npc;
            if (!npcs.TryGetValue("Zafir", out TalkableNPC zafir)) { Debug.LogError("[Ashes Zafir] No Zafir in Palace."); return; }
            DanceStage stage = Object.FindFirstObjectByType<DanceStage>();
            if (stage == null) { Debug.LogError("[Ashes Zafir] Run Ashes > Level > Add Dance Stage (Palace) first."); return; }

            // His day spot so far (by the fountain) becomes the "after meeting Nura" spot.
            Vector3 fountain = zafir.transform.position;
            Quaternion fountainRot = zafir.transform.rotation;
            foreach (NPCSpawnPoint point in Object.FindObjectsByType<NPCSpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (point.Character == zafir.gameObject && point.Phases.Includes(DayPhase.Day)) { fountain = point.transform.position; fountainRot = point.transform.rotation; break; }

            GameObject rootGo = GameObject.Find("ZafirTail");
            if (rootGo == null)
            {
                rootGo = new GameObject("ZafirTail");
                rootGo.transform.position = fountain;
                Debug.LogWarning("[Ashes Zafir] No ZafirTail object yet: the knife spot is at his fountain spot. Drag \"ZafirTail\" where the knife should be taken.");
            }
            Transform root = rootGo.transform;
            for (int i = root.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.GetChild(i).gameObject);
            ZafirTail tail = rootGo.GetComponent<ZafirTail>();
            if (tail == null) tail = rootGo.AddComponent<ZafirTail>();

            // Practice: beside Nura and Aisha in the dancers' area.
            Vector3 practice = fountain;
            if (npcs.TryGetValue("Nura", out TalkableNPC nura) && npcs.TryGetValue("Aisha", out TalkableNPC aisha))
            {
                Vector3 mid = (nura.transform.position + aisha.transform.position) * 0.5f;
                Vector3 side = Vector3.Cross(Vector3.up, Flat(aisha.transform.position - nura.transform.position));
                practice = mid + side * 1.6f;
            }
            Transform practiceT = Spot(root, "Zafir_Practice", practice, Quaternion.LookRotation(Flat(practice - fountain + Vector3.forward * 0.01f)));
            Transform fountainT = Spot(root, "Zafir_Fountain", fountain, fountainRot);
            Vector3 floor = stage.transform.position + stage.transform.right * 2.5f;
            Transform floorT = Spot(root, "Zafir_DanceFloor", floor, Quaternion.LookRotation(Flat(stage.transform.position - floor)));

            var so = new SerializedObject(tail);
            so.FindProperty("_zafir").objectReferenceValue = zafir;
            so.FindProperty("_practice").objectReferenceValue = practiceT;
            so.FindProperty("_fountain").objectReferenceValue = fountainT;
            so.FindProperty("_danceFloor").objectReferenceValue = floorT;
            so.FindProperty("_start").objectReferenceValue = floorT;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Night audience: Nura, Aisha, Idris and Tariq watch the dance from the hall side, facing the floor.
            GameObject oldAudience = GameObject.Find("NightAudience");
            if (oldAudience != null) Object.DestroyImmediate(oldAudience);
            Transform audience = new GameObject("NightAudience").transform;
            float[] angles = { -50f, -17f, 17f, 50f };
            for (int i = 0; i < Audience.Length; i++)
            {
                if (!npcs.TryGetValue(Audience[i], out TalkableNPC watcher)) continue;
                Vector3 p = stage.transform.position + Quaternion.Euler(0f, angles[i], 0f) * Flat(stage.transform.forward) * 5f;
                Transform pointT = Spot(audience, "Night_" + Audience[i], p, Quaternion.LookRotation(Flat(stage.transform.position - p)));
                NPCSpawnPoint point = pointT.gameObject.AddComponent<NPCSpawnPoint>();
                point.Configure(watcher.gameObject, 1, 1, DayPhaseMask.Night | DayPhaseMask.KeyScene);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = rootGo;
            Debug.Log("[Ashes Zafir] Schedule set: Zafir_Practice → Zafir_Fountain (after Nura) → Zafir_DanceFloor (night) → the ZafirTail spot (knife). NightAudience points added for Nura, Aisha, Idris, Tariq.");
        }

        private static Transform Spot(Transform parent, string name, Vector3 position, Quaternion rotation)
        {
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas)) position = hit.position;
            var t = new GameObject(name).transform;
            t.SetParent(parent, true);
            t.SetPositionAndRotation(position, rotation);
            return t;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }
    }
}
