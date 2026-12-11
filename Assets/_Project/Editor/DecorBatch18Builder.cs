// AI-assisted: Claude Code, 09.12.2026, prefabs for decor batch 18 (curtains, braziers, guard post, king's desk, hiding spots and story props). Reviewed by: pending.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Decor_Batch18.fbx (Art/Source/Decor/make_batch18.py) -> P_Decor_*. Wall pieces (FireBowl_Wall, DutyBoard_Wall)
    /// have their back on the wall at z = 0, front +Z. The braziers get the Toon pack's fire and a light.
    /// Curtains block (hiding spots); small story props and the loose tile have no collider.
    /// </summary>
    public static class DecorBatch18Builder
    {
        private const string Folder = "Assets/_Project/Prefabs/Decor/";
        private const string Fire = "Assets/Toon Deserted Temples/Particles/TFD_Fire_01A.prefab";
        private const string Embers = "Assets/Toon Deserted Temples/Particles/TFD_Fire_Embers_01A.prefab";

        [MenuItem("Ashes/Decor/Build Batch 18 (curtains, braziers, guard post, story props)")]
        public static void Build()
        {
            if (Application.isPlaying) { Debug.LogWarning("[Ashes Decor] Stop Play mode first."); return; }
            AssetDatabase.Refresh();
            var glow = AssetDatabase.LoadAssetAtPath<Material>(Folder + "M_Decor_LanternGlow.mat");
            var made = DecorSetBuilder.BuildSet("Decor_Batch18.fbx", new Dictionary<string, Material> { { "M_Decor_LanternGlow", glow } }, "P_Decor_");
            foreach (string path in made)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                var box = root.GetComponent<BoxCollider>();
                switch (root.name.Replace("P_Decor_", ""))
                {
                    case "Brazier_Standing":
                        Flame(root, new Vector3(0f, 0.74f, 0f), 1.1f);
                        Light(root, new Vector3(0f, 1.2f, 0f), 7f, 2.2f);
                        break;
                    case "FireBowl_Wall":
                        Flame(root, new Vector3(0f, 1.1f, 0.27f), 0.7f);
                        Light(root, new Vector3(0f, 1.45f, 0.35f), 5f, 1.6f);
                        break;
                    case "LooseTile": case "Clue_Scarf": case "Clue_DanceShoe": case "Clue_SpiltCup": case "KingsLetters": case "GuardMeal":
                        Object.DestroyImmediate(box);
                        foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        break;
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[Ashes Decor] Batch 18 done: " + made.Count + " props.");
        }

        private static void Flame(GameObject root, Vector3 pos, float scale)
        {
            foreach (string p in new[] { Fire, Embers })
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (asset == null) { Debug.LogWarning("[Ashes Decor] Missing " + p); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
                go.transform.localPosition = pos;
                go.transform.localScale = Vector3.one * scale;
            }
        }

        private static void Light(GameObject root, Vector3 pos, float range, float intensity)
        {
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(root.transform, false);
            l.transform.localPosition = pos;
            l.type = LightType.Point;
            l.color = new Color(1f, 0.62f, 0.3f);
            l.range = range;
            l.intensity = intensity * 0.5f;
            l.shadows = LightShadows.None;
        }

        /// <summary>Batch mode: renders the Toon pack's cloth pieces (style reference for the curtains).</summary>
        public static void RenderPackCloth()
        {
            var names = new List<string>();
            foreach (string c in new[] { "01A", "01B", "02A", "03A" }) names.Add("Assets/Toon Deserted Temples/Prefabs/Props/TFD_Cloth_" + c + ".prefab");
            names.Add("P_Decor_Curtain_Alcove");
            DecorSetBuilder.RenderSet(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "PackCloth.jpg"), names, 12f, tight: true);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        /// <summary>Batch mode: builds batch 18 and renders it in Unity.</summary>
        public static void BuildAndRender()
        {
            Build();
            const string renders = "Assets/_Project/Art/Renders/Decor/Decor_19_";
            DecorSetBuilder.RenderSet(renders + "Fire_unity.jpg", new[] { "P_Decor_Brazier_Standing", "P_Decor_GuardBench", "P_Decor_KingsDesk", "P_Decor_CostumeChest" }, 30f, tight: true);
            DecorSetBuilder.RenderSet(renders + "Curtains_unity.jpg", new[] { "P_Decor_Curtain_Alcove", "P_Decor_Curtain_Doorway", "P_Decor_Curtain_Window" }, 30f, tight: true);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }
}
