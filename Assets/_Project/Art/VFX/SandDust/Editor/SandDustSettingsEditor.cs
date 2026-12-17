// AI-assisted: Claude, 16.12.2026 (v3: 17.12.2026), editor side of the sand and dust: the Settings menu (makes SO_SandDust and finds the pack materials), the zones as boxes in the Scene view, a Gust now button for tuning, and (v3) the one-time move of an older SO_SandDust to the new look (Kayra's VFX task 1). Reviewed by: pending.
using System.IO;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Ashes.VFX.EditorTools
{
    /// <summary>Ashes > VFX > Sand Dust: makes or selects Resources/SO_SandDust.</summary>
    public static class SandDustMenu
    {
        public const string Folder = "Assets/_Project/Art/VFX/SandDust/Resources";
        public const string AssetPath = Folder + "/" + SandDustSettings.ResourceName + ".asset";

        [MenuItem("Ashes/VFX/Sand Dust/Settings (make or select)")]
        public static void SelectSettings()
        {
            SandDustSettings settings = Find();
            if (settings == null)
            {
                if (File.Exists(AssetPath))
                {
                    Debug.LogWarning("[Ashes VFX] " + AssetPath + " is on disk but not imported yet. Wait for the import and try again.");
                    return;
                }
                EnsureFolder(Folder);
                settings = ScriptableObject.CreateInstance<SandDustSettings>();
                settings.LookVersion = SandDustSettings.CurrentLookVersion;
                FillPackMaterials(settings);
                AssetDatabase.CreateAsset(settings, AssetPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[Ashes VFX] Made " + AssetPath + ". Mote material: " + Describe(settings.MoteMaterial) + ", puff material: " + Describe(settings.PuffMaterial) + ".");
            }
            Selection.activeObject = settings;
            EditorGUIUtility.PingObject(settings);
        }

        /// <summary>The first SandDustSettings asset in the project, or null.</summary>
        public static SandDustSettings Find()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(SandDustSettings)))
            {
                var settings = AssetDatabase.LoadAssetAtPath<SandDustSettings>(AssetDatabase.GUIDToAssetPath(guid));
                if (settings != null) return settings;
            }
            return null;
        }

        /// <summary>Fills empty material slots from the Toon Deserted Temples pack.</summary>
        public static void FillPackMaterials(SandDustSettings settings)
        {
            if (settings.MoteMaterial == null) settings.MoteMaterial = FindMaterial("TFD_Dust_01A");
            if (settings.PuffMaterial == null) settings.PuffMaterial = FindMaterial("TFD_Sand_Storm_01B");
            if (settings.PuffMaterial == null) settings.PuffMaterial = FindMaterial("TFD_Sand_Storm_01A");
        }

        private static Material FindMaterial(string materialName)
        {
            foreach (string guid in AssetDatabase.FindAssets(materialName + " t:Material"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == materialName) return AssetDatabase.LoadAssetAtPath<Material>(path);
            }
            return null;
        }

        private static string Describe(Material material) => material != null ? material.name : "NOT FOUND (import Toon Deserted Temples)";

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
    /// When the editor loads: an SO_SandDust made before v3 gets the v3 look once (specks, glints, light, streaks, wind
    /// lines, footstep dust). Zones, materials and the on/off switches stay. Undo works; the asset is saved.
    /// </summary>
    [InitializeOnLoad]
    public static class SandDustLookUpgrade
    {
        static SandDustLookUpgrade()
        {
            EditorApplication.delayCall += Run;
        }

        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SandDustSettings settings = SandDustMenu.Find();
            if (settings == null || settings.LookVersion >= SandDustSettings.CurrentLookVersion) return;
            Apply(settings);
            Debug.Log("[Ashes VFX] SO_SandDust: moved to the v3 look (small grains lit by the sun, glints, twin wind lines, cartoon puffs). Zones, materials and on/off switches stay.");
        }

        public static void Apply(SandDustSettings settings)
        {
            Undo.RecordObject(settings, "Sand dust: new look (v3)");
            settings.ApplyNewLook();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
        }
    }

    /// <summary>
    /// SO_SandDust's inspector. While the asset is selected its zones are boxes in the Scene view: click the ball in
    /// a box to pick it, then drag its faces to resize it and the arrows to move it (Undo works). Red boxes are
    /// NoDesert boxes; faint boxes are switched off.
    /// </summary>
    [CustomEditor(typeof(SandDustSettings))]
    public class SandDustSettingsEditor : Editor
    {
        private readonly BoxBoundsHandle _box = new BoxBoundsHandle();
        private int _selected = -1;

        private void OnEnable()
        {
            SceneView.duringSceneGui += DrawZones;
            SceneView.RepaintAll();
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= DrawZones;
            SceneView.RepaintAll();
        }

        public override void OnInspectorGUI()
        {
            var settings = (SandDustSettings)target;
            EditorGUILayout.HelpBox("Zones are drawn as boxes in the Scene view while this asset is selected. Click the ball in a box to pick it; drag its faces to resize, the arrows to move. Red = NoDesert (no sand, streaks, wind lines or footstep dust inside). Values changed in Play mode stay.", MessageType.Info);
            if (settings.MoteMaterial == null || settings.PuffMaterial == null)
            {
                EditorGUILayout.HelpBox("A pack material is missing. Import Toon Deserted Temples, then press Find pack materials.", MessageType.Warning);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Find pack materials"))
                {
                    Undo.RecordObject(settings, "Find pack materials");
                    SandDustMenu.FillPackMaterials(settings);
                    EditorUtility.SetDirty(settings);
                }
                if (GUILayout.Button("New dust zone here")) AddZone(settings, DustKind.Garden, "New dust zone");
                if (GUILayout.Button("New no-desert box here")) AddZone(settings, DustKind.NoDesert, "New no-desert box");
            }

            if (Application.isPlaying && SandDustSystem.Instance != null)
            {
                if (GUILayout.Button("Gust now")) SandDustSystem.Instance.GustNow();
            }

            if (GUILayout.Button("Reset look to the v3 defaults (zones and materials stay)")) SandDustLookUpgrade.Apply(settings);

            if (settings.Zones != null && settings.Zones.Count > 0)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField("Go to zone", GUILayout.Width(80f));
                    for (int i = 0; i < settings.Zones.Count; i++)
                    {
                        if (GUILayout.Button((i + 1).ToString(), GUILayout.Width(30f))) Frame(settings, i);
                    }
                }
            }

            EditorGUILayout.Space();
            DrawDefaultInspector();
        }

        private void AddZone(SandDustSettings settings, DustKind kind, string zoneName)
        {
            Undo.RecordObject(settings, "Add dust zone");
            SceneView view = SceneView.lastActiveSceneView;
            Vector3 center = view != null ? view.pivot : Vector3.zero;
            settings.Zones.Add(new DustZone(zoneName, kind, center, new Vector3(20f, 10f, 20f), 0.6f));
            _selected = settings.Zones.Count - 1;
            EditorUtility.SetDirty(settings);
            SceneView.RepaintAll();
        }

        private void Frame(SandDustSettings settings, int index)
        {
            _selected = index;
            SceneView view = SceneView.lastActiveSceneView;
            DustZone zone = settings.Zones[index];
            if (view != null && zone != null) view.Frame(new Bounds(zone.Center, zone.Size), false);
            SceneView.RepaintAll();
        }

        private static Color KindColor(DustZone zone)
        {
            Color color;
            switch (zone.Kind)
            {
                case DustKind.OutdoorSand: color = new Color(1f, 0.72f, 0.3f); break;
                case DustKind.SunlitHall: color = new Color(1f, 0.95f, 0.45f); break;
                case DustKind.NoDesert: color = new Color(1f, 0.3f, 0.25f); break;
                default: color = new Color(0.55f, 0.9f, 0.5f); break;
            }
            if (!zone.Enabled) color.a = 0.3f;
            return color;
        }

        private static string KindText(DustZone zone)
        {
            string kind = zone.Kind == DustKind.NoDesert ? "no desert" : zone.Kind.ToString();
            return zone.Enabled ? kind : kind + ", off";
        }

        private void DrawZones(SceneView view)
        {
            var settings = target as SandDustSettings;
            if (settings == null || settings.Zones == null) return;
            for (int i = 0; i < settings.Zones.Count; i++)
            {
                DustZone zone = settings.Zones[i];
                if (zone == null) continue;
                Color color = KindColor(zone);
                Quaternion turn = Quaternion.Euler(0f, zone.Yaw, 0f);
                Matrix4x4 matrix = Matrix4x4.TRS(zone.Center, turn, Vector3.one);

                using (new Handles.DrawingScope(color, matrix))
                {
                    if (i == _selected)
                    {
                        _box.center = Vector3.zero;
                        _box.size = zone.Size;
                        _box.handleColor = color;
                        _box.wireframeColor = color;
                        EditorGUI.BeginChangeCheck();
                        _box.DrawHandle();
                        if (EditorGUI.EndChangeCheck())
                        {
                            Undo.RecordObject(settings, "Resize dust zone");
                            zone.Center = matrix.MultiplyPoint3x4(_box.center);
                            zone.Size = _box.size;
                            EditorUtility.SetDirty(settings);
                        }
                    }
                    else
                    {
                        Handles.DrawWireCube(Vector3.zero, zone.Size);
                    }
                }

                Handles.Label(zone.Center + Vector3.up * (zone.Size.y * 0.5f + 0.5f), (i + 1) + ". " + zone.Name + " (" + KindText(zone) + ")");

                if (i == _selected)
                {
                    EditorGUI.BeginChangeCheck();
                    Vector3 moved = Handles.PositionHandle(zone.Center, turn);
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(settings, "Move dust zone");
                        zone.Center = moved;
                        EditorUtility.SetDirty(settings);
                    }
                }
                else
                {
                    float size = HandleUtility.GetHandleSize(zone.Center) * 0.15f;
                    using (new Handles.DrawingScope(color))
                    {
                        if (Handles.Button(zone.Center, Quaternion.identity, size, size, Handles.SphereHandleCap))
                        {
                            _selected = i;
                            Repaint();
                        }
                    }
                }
            }
        }
    }
}
