// AI-assisted: Claude Code, 08.12.2026, prefabs for decor batch 16 (red carpets, vases, seats, small palace things). Reviewed by: pending.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Decor_Batch16.fbx (Art/Source/Decor/make_batch16.py) -> P_Decor_RedCarpet_* and 18 other P_Decor_* prefabs.
    /// Carpets have no collider (walk over them). Stair carpets: pivot at the foot of the lowest step, front +Z;
    /// RedCarpet_Stairs fits one TFD_Stairs_02A, RedCarpet_Stairs_Steep one TFD_Stairs_01A (scale Z with the stairs).
    /// </summary>
    public static class DecorBatch16Builder
    {
        private const string Atlas = "Assets/Toon Deserted Temples/Models/Materials/TFD_Atlas_1A.mat";
        private const string Fbx = "Assets/_Project/Art/Models/Decor/Decor_Batch16.fbx";
        private const string Folder = "Assets/_Project/Prefabs/Decor/";
        private static readonly string[] Carpets = { "Runner", "Rect", "Round", "HalfRound", "Stairs" };

        [MenuItem("Ashes/Decor/Build Batch 16 (red carpets, vases, seats)")]
        public static void Build()
        {
            if (Application.isPlaying) { Debug.LogWarning("[Ashes Decor] Stop Play mode first."); return; }
            AssetDatabase.Refresh();
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(Atlas);
            if (atlas == null || AssetImporter.GetAtPath(Fbx) == null)
            {
                Debug.LogError("[Ashes Decor] Missing " + (atlas == null ? Atlas : Fbx));
                return;
            }
            var materials = new Dictionary<string, Material>();
            foreach (string name in Carpets) materials["M_Decor_RedCarpet_" + name] = CarpetMaterial(name, atlas);
            List<string> made = DecorSetBuilder.BuildSet("Decor_Batch16.fbx", materials, "P_Decor_");
            foreach (string path in made)
            {
                bool carpet = path.Contains("RedCarpet_"), hookah = path.Contains("_Hookah");
                if (!carpet && !hookah) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                var box = root.GetComponent<BoxCollider>();
                if (carpet)
                {
                    Object.DestroyImmediate(box);
                    root.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
                else                                              // only the bottle blocks, not the hose on the floor
                {
                    box.center = new Vector3(0f, 0.5f, 0f);
                    box.size = new Vector3(0.3f, 1f, 0.3f);
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[Ashes Decor] Batch 16 done: " + made.Count + " prefabs in " + Folder);
        }

        /// <summary>The pack's toon material with our painted carpet.</summary>
        private static Material CarpetMaterial(string name, Material atlas)
        {
            string path = Folder + "M_Decor_RedCarpet_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(atlas);
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetTexture("_TextureSample", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/Decor/T_Decor_RedCarpet_" + name + ".png"));
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
