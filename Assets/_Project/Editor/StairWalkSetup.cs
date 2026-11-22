// AI-assisted: Claude Code, 19.11.2026, sets up P_Sahra for smooth stair walking (StepSmoothing + ground layers). Reviewed by: pending.
using Ashes.Player;
using UnityEditor;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes > Player > Set Up Smooth Stair Walking: adds StepSmoothing to P_Sahra (smoothing the visible body and
    /// the CameraTarget) and lets PlayerMovement snap onto Default + WalkSurface ground. Safe to run again.
    /// </summary>
    public static class StairWalkSetup
    {
        private const string SahraPrefab = "Assets/_Project/Prefabs/Player/P_Sahra.prefab";
        private static readonly string[] SmoothedChildren = { "Body_Placeholder", "Facing_Placeholder", "CameraTarget" };

        [MenuItem("Ashes/Player/Set Up Smooth Stair Walking")]
        public static void ConfigureSahra()
        {
            int walkLayer = WalkSurfaceTool.EnsureLayer();
            GameObject root = PrefabUtility.LoadPrefabContents(SahraPrefab);
            try
            {
                var smoothing = root.GetComponent<StepSmoothing>();
                if (smoothing == null) smoothing = root.AddComponent<StepSmoothing>();
                var so = new SerializedObject(smoothing);
                SerializedProperty list = so.FindProperty("_smoothed");
                list.ClearArray();
                foreach (string child in SmoothedChildren)
                {
                    Transform t = root.transform.Find(child);
                    if (t == null) continue;
                    list.InsertArrayElementAtIndex(list.arraySize);
                    list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = t;
                }
                so.ApplyModifiedPropertiesWithoutUndo();

                var movement = root.GetComponent<PlayerMovement>();
                if (movement != null)
                {
                    var mso = new SerializedObject(movement);
                    int mask = 1 << 0; // Default
                    if (walkLayer >= 0) mask |= 1 << walkLayer;
                    mso.FindProperty("_groundLayers").intValue = mask;
                    mso.FindProperty("_snapToGround").boolValue = true;
                    mso.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(root, SahraPrefab);
                Debug.Log("[Ashes Player] P_Sahra: StepSmoothing on " + list.arraySize + " children, ground snap on Default + " + WalkSurfaceTool.LayerName + ".");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
