// AI-assisted: Claude Code, 24.11.2026, places the Chapter 1 stealth set in Palace around the garden fountain: the Suspicion meter, a patrolling garden guard, a second guard at the lattice stop, 2 hiding spots and the eavesdrop spot (Phase 10; placeholders Merve moves). Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Data;
using Ashes.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; Level &gt; Add Guards And Hiding Spots (Palace). Safe to run again: it replaces the "Stealth" root.
    /// Everything is placed relative to the "Fountain" object on the NavMesh; move the points, spots and guards freely.
    /// </summary>
    public static class StealthSetup
    {
        private const string PalacePath = "Assets/_Project/Scenes/Palace.unity";
        private const string GuardModelPath = "Assets/_Project/Prefabs/Characters/P_Idris.prefab";
        private const string ScreenPath = "Assets/_Project/Prefabs/Decor/PF_LatticeScreen_Full_A.prefab";
        private const string BarksPath = CsvImporter.DataFolder + "/SO_Barks.asset";
        private const float LoopRadius = 8f;

        [MenuItem("Ashes/Level/Add Guards And Hiding Spots (Palace)")]
        public static void Run()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != PalacePath)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(PalacePath);
            }
            GameObject fountain = GameObject.Find("Fountain");
            if (fountain == null) { Debug.LogError("[Ashes Stealth] No \"Fountain\" in Palace; place the set by hand."); return; }
            Vector3 centre = fountain.transform.position;

            GameObject old = GameObject.Find("Stealth");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("Stealth");
            root.AddComponent<SuspicionMeter>();

            // Garden loop: N, E (the lattice stop, 12 s with guard 2), S, W.
            var route = new GameObject("GuardRoute_Garden").transform;
            route.SetParent(root.transform, false);
            Vector3[] dirs = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            float[] waits = { 3f, 12f, 3f, 3f };
            var stops = new List<GuardAI.Stop>();
            for (int i = 0; i < dirs.Length; i++)
            {
                Vector3 p = OnNavMesh(centre + dirs[i] * LoopRadius);
                var point = new GameObject(i == 1 ? "Stop_LatticeScreen" : "Stop_" + i).transform;
                point.SetParent(route, false);
                point.position = p;
                point.rotation = Quaternion.LookRotation(i == 1 ? dirs[i] : Vector3.Cross(Vector3.up, dirs[i]));
                stops.Add(new GuardAI.Stop { Point = point, Wait = waits[i] });
            }
            Transform latticeStop = stops[1].Point;

            GuardAI garden = Guard("P_Guard_Garden", root.transform, stops[0].Point.position, stops);
            var meetPoint = new GameObject("Stop_Guard2").transform;
            meetPoint.SetParent(route, false);
            meetPoint.position = OnNavMesh(latticeStop.position + Vector3.forward * 1.6f);
            meetPoint.rotation = Quaternion.LookRotation(latticeStop.position - meetPoint.position);
            GuardAI second = Guard("P_Guard_Lattice", root.transform, meetPoint.position, new List<GuardAI.Stop> { new GuardAI.Stop { Point = meetPoint } });

            // Hiding spots: the lattice screen just outside the stop (eavesdrop) and an alcove on the west side.
            HidingSpot lattice = Spot("P_HidingSpot_Lattice", root.transform, OnNavMesh(latticeStop.position + Vector3.right * 2.2f), Vector3.left);
            Spot("P_HidingSpot_Alcove", root.transform, OnNavMesh(centre + Vector3.left * (LoopRadius + 3f)), Vector3.right);

            var listen = new GameObject("P_EavesdropSpot_Lattice");
            listen.transform.SetParent(root.transform, false);
            listen.transform.position = latticeStop.position;
            EavesdropSpot eavesdrop = listen.AddComponent<EavesdropSpot>();
            var so = new SerializedObject(eavesdrop);
            so.FindProperty("_spot").objectReferenceValue = lattice;
            so.FindProperty("_barks").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BarkTable>(BarksPath);
            SerializedProperty speakers = so.FindProperty("_speakers");
            speakers.arraySize = 2;
            speakers.GetArrayElementAtIndex(0).objectReferenceValue = garden;
            speakers.GetArrayElementAtIndex(1).objectReferenceValue = second;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = root;
            Debug.Log("[Ashes Stealth] Placed the Suspicion meter, 2 guards, 2 hiding spots and the eavesdrop spot around the fountain. Run Ashes > Data > Import if SO_Barks is empty.");
        }

        private static GuardAI Guard(string name, Transform parent, Vector3 position, List<GuardAI.Stop> route)
        {
            GameObject guard;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(GuardModelPath);
            if (model != null)
            {
                guard = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
                PrefabUtility.UnpackPrefabInstance(guard, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (MonoBehaviour b in guard.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    string type = b.GetType().Name;
                    if (type == "TalkableNPC" || type == "CharacterTalkAnimation") Object.DestroyImmediate(b);
                }
            }
            else
            {
                guard = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                guard.transform.SetParent(parent, false);
            }
            guard.name = name;
            guard.transform.position = position;
            // Unity's "missing component" object is not C# null, so no ?? here.
            NavMeshAgent agent = guard.GetComponent<NavMeshAgent>();
            if (agent == null) agent = guard.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = 1.8f;
            agent.speed = 1.6f;
            agent.angularSpeed = 240f;
            agent.stoppingDistance = 0.2f;
            GuardAI ai = guard.AddComponent<GuardAI>();
            var so = new SerializedObject(ai);
            SerializedProperty list = so.FindProperty("_route");
            list.arraySize = route.Count;
            for (int i = 0; i < route.Count; i++)
            {
                list.GetArrayElementAtIndex(i).FindPropertyRelative("Point").objectReferenceValue = route[i].Point;
                list.GetArrayElementAtIndex(i).FindPropertyRelative("Wait").floatValue = route[i].Wait;
            }
            so.FindProperty("_animator").objectReferenceValue = guard.GetComponentInChildren<Animator>();
            so.ApplyModifiedPropertiesWithoutUndo();
            return ai;
        }

        private static HidingSpot Spot(string name, Transform parent, Vector3 position, Vector3 facing)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(facing));
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1f, 0f);
            trigger.size = new Vector3(1.4f, 2f, 0.6f);
            var screen = AssetDatabase.LoadAssetAtPath<GameObject>(ScreenPath);
            if (screen != null)
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(screen, go.transform);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
            }
            var hide = new GameObject("HidePoint").transform;
            hide.SetParent(go.transform, false);
            hide.localPosition = new Vector3(0f, 0f, -0.8f); // behind the screen, away from the garden
            HidingSpot spot = go.AddComponent<HidingSpot>();
            var so = new SerializedObject(spot);
            so.FindProperty("_hidePoint").objectReferenceValue = hide;
            so.ApplyModifiedPropertiesWithoutUndo();
            return spot;
        }

        /// <summary>
        /// Snaps a point onto the NavMesh and keeps it at least 0.5 m from a wall (pushed 0.6 m out), so a guard
        /// never walks into a corner and sticks there (Merve 24.11). Warns when it can't snap.
        /// </summary>
        private static Vector3 OnNavMesh(Vector3 p)
        {
            if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 4f, NavMesh.AllAreas))
            {
                Debug.LogWarning("[Ashes Stealth] No NavMesh near " + p + "; move this point by hand.");
                return p;
            }
            Vector3 point = hit.position;
            if (NavMesh.FindClosestEdge(point, out NavMeshHit edge, NavMesh.AllAreas) && edge.distance < 0.5f)
            {
                Vector3 away = edge.normal.sqrMagnitude > 0.01f ? edge.normal : (point - edge.position);
                away.y = 0f;
                if (away.sqrMagnitude > 0.0001f && NavMesh.SamplePosition(point + away.normalized * 0.6f, out NavMeshHit pushed, 1f, NavMesh.AllAreas))
                {
                    point = pushed.position;
                }
            }
            return point;
        }
    }
}
