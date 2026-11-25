// AI-assisted: Claude Code, 25.11.2026, Chapter 3 in Palace (level-design §6): Vashir becomes talkable for his audience, the private dance floor in the King's Chamber, the Throne Hall floor skips Chapters 3 and 6 (Phase 13). Reviewed by: pending.
using Ashes.Gameplay;
using Ashes.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>Ashes &gt; Level &gt; Set Up Chapter 3 (Palace). Run after Add Dance Stage. Safe to run again.</summary>
    public static class Chapter3Setup
    {
        private const string PalacePath = "Assets/_Project/Scenes/Palace.unity";

        [MenuItem("Ashes/Level/Set Up Chapter 3 (Palace)")]
        public static void Run()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != PalacePath)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(PalacePath);
            }

            // Vashir: talkable from Chapter 3 (his audience); silent in chapters without a scene for him.
            GameObject vashir = GameObject.Find("P_Vashir");
            if (vashir != null)
            {
                if (!vashir.TryGetComponent(out TalkableNPC talk)) talk = vashir.AddComponent<TalkableNPC>();
                var so = new SerializedObject(talk);
                so.FindProperty("_displayName").stringValue = "King Vashir";
                so.FindProperty("_characterId").stringValue = "Vashir";
                so.FindProperty("_sceneId").stringValue = "Ch3_VashirAudience";
                so.FindProperty("_usesLLM").boolValue = true;
                so.FindProperty("_promptHeight").floatValue = 2.4f;
                so.FindProperty("_unavailableLine").stringValue = "";
                so.FindProperty("_silentWithoutScene").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                bool hasTrigger = false;
                foreach (Collider c in vashir.GetComponentsInChildren<Collider>()) hasTrigger |= c.isTrigger;
                if (!hasTrigger)
                {
                    var trigger = vashir.AddComponent<SphereCollider>();
                    trigger.isTrigger = true;
                    trigger.center = new Vector3(0f, 1f, 0f);
                    trigger.radius = 1.5f;
                }
            }
            else Debug.LogWarning("[Ashes Ch3] No P_Vashir in Palace.");

            // The Throne Hall floor is not used in Chapters 3 and 6 (private dances in the King's Chamber).
            DanceStage hall = null;
            foreach (DanceStage s in Object.FindObjectsByType<DanceStage>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (s.name == "DanceStage") hall = s;
            if (hall == null) { Debug.LogError("[Ashes Ch3] Run Ashes > Level > Add Dance Stage (Palace) first."); return; }
            var hallSo = new SerializedObject(hall);
            SerializedProperty except = hallSo.FindProperty("_exceptChapters");
            except.arraySize = 2;
            except.GetArrayElementAtIndex(0).intValue = 3;
            except.GetArrayElementAtIndex(1).intValue = 6;
            hallSo.ApplyModifiedPropertiesWithoutUndo();

            // The King's Chamber floor: a copy of the Throne Hall stage in the middle of the restricted room.
            GameObject oldPrivate = GameObject.Find("DanceStage_KingsChamber");
            if (oldPrivate != null) Object.DestroyImmediate(oldPrivate);
            RestrictedZone chamber = Object.FindFirstObjectByType<RestrictedZone>();
            Vector3 spot = chamber != null && chamber.TryGetComponent(out Collider box) ? box.bounds.center : hall.transform.position + Vector3.up * 9f;
            if (NavMesh.SamplePosition(spot, out NavMeshHit hit, 6f, NavMesh.AllAreas)) spot = hit.position;
            GameObject privateStage = Object.Instantiate(hall.gameObject);
            privateStage.name = "DanceStage_KingsChamber";
            privateStage.transform.position = spot;
            var privSo = new SerializedObject(privateStage.GetComponent<DanceStage>());
            privSo.FindProperty("_onlyChapter").intValue = 3;
            privSo.FindProperty("_exceptChapters").arraySize = 0;
            privSo.FindProperty("_safeRadius").floatValue = 10f;
            privSo.ApplyModifiedPropertiesWithoutUndo();
            if (chamber == null) Debug.LogWarning("[Ashes Ch3] No RestrictedZone (King's Chamber) found; drag DanceStage_KingsChamber into the chamber.");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = privateStage;
            Debug.Log("[Ashes Ch3] Vashir talkable (audience), King's Chamber dance floor placed, Throne Hall floor skips Chapters 3 and 6.");
        }
    }
}
