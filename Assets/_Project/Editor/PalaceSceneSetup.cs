// AI-assisted: Claude Code, 18.11.2026, makes the Palace scene from the Toon pack's Oasis Night demo (Merve's choice 18.11) and moves our gameplay into it. Reviewed by: pending.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ashes.Core;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Menu Ashes > Palace > Make Palace From Oasis Night. Replaces Assets/_Project/Scenes/Palace.unity with a copy of
    /// the Oasis Night demo (the pack's original stays untouched), moves the gameplay objects of the Test scene into it
    /// (Sahra, camera rig, Zafir, prompt, conversation screen, AI), puts Sahra on walkable ground near the ruins and
    /// Zafir by the water, adds trunk colliders to palms and trees near the play area, and bakes a NavMesh there.
    /// Run it again to start over from the demo (hand edits in Palace are lost then).
    /// </summary>
    public static class PalaceSceneSetup
    {
        private const string Source = "Assets/Toon Deserted Temples/Scenes/Demo_Scene_Oasis_Night.unity";
        private const string PalacePath = "Assets/_Project/Scenes/Palace.unity";
        private const string TestPath = "Assets/_Project/Scenes/Test.unity";
        private const string NavMeshPath = "Assets/_Project/Scenes/Palace_NavMesh.asset";

        // The demo camera looks at the ruins with the stairs and arches around here.
        private static readonly Vector3 PlayAreaCentre = new Vector3(78f, 0f, 70f);
        private const float PlayAreaSize = 140f;

        private static readonly string[] GameplayRoots =
        {
            "Main Camera", "P_Sahra", "CM_PlayerCamera", "P_Zafir", "UI_InteractPrompt", "AI", "EventSystem", "UI_Conversation", "Conversation",
        };

        [MenuItem("Ashes/Palace/Make Palace From Oasis Night")]
        public static void Run()
        {
            // 1. Fresh copy of the demo as our Palace scene (the pack's file is only read). Copying the file contents over
            //    the existing Palace.unity keeps its GUID, so the build list and anything else pointing at Palace stay valid.
            if (File.Exists(PalacePath))
            {
                File.Copy(Source, PalacePath, true);
                AssetDatabase.ImportAsset(PalacePath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            }
            else if (!AssetDatabase.CopyAsset(Source, PalacePath))
            {
                Debug.LogError("[Ashes Palace] Could not copy " + Source + ".");
                return;
            }
            EditorBuildSettings.scenes = ProjectInfo.SceneNames
                .Select(n => new EditorBuildSettingsScene("Assets/_Project/Scenes/" + n + ".unity", true)).ToArray();

            Scene palace = EditorSceneManager.OpenScene(PalacePath, OpenSceneMode.Single);
            Scene test = EditorSceneManager.OpenScene(TestPath, OpenSceneMode.Additive);

            // 2. The demo's showcase camera goes; its post-processing stays as a plain global volume (no second volume).
            GameObject demoCamera = palace.GetRootGameObjects().FirstOrDefault(g => g.name == "Camera" && g.GetComponent<Camera>() != null);
            if (demoCamera != null)
            {
                Volume demoVolume = demoCamera.GetComponent<Volume>();
                var volumeGo = new GameObject("Global Volume (Oasis Night)");
                SceneManager.MoveGameObjectToScene(volumeGo, palace);
                Volume v = volumeGo.AddComponent<Volume>();
                v.isGlobal = true;
                v.sharedProfile = demoVolume != null ? demoVolume.sharedProfile : null;
                Object.DestroyImmediate(demoCamera);
            }

            // 3. Move our gameplay objects over (moving keeps their prefab links and the references between them).
            var moved = new List<string>();
            foreach (GameObject root in test.GetRootGameObjects())
            {
                if (!GameplayRoots.Contains(root.name)) continue;
                SceneManager.MoveGameObjectToScene(root, palace);
                moved.Add(root.name);
            }
            EditorSceneManager.CloseScene(test, true); // not saved: the Test scene stays as it was on disk
            Debug.Log("[Ashes Palace] Moved into Palace: " + string.Join(", ", moved) + ".");

            Physics.SyncTransforms();
            Bounds water = WaterBounds(palace);
            Debug.Log("[Ashes Palace] Water bounds " + water.center + " size " + water.size + ".");

            // 4. Sahra on walkable ground near the ruins, Zafir on the shore facing her.
            Vector3 spawn = FindGround(PlayAreaCentre, 30f, water);
            GameObject sahra = palace.GetRootGameObjects().First(g => g.name == "P_Sahra");
            sahra.transform.position = spawn;
            Vector3 toWater = water.size.sqrMagnitude > 0f ? Flat(water.ClosestPoint(spawn) - spawn) : Vector3.forward;
            Vector3 zafirPos = toWater.magnitude > 3f && toWater.magnitude < 45f
                ? FindGround(spawn + toWater - toWater.normalized * 2.5f, 6f, water)
                : FindGround(spawn + sahra.transform.forward * 6f, 6f, water);
            GameObject zafir = palace.GetRootGameObjects().First(g => g.name == "P_Zafir");
            zafir.transform.position = zafirPos;
            zafir.transform.rotation = Quaternion.LookRotation(Flat(spawn - zafirPos).normalized + new Vector3(0f, 0f, 0.0001f));
            sahra.transform.rotation = Quaternion.LookRotation(Flat(zafirPos - spawn).normalized + new Vector3(0f, 0f, 0.0001f));
            var spawnMarker = new GameObject("PlayerSpawn");
            SceneManager.MoveGameObjectToScene(spawnMarker, palace);
            spawnMarker.transform.SetPositionAndRotation(spawn, sahra.transform.rotation);
            Debug.Log("[Ashes Palace] Sahra at " + spawn + ", Zafir at " + zafirPos + ".");

            // 5. Trunk colliders on palms and trees near the play area (the demo's vegetation has none).
            var area = new Bounds(new Vector3(PlayAreaCentre.x, 0f, PlayAreaCentre.z), new Vector3(PlayAreaSize, 400f, PlayAreaSize));
            int trunks = 0;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                string n = t.name;
                bool tree = n.StartsWith("TFD_Palm_Tree") || n.StartsWith("TFD_Tree_");
                if (!tree || n.Contains("Broken") || !area.Contains(t.position) || t.GetComponentInChildren<Collider>() != null) continue;
                if (PrefabUtility.IsPartOfPrefabInstance(t.gameObject) && !PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue;
                var c = t.gameObject.AddComponent<CapsuleCollider>();
                float s = Mathf.Max(0.01f, t.lossyScale.y);
                c.radius = 0.35f / Mathf.Max(0.01f, t.lossyScale.x);
                c.height = 4f / s;
                c.center = new Vector3(0f, 2f / s, 0f);
                trunks++;
            }
            Debug.Log("[Ashes Palace] Trunk colliders added: " + trunks + ".");

            // 5b. Rocks, ruins and props near the play area that have no collider at all get a mesh collider from
            // their most detailed LOD, so Sahra can't walk through them. Soft things (plants, cloth...) stay walk-through.
            string[] soft = { "Grass", "Flower", "Plant", "Bush", "Vine", "Roots", "Cloth", "Web", "Papyrus", "Lily", "Dust", "Debris", "Ripple", "Water", "Leaves", "Sapling", "Pebble", "Rock_Small", "Coin", "Candle", "Wax" };
            var added = new Dictionary<string, int>();
            foreach (GameObject root in palace.GetRootGameObjects().Where(r => r.name == "Rocks" || r.name == "Oasis Ruins" || r.name == "Temple Ruins & Props"))
            {
                // Each placed piece has a LODGroup (sometimes nested in sub-groups), so work per LODGroup.
                foreach (Transform piece in root.GetComponentsInChildren<LODGroup>(true).Select(g => g.transform)
                             .Concat(root.transform.Cast<Transform>().Where(t => t.GetComponentInChildren<LODGroup>(true) == null)))
                {
                    if (!area.Contains(piece.position) || piece.GetComponentInChildren<Collider>(true) != null) continue;
                    if (soft.Any(s => piece.name.Contains(s))) continue;
                    MeshFilter mf = piece.GetComponentsInChildren<MeshFilter>()
                        .OrderBy(f => f.name.Contains("LOD0") ? 0 : 1)
                        .FirstOrDefault(f => f.sharedMesh != null);
                    if (mf == null) continue;
                    Renderer r = mf.GetComponent<Renderer>();
                    if (r == null || r.bounds.size.magnitude < 1.2f) continue;
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                    string key = root.name;
                    added[key] = added.TryGetValue(key, out int n) ? n + 1 : 1;
                }
            }
            Debug.Log("[Ashes Palace] Mesh colliders added: " + (added.Count == 0 ? "none" : string.Join(", ", added.Select(kv => kv.Key + " " + kv.Value))) + ".");

            // 6. NavMesh for guards, only around the play area, from colliders (not the 50k vegetation renderers).
            var navGo = new GameObject("NavMesh (play area)");
            SceneManager.MoveGameObjectToScene(navGo, palace);
            navGo.transform.position = new Vector3(PlayAreaCentre.x, spawn.y, PlayAreaCentre.z);
            var surface = navGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Volume;
            surface.size = new Vector3(PlayAreaSize, 80f, PlayAreaSize);
            surface.center = Vector3.zero;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            if (surface.navMeshData != null)
            {
                if (File.Exists(NavMeshPath)) AssetDatabase.DeleteAsset(NavMeshPath);
                AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);
                NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
                bool onMesh = NavMesh.SamplePosition(spawn, out NavMeshHit hit, 1.5f, NavMesh.AllAreas);
                Debug.Log("[Ashes Palace] NavMesh baked: " + tri.indices.Length / 3 + " triangles; spawn on NavMesh: " + onMesh + ".");
            }

            EditorSceneManager.MarkSceneDirty(palace);
            EditorSceneManager.SaveScene(palace);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes Palace] Palace scene ready: " + PalacePath + ".");
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static Bounds WaterBounds(Scene scene)
        {
            GameObject water = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Water");
            Renderer[] rs = water != null ? water.GetComponentsInChildren<Renderer>() : new Renderer[0];
            Bounds b = new Bounds();
            for (int i = 0; i < rs.Length; i++)
            {
                if (!PlayAreaContains(rs[i].bounds.center)) continue;
                if (b.size == Vector3.zero) b = rs[i].bounds; else b.Encapsulate(rs[i].bounds);
                Debug.Log("[Ashes Palace] Water piece " + rs[i].name + " " + rs[i].bounds.center + " size " + rs[i].bounds.size);
            }
            return b;
        }

        private static bool PlayAreaContains(Vector3 p) =>
            Mathf.Abs(p.x - PlayAreaCentre.x) < PlayAreaSize * 0.5f && Mathf.Abs(p.z - PlayAreaCentre.z) < PlayAreaSize * 0.5f;

        /// <summary>Nearest flat, free spot to the target (walkable slope, room for a 1.8 m character, not in the water).</summary>
        private static Vector3 FindGround(Vector3 target, float radius, Bounds water)
        {
            Vector3 best = target;
            float bestDistance = float.MaxValue;
            for (float dx = -radius; dx <= radius; dx += 1f)
            {
                for (float dz = -radius; dz <= radius; dz += 1f)
                {
                    var origin = new Vector3(target.x + dx, 200f, target.z + dz);
                    if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 400f)) continue;
                    if (hit.normal.y < 0.9f) continue;
                    if (water.size != Vector3.zero && water.Contains(new Vector3(hit.point.x, water.center.y, hit.point.z)) && hit.point.y < water.max.y + 0.3f) continue;
                    Vector3 bottom = hit.point + Vector3.up * 0.45f, top = hit.point + Vector3.up * 1.5f;
                    if (Physics.CheckCapsule(bottom, top, 0.4f)) continue;
                    float d = dx * dx + dz * dz;
                    if (d < bestDistance)
                    {
                        bestDistance = d;
                        best = hit.point;
                    }
                }
            }
            return best;
        }
    }
}
