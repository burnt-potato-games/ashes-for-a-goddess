// AI-assisted: Claude Code, 19.11.2026, smooth invisible walk surfaces over straight, S-curved and circular stairs (Merve: "some stairs are s curved so slopes do not exactly work"). Reviewed by: pending.
// AI-assisted: Claude Code, 20.11.2026, surfaces follow their stairs, rebuild + NavMesh bake menu, remove menu, selection checks (Merve: "I moved some stairs but the ramps stay there"). Reviewed by: pending.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ashes.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes > Level > Add Smooth Walk Surface To Selected Stairs. Select the stair pieces of one staircase
    /// (straight, S-curved or circular, one or several pieces), run it, then re-bake the NavMesh.
    /// It samples the steps every 0.2 m, lays one smooth invisible MeshCollider over the step noses that follows
    /// the curve exactly and only exists where there are stairs, and puts it under "Walk Ramps (invisible)" on the
    /// WalkSurface layer: Sahra's controller and the NavMesh use it, the camera and the foot IK ignore it.
    /// The visible steps keep their own colliders. Ctrl+Z undoes. Running it again on the same stairs replaces the old surface.
    /// Each surface remembers its stairs (WalkSurfaceSource): when they move, turn or scale it is rebuilt by itself,
    /// and when they are deleted it goes too. The NavMesh is baked data, so after changes use
    /// Ashes > Level > Rebuild Walk Surfaces And Bake NavMesh (or the NavMesh object's own Bake button).
    /// </summary>
    public static class WalkSurfaceTool
    {
        public const string LayerName = "WalkSurface";
        private const string RootName = "Walk Ramps (invisible)";
        private const string MeshFolder = "Assets/_Project/Art/Meshes/WalkSurfaces";
        private const float Cell = 0.2f;
        private const float Lift = 0.02f;
        private const float SkirtDepth = 0.35f;
        private const int Margin = 3;

        [MenuItem("Ashes/Level/Add Smooth Walk Surface To Selected Stairs")]
        public static void AddForSelection()
        {
            GameObject[] selected = Selection.gameObjects;
            if (selected.Length == 0)
            {
                EditorUtility.DisplayDialog("Smooth walk surface", "Select the stair pieces of one staircase first.", "OK");
                return;
            }
            GameObject[] stairs = FilterStairs(selected);
            if (stairs.Length == 0) return;
            GameObject surface = Build(stairs, true);
            if (surface != null)
            {
                Selection.activeGameObject = surface;
                Debug.Log("[Ashes Level] Smooth walk surface added: " + surface.name + ". Re-bake the NavMesh (select \"NavMesh (play area)\" > Bake).");
            }
        }

        [MenuItem("Ashes/Level/Add Smooth Walk Surface To Selected Stairs", true)]
        private static bool CanAdd() => Selection.gameObjects.Length > 0;

        /// <summary>Makes sure the WalkSurface layer exists and returns its index (or -1 if all user layers are taken).</summary>
        public static int EnsureLayer()
        {
            int existing = LayerMask.NameToLayer(LayerName);
            if (existing >= 0) return existing;
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty p = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(p.stringValue))
                {
                    p.stringValue = LayerName;
                    tagManager.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.SaveAssets();
                    return i;
                }
            }
            Debug.LogError("[Ashes Level] No free layer for " + LayerName + ".");
            return -1;
        }

        /// <summary>Builds the surface for these stair pieces. Returns the new GameObject, or null if no steps were found.</summary>
        public static GameObject Build(GameObject[] stairs, bool saveMeshAsset, WalkSurfaceSource existing = null, bool undo = true)
        {
            if (existing == null) existing = FindSourceFor(stairs);
            int layer = EnsureLayer();
            var colliders = new List<Collider>();
            var temporary = new List<Collider>();
            Bounds bounds = default;
            bool hasBounds = false;
            foreach (GameObject s in stairs)
            {
                foreach (Renderer r in s.GetComponentsInChildren<Renderer>())
                {
                    if (!hasBounds) { bounds = r.bounds; hasBounds = true; } else bounds.Encapsulate(r.bounds);
                }
                Collider[] own = s.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger && c.gameObject.layer != layer).ToArray();
                if (own.Length > 0) { colliders.AddRange(own); continue; }
                foreach (MeshFilter mf in s.GetComponentsInChildren<MeshFilter>().Where(m => m.sharedMesh != null))
                {
                    var temp = mf.gameObject.AddComponent<MeshCollider>();
                    temp.sharedMesh = mf.sharedMesh;
                    temporary.Add(temp);
                    colliders.Add(temp);
                }
            }
            if (!hasBounds || colliders.Count == 0)
            {
                Debug.LogWarning("[Ashes Level] No stair meshes in the selection.");
                return null;
            }

            Physics.SyncTransforms(); // colliders of just-moved objects must be up to date for the raycasts

            // Sample the step heights on a grid a little larger than the stairs (Margin cells of floor around them).
            Vector3 origin = new Vector3(bounds.min.x - Margin * Cell, 0f, bounds.min.z - Margin * Cell);
            int nx = Mathf.CeilToInt(bounds.size.x / Cell) + 2 * Margin + 1;
            int nz = Mathf.CeilToInt(bounds.size.z / Cell) + 2 * Margin + 1;
            var raw = new float[nx, nz];
            int hits = 0;
            for (int x = 0; x < nx; x++)
            for (int z = 0; z < nz; z++)
            {
                var ray = new Ray(new Vector3(origin.x + x * Cell, bounds.max.y + 2f, origin.z + z * Cell), Vector3.down);
                float best = float.NaN;
                foreach (Collider c in colliders)
                {
                    if (c.Raycast(ray, out RaycastHit hit, bounds.size.y + 4f) && hit.normal.y > 0.35f &&
                        (float.IsNaN(best) || hit.point.y > best))
                    {
                        best = hit.point.y;
                    }
                }
                raw[x, z] = best;
                if (!float.IsNaN(best)) hits++;
            }
            float[,] ground = SampleGround(raw, origin, bounds, colliders, layer);
            foreach (Collider t in temporary) Object.DestroyImmediate(t);
            if (hits < 4)
            {
                Debug.LogWarning("[Ashes Level] Found almost no steps under the selection, nothing added.");
                return null;
            }

            float[,] surface = WalkSurfaceMath.Build(raw, ground, 1, 1);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            WalkSurfaceMath.Triangulate(surface, origin, Cell, Lift, SkirtDepth, vertices, triangles);
            var mesh = new Mesh { name = "WalkSurface_" + stairs[0].name };
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();

            string name = "WalkSurface_" + stairs[0].name;
            GameObject go;
            WalkSurfaceSource source;
            if (existing != null)
            {
                go = existing.gameObject;
                source = existing;
                if (undo) Undo.RecordObjects(new Object[] { go, source, go.GetComponent<MeshCollider>() }, "Walk surface");
            }
            else
            {
                GameObject root = GameObject.Find(RootName);
                if (root == null)
                {
                    root = new GameObject(RootName);
                    if (undo) Undo.RegisterCreatedObjectUndo(root, "Walk surface");
                }
                Transform old = root.transform.Find(name);
                if (old != null && old.GetComponent<WalkSurfaceSource>() == null) Undo.DestroyObjectImmediate(old.gameObject); // old-style surface
                go = new GameObject(name);
                if (undo) Undo.RegisterCreatedObjectUndo(go, "Walk surface");
                go.transform.SetParent(root.transform, false);
                source = go.AddComponent<WalkSurfaceSource>();
                source.Id = System.Guid.NewGuid().ToString("N").Substring(0, 8);
            }
            go.name = name;
            if (layer >= 0) go.layer = layer;
            go.isStatic = true;
            var meshCollider = go.GetComponent<MeshCollider>();
            if (meshCollider == null) meshCollider = go.AddComponent<MeshCollider>();
            if (saveMeshAsset) mesh = SaveMesh(mesh, stairs[0], source.Id, meshCollider.sharedMesh);
            meshCollider.sharedMesh = null; // forces the collider to take the new shape
            meshCollider.sharedMesh = mesh;
            source.Stairs = stairs;
            source.RecordPoses();
            EditorUtility.SetDirty(source);
            if (go.scene.IsValid()) EditorSceneManager.MarkSceneDirty(go.scene);
            Debug.Log("[Ashes Level] " + name + ": " + hits + " step samples, " + triangles.Count / 3 + " triangles, " +
                      bounds.size.y.ToString("0.0") + " m high.");
            return go;
        }

        /// <summary>Keeps only real stair pieces: not the NavMesh object, not walk surfaces, not huge objects (a whole level).</summary>
        public static GameObject[] FilterStairs(GameObject[] selected, bool quiet = false)
        {
            var kept = new List<GameObject>();
            var skipped = new List<string>();
            foreach (GameObject g in selected)
            {
                bool isNav = g.GetComponent<Unity.AI.Navigation.NavMeshSurface>() != null;
                bool isWalk = g.GetComponentInParent<WalkSurfaceSource>() != null || g.name == RootName;
                Bounds b = default;
                bool any = false;
                foreach (Renderer r in g.GetComponentsInChildren<Renderer>())
                {
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                }
                if (!any)
                {
                    foreach (Collider c in g.GetComponentsInChildren<Collider>())
                    {
                        if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds);
                    }
                }
                bool huge = any && (b.size.x > 30f || b.size.z > 30f);
                if (isNav || isWalk || huge || !any) skipped.Add(g.name + (isNav ? " (NavMesh object)" : isWalk ? " (walk surface)" : huge ? " (too big for one staircase)" : " (no mesh)"));
                else kept.Add(g);
            }
            if (skipped.Count > 0 && !quiet)
            {
                string msg = "These are not stair pieces and were left out:\n- " + string.Join("\n- ", skipped) +
                             (kept.Count == 0 ? "\n\nSelect the stair pieces themselves (in the Scene view or the Hierarchy)." : "");
                if (Application.isBatchMode) Debug.LogWarning("[Ashes Level] " + msg);
                else EditorUtility.DisplayDialog("Smooth walk surface", msg, "OK");
            }
            return kept.ToArray();
        }

        /// <summary>The walk surface already built from any of these stairs, if there is one.</summary>
        public static WalkSurfaceSource FindSourceFor(GameObject[] stairs)
        {
            foreach (var source in Object.FindObjectsByType<WalkSurfaceSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (source.Stairs.Any(s => s != null && stairs.Contains(s))) return source;
            }
            return null;
        }

        [MenuItem("Ashes/Level/Remove Walk Surface From Selected Stairs")]
        public static void RemoveForSelection()
        {
            int removed = 0;
            foreach (GameObject g in Selection.gameObjects)
            {
                WalkSurfaceSource source = g.GetComponentInParent<WalkSurfaceSource>();
                if (source == null) source = FindSourceFor(new[] { g });
                if (source == null) continue;
                Undo.DestroyObjectImmediate(source.gameObject);
                removed++;
            }
            Debug.Log("[Ashes Level] Walk surfaces removed: " + removed + ". Re-bake the NavMesh (Ashes > Level > Rebuild Walk Surfaces And Bake NavMesh).");
        }

        /// <summary>
        /// Rebuilds every walk surface from where its stairs are now, removes surfaces whose stairs are gone,
        /// then bakes every NavMesh in the open scene and saves it over the old NavMesh file. Save the scene afterwards.
        /// </summary>
        [MenuItem("Ashes/Level/Rebuild Walk Surfaces And Bake NavMesh")]
        public static void RebuildAllAndBake()
        {
            int converted = ConvertLegacy(out int staleRemoved);
            if (converted + staleRemoved > 0)
                Debug.Log("[Ashes Level] Old ramps upgraded: " + converted + " staircases now have a linked walk surface; " + staleRemoved + " old ramps removed.");
            int rebuilt = 0, removed = 0;
            foreach (var source in Object.FindObjectsByType<WalkSurfaceSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (source.AllStairsMissing()) { Undo.DestroyObjectImmediate(source.gameObject); removed++; continue; }
                Build(source.Stairs.Where(s => s != null).ToArray(), true, source);
                rebuilt++;
            }
            // Surfaces made before 20.11.2026 don't know their stairs: name them so they can be redone.
            GameObject root = GameObject.Find(RootName);
            var legacy = new List<string>();
            if (root != null)
            {
                foreach (Transform t in root.transform)
                {
                    if (t.GetComponent<Collider>() != null && t.GetComponent<WalkSurfaceSource>() == null) legacy.Add(t.name);
                }
            }
            int baked = BakeNavMeshes();
            Debug.Log("[Ashes Level] Walk surfaces rebuilt: " + rebuilt + ", removed (stairs deleted): " + removed + ", NavMeshes baked: " + baked + ". Save the scene.");
            if (legacy.Count > 0)
            {
                string msg = "These old ramps could not be matched to their stairs, so they were not moved:\n- " +
                             string.Join("\n- ", legacy) + "\n\nDelete them in the Hierarchy (under \"" + RootName + "\"), select their stairs, run Add Smooth Walk Surface again, then run this menu again.";
                if (Application.isBatchMode) Debug.LogWarning("[Ashes Level] " + msg);
                else EditorUtility.DisplayDialog("Walk surfaces", msg, "OK");
            }
        }

        /// <summary>
        /// Upgrades ramps made before 20.11.2026 (box "WalkRamp_&lt;stairs&gt;" and unlinked "WalkSurface_&lt;stairs&gt;"):
        /// finds their stairs by name, builds one linked walk surface per staircase and deletes the old ramps.
        /// Old ramps whose stairs are gone are deleted; ones whose name matches several objects are kept and listed.
        /// </summary>
        public static int ConvertLegacy(out int removed)
        {
            removed = 0;
            var legacy = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(t => t.GetComponent<WalkSurfaceSource>() == null && t.GetComponent<Collider>() != null &&
                            (t.name.StartsWith("WalkRamp_") || t.name.StartsWith("WalkSurface_")))
                .Select(t => t.gameObject).ToList();
            if (legacy.Count == 0) return 0;
            var byName = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(t => !t.name.StartsWith("WalkRamp_") && !t.name.StartsWith("WalkSurface_") && t.GetComponentInParent<WalkSurfaceSource>() == null)
                .GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.Select(t => t.gameObject).ToList());
            var stairsToBuild = new List<GameObject>();
            var unclear = new List<string>();
            foreach (GameObject old in legacy)
            {
                string stairsName = old.name.StartsWith("WalkRamp_") ? old.name.Substring("WalkRamp_".Length) : old.name.Substring("WalkSurface_".Length);
                byName.TryGetValue(stairsName, out List<GameObject> found);
                GameObject[] candidates = found == null ? new GameObject[0] : FilterStairs(found.ToArray(), true);
                if (candidates.Length > 1) { unclear.Add(old.name); continue; }
                if (candidates.Length == 1 && !stairsToBuild.Contains(candidates[0])) stairsToBuild.Add(candidates[0]);
                Undo.DestroyObjectImmediate(old);
                removed++;
            }
            int built = 0;
            foreach (GameObject s in stairsToBuild)
            {
                if (FindSourceFor(new[] { s }) != null || Build(new[] { s }, true) != null) built++;
            }
            if (unclear.Count > 0)
                Debug.LogWarning("[Ashes Level] Kept these old ramps: several objects have their stairs' name, so I can't tell which one they belong to. Delete them and add the walk surface again:\n- " + string.Join("\n- ", unclear));
            return built;
        }

        /// <summary>Bakes every NavMeshSurface in the open scenes (characters left out) and saves each over its old file.</summary>
        public static int BakeNavMeshes()
        {
            var characters = Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None).Select(c => c.gameObject).Where(g => g.activeSelf).ToList();
            foreach (GameObject g in characters) g.SetActive(false); // otherwise the NavMesh is baked on top of their capsules
            int baked = 0;
            try
            {
                foreach (var surface in Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(FindObjectsSortMode.None))
                {
                    string path = surface.navMeshData != null ? AssetDatabase.GetAssetPath(surface.navMeshData) : "";
                    if (string.IsNullOrEmpty(path))
                    {
                        string scenePath = surface.gameObject.scene.path;
                        string parent = Path.GetDirectoryName(scenePath).Replace('\\', '/');
                        string sceneName = Path.GetFileNameWithoutExtension(scenePath);
                        if (!AssetDatabase.IsValidFolder(parent + "/" + sceneName)) AssetDatabase.CreateFolder(parent, sceneName);
                        path = parent + "/" + sceneName + "/NavMesh-" + surface.gameObject.name + ".asset";
                    }
                    Undo.RecordObject(surface, "Bake NavMesh");
                    surface.BuildNavMesh();
                    if (surface.navMeshData == null) continue;
                    if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(surface.navMeshData, path);
                    EditorUtility.SetDirty(surface);
                    EditorSceneManager.MarkSceneDirty(surface.gameObject.scene);
                    baked++;
                }
            }
            finally
            {
                foreach (GameObject g in characters) g.SetActive(true);
            }
            AssetDatabase.SaveAssets();
            return baked;
        }

        /// <summary>
        /// Floor and landings right around the stairs (within Margin cells): the highest walkable hit that is not the
        /// stairs themselves, another walk surface, a trigger or a character. Lets the surface meet the floor smoothly.
        /// </summary>
        private static float[,] SampleGround(float[,] stairs, Vector3 origin, Bounds bounds, List<Collider> own, int walkLayer)
        {
            int nx = stairs.GetLength(0), nz = stairs.GetLength(1);
            var ground = new float[nx, nz];
            var ownSet = new HashSet<Collider>(own);
            int mask = ~(1 << 2); // not Ignore Raycast
            if (walkLayer >= 0) mask &= ~(1 << walkLayer);
            for (int x = 0; x < nx; x++)
            for (int z = 0; z < nz; z++)
            {
                ground[x, z] = float.NaN;
                if (WalkSurfaceMath.Valid(stairs[x, z]) || !NearStairs(stairs, x, z)) continue;
                var start = new Vector3(origin.x + x * Cell, bounds.max.y + 2f, origin.z + z * Cell);
                float best = float.NaN;
                foreach (RaycastHit hit in Physics.RaycastAll(start, Vector3.down, bounds.size.y + 6f, mask, QueryTriggerInteraction.Ignore))
                {
                    if (ownSet.Contains(hit.collider) || hit.collider is CharacterController || hit.normal.y < 0.7f) continue;
                    if (hit.point.y > bounds.max.y + 0.3f) continue; // a roof or a beam above, not the floor
                    if (float.IsNaN(best) || hit.point.y > best) best = hit.point.y;
                }
                ground[x, z] = best;
            }
            return ground;
        }

        private static bool NearStairs(float[,] stairs, int x, int z)
        {
            for (int dx = -Margin; dx <= Margin; dx++)
            for (int dz = -Margin; dz <= Margin; dz++)
            {
                int i = x + dx, j = z + dz;
                if (i >= 0 && j >= 0 && i < stairs.GetLength(0) && j < stairs.GetLength(1) && WalkSurfaceMath.Valid(stairs[i, j])) return true;
            }
            return false;
        }

        private static Mesh SaveMesh(Mesh mesh, GameObject stairs, string id, Mesh previous)
        {
            // Rebuilding: overwrite the file this surface already uses, so moving stairs leaves no old files behind.
            string previousPath = previous != null ? AssetDatabase.GetAssetPath(previous) : "";
            if (!string.IsNullOrEmpty(previousPath) && previousPath.StartsWith(MeshFolder))
            {
                EditorUtility.CopySerialized(mesh, previous);
                previous.name = mesh.name;
                AssetDatabase.SaveAssets();
                return previous;
            }
            if (!AssetDatabase.IsValidFolder(MeshFolder))
            {
                Directory.CreateDirectory(MeshFolder);
                AssetDatabase.Refresh();
            }
            string sceneName = stairs.scene.IsValid() && !string.IsNullOrEmpty(stairs.scene.name) ? stairs.scene.name : "Scene";
            string path = MeshFolder + "/" + sceneName + "_" + mesh.name.Replace(" ", "_") + "_" + id + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                AssetDatabase.SaveAssets();
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
