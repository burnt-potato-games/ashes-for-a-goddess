// AI-assisted: Claude Code, 19.11.2026, smooth invisible walk surfaces over straight, S-curved and circular stairs (Merve: "some stairs are s curved so slopes do not exactly work"). Reviewed by: pending.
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
            GameObject surface = Build(selected, true);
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
        public static GameObject Build(GameObject[] stairs, bool saveMeshAsset)
        {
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
                Collider[] own = s.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger).ToArray();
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

            if (saveMeshAsset) mesh = SaveMesh(mesh, stairs[0]);

            GameObject root = GameObject.Find(RootName);
            if (root == null)
            {
                root = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(root, "Walk surface");
            }
            string name = "WalkSurface_" + stairs[0].name;
            Transform old = root.transform.Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Walk surface");
            go.transform.SetParent(root.transform, false);
            if (layer >= 0) go.layer = layer;
            go.isStatic = true;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            Debug.Log("[Ashes Level] " + name + ": " + hits + " step samples, " + triangles.Count / 3 + " triangles, " +
                      bounds.size.y.ToString("0.0") + " m high.");
            return go;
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

        private static Mesh SaveMesh(Mesh mesh, GameObject stairs)
        {
            if (!AssetDatabase.IsValidFolder(MeshFolder))
            {
                Directory.CreateDirectory(MeshFolder);
                AssetDatabase.Refresh();
            }
            string sceneName = stairs.scene.IsValid() && !string.IsNullOrEmpty(stairs.scene.name) ? stairs.scene.name : "Scene";
            string path = MeshFolder + "/" + sceneName + "_" + mesh.name.Replace(" ", "_") + "_" + Mathf.RoundToInt(stairs.transform.position.x) + "_" + Mathf.RoundToInt(stairs.transform.position.z) + ".asset";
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
