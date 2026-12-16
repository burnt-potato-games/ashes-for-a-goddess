// AI-assisted: Claude Code, 01.12.2026, Chapter 5 in Palace (level-design §8): Chapter 1 spots copied, Zafir only at the duet and on the Rooftop Terrace, Ilyas in the garden, the king's servant following Sahra by day, the doubled guard at the Dancers' Quarters and the two nobles' eavesdrop in the Throne Hall (Phase 13). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, the two nobles wear Merve's new noble models. Reviewed by: pending.
using System.Linq;
using Ashes.Core;
using Ashes.Data;
using Ashes.Gameplay;
using Ashes.Level;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>Ashes &gt; Level &gt; Set Up Chapter 5 (Palace). Safe to run again (replaces "Chapter5").</summary>
    public static class Chapter5Setup
    {
        private const string PalacePath = "Assets/_Project/Scenes/Palace.unity";
        private const string BarksPath = "Assets/_Project/Data/SO_Barks.asset";
        private const string ServantVrm = "Assets/_Project/Art/Characters/Servants_VRoid/Servant_M2.vrm";
        private static readonly string[] NobleVrms = { "Assets/_Project/Art/Characters/Nobles_VRoid/Noble_F4.vrm", "Assets/_Project/Art/Characters/Nobles_VRoid/Noble_M2.vrm" };

        [MenuItem("Ashes/Level/Set Up Chapter 5 (Palace)")]
        public static void Run()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != PalacePath)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(PalacePath);
            }
            // 1. Everyone's Chapter 1 places, then the Chapter 5 changes.
            ChapterSpotsSetup.Run(5);
            scene = SceneManager.GetActiveScene();
            Transform spots = GameObject.Find("Chapter5Spots").transform;
            TalkableNPC Npc(string id) => Object.FindObjectsByType<TalkableNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(n => n.CharacterId == id);
            Transform Spot(string contains) => spots.Cast<Transform>().FirstOrDefault(t => t.name.Contains(contains));

            Transform tail = GameObject.Find("ZafirTail") != null ? GameObject.Find("ZafirTail").transform : null;
            Transform ilyasCh1 = Object.FindObjectsByType<NPCSpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(p => p.Character != null && p.Character == (Npc("Ilyas") != null ? Npc("Ilyas").gameObject : null) && p.FromChapter == 1).Select(p => p.transform).FirstOrDefault();
            // The Palace greybox has no Rooftop Terrace yet: the highest open-sky walkable place Sahra can reach stands in for it.
            Vector3 rooftop = HighestOpenSpot(GameObject.Find("DanceStage") != null ? GameObject.Find("DanceStage").transform.position : Vector3.zero);
            Quaternion rooftopFacing = Quaternion.identity;

            // Zafir: not seen by day; the duet at night; the Rooftop Terrace for the key scene and the ending.
            DestroySpot(Spot("Zafir_PracticeRoom"));
            Transform key = Spot("Zafir_KeyScene");
            if (key != null) key.SetPositionAndRotation(rooftop, rooftopFacing);
            // Ilyas is back from the temple, in the garden (by Tariq's fountain spot); Tariq is not in this chapter.
            Transform ilyas = spots.Cast<Transform>().FirstOrDefault(t => t.GetComponent<NPCSpawnPoint>() != null && Npc("Ilyas") != null && t.GetComponent<NPCSpawnPoint>().Character == Npc("Ilyas").gameObject);
            Transform tariq = spots.Cast<Transform>().FirstOrDefault(t => t.GetComponent<NPCSpawnPoint>() != null && Npc("Tariq") != null && t.GetComponent<NPCSpawnPoint>().Character == Npc("Tariq").gameObject);
            if (ilyas != null && tariq != null) ilyas.SetPositionAndRotation(OnNavMesh(tariq.position + tariq.right * 3f), tariq.rotation);
            DestroySpot(tariq);

            GameObject old = GameObject.Find("Chapter5");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("Chapter5").transform;
            AnimatorController npcAc = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/_Project/Animations/AC_NPC.controller");
            if (npcAc == null) npcAc = AssetDatabase.FindAssets("AC_NPC t:AnimatorController").Select(g => AssetDatabase.LoadAssetAtPath<AnimatorController>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault();

            // 2. The king's servant: waits at Sahra's door in the morning and follows her all day.
            PlayerSpawnPoint room = PlayerSpawnPoint.For(5);
            Vector3 door = room != null ? OnNavMesh(room.transform.position + room.transform.forward * 3f) : Vector3.zero;
            GameObject servant = Figure("P_KingsServant", root, ServantVrm, door, room != null ? Quaternion.LookRotation(-room.transform.forward) : Quaternion.identity, npcAc);
            servant.AddComponent<KingsServant>();
            AddSpot(root, servant, door, servant.transform.rotation, DayPhaseMask.Day, "Ch5_KingsServant_Door");

            // 3. The doubled guard: two posts by the Dancers' Quarters door.
            GameObject template = GameObject.Find("P_Guard_Centre");
            if (template != null && room != null)
            {
                for (int i = 0; i < 2; i++)
                {
                    Vector3 post = OnNavMesh(room.transform.position + room.transform.forward * 6f + room.transform.right * (i == 0 ? 2.5f : -2.5f));
                    GameObject guard = Object.Instantiate(template, root);
                    guard.name = "P_Guard_Ch5_Doubled_" + (i + 1);
                    Transform postPoint = new GameObject("Post_Ch5_Doubled_" + (i + 1)).transform;
                    postPoint.SetParent(root, true);
                    postPoint.SetPositionAndRotation(post, Quaternion.LookRotation(room.transform.forward));
                    guard.transform.SetPositionAndRotation(post, postPoint.rotation);
                    var gso = new SerializedObject(guard.GetComponent<GuardAI>());
                    SerializedProperty route = gso.FindProperty("_route");
                    route.arraySize = 1;
                    route.GetArrayElementAtIndex(0).FindPropertyRelative("Point").objectReferenceValue = postPoint;
                    route.GetArrayElementAtIndex(0).FindPropertyRelative("Wait").floatValue = 0f;
                    gso.FindProperty("_onlyChapter").intValue = 5;
                    gso.FindProperty("_offDutyFlag").stringValue = "";
                    gso.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // 4. Two nobles gossiping in the Throne Hall by day, a hiding spot beside them, and the eavesdrop (Do 2).
            Transform danceFloor = tail != null ? tail.Find("Zafir_DanceFloor") : null;
            if (danceFloor != null)
            {
                Vector3 side = OnNavMesh(danceFloor.position + danceFloor.right * 7f);
                for (int i = 0; i < 2; i++)
                {
                    Vector3 at = OnNavMesh(side + danceFloor.forward * (i == 0 ? 0.7f : -0.7f));
                    Quaternion face = Quaternion.LookRotation(danceFloor.forward * (i == 0 ? -1f : 1f));
                    GameObject noble = Figure("P_Noble_Ch5_" + (i + 1), root, NobleVrms[i], at, face, npcAc);
                    AddSpot(root, noble, at, face, DayPhaseMask.Day, "Ch5_Noble_" + (i + 1));
                }
                GameObject spotTemplate = GameObject.Find("P_HidingSpot_Centre");
                HidingSpot hide = null;
                if (spotTemplate != null)
                {
                    GameObject copy = Object.Instantiate(spotTemplate, root);
                    copy.name = "P_HidingSpot_Ch5_Nobles";
                    Vector3 hidePos = OnNavMesh(side + danceFloor.right * 2.2f);
                    copy.transform.SetPositionAndRotation(hidePos, Quaternion.LookRotation(-danceFloor.right));
                    hide = copy.GetComponent<HidingSpot>();
                    copy.AddComponent<ChapterDressing>().Configure(5, 5, DayPhaseMask.Day);
                }
                var listen = new GameObject("P_EavesdropSpot_Ch5_Nobles");
                listen.transform.SetParent(root, false);
                listen.transform.position = side;
                EavesdropSpot eavesdrop = listen.AddComponent<EavesdropSpot>();
                var eso = new SerializedObject(eavesdrop);
                eso.FindProperty("_spot").objectReferenceValue = hide;
                eso.FindProperty("_barks").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BarkTable>(BarksPath);
                eso.FindProperty("_barkId").stringValue = "ch5_nobles_weave";
                eso.FindProperty("_holder").stringValue = "Nobles in the Throne Hall";
                eso.FindProperty("_speakers").arraySize = 0;
                eso.ApplyModifiedPropertiesWithoutUndo();
            }
            else Debug.LogWarning("[Ashes Ch5] No Zafir_DanceFloor (Add Zafir Schedule first): no nobles' eavesdrop.");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Ashes Ch5] Chapter 5: spots copied, Zafir at the duet and on the rooftop " + rooftop.ToString("F1") + ", the king's servant at Sahra's door, the doubled guard, the nobles' eavesdrop.");
        }

        // A standing VRoid figure (not talkable) with a body collider so Sahra can corner or bump into it.
        private static GameObject Figure(string name, Transform parent, string vrmPath, Vector3 at, Quaternion face, AnimatorController ac)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, face);
            var body = go.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0f, 0.9f, 0f); body.height = 1.8f; body.radius = 0.3f;
            var vrm = AssetDatabase.LoadMainAssetAtPath(vrmPath) as GameObject;
            if (vrm != null)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(vrm, go.transform);
                model.name = "Model";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // VRMs look along -Z
                var animator = model.GetComponent<Animator>();
                animator.runtimeAnimatorController = ac;
                animator.applyRootMotion = false;
                foreach (string type in new[] { "Ashes.Characters.VRoidLighting, Ashes.VRoid", "Ashes.Characters.VRoidBlink, Ashes.VRoid" })
                {
                    System.Type t = System.Type.GetType(type);
                    if (t != null) model.AddComponent(t);
                }
            }
            else Debug.LogWarning("[Ashes Ch5] Missing " + vrmPath);
            return go;
        }

        private static void AddSpot(Transform parent, GameObject character, Vector3 at, Quaternion face, DayPhaseMask phases, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, face);
            go.AddComponent<NPCSpawnPoint>().Configure(character, 5, 5, phases);
        }

        private static void DestroySpot(Transform t)
        {
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        /// <summary>The highest walkable point under open sky that has a complete path from the start (the rooftop stand-in).</summary>
        public static Vector3 HighestOpenSpot(Vector3 from)
        {
            Vector3 best = from; float bestY = float.MinValue;
            // The start itself (Sahra's room) does not count as a rooftop.
            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(from, out NavMeshHit start, 15f, NavMesh.AllAreas)) { Debug.LogWarning("[Ashes Ch5] The start is not near the NavMesh; no rooftop stand-in."); return from; }
            for (float x = -70f; x <= 70f; x += 4f)
            for (float z = -40f; z <= 180f; z += 4f)
            {
                if (!NavMesh.SamplePosition(new Vector3(x, 40f, z), out NavMeshHit hit, 45f, NavMesh.AllAreas)) continue;
                if ((hit.position - start.position).sqrMagnitude < 15f * 15f) continue;
                if (hit.position.y <= bestY || Physics.Raycast(hit.position + Vector3.up * 2.2f, Vector3.up, 30f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (!NavMesh.CalculatePath(start.position, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                best = hit.position; bestY = hit.position.y;
            }
            return best;
        }

        private static Vector3 OnNavMesh(Vector3 p) => NavMesh.SamplePosition(p, out NavMeshHit hit, 4f, NavMesh.AllAreas) ? hit.position : p;
    }
}
