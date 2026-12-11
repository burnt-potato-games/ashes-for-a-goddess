// AI-assisted: Claude Code, 08.12.2026, prefabs for the fancy lanterns and candle holders (decor batch 12), and one menu that rebuilds all the renewed decor. Reviewed by: pending.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>Decor_Batch12.fbx (Art/Source/Decor/make_batch12.py) -> P_Decor_* lanterns and candle holders with the Toon pack's candles.</summary>
    public static class DecorBatch12Builder
    {
        private const string Folder = "Assets/_Project/Prefabs/Decor/";
        private const string Renders = "Assets/_Project/Art/Renders/Decor/Decor_";

        [MenuItem("Ashes/Decor/Build Batch 12 (fancy lanterns, candles)")]
        public static void Build()
        {
            var glow = AssetDatabase.LoadAssetAtPath<Material>(Folder + "M_Decor_LanternGlow.mat");
            foreach (string path in DecorSetBuilder.BuildSet("Decor_Batch12.fbx", new Dictionary<string, Material> { { "M_Decor_LanternGlow", glow } }, "P_Decor_"))
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                var box = root.GetComponent<BoxCollider>();
                switch (root.name.Replace("P_Decor_", ""))
                {
                    case "Lantern_Ornate_Floor":
                        Glow(root, new Vector3(0f, 0.55f, 0f), 6f, 1.6f);
                        break;
                    case "Lantern_Ornate_Stand":
                        Glow(root, new Vector3(-0.3f, 1.35f, 0f), 6f, 1.6f);
                        Block(box, 0.35f);
                        break;
                    case "Lantern_Ornate_Hanging":
                        Glow(root, new Vector3(0f, 0.45f, 0f), 6f, 1.6f);
                        Object.DestroyImmediate(box);
                        break;
                    case "Candelabra_Standing":
                        Ring(root, 6, 0.34f, 1.33f, 0f, "TFD_Candle_02A");
                        Candle(root, new Vector3(0f, 1.43f, 0f), "TFD_Candle_06A", 1f);
                        Glow(root, new Vector3(0f, 1.8f, 0f), 6f, 1.6f);
                        Block(box, 0.45f);
                        break;
                    case "Candelabra_Table":
                        Ring(root, 2, 0.14f, 0.285f, 0f, "TFD_Candle_02A", 0.75f);
                        Candle(root, new Vector3(0f, 0.325f, 0f), "TFD_Candle_02A", 0.85f);
                        Glow(root, new Vector3(0f, 0.6f, 0f), 3.5f, 1f);
                        break;
                    case "Sconce_Sun":
                        foreach (float x in new[] { -0.16f, 0.16f }) Candle(root, new Vector3(x, 0.25f, 0.17f), "TFD_Candle_02A", 0.9f);
                        Glow(root, new Vector3(0f, 0.55f, 0.3f), 5f, 1.4f);
                        Object.DestroyImmediate(box);
                        break;
                    case "Chandelier_Ring":
                        Ring(root, 12, 0.78f, 0.634f, 15f, "TFD_Candle_02A");
                        Glow(root, new Vector3(0f, 0.4f, 0f), 11f, 2.4f);
                        Object.DestroyImmediate(box);
                        break;
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Ring(GameObject root, int n, float r, float h, float off, string candle, float scale = 1f)
        {
            for (int i = 0; i < n; i++)
            {
                float a = (360f * i / n + off) * Mathf.Deg2Rad;
                Candle(root, new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r), candle, scale);
            }
        }

        private static void Candle(GameObject root, Vector3 pos, string name, float scale) =>
            AddPack(root, "Candles/" + name, pos, pos.x * 900f + pos.z * 500f, scale);

        /// <summary>Puts a Toon pack prefab into a decor prefab, without its colliders.</summary>
        public static void AddPack(GameObject root, string prefab, Vector3 pos, float yaw, float scale)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Toon Deserted Temples/Prefabs/" + prefab + ".prefab");
            if (asset == null) { Debug.LogWarning("[Ashes Decor] Missing " + prefab); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            foreach (Collider c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
        }

        private static void Block(BoxCollider box, float w)
        {
            box.center = new Vector3(0f, box.center.y, 0f);
            box.size = new Vector3(w, box.size.y, w);
        }

        private static void Glow(GameObject root, Vector3 pos, float range, float intensity)
        {
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(root.transform, false);
            l.transform.localPosition = pos;
            l.type = LightType.Point;
            l.color = new Color(1f, 0.72f, 0.42f);
            l.range = range;
            l.intensity = intensity * 0.5f;
            l.shadows = LightShadows.None;
        }

        [MenuItem("Ashes/Decor/Rebuild fountains, carpets, plants, statues, lanterns")]
        public static void BuildAll()
        {
            DecorBatch10Builder.Build();
            DecorSetBuilder.BuildBatch11();
            Build();
        }

        public static void BuildAndRenderAll()
        {
            BuildAll();
            DancePlatformBuilder.Build();
            Render("13_Fountains", "Fountain_Wall", "Fountain_Tiered", "Fountain_Basin");
            Render("13_Carpets", "Rug_Rect", "Rug_Round", "Rug_Runner");
            Render("13_Plants", "Plant_FlowerPlanter", "Plant_BushPot", "Plant_HangingPot", "Plant_PalmJar");
            Render("13_Goddesses", "Statue_SunGoddess", "Statue_SunGoddess_Flame", "Statue_Dancer");
            Render("13_Animals", "Statue_Lion", "Statue_Phoenix_Rising", "Statue_Phoenix_Small");
            Render("13_Lanterns", "Candelabra_Table", "Sconce_Sun", "Lantern_Ornate_Floor", "Candelabra_Standing", "Lantern_Ornate_Stand", "Lantern_Ornate_Hanging", "Chandelier_Ring");
            Render("12_DancePlatforms", "DancePlatform", "DancePlatform_Small");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        private static void Render(string file, params string[] names) =>
            DecorSetBuilder.RenderSet(Renders + file + "_unity.jpg", System.Array.ConvertAll(names, n => "P_Decor_" + n), 30f, tight: true);
    }
}
