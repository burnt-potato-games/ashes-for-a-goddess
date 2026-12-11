// AI-assisted: Claude Code, 18.11.2026, makes the Palace scene from a Toon pack demo scene (Oasis Night first, then Temple Gardens: Merve's choices 18.11) and moves our gameplay into it. Reviewed by: pending.
// 11.12.2026: repo cleanup, the Test scene was removed; the Test scene step now logs a warning and skips.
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
    /// Menu Ashes > Palace > Make Palace From .... Replaces Assets/_Project/Scenes/Palace.unity with a copy of a Toon demo
    /// scene (the pack's original is only read), moves the gameplay objects of the Test scene into it (Sahra, camera rig,
    /// Zafir, prompt, conversation screen, AI), puts Sahra and Zafir on walkable ground, blocks the water with invisible
    /// colliders, adds colliders to solid pieces that have none and bakes a NavMesh for the play area.
    /// Run it again to start over from the demo (hand edits in Palace are lost then).
    /// </summary>
    public static class PalaceSceneSetup
    {
        private const string PalacePath = "Assets/_Project/Scenes/Palace.unity";
        private const string TestPath = "Assets/_Project/Scenes/Test.unity";
        private const string NavMeshPath = "Assets/_Project/Scenes/Palace_NavMesh.asset";
        private const int IgnoreRaycastLayer = 2; // water blockers: the player collides, the camera and ground probes don't

        private static readonly string[] GameplayRoots =
        {
            "Main Camera", "P_Sahra", "CM_PlayerCamera", "P_Zafir", "UI_InteractPrompt", "AI", "EventSystem", "UI_Conversation", "Conversation",
        };

        private static readonly string[] SoftPieces =
        {
            "Grass", "Flower", "Plant", "Bush", "Vine", "Roots", "Cloth", "Web", "Papyrus", "Lily", "Dust", "Debris", "Ripple", "Water", "Leaves",
            "Sapling", "Pebble", "Rock_Small", "Coin", "Candle", "Wax", "Splash", "Particle", "Ivy", "Fern",
        };

        /// <summary>Where a demo's play area is and where our characters start.</summary>
        public sealed class Layout
        {
            public string Source;
            public string Label;
            public Vector3 PlayCentre;     // y is ignored
            public Vector3 PlaySize;       // NavMesh and collider area (x, height, z)
            public Vector3 SahraTarget;    // y is ignored; the nearest free walkable spot is used
            public Vector3 ZafirTarget;
            public bool BlockWater;
        }

        public static readonly Layout OasisNight = new Layout
        {
            Source = "Assets/Toon Deserted Temples/Scenes/Demo_Scene_Oasis_Night.unity",
            Label = "Oasis Night",
            PlayCentre = new Vector3(78f, 0f, 70f),
            PlaySize = new Vector3(140f, 80f, 140f),
            SahraTarget = new Vector3(78f, 0f, 70f),
            ZafirTarget = new Vector3(72f, 0f, 70f),
            BlockWater = false,
        };

        /// <summary>Temple Gardens: the round sandy plaza with the red rug in the lily pond is the Garden of Dusk.</summary>
        public static readonly Layout TempleGardens = new Layout
        {
            Source = "Assets/Toon Deserted Temples/Scenes/Demo_Scene_Temple_Gardens.unity",
            Label = "Temple Gardens",
            PlayCentre = new Vector3(0f, 0f, 42f),         // the walled garden (z 53..118) and the causeway to the south
            PlaySize = new Vector3(90f, 110f, 170f),
            SahraTarget = new Vector3(-0.3f, 0f, 67f),     // south edge of the plaza
            ZafirTarget = new Vector3(2.2f, 0f, 76.5f),    // by the rug, near the pool
            BlockWater = true,
        };

        public static readonly Vector3 TempleGardensPlaza = new Vector3(-0.3f, 0f, 74.6f);

        [MenuItem("Ashes/Palace/Make Palace From Oasis Night")]
        public static void RunOasisNight() => Run(OasisNight);

        [MenuItem("Ashes/Palace/Make Palace From Temple Gardens")]
        public static void RunTempleGardens() => Run(TempleGardens);

        public static void Run(Layout layout)
        {
            // 11.12.2026: the Test scene was removed. Without it there are no gameplay objects to move, so stop here
            // before Palace.unity is overwritten.
            if (!File.Exists(TestPath))
            {
                Debug.LogWarning("[Ashes Palace] Skipped: " + TestPath + " no longer exists (removed 11.12.2026). Palace was not changed.");
                return;
            }
            // 1. Fresh copy of the demo as our Palace scene. Copying the file contents over the existing Palace.unity keeps
            //    its GUID, so the build list and anything else pointing at Palace stay valid.
            if (File.Exists(PalacePath))
            {
                File.Copy(layout.Source, PalacePath, true);
                AssetDatabase.ImportAsset(PalacePath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            }
            else if (!AssetDatabase.CopyAsset(layout.Source, PalacePath))
            {
                Debug.LogError("[Ashes Palace] Could not copy " + layout.Source + ".");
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
                var volumeGo = new GameObject("Global Volume (" + layout.Label + ")");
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

            var area = new Bounds(new Vector3(layout.PlayCentre.x, layout.PlaySize.y * 0.5f - 20f, layout.PlayCentre.z), layout.PlaySize);
            List<Bounds> water = WaterPlanes(palace, area);

            // 4. Sahra and Zafir on free walkable ground, facing each other.
            Vector3 spawn = FindGround(layout.SahraTarget, 12f, water);
            Vector3 zafirPos = FindGround(layout.ZafirTarget, 8f, water);
            GameObject sahra = palace.GetRootGameObjects().First(g => g.name == "P_Sahra");
            GameObject zafir = palace.GetRootGameObjects().First(g => g.name == "P_Zafir");
            sahra.transform.SetPositionAndRotation(spawn, Face(spawn, zafirPos));
            zafir.transform.SetPositionAndRotation(zafirPos, Face(zafirPos, spawn));
            var spawnMarker = new GameObject("PlayerSpawn");
            SceneManager.MoveGameObjectToScene(spawnMarker, palace);
            spawnMarker.transform.SetPositionAndRotation(spawn, sahra.transform.rotation);
            Debug.Log("[Ashes Palace] Sahra at " + spawn + ", Zafir at " + zafirPos + ".");

            // 5. Colliders: trunks for palms and trees, mesh colliders for solid pieces that have none.
            AddTrunkColliders(area);
            AddMissingMeshColliders(palace, area);

            // 6. Invisible walls where the ground is at water level, so Sahra can't walk or fall into the water.
            GameObject blockers = layout.BlockWater ? BlockWater(palace, water) : null;

            // 7. NavMesh for guards in the play area, from colliders (the water blockers are left out).
            var navGo = new GameObject("NavMesh (play area)");
            SceneManager.MoveGameObjectToScene(navGo, palace);
            navGo.transform.position = new Vector3(layout.PlayCentre.x, area.center.y, layout.PlayCentre.z);
            var surface = navGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Volume;
            surface.size = layout.PlaySize;
            surface.center = Vector3.zero;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(1 << IgnoreRaycastLayer);
            surface.BuildNavMesh();
            if (surface.navMeshData != null)
            {
                if (File.Exists(NavMeshPath)) AssetDatabase.DeleteAsset(NavMeshPath);
                AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);
                NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
                bool spawnOn = NavMesh.SamplePosition(spawn, out NavMeshHit a, 1.5f, NavMesh.AllAreas);
                bool zafirOn = NavMesh.SamplePosition(zafirPos, out NavMeshHit b, 1.5f, NavMesh.AllAreas);
                var path = new NavMeshPath();
                bool found = spawnOn && zafirOn && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
                Debug.Log("[Ashes Palace] NavMesh baked: " + tri.indices.Length / 3 + " triangles; Sahra on NavMesh: " + spawnOn +
                          ", Zafir on NavMesh: " + zafirOn + ", path between them: " + (found ? path.status.ToString() : "none") + ".");
            }

            EditorSceneManager.MarkSceneDirty(palace);
            EditorSceneManager.SaveScene(palace);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes Palace] Palace scene ready from " + layout.Label + ": " + PalacePath + ".");
        }

        private static Quaternion Face(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            d.y = 0f;
            return d.sqrMagnitude > 0.001f ? Quaternion.LookRotation(d.normalized) : Quaternion.identity;
        }

        /// <summary>Flat water planes (not waterfalls or ripples) inside the play area.</summary>
        private static List<Bounds> WaterPlanes(Scene scene, Bounds area)
        {
            var list = new List<Bounds>();
            GameObject waterRoot = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Water");
            if (waterRoot == null) return list;
            foreach (Renderer r in waterRoot.GetComponentsInChildren<Renderer>())
            {
                if (!r.name.StartsWith("Water") || r.bounds.size.y > 0.05f) continue;
                if (!area.Intersects(new Bounds(r.bounds.center, r.bounds.size + Vector3.up))) continue;
                list.Add(r.bounds);
                Debug.Log("[Ashes Palace] Water plane " + r.name + " at y " + r.bounds.center.y.ToString("0.0") + ", " + r.bounds.size.x + " x " + r.bounds.size.z + " m.");
            }
            return list;
        }

        private static bool InWater(Vector3 ground, List<Bounds> water)
        {
            foreach (Bounds w in water)
            {
                if (ground.x < w.min.x || ground.x > w.max.x || ground.z < w.min.z || ground.z > w.max.z) continue;
                if (ground.y < w.center.y + 0.35f) return true;
            }
            return false;
        }

        /// <summary>Nearest flat, free spot to the target (walkable slope, room for a 1.8 m character, not in the water).</summary>
        private static Vector3 FindGround(Vector3 target, float radius, List<Bounds> water)
        {
            Vector3 best = target;
            float bestDistance = float.MaxValue;
            for (float dx = -radius; dx <= radius; dx += 0.5f)
            {
                for (float dz = -radius; dz <= radius; dz += 0.5f)
                {
                    float d = dx * dx + dz * dz;
                    if (d >= bestDistance) continue;
                    var origin = new Vector3(target.x + dx, 300f, target.z + dz);
                    if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 600f)) continue;
                    if (hit.normal.y < 0.9f || InWater(hit.point, water)) continue;
                    if (Physics.CheckCapsule(hit.point + Vector3.up * 0.45f, hit.point + Vector3.up * 1.5f, 0.4f)) continue;
                    bestDistance = d;
                    best = hit.point;
                }
            }
            return best;
        }

        private static void AddTrunkColliders(Bounds area)
        {
            int trunks = 0;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                string n = t.name;
                bool tree = n.StartsWith("TFD_Palm_Tree") || n.StartsWith("TFD_Tree_");
                if (!tree || n.Contains("Broken") || n.Contains("_LOD") || !area.Contains(t.position) || t.GetComponentInChildren<Collider>(true) != null) continue;
                var c = t.gameObject.AddComponent<CapsuleCollider>();
                float sy = Mathf.Max(0.01f, t.lossyScale.y), sx = Mathf.Max(0.01f, t.lossyScale.x);
                c.radius = 0.35f / sx;
                c.height = 4f / sy;
                c.center = new Vector3(0f, 2f / sy, 0f);
                trunks++;
            }
            Debug.Log("[Ashes Palace] Trunk colliders added: " + trunks + ".");
        }

        private static void AddMissingMeshColliders(Scene scene, Bounds area)
        {
            var added = new Dictionary<string, int>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (GameplayRoots.Contains(root.name) || root.name == "Vegetation" || root.name == "Water" || root.name == "Particles") continue;
                IEnumerable<Transform> pieces = root.GetComponentsInChildren<LODGroup>(true).Select(g => g.transform)
                    .Concat(root.transform.Cast<Transform>().Where(t => t.GetComponentInChildren<LODGroup>(true) == null));
                foreach (Transform piece in pieces)
                {
                    if (!area.Contains(piece.position) || piece.GetComponentInChildren<Collider>(true) != null) continue;
                    if (SoftPieces.Any(s => piece.name.Contains(s))) continue;
                    MeshFilter mf = piece.GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name.Contains("LOD0") ? 0 : 1).FirstOrDefault(f => f.sharedMesh != null);
                    if (mf == null) continue;
                    Renderer r = mf.GetComponent<Renderer>();
                    if (r == null || r.bounds.size.magnitude < 1.2f) continue;
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                    added[root.name] = added.TryGetValue(root.name, out int n) ? n + 1 : 1;
                }
            }
            Debug.Log("[Ashes Palace] Mesh colliders added: " + (added.Count == 0 ? "none" : string.Join(", ", added.Select(kv => kv.Key + " " + kv.Value))) + ".");
        }

        /// <summary>
        /// A 1 m grid over each water plane: where the ground under a cell is at water level (or there is none), the cell
        /// gets blocked. Cells are merged into strips along x, each strip one box from 1 m under to 4 m over the water.
        /// </summary>
        private static GameObject BlockWater(Scene scene, List<Bounds> water)
        {
            var root = new GameObject("Water Blockers (invisible)");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.layer = IgnoreRaycastLayer;
            var modifier = root.AddComponent<NavMeshModifier>();
            modifier.ignoreFromBuild = true;
            int boxes = 0;
            foreach (Bounds w in water)
            {
                float y = w.center.y;
                for (float z = w.min.z + 0.5f; z < w.max.z; z += 1f)
                {
                    float stripStart = float.NaN;
                    for (float x = w.min.x + 0.5f; x < w.max.x + 1f; x += 1f)
                    {
                        bool wet = false;
                        if (x < w.max.x)
                        {
                            bool hit = Physics.Raycast(new Vector3(x, y + 60f, z), Vector3.down, out RaycastHit h, 120f);
                            wet = !hit || h.point.y < y + 0.35f;
                        }
                        if (wet && float.IsNaN(stripStart)) stripStart = x;
                        if (!wet && !float.IsNaN(stripStart))
                        {
                            var box = new GameObject("Blocker");
                            box.layer = IgnoreRaycastLayer;
                            box.transform.SetParent(root.transform, false);
                            float x0 = stripStart - 0.5f, x1 = x - 0.5f;
                            box.transform.position = new Vector3((x0 + x1) * 0.5f, y + 1.5f, z);
                            box.AddComponent<BoxCollider>().size = new Vector3(x1 - x0, 5f, 1f);
                            boxes++;
                            stripStart = float.NaN;
                        }
                    }
                }
            }
            Debug.Log("[Ashes Palace] Water blockers: " + boxes + " invisible boxes.");
            return root;
        }
    }
}
