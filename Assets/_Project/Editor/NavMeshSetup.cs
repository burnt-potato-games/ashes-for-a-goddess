// AI-assisted: Claude Code, 14.12.2026, the whole level gets a NavMesh (Merve 14.12: NPCs walk anywhere: palace, gardens, gate, temples and the paths between), without furniture, props and water. Reviewed by: pending.
using System.Linq;
using System.Text.RegularExpressions;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Marks what nobody walks on, then bakes. The marks are normal components in the scene, so the surface's own Bake
    /// button and "Rebuild Walk Surfaces And Bake NavMesh" respect them too. Run it again after placing new props outdoors.
    /// </summary>
    public static class NavMeshSetup
    {
        private const int NotWalkable = 1;
        private const string WaterRoot = "NavMesh Water (not walkable)";

        // From the Caravan Rest in the west to behind the fire of the Crimson Zenith in the east.
        private static readonly Vector3 Min = new Vector3(-175f, -115f, -440f), Max = new Vector3(205f, -5f, 130f);

        // Loose things of the asset pack. Beams, columns, walls and pavements are the building itself.
        private static readonly Regex Prop = new Regex("^TFD_(Barrel|Basket|Bowl|Box|Braizer|Chair|Chest|Console|Gold|Lamp|Palm|Pot|Railing|Rock_Small|Small_Rock|Rubble|Sack|Sarcoph|Stone|Table|Tree|Urn|Wheel|Altar|Sundial|Fountain|Wall_Block)");

        // Courtyard, city gate, water temple, long road, the way up to the Crimson Zenith, its door. The path search gives up on very
        // long ways, so "can it be walked to" is asked from the nearest two.
        private static readonly Vector3[] Hubs =
        {
            new Vector3(-1.7f, -62.8f, -319f), new Vector3(0.4f, -58.8f, -232.6f), new Vector3(-7.9f, -75.6f, -176.6f), new Vector3(-8f, -75.2f, -127.8f),
            new Vector3(6f, -72.9f, -82.8f), new Vector3(-91f, -71.4f, -87f), new Vector3(108.6f, -69.5f, 2.4f), new Vector3(145.7f, -54.6f, 39.8f),
        };

        [MenuItem("Ashes/Level/Set Up And Bake NPC NavMesh")]
        public static void SetUp()
        {
            NavMeshSurface surface = Object.FindFirstObjectByType<NavMeshSurface>();
            GameObject furniture = GameObject.Find("INTERIOR DESIGN");
            if (surface == null || furniture == null)
            {
                Debug.LogWarning("[Ashes NavMesh] Open the Palace scene first (NavMesh (play area) and INTERIOR DESIGN are needed).");
                return;
            }
            Undo.RecordObject(surface, "NavMesh bounds");
            surface.center = surface.transform.InverseTransformPoint((Min + Max) * 0.5f);
            surface.size = Max - Min;

            Mark(furniture, NotWalkable);
            foreach (Transform t in furniture.transform)
                if (t.name.StartsWith("P_Decor_DancePlatform")) Mark(t.gameObject, 0); // danced and walked on
            int water = Water(surface.transform.parent);
            Physics.SyncTransforms();
            WalkSurfaceTool.BakeNavMeshes();

            // Props that can be climbed from the floor; marking one can open another, so a few rounds.
            int props = 0;
            for (int round = 0; round < 4; round++)
            {
                int more = MarkProps(furniture.transform, surface.transform);
                if (more == 0) break;
                props += more;
                WalkSurfaceTool.BakeNavMeshes();
            }
            EditorSceneManager.MarkSceneDirty(surface.gameObject.scene);
            Debug.Log("[Ashes NavMesh] Baked. New marks: " + props + " props; " + water + " water areas; all furniture under INTERIOR DESIGN.");
        }

        private static void Mark(GameObject g, int area)
        {
            NavMeshModifier m = g.GetComponent<NavMeshModifier>();
            if (m == null) m = Undo.AddComponent<NavMeshModifier>(g);
            m.overrideArea = true;
            m.area = area;
            m.applyToChildren = true;
            EditorUtility.SetDirty(m);
        }

        // The water planes have no colliders: without this people would walk on the pool floors.
        private static int Water(Transform parent)
        {
            Transform old = parent.Find(WaterRoot);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            var root = new GameObject(WaterRoot);
            Undo.RegisterCreatedObjectUndo(root, "NavMesh water");
            root.transform.SetParent(parent, false);
            int n = 0;
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!Regex.IsMatch(r.name, @"^Water( \(\d+\))?$") || r.transform.parent == null || r.transform.parent.name != "Water") continue;
                // Deeper floors cannot be reached, and more would cut the floor of the terrace below; nothing dry lies under the courtyard pools (Water (14), (15)).
                float depth = r.transform.root.name == "PALACE" && (r.name == "Water (14)" || r.name == "Water (15)") ? 12f : 2.4f;
                var g = new GameObject("No walking: " + r.transform.root.name + " " + r.name);
                g.transform.SetParent(root.transform, false);
                g.transform.SetPositionAndRotation(r.bounds.center, Quaternion.identity);
                NavMeshModifierVolume v = g.AddComponent<NavMeshModifierVolume>();
                v.center = new Vector3(0f, 0.05f - depth * 0.5f, 0f);
                v.size = new Vector3(r.bounds.size.x, depth, r.bounds.size.z);
                v.area = NotWalkable;
                n++;
            }
            return n;
        }

        private static int MarkProps(Transform furniture, Transform surface)
        {
            var path = new NavMeshPath();
            int n = 0;
            foreach (Collider c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (c.isTrigger || c is TerrainCollider || c.transform.IsChildOf(furniture) || c.GetComponent<NavMeshModifier>() != null) continue;
                MeshFilter mesh = c.GetComponent<MeshFilter>();
                if (!Prop.IsMatch(mesh != null && mesh.sharedMesh != null ? mesh.sharedMesh.name : c.name)) continue;
                Bounds b = c.bounds;
                if (b.size.y < 0.25f || !Climbable(c, b, path)) continue;
                Mark(c.gameObject, NotWalkable);
                n++;
            }
            return n;
        }

        /// <summary>Can this place on the NavMesh be walked to from the level's main places?</summary>
        public static bool Reached(Vector3 at, NavMeshPath path)
        {
            foreach (Vector3 hub in Hubs.OrderBy(h => (h - at).sqrMagnitude).Take(2))
                if (NavMesh.SamplePosition(hub, out NavMeshHit start, 2f, NavMesh.AllAreas) && NavMesh.CalculatePath(start.position, at, NavMesh.AllAreas, path)
                    && path.status == NavMeshPathStatus.PathComplete) return true;
            return false;
        }

        private static bool Climbable(Collider c, Bounds b, NavMeshPath path)
        {
            for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
            {
                var from = new Vector3(b.center.x + x * b.extents.x * 0.5f, b.max.y + 0.3f, b.center.z + z * b.extents.z * 0.5f);
                if (!c.Raycast(new Ray(from, Vector3.down), out RaycastHit top, b.size.y + 1f)) continue;
                if (!NavMesh.SamplePosition(top.point, out NavMeshHit on, 0.25f, NavMesh.AllAreas) || Mathf.Abs(on.position.y - top.point.y) > 0.2f) continue;
                if (Reached(on.position, path)) return true;
            }
            return false;
        }
    }
}
