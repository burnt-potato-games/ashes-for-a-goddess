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
            // The chamber has no NavMesh: stand the floor trigger on the chamber floor (it hung 3 m up at the zone's centre).
            else if (Physics.Raycast(spot + Vector3.up * 0.5f, Vector3.down, out RaycastHit floorHit, 10f, ~0, QueryTriggerInteraction.Ignore)) spot = floorHit.point;
            GameObject privateStage = Object.Instantiate(hall.gameObject);
            privateStage.name = "DanceStage_KingsChamber";
            privateStage.transform.position = spot;
            var privSo = new SerializedObject(privateStage.GetComponent<DanceStage>());
            privSo.FindProperty("_onlyChapter").intValue = 3;
            privSo.FindProperty("_exceptChapters").arraySize = 0;
            privSo.FindProperty("_safeRadius").floatValue = 10f;
            privSo.ApplyModifiedPropertiesWithoutUndo();
            if (chamber == null) Debug.LogWarning("[Ashes Ch3] No RestrictedZone (King's Chamber) found; drag DanceStage_KingsChamber into the chamber.");

            // Do 1: the door (the chamber's edge nearest the Throne Hall), a Chapter 3 guard on it, the scouting trigger.
            GameObject oldDo = GameObject.Find("Chapter3Do");
            if (oldDo != null) Object.DestroyImmediate(oldDo);
            var root = new GameObject("Chapter3Do").transform;
            Vector3 door = chamber != null && chamber.TryGetComponent(out Collider room) ? room.bounds.ClosestPoint(hall.transform.position) : spot;
            Vector3 outward = Vector3.ProjectOnPlane(hall.transform.position - door, Vector3.up).normalized;
            if (outward.sqrMagnitude < 0.01f) outward = Vector3.forward;
            Vector3 scoutPos = door + outward * 2.5f;
            if (NavMesh.SamplePosition(scoutPos, out NavMeshHit scoutHit, 6f, NavMesh.AllAreas)) scoutPos = scoutHit.position;
            var scout = new GameObject("P_DoorScout_KingsChamber");
            scout.transform.SetParent(root, false);
            scout.transform.position = scoutPos;
            var scoutBox = scout.AddComponent<BoxCollider>();
            scoutBox.isTrigger = true;
            scoutBox.center = new Vector3(0f, 1f, 0f);
            scoutBox.size = new Vector3(3f, 2f, 3f);
            scout.AddComponent<DoorScout>();

            GameObject template = GameObject.Find("P_Guard_Centre");
            if (template == null) template = GameObject.Find("P_Guard_Throne");
            if (template != null)
            {
                GameObject guard = Object.Instantiate(template, root);
                guard.name = "P_Guard_Ch3_ChamberDoor";
                Vector3 post = door + outward * 1f;
                if (NavMesh.SamplePosition(post, out NavMeshHit postHit, 6f, NavMesh.AllAreas)) post = postHit.position;
                guard.transform.SetPositionAndRotation(post, Quaternion.LookRotation(outward));
                var postPoint = new GameObject("Post_Ch3_ChamberDoor").transform;
                postPoint.SetParent(root, false);
                postPoint.SetPositionAndRotation(post, Quaternion.LookRotation(outward));
                var gso = new SerializedObject(guard.GetComponent<GuardAI>());
                SerializedProperty route = gso.FindProperty("_route");
                route.arraySize = 1;
                route.GetArrayElementAtIndex(0).FindPropertyRelative("Point").objectReferenceValue = postPoint;
                route.GetArrayElementAtIndex(0).FindPropertyRelative("Wait").floatValue = 0f;
                gso.FindProperty("_onlyChapter").intValue = 3;
                gso.FindProperty("_offDutyFlag").stringValue = "";
                gso.ApplyModifiedPropertiesWithoutUndo();
            }

            // Do 2: the dusk bell sends Ilyas back to the temple.
            var bell = new GameObject("P_DuskBell");
            bell.transform.SetParent(root, false);
            DuskBell dusk = bell.AddComponent<DuskBell>();
            foreach (TalkableNPC npc in Object.FindObjectsByType<TalkableNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (npc.CharacterId != "Ilyas") continue;
                var dso = new SerializedObject(dusk);
                dso.FindProperty("_ilyas").objectReferenceValue = npc;
                dso.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = privateStage;
            Debug.Log("[Ashes Ch3] Vashir talkable (audience), King's Chamber dance floor placed, Throne Hall floor skips Chapters 3 and 6.");
        }
    }
}
