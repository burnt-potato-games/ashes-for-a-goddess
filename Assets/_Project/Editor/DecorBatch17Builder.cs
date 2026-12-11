// AI-assisted: Claude Code, 09.12.2026, prefabs for decor batch 17 (hanging plants in their pots). Reviewed by: pending.
using UnityEditor;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Decor_Batch17.fbx (Art/Source/Decor/make_batch17.py) -> P_Decor_Hanging_*. Pivot at the top (ceiling plate);
    /// Hanging_WallArm has its back on the wall at z = 0, front +Z. No colliders, so nobody bumps into the leaves.
    /// </summary>
    public static class DecorBatch17Builder
    {
        private const string Fbx = "Assets/_Project/Art/Models/Decor/Decor_Batch17.fbx";

        [MenuItem("Ashes/Decor/Build Batch 17 (hanging plants)")]
        public static void Build()
        {
            if (Application.isPlaying) { Debug.LogWarning("[Ashes Decor] Stop Play mode first."); return; }
            AssetDatabase.Refresh();
            if (AssetImporter.GetAtPath(Fbx) == null) { Debug.LogError("[Ashes Decor] Missing " + Fbx); return; }
            var made = DecorSetBuilder.BuildSet("Decor_Batch17.fbx", null, "P_Decor_");
            foreach (string path in made)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                Object.DestroyImmediate(root.GetComponent<BoxCollider>());
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[Ashes Decor] Batch 17 done: " + made.Count + " hanging plants.");
        }

        /// <summary>Batch mode: builds the hanging plants and batch 16, and renders batch 16.</summary>
        public static void BuildAndRender()
        {
            Build();
            DecorBatch16Builder.Build();
            const string renders = "Assets/_Project/Art/Renders/Decor/Decor_17_";
            DecorSetBuilder.RenderSet(renders + "Seat_unity.jpg", new[] { "P_Decor_Seat_Palace", "P_Decor_Pouf_Red", "P_Decor_SideTable_Octagon" }, 30f, tight: true);
            DecorSetBuilder.RenderSet(renders + "Carpets_unity.jpg", new[] { "P_Decor_RedCarpet_Rect", "P_Decor_RedCarpet_Round", "P_Decor_RedCarpet_HalfRound", "P_Decor_RedCarpet_Stairs" }, 30f, tight: true);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }
}
