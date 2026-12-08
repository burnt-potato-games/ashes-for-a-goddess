// AI-assisted: Claude Code, 08.12.2026, prefabs for the wall decorations (decor batch 14: tapestries, wall carpets, banners, pictures, plates). Reviewed by: pending.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>Decor_Batch14.fbx (Art/Source/Decor/make_batch14.py) -> P_Decor_Wall_*. Back on the wall at z = 0, front +Z, pivot bottom centre, no colliders.</summary>
    public static class DecorBatch14Builder
    {
        private const string Atlas = "Assets/Toon Deserted Temples/Models/Materials/TFD_Atlas_1A.mat";
        private static readonly string[] Painted =
        {
            "Tapestry_Goddess", "Tapestry_Phoenix", "Carpet_Blue", "Carpet_Green", "Banner_Sun", "Banner_Moon",
            "Picture_Desert", "Picture_Palace", "Picture_Roses"
        };

        [MenuItem("Ashes/Decor/Build Batch 14 (wall decorations)")]
        public static void Build()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(Atlas);
            if (atlas == null) { Debug.LogError("[Ashes Decor] Missing " + Atlas); return; }
            var materials = new Dictionary<string, Material>();
            foreach (string name in Painted) materials["M_Decor_Wall_" + name] = PaintedMaterial(name, atlas);
            foreach (string path in DecorSetBuilder.BuildSet("Decor_Batch14.fbx", materials, "P_Decor_"))
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                Object.DestroyImmediate(root.GetComponent<BoxCollider>());
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void BuildAndRender()
        {
            Build();
            Render("15_WallCloth", "Tapestry_Goddess", "Tapestry_Phoenix", "Carpet_Blue", "Carpet_Green", "Banner_Sun", "Banner_Moon");
            Render("15_WallPictures", "Picture_Desert", "Picture_Palace", "Picture_Roses", "Plates");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        private static void Render(string file, params string[] names) =>
            DecorSetBuilder.RenderSet("Assets/_Project/Art/Renders/Decor/Decor_" + file + "_unity.jpg", System.Array.ConvertAll(names, n => "P_Decor_Wall_" + n), 30f);

        /// <summary>The pack's toon material with our own painted picture.</summary>
        private static Material PaintedMaterial(string name, Material atlas)
        {
            string path = "Assets/_Project/Prefabs/Decor/M_Decor_Wall_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(atlas);
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetTexture("_TextureSample", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/Decor/T_Decor_Wall_" + name + ".png"));
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
