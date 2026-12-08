// AI-assisted: Claude Code, 08.12.2026, prefabs for the red roses and the new potted plants (decor batch 13). Reviewed by: pending.
using UnityEditor;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>Decor_Batch13.fbx (Art/Source/Decor/make_batch13.py) -> P_Decor_Plant_* with the Toon pack's plants in the pots.</summary>
    public static class DecorBatch13Builder
    {
        [MenuItem("Ashes/Decor/Build Batch 13 (roses, plants)")]
        public static void Build()
        {
            foreach (string path in DecorSetBuilder.BuildSet("Decor_Batch13.fbx", null, "P_Decor_"))
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                var box = root.GetComponent<BoxCollider>();
                switch (root.name.Replace("P_Decor_Plant_", ""))
                {
                    case "RoseUrn": Block(box, 0.6f, 0.75f); break;
                    case "RosePot": Block(box, 0.5f, 0.6f); break;
                    case "RoseTree": Block(box, 0.54f, 1.2f); break;
                    case "RoseVase": Block(box, 0.18f, 0.27f); break;
                    case "FernBowl":
                        Plant(root, "Plants/TFD_Plant_06A", Vector3.up * 0.32f, 20f, 0.5f);
                        break;
                    case "GlazedJar":
                        Plant(root, "Plants/TFD_Plant_03A", Vector3.up * 0.86f, 30f, 0.55f);
                        Block(box, 0.56f, 0.9f);
                        break;
                    case "BrassPot":
                        Plant(root, "Trees/TFD_Palm_Sapling_02A", Vector3.up * 0.49f, 0f, 0.6f);
                        break;
                    case "FlowerDrum":
                        for (int i = 0; i < 6; i++)
                        {
                            float a = i * 60f * Mathf.Deg2Rad;
                            Plant(root, "Plants/TFD_Flowers_Patch_01C", new Vector3(Mathf.Cos(a) * 0.13f, 0.4f, Mathf.Sin(a) * 0.13f), i * 97f, 0.5f);
                        }
                        break;
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void BuildAndRender()
        {
            Build();
            Render("14_Roses", "RosePot", "RoseBox", "RoseUrn", "RoseTree", "RoseVase");
            Render("14_Plants", "FlowerDrum", "FernBowl", "BrassPot", "GlazedJar");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        private static void Render(string file, params string[] names) =>
            DecorSetBuilder.RenderSet("Assets/_Project/Art/Renders/Decor/Decor_" + file + "_unity.jpg", System.Array.ConvertAll(names, n => "P_Decor_Plant_" + n), 30f, tight: true);

        private static void Plant(GameObject root, string prefab, Vector3 pos, float yaw, float scale) =>
            DecorBatch12Builder.AddPack(root, "Vegetation/" + prefab, pos, yaw, scale);

        // Only the pot blocks the way, not the leaves.
        private static void Block(BoxCollider box, float width, float height)
        {
            box.center = new Vector3(0f, height / 2f, 0f);
            box.size = new Vector3(width, height, width);
        }
    }
}
