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

            // Merve 24.11: more guards. Anchors: the fountain (centre), Vashir at the throne, Captain Idris at the entrance.
            Transform throne = Anchor("P_Vashir");
            Transform idris = Anchor("P_Idris");

            // 1. Garden patrol: a loop around the centre.
            Vector3[] dirs = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            var garden = new List<GuardAI.Stop>();
            for (int i = 0; i < dirs.Length; i++)
                garden.Add(StopAt(root.transform, "GuardRoute_Garden", "Stop_" + i, centre + dirs[i] * LoopRadius, Vector3.Cross(Vector3.up, dirs[i]), 3f));
            Guard("P_Guard_Garden", root.transform, garden[0].Point.position, garden);

            // 2. Centre: on post by the fountain, looking out over the terrace.
            GuardAI.Stop centrePost = StopAt(root.transform, "Posts", "Post_Centre", centre + Vector3.back * 2.5f, Vector3.back, 0f);
            Guard("P_Guard_Centre", root.transform, centrePost.Point.position, new List<GuardAI.Stop> { centrePost });

            // 3. Throne: on post in front of the throne, facing the room.
            if (throne != null)
            {
                GuardAI.Stop thronePost = StopAt(root.transform, "Posts", "Post_Throne", throne.position + throne.forward * 3f + throne.right * 1.5f, throne.forward, 0f);
                Guard("P_Guard_Throne", root.transform, thronePost.Point.position, new List<GuardAI.Stop> { thronePost });
            }

            // 4 + 5. Entrance: a patrol near Idris (kept 3+ m from his talk spot) and a guard on post at the talk stop.
            Vector3 e = idris != null ? idris.position : centre + Vector3.back * 15f;
            Vector3 fwd = idris != null ? Flat(idris.forward) : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            var entrance = new List<GuardAI.Stop>
            {
                StopAt(root.transform, "GuardRoute_Entrance", "Stop_0", e + right * 6f + fwd * 2f, fwd, 3f),
                StopAt(root.transform, "GuardRoute_Entrance", "Stop_1", e + fwd * 6f, fwd, 3f),
                StopAt(root.transform, "GuardRoute_Entrance", "Stop_Talk", e - right * 6f + fwd * 2f, -right, 12f),
                StopAt(root.transform, "GuardRoute_Entrance", "Stop_3", e - fwd * 4f, -fwd, 3f),
            };
            Transform talk = entrance[2].Point;
            GuardAI entranceGuard = Guard("P_Guard_Entrance", root.transform, entrance[0].Point.position, entrance);
            GuardAI.Stop pairPost = StopAt(root.transform, "Posts", "Post_EntrancePair", talk.position - right * 1.6f, right, 0f);
            GuardAI pair = Guard("P_Guard_EntrancePost", root.transform, pairPost.Point.position, new List<GuardAI.Stop> { pairPost });

            // Hiding spots: one beside the entrance talk stop (eavesdrop) and one at the edge of the centre.
            HidingSpot entranceSpot = Spot("P_HidingSpot_Entrance", root.transform, OnNavMesh(talk.position + fwd * 2.5f), -fwd);
            Spot("P_HidingSpot_Centre", root.transform, OnNavMesh(centre + Vector3.left * (LoopRadius + 3f)), Vector3.right);

            var listen = new GameObject("P_EavesdropSpot_Entrance");
            listen.transform.SetParent(root.transform, false);
            listen.transform.position = talk.position;
            EavesdropSpot eavesdrop = listen.AddComponent<EavesdropSpot>();
            var so = new SerializedObject(eavesdrop);
            so.FindProperty("_spot").objectReferenceValue = entranceSpot;
            so.FindProperty("_barks").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BarkTable>(BarksPath);
            SerializedProperty speakers = so.FindProperty("_speakers");
            speakers.arraySize = 2;
            speakers.GetArrayElementAtIndex(0).objectReferenceValue = entranceGuard;
            speakers.GetArrayElementAtIndex(1).objectReferenceValue = pair;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = root;
            Debug.Log("[Ashes Stealth] Placed 5 guards (garden patrol, centre post, throne post, entrance patrol + post), 2 hiding spots and the entrance eavesdrop spot." +
                      (throne == null ? " No P_Vashir found: no throne guard." : "") + (idris == null ? " No P_Idris found: entrance placed south of the fountain." : ""));
        }

        private static Transform Anchor(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go == null) Debug.LogWarning("[Ashes Stealth] No \"" + name + "\" in the scene.");
            return go != null ? go.transform : null;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }

        private static GuardAI.Stop StopAt(Transform root, string group, string name, Vector3 position, Vector3 facing, float wait)
        {
            Transform parent = root.Find(group);
            if (parent == null)
            {
                parent = new GameObject(group).transform;
                parent.SetParent(root, false);
            }
            var point = new GameObject(name).transform;
            point.SetParent(parent, false);
            point.position = OnNavMesh(position);
            point.rotation = Quaternion.LookRotation(Flat(facing));
            return new GuardAI.Stop { Point = point, Wait = wait };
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
