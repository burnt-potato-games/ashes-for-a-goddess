// AI-assisted: Claude Code, 20.11.2026, walk surfaces follow their stairs in the editor (Merve: "I moved some stairs but the ramps stay there"). Reviewed by: pending.
using System.Linq;
using Ashes.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Twice a second (in the editor, not in Play Mode, not while dragging a handle) it checks every walk surface:
    /// if its stairs moved, turned or scaled, the surface is rebuilt where they are now; if they were deleted, the
    /// surface is removed. The NavMesh is baked data and is not re-baked here (that takes a while): use
    /// Ashes > Level > Rebuild Walk Surfaces And Bake NavMesh when you are done moving things.
    /// </summary>
    [InitializeOnLoad]
    public static class WalkSurfaceAutoUpdate
    {
        private static double _next;
        private static bool _warned;

        static WalkSurfaceAutoUpdate()
        {
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup < _next) return;
            _next = EditorApplication.timeSinceStartup + 0.5;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || Application.isBatchMode) return;
            if (GUIUtility.hotControl != 0) return; // still dragging: wait until the move is finished
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return;

            foreach (var source in Object.FindObjectsByType<WalkSurfaceSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (source == null || !source.gameObject.scene.IsValid()) continue;
                if (source.AllStairsMissing())
                {
                    Debug.Log("[Ashes Level] " + source.name + " removed: its stairs were deleted. Re-bake the NavMesh when you're done (Ashes > Level > Rebuild Walk Surfaces And Bake NavMesh).");
                    Undo.DestroyObjectImmediate(source.gameObject);
                    _warned = true;
                    continue;
                }
                if (!source.StairsChanged()) continue;
                GameObject[] stairs = source.Stairs.Where(s => s != null).ToArray();
                if (WalkSurfaceTool.Build(stairs, true, source, false) == null) continue;
                if (!_warned)
                {
                    Debug.Log("[Ashes Level] " + source.name + " follows its stairs. When you're done moving things, re-bake the NavMesh: Ashes > Level > Rebuild Walk Surfaces And Bake NavMesh.");
                    _warned = true;
                }
            }
        }
    }
}
