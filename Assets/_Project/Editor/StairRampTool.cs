// AI-assisted: Claude Code, 18.11.2026 (19.11.2026: WalkSurface layer; 20.11.2026: now makes linked smooth walk surfaces), one-click invisible walk ramps over selected stair pieces (Merve: "how can I make these stairs walkable"). Reviewed by: pending.
using UnityEditor;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes > Level > Add Walk Ramp To Selected Stairs: one invisible walk surface per selected stair piece.
    /// Since 20.11.2026 it makes the same linked smooth surfaces as Add Smooth Walk Surface To Selected Stairs
    /// (they follow their stairs when moved), instead of the old straight box ramps that stayed behind.
    /// For one staircase made of several pieces (S-curves), use Add Smooth Walk Surface with all pieces selected.
    /// Old box ramps ("WalkRamp_...") are upgraded by Ashes > Level > Rebuild Walk Surfaces And Bake NavMesh.
    /// </summary>
    public static class StairRampTool
    {
        [MenuItem("Ashes/Level/Add Walk Ramp To Selected Stairs")]
        public static void AddRamps()
        {
            GameObject[] selected = WalkSurfaceTool.FilterStairs(Selection.gameObjects);
            if (selected.Length == 0)
            {
                EditorUtility.DisplayDialog("Walk ramps", "Select one or more stair pieces in the Scene first.", "OK");
                return;
            }
            int made = 0;
            foreach (GameObject stairs in selected)
            {
                if (WalkSurfaceTool.Build(new[] { stairs }, true) != null) made++;
            }
            Debug.Log("[Ashes Level] Walk ramps added: " + made + " of " + selected.Length +
                      ". When you're done, run Ashes > Level > Rebuild Walk Surfaces And Bake NavMesh and save.");
        }

        [MenuItem("Ashes/Level/Add Walk Ramp To Selected Stairs", true)]
        private static bool CanAddRamps() => Selection.gameObjects.Length > 0;
    }
}
