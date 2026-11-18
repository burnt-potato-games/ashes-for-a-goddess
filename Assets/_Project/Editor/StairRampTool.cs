// AI-assisted: Claude Code, 18.11.2026 (19.11.2026: WalkSurface layer), one-click invisible walk ramps over selected stair pieces (Merve: "how can I make these stairs walkable"). Reviewed by: pending.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Select one or more straight stair pieces in the Scene and use Ashes > Level > Add Walk Ramp To Selected Stairs.
    /// Each gets an invisible box collider lying on its steps, from the bottom edge to the top edge, so Sahra walks up
    /// smoothly and the NavMesh bakes over it. The ramps go under one "Walk Ramps (invisible)" object; Ctrl+Z undoes.
    /// Re-bake the NavMesh afterwards (select "NavMesh (play area)" > Bake). For curved or spiral stairs use
    /// Ashes > Level > Add Smooth Walk Surface To Selected Stairs (WalkSurfaceTool) instead.
    /// </summary>
    public static class StairRampTool
    {
        private const string RootName = "Walk Ramps (invisible)";

        [MenuItem("Ashes/Level/Add Walk Ramp To Selected Stairs")]
        public static void AddRamps()
        {
            GameObject[] selected = Selection.gameObjects;
            if (selected.Length == 0)
            {
                EditorUtility.DisplayDialog("Walk ramps", "Select one or more stair pieces in the Scene first.", "OK");
                return;
            }

            GameObject root = GameObject.Find(RootName);
            if (root == null)
            {
                root = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(root, "Walk ramps");
            }

            int made = 0;
            foreach (GameObject stairs in selected)
            {
                if (MakeRamp(stairs, root.transform)) made++;
            }
            Debug.Log("[Ashes Level] Walk ramps added: " + made + " of " + selected.Length + ". Re-bake the NavMesh to include them.");
        }

        [MenuItem("Ashes/Level/Add Walk Ramp To Selected Stairs", true)]
        private static bool CanAddRamps() => Selection.gameObjects.Length > 0;

        private static bool MakeRamp(GameObject stairs, Transform parent)
        {
            Renderer[] renderers = stairs.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                Debug.LogWarning("[Ashes Level] " + stairs.name + " has no mesh, skipped.");
                return false;
            }
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);

            // Heights of the step surface near the four edges, measured on this object's own meshes and colliders.
            float inset = 0.25f;
            var edges = new Dictionary<string, Vector3>
            {
                { "-x", new Vector3(b.min.x + inset, 0f, b.center.z) },
                { "+x", new Vector3(b.max.x - inset, 0f, b.center.z) },
                { "-z", new Vector3(b.center.x, 0f, b.min.z + inset) },
                { "+z", new Vector3(b.center.x, 0f, b.max.z - inset) },
            };
            var heights = new Dictionary<string, float>();
            foreach (var e in edges) heights[e.Key] = SurfaceHeight(stairs, e.Value, b);

            float dx = heights["+x"] - heights["-x"], dz = heights["+z"] - heights["-z"];
            bool alongX = Mathf.Abs(dx) >= Mathf.Abs(dz);
            string lowKey = alongX ? (dx > 0f ? "-x" : "+x") : (dz > 0f ? "-z" : "+z");
            string highKey = alongX ? (dx > 0f ? "+x" : "-x") : (dz > 0f ? "+z" : "-z");
            if (Mathf.Abs(alongX ? dx : dz) < 0.2f)
            {
                Debug.LogWarning("[Ashes Level] " + stairs.name + " looks flat (no height difference found), skipped.");
                return false;
            }

            // Run the ramp edge to edge (not just between the sample points) so it meets the floors at both ends.
            Vector3 low = edges[lowKey], high = edges[highKey];
            Vector3 dir = (high - low).normalized;
            low -= dir * inset;
            high += dir * inset;
            low.y = heights[lowKey];
            high.y = heights[highKey];
            float width = alongX ? b.size.z : b.size.x;

            var ramp = new GameObject("WalkRamp_" + stairs.name);
            Undo.RegisterCreatedObjectUndo(ramp, "Walk ramp");
            ramp.transform.SetParent(parent, true);
            ramp.transform.position = (low + high) * 0.5f;
            ramp.transform.rotation = Quaternion.LookRotation(high - low, Vector3.up);
            int layer = WalkSurfaceTool.EnsureLayer(); // controller + NavMesh use it; camera and foot IK ignore it
            if (layer >= 0) ramp.layer = layer;
            var box = ramp.AddComponent<BoxCollider>();
            box.size = new Vector3(Mathf.Max(0.8f, width - 0.2f), 0.1f, (high - low).magnitude + 0.3f);
            float slope = Mathf.Atan2(high.y - low.y, new Vector2(high.x - low.x, high.z - low.z).magnitude) * Mathf.Rad2Deg;
            Debug.Log("[Ashes Level] Ramp for " + stairs.name + ": " + (high.y - low.y).ToString("0.0") + " m up over " +
                      new Vector2(high.x - low.x, high.z - low.z).magnitude.ToString("0.0") + " m (" + slope.ToString("0") + " degrees)" +
                      (slope > 40f ? " - steep: Sahra's controller allows 45 degrees." : "."));
            return true;
        }

        /// <summary>Highest point of this object's colliders (or, without colliders, its bounds top) at a spot.</summary>
        private static float SurfaceHeight(GameObject stairs, Vector3 at, Bounds b)
        {
            var ray = new Ray(new Vector3(at.x, b.max.y + 5f, at.z), Vector3.down);
            float best = float.NegativeInfinity;
            foreach (Collider c in stairs.GetComponentsInChildren<Collider>())
            {
                if (c.enabled && c.Raycast(ray, out RaycastHit hit, b.size.y + 10f)) best = Mathf.Max(best, hit.point.y);
            }
            if (!float.IsNegativeInfinity(best)) return best;
            foreach (MeshFilter mf in stairs.GetComponentsInChildren<MeshFilter>().Where(m => m.sharedMesh != null))
            {
                // No collider: use a temporary one to measure the mesh.
                var temp = mf.gameObject.AddComponent<MeshCollider>();
                temp.sharedMesh = mf.sharedMesh;
                if (temp.Raycast(ray, out RaycastHit hit, b.size.y + 10f)) best = Mathf.Max(best, hit.point.y);
                Object.DestroyImmediate(temp);
            }
            return float.IsNegativeInfinity(best) ? b.min.y : best;
        }
    }
}
