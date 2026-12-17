// AI-assisted: Claude, 17.12.2026 (v2 the same day: one-time move of an older SO_WaterDrips to the new look), editor side of the water drips: the Settings menu (makes SO_WaterDrips and finds the pack material) and a Soak Sahra button for testing in Play mode (Kayra's VFX task). Reviewed by: pending.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ashes.VFX.EditorTools
{
    /// <summary>Ashes > VFX > Water Drips: makes or selects Resources/SO_WaterDrips, and soaks Sahra while playing.</summary>
    public static class WaterDripMenu
    {
        public const string Folder = "Assets/_Project/Art/VFX/WaterDrips/Resources";
        public const string AssetPath = Folder + "/" + WaterDripSettings.ResourceName + ".asset";

        [MenuItem("Ashes/VFX/Water Drips/Settings (make or select)")]
        public static void SelectSettings()
        {
            WaterDripSettings settings = Find();
            if (settings == null)
            {
                if (File.Exists(AssetPath))
                {
                    Debug.LogWarning("[Ashes VFX] " + AssetPath + " is on disk but not imported yet. Wait for the import and try again.");
                    return;
                }
                EnsureFolder(Folder);
                settings = ScriptableObject.CreateInstance<WaterDripSettings>();
                settings.LookVersion = WaterDripSettings.CurrentLookVersion;
                FillPackMaterial(settings);
                AssetDatabase.CreateAsset(settings, AssetPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[Ashes VFX] Made " + AssetPath + ". Shader material: " + (settings.ShaderMaterial != null ? settings.ShaderMaterial.name : "NOT FOUND (import Toon Deserted Temples)") + ".");
            }
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
        }

        [MenuItem("Ashes/VFX/Water Drips/Soak Sahra now (Play mode)")]
        public static void Soak()
        {
            if (WaterDripSystem.Instance != null) WaterDripSystem.Instance.Soak();
        }

        [MenuItem("Ashes/VFX/Water Drips/Soak Sahra now (Play mode)", true)]
        private static bool CanSoak() => Application.isPlaying && WaterDripSystem.Instance != null;

        /// <summary>The first WaterDripSettings asset in the project, or null.</summary>
        public static WaterDripSettings Find()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(WaterDripSettings)))
            {
                var settings = AssetDatabase.LoadAssetAtPath<WaterDripSettings>(AssetDatabase.GUIDToAssetPath(guid));
                if (settings != null) return settings;
            }
            return null;
        }

        /// <summary>Fills an empty material slot from the Toon Deserted Temples pack.</summary>
        public static void FillPackMaterial(WaterDripSettings settings)
        {
            if (settings.ShaderMaterial != null) return;
            foreach (string guid in AssetDatabase.FindAssets("TFD_Dust_01A t:Material"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != "TFD_Dust_01A") continue;
                settings.ShaderMaterial = AssetDatabase.LoadAssetAtPath<Material>(path);
                return;
            }
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(parent)) return;
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }

    /// <summary>
    /// When the editor loads: an SO_WaterDrips made before v2 gets the v2 look once (smaller and fewer drops, thinner
    /// rings, dim in shade). Scenes, the material, the water names and the bone words stay. Undo works; the asset is saved.
    /// </summary>
    [InitializeOnLoad]
    public static class WaterDripLookUpgrade
    {
        static WaterDripLookUpgrade()
        {
            EditorApplication.delayCall += Run;
        }

        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            WaterDripSettings settings = WaterDripMenu.Find();
            if (settings == null || settings.LookVersion >= WaterDripSettings.CurrentLookVersion) return;
            Apply(settings);
            Debug.Log("[Ashes VFX] SO_WaterDrips: moved to the v2 look (smaller and fewer drops, thinner rings, dim in shade). The material, water names and bone words stay.");
        }

        public static void Apply(WaterDripSettings settings)
        {
            Undo.RecordObject(settings, "Water drips: new look (v2)");
            settings.ApplyNewLook();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
        }
    }

    /// <summary>SO_WaterDrips' inspector: a Soak Sahra button while playing, then every value.</summary>
    [CustomEditor(typeof(WaterDripSettings))]
    public class WaterDripSettingsEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var settings = (WaterDripSettings)target;
            EditorGUILayout.HelpBox("Sahra drips when she comes out of water (flat objects named Water). While playing, Soak Sahra now makes her dripping wet everywhere, as if she just came out of deep water. Values changed in Play mode stay.", MessageType.Info);
            if (settings.ShaderMaterial == null)
            {
                EditorGUILayout.HelpBox("The pack material is missing. Import Toon Deserted Temples, then press Find pack material.", MessageType.Warning);
                if (GUILayout.Button("Find pack material"))
                {
                    Undo.RecordObject(settings, "Find pack material");
                    WaterDripMenu.FillPackMaterial(settings);
                    EditorUtility.SetDirty(settings);
                }
            }
            if (Application.isPlaying && WaterDripSystem.Instance != null)
            {
                if (GUILayout.Button("Soak Sahra now", GUILayout.Height(28f))) WaterDripSystem.Instance.Soak();
            }
            if (GUILayout.Button("Reset look to the v2 defaults (material and water names stay)")) WaterDripLookUpgrade.Apply(settings);
            EditorGUILayout.Space();
            DrawDefaultInspector();
        }
    }
}
