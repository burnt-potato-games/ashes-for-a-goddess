// AI-assisted: Claude Code, 08.12.2026, dance platforms for the dance spots, made only of Toon Deserted Temples pieces. Reviewed by: pending.
using UnityEditor;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; Decor &gt; Build Dance Platforms: P_Decor_DancePlatform (6.6 m, Throne Hall) and P_Decor_DancePlatform_Small
    /// (4.9 m, King's Chamber). Pivot bottom centre, front +Z, walkable from all four sides by 0.2 m steps; placed by hand.
    /// </summary>
    public static class DancePlatformBuilder
    {
        private const string Pack = "Assets/Toon Deserted Temples/";
        private const string Kit = Pack + "Prefabs/Buildings/Building Kit/";
        private const string Folder = "Assets/_Project/Prefabs/Decor/";
        private const float Slab = 1.64f;      // TFD_Altar_02A is 1.64 x 0.80 x 1.64 m
        private const float Height = 0.4f;
        private const float StepHeight = 0.2f;
        private const float StepDepth = 0.7f;
        private const float Tiles = 0.06f;     // how far the pavement stands out of the stone

        [MenuItem("Ashes/Decor/Build Dance Platforms")]
        public static void Build()
        {
            Make("P_Decor_DancePlatform", 4, Kit + "TFD_Pavement_06A.prefab", 1.2f, 0.75f);
            Make("P_Decor_DancePlatform_Small", 3, Kit + "TFD_Pavement_06A.prefab", 0.85f, 0.5f);
            AssetDatabase.SaveAssets();
        }

        public static void BuildAndRender()
        {
            Build();
            DecorSetBuilder.RenderSet("Assets/_Project/Art/Renders/Decor/Decor_12_DancePlatforms_unity.jpg",
                                      new[] { "P_Decor_DancePlatform", "P_Decor_DancePlatform_Small" }, rowWidth: 20f, tight: true);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        private static void Make(string name, int n, string pavement, float pavementScale, float brazierScale)
        {
            var root = new GameObject(name);
            float half = n * Slab / 2f;

            // The stage: a grid of altar slabs, pressed down to 0.4 m, so the carved moulding runs round the edge.
            for (int x = 0; x < n; x++)
                for (int z = 0; z < n; z++)
                    Piece(root, Kit + "TFD_Altar_02A.prefab", new Vector3((x + 0.5f) * Slab - half, 0f, (z + 0.5f) * Slab - half), 0f,
                          new Vector3(1f, Height / 0.8f, 1f), false);

            // The patterned dance floor in the middle; its top is 0.1 m above its pivot.
            GameObject floor = Piece(root, pavement, Vector3.zero, 0f, new Vector3(pavementScale, 1f, pavementScale), false);
            float top = floor.GetComponentInChildren<Renderer>().bounds.max.y;
            floor.transform.localPosition = new Vector3(0f, Height + Tiles - top, 0f);
            float f = 2f * pavementScale;
            Box(root, "Stage", new Vector3(0f, Height / 2f, 0f), new Vector3(half * 2f, Height, half * 2f));
            Box(root, "Dance floor", new Vector3(0f, (Height + Tiles) / 2f, 0f), new Vector3(f * 2f, Height + Tiles, f * 2f));

            // One wide step in the middle of every side (TFD_Altar_01A: 1.64 x 1.00 x 3.20 m, long side along Z).
            for (int side = 0; side < 4; side++)
            {
                Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
                Vector3 at = turn * new Vector3(0f, 0f, half + StepDepth / 2f - 0.15f);
                Piece(root, Kit + "TFD_Altar_01A.prefab", at, side * 90f + 90f, new Vector3(StepDepth / 1.64f, StepHeight, 1f), false);
                Vector3 size = side % 2 == 0 ? new Vector3(3.2f, StepHeight, StepDepth) : new Vector3(StepDepth, StepHeight, 3.2f);
                Box(root, "Step " + side, at + Vector3.up * StepHeight / 2f, size);
            }

            // Corners: a burning brazier each, candles beside it.
            float c = half - 0.4f;
            for (int i = 0; i < 4; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 90f, 0f);
                Vector3 at = turn * new Vector3(c, Height, c);
                Piece(root, Kit + "TFD_Braizer_01A.prefab", at, i * 90f, Vector3.one * brazierScale, true);
                Vector3 bowl = at + Vector3.up * (2.4f * brazierScale);
                GameObject fire = Piece(root, Pack + "Particles/TFD_Fire_01A.prefab", bowl + Vector3.up * (0.75f * brazierScale), 0f, Vector3.one * brazierScale * 2.8f, false);
                foreach (Light own in fire.GetComponentsInChildren<Light>()) own.enabled = false; // four of the pack's fire lights burn the stone white
                foreach (ParticleSystem ps in fire.GetComponentsInChildren<ParticleSystem>())
                {
                    ParticleSystem.MainModule main = ps.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                }
                Piece(root, Pack + "Prefabs/Candles/TFD_Candles_Cluster_02A.prefab", at + turn * new Vector3(-0.62f, 0f, 0.1f), i * 90f, Vector3.one, false);
                Piece(root, Pack + "Prefabs/Candles/TFD_Candles_Cluster_01A.prefab", at + turn * new Vector3(0.1f, 0f, -0.62f), i * 90f + 40f, Vector3.one, false);
                if (i % 2 != 0) continue; // two warm lights on opposite corners are enough
                var light = new GameObject("Fire Light").AddComponent<Light>();
                light.transform.SetParent(root.transform, false);
                light.transform.localPosition = bowl + Vector3.up * 1.2f;
                light.type = LightType.Point;
                light.color = new Color(1f, 0.62f, 0.32f);
                light.range = 7f;
                light.intensity = 0.7f;
                light.shadows = LightShadows.None;
            }

            string path = Folder + name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            Debug.Log("[Ashes Decor] " + path + "  " + (half * 2f).ToString("0.00") + " m stage");
        }

        // keepColliders: false = the platform's own simple boxes carry the feet, not the many pack boxes.
        private static GameObject Piece(GameObject root, string prefab, Vector3 pos, float yaw, Vector3 scale, bool keepColliders)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
            if (asset == null) throw new System.InvalidOperationException("[Ashes Decor] Missing " + prefab);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * asset.transform.localRotation;
            go.transform.localScale = Vector3.Scale(asset.transform.localScale, scale);
            if (!keepColliders) foreach (Collider col in go.GetComponentsInChildren<Collider>()) col.enabled = false;
            return go;
        }

        private static void Box(GameObject root, string name, Vector3 centre, Vector3 size)
        {
            var go = new GameObject("Col " + name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = centre;
            go.AddComponent<BoxCollider>().size = size;
            go.isStatic = true;
        }
    }
}
