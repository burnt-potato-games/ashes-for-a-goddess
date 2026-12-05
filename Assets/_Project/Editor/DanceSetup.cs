// AI-assisted: Claude Code, 24.11.2026, places the dance floor in front of the throne in Palace and adds a placeholder Night1 chart to SO_DanceCharts (Phase 11; Tuana's chart and animations replace the placeholders; keeps the Celestial dance screen, Phase 15 step 8, 04.12.2026). Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Data;
using Ashes.Gameplay;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>Ashes &gt; Level &gt; Add Dance Stage (Palace). Safe to run again (replaces "DanceStage"; keeps an existing Night1 chart).</summary>
    public static class DanceSetup
    {
        private const string PalacePath = "Assets/_Project/Scenes/Palace.unity";
        private const string ChartsPath = CsvImporter.DataFolder + "/SO_DanceCharts.asset";
        private const string FontFolder = "Assets/_Project/UI/Fonts/";

        [MenuItem("Ashes/Level/Add Dance Stage (Palace)")]
        public static void Run()
        {
            DanceChartTable charts = AssetDatabase.LoadAssetAtPath<DanceChartTable>(ChartsPath);
            if (charts == null)
            {
                charts = ScriptableObject.CreateInstance<DanceChartTable>();
                AssetDatabase.CreateAsset(charts, ChartsPath);
            }
            if (charts.Find("Night1") == null)
            {
                var rows = new List<DanceChart>(charts.Rows) { DanceGrader.PlaceholderChart("Night1", 100f, 30f, "ch1_nobles_doors") };
                charts.SetRows(rows);
                EditorUtility.SetDirty(charts);
                AssetDatabase.SaveAssets();
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != PalacePath)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(PalacePath);
            }
            GameObject old = GameObject.Find("DanceStage");
            if (old != null) Object.DestroyImmediate(old);

            // The Phase 8 placeholder ("Finish the dance", a night PhaseTrigger) skipped the dance: switch it off.
            foreach (Ashes.Level.PhaseTrigger placeholder in Object.FindObjectsByType<Ashes.Level.PhaseTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                SerializedProperty phase = new SerializedObject(placeholder).FindProperty("_phase");
                if (phase == null || phase.enumValueIndex != (int)Ashes.Core.DayPhase.Night || !placeholder.enabled) continue;
                placeholder.enabled = false;
                EditorUtility.SetDirty(placeholder);
                Debug.Log("[Ashes Dance] Switched off the placeholder night trigger on " + placeholder.name + ".");
            }

            // The open floor in front of the throne (Merve 24.11: the dancers dance there). Vashir marks the throne.
            GameObject vashir = GameObject.Find("P_Vashir");
            Vector3 spot = vashir != null ? vashir.transform.position + Flat(vashir.transform.forward) * 6f : Vector3.zero;
            if (vashir == null) Debug.LogWarning("[Ashes Dance] No P_Vashir in Palace; the stage is at the origin, move it in front of the throne.");
            if (NavMesh.SamplePosition(spot, out NavMeshHit hit, 4f, NavMesh.AllAreas)) spot = hit.position;

            var stage = new GameObject("DanceStage");
            stage.transform.position = spot;
            if (vashir != null) stage.transform.rotation = Quaternion.LookRotation(-Flat(vashir.transform.forward));
            var trigger = stage.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1f, 0f);
            trigger.size = new Vector3(4f, 2f, 4f);

            var danceGo = new GameObject("P_DanceMinigame");
            danceGo.transform.SetParent(stage.transform, false);
            var music = danceGo.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.spatialBlend = 0f;
            DanceMinigame dance = danceGo.AddComponent<DanceMinigame>();
            var so = new SerializedObject(dance);
            so.FindProperty("_charts").objectReferenceValue = charts;
            so.FindProperty("_music").objectReferenceValue = music;
            so.FindProperty("_headingFont").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontFolder + "F_Cinzel SDF.asset");
            so.FindProperty("_bodyFont").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontFolder + "F_EBGaramond SDF.asset");
            so.FindProperty("_noteSprite").objectReferenceValue = UiKitSetup.Kit("UI_Button_Normal");
            so.FindProperty("_frameSprite").objectReferenceValue = UiKitSetup.Kit("UI_Frame_Dialogue");
            so.FindProperty("_screenPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Ashes.UI.DanceScreenView>(CelestialDanceSetup.PrefabPath); // Celestial screen (Phase 15 step 8), when built
            so.ApplyModifiedPropertiesWithoutUndo();

            DanceStage floor = stage.AddComponent<DanceStage>();
            var floorSo = new SerializedObject(floor);
            floorSo.FindProperty("_dance").objectReferenceValue = dance;
            floorSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = stage;
            Debug.Log("[Ashes Dance] DanceStage placed in front of the throne; SO_DanceCharts has Night1 (placeholder).");
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }
    }
}
