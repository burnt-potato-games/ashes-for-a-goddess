// AI-assisted: Claude Code, 01.12.2026, Chapter 6 in Palace (level-design §9): Chapter 1 spots copied, Idris absent, Zafir unseen (held behind the curtain), Aisha on the rooftop stand-in, Ilyas in the garden, Tariq at the Guard Post, Vashir waiting in the King's Chamber, the solo dance floor there, and the servants' passage plan check (Phase 13). Reviewed by: pending.
using System.Linq;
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
    /// <summary>Ashes &gt; Level &gt; Set Up Chapter 6 (Palace). Run after Set Up Chapter 3. Safe to run again (replaces "Chapter6").</summary>
    public static class Chapter6Setup
    {
        private const string PalacePath = "Assets/_Project/Scenes/Palace.unity";

        [MenuItem("Ashes/Level/Set Up Chapter 6 (Palace)")]
        public static void Run()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != PalacePath)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(PalacePath);
            }
            ChapterSpotsSetup.Run(6);
            scene = SceneManager.GetActiveScene();
            Transform spots = GameObject.Find("Chapter6Spots").transform;
            GameObject Npc(string id) => Object.FindObjectsByType<TalkableNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(n => n.CharacterId == id).Select(n => n.gameObject).FirstOrDefault();
            Transform[] SpotsOf(string id) => spots.Cast<Transform>().Where(t => t.GetComponent<NPCSpawnPoint>() != null && t.GetComponent<NPCSpawnPoint>().Character == Npc(id)).ToArray();
            Transform Ch1Spot(string id) => Object.FindObjectsByType<NPCSpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(p => p.Character == Npc(id) && p.FromChapter == 1 && p.ToChapter == 1).Select(p => p.transform).FirstOrDefault();

            // Idris is absent (called to the king); Zafir is held behind the curtain all day.
            foreach (Transform t in SpotsOf("Idris").Concat(SpotsOf("Zafir"))) Object.DestroyImmediate(t.gameObject);
            Vector3 rooftop = Chapter5Setup.HighestOpenSpot(GameObject.Find("DanceStage") != null ? GameObject.Find("DanceStage").transform.position : Vector3.zero);
            foreach (Transform t in SpotsOf("Aisha")) t.position = rooftop;
            Transform tariqCh1 = Ch1Spot("Tariq"), idrisCh1 = Ch1Spot("Idris");
            if (tariqCh1 != null) foreach (Transform t in SpotsOf("Ilyas")) t.SetPositionAndRotation(OnNavMesh(tariqCh1.position + tariqCh1.right * 3f), tariqCh1.rotation);
            if (idrisCh1 != null) foreach (Transform t in SpotsOf("Tariq")) t.SetPositionAndRotation(idrisCh1.position, idrisCh1.rotation);

            GameObject old = GameObject.Find("Chapter6");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("Chapter6").transform;

            // The King's Chamber: Vashir waits there from nightfall; the solo dance floor (a copy of Chapter 3's).
            RestrictedZone chamber = Object.FindObjectsByType<RestrictedZone>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            GameObject privateStage = GameObject.Find("DanceStage_KingsChamber");
            if (chamber == null || privateStage == null) { Debug.LogError("[Ashes Ch6] Run Ashes > Level > Set Up Chapter 3 first (the King's Chamber stage)."); return; }
            Bounds room = chamber.GetComponent<Collider>().bounds;
            GameObject stage6 = Object.Instantiate(privateStage, root);
            stage6.name = "DanceStage_KingsChamber_Ch6";
            var sso = new SerializedObject(stage6.GetComponent<DanceStage>());
            sso.FindProperty("_onlyChapter").intValue = 6;
            sso.ApplyModifiedPropertiesWithoutUndo();
            // The chamber has no NavMesh: stand on its floor (the first surface below the room's centre).
            Vector3 stage = Floor(stage6.transform.position);
            stage6.transform.position = stage;
            Vector3 throne = Floor(stage + stage6.transform.forward * 3f);
            Quaternion facing = Quaternion.LookRotation(Flat(stage - throne));
            GameObject vashir = Npc("Vashir");
            if (vashir != null)
            {
                var spot = new GameObject("Ch6_Vashir_KingsChamber");
                spot.transform.SetParent(spots, false);
                spot.transform.SetPositionAndRotation(throne, facing);
                spot.AddComponent<NPCSpawnPoint>().Configure(vashir, 6, 6, DayPhaseMask.Night | DayPhaseMask.KeyScene | DayPhaseMask.Ending);
            }

            // Plan check (Do 1): the servants' passage behind the curtain, unlocked and swept clean.
            var passage = new GameObject("P_ClueTrigger_Ch6_Passage");
            passage.transform.SetParent(root, false);
            passage.transform.position = room.center;
            var box = passage.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = room.size;
            passage.AddComponent<ClueTrigger>().Configure(6, true, "ch6_passage_unlocked", "The servants' passage",
                "Behind the curtain the servants' passage is unlocked and swept clean. Everything is ready. Almost too ready.");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Ashes Ch6] Chapter 6: spots copied (no Idris, no Zafir by day), Vashir and the solo dance floor in the King's Chamber " + stage.ToString("F1") + ", the passage check.");
        }

        private static Vector3 Floor(Vector3 p) => Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 10f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : p;

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward; }

        private static Vector3 OnNavMesh(Vector3 p) => NavMesh.SamplePosition(p, out NavMeshHit hit, 4f, NavMesh.AllAreas) ? hit.position : p;
    }
}
