// AI-assisted: Claude Code, 23.11.2026, one-click Phase 9 setup: toast and Rumor Journal UI, SO_Clues on P_GameManager, Test and Palace wiring (Phase 9). Reviewed by: pending.
// 11.12.2026: repo cleanup, the Test scene was removed from the scene list.
using Ashes.Core;
using Ashes.Data;
using Ashes.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes > Setup > Phase 9 Clues: builds UI_Toast and UI_RumorJournal (placeholder look for Tuana), gives
    /// P_GameManager the SO_Clues table and adds both UIs to the Test and Palace scenes (saved). Run Phase 8 first.
    /// Safe to run again: the UI objects are replaced.
    /// </summary>
    public static class JournalSetup
    {
        private const string UiFolder = "Assets/_Project/UI";
        public const string ToastPath = UiFolder + "/UI_Toast.prefab";
        public const string JournalPath = UiFolder + "/UI_RumorJournal.prefab";
        private static readonly string[] Scenes = { "Assets/_Project/Scenes/Palace.unity" };

        private static readonly Color CorePrimary = new Color32(0xC9, 0xA2, 0x5B, 0xFF);    // Old gold
        private static readonly Color CoreBackground = new Color32(0x2A, 0x14, 0x26, 0xF0); // Night plum
        private static readonly Color CoreText = new Color32(0xF1, 0xE3, 0xC8, 0xFF);       // Moon cream

        [MenuItem("Ashes/Setup/Phase 9 Clues")]
        public static void Run()
        {
            if (AssetDatabase.LoadAssetAtPath<ClueTable>(CsvImporter.CluesPath) == null) CsvImporter.Import();
            BuildAssets();
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("[Ashes Setup] Scenes not changed: the open scene was not saved.");
                return;
            }
            foreach (string path in Scenes)
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                AddToScene(scene);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("[Ashes Setup] Phase 9 ready: UI_Toast, UI_RumorJournal, SO_Clues on P_GameManager; Test and Palace wired.");
        }

        public static void BuildAssets()
        {
            // SO_Clues on the GameManager prefab (scene instances follow the prefab).
            GameObject managerRoot = PrefabUtility.LoadPrefabContents(DayNightSetup.GameManagerPath);
            var so = new SerializedObject(managerRoot.GetComponent<GameManager>());
            so.FindProperty("_clues").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ClueTable>(CsvImporter.CluesPath);
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(managerRoot, DayNightSetup.GameManagerPath);
            PrefabUtility.UnloadPrefabContents(managerRoot);

            Save(BuildToast(), ToastPath);
            Save(BuildJournal(), JournalPath);
            AssetDatabase.SaveAssets();
        }

        public static void AddToScene(Scene scene)
        {
            foreach (GameObject old in scene.GetRootGameObjects())
            {
                if (old.name == "UI_Toast" || old.name == "UI_RumorJournal") Object.DestroyImmediate(old);
            }
            foreach (GameManager manager in Object.FindObjectsByType<GameManager>(FindObjectsSortMode.None))
            {
                var so = new SerializedObject(manager);
                SerializedProperty clues = so.FindProperty("_clues");
                if (clues.objectReferenceValue == null)
                {
                    clues.objectReferenceValue = AssetDatabase.LoadAssetAtPath<ClueTable>(CsvImporter.CluesPath);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            var toast = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ToastPath), scene);
            toast.name = "UI_Toast";
            var journal = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(JournalPath), scene);
            journal.name = "UI_RumorJournal";
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static GameObject BuildToast()
        {
            GameObject root = Canvas("UI_Toast", 30);
            root.AddComponent<CanvasGroup>();
            var panel = Box("Panel", root.transform, new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(1100, 110), new Color32(0x2A, 0x14, 0x26, 0xE6));
            TMP_Text text = Label("Text", panel.transform, Vector2.zero, Vector2.one, new Vector2(24, 10), new Vector2(-24, -10), 26, FontStyles.Normal, CoreText);
            text.alignment = TextAlignmentOptions.Center;
            ToastView view = root.AddComponent<ToastView>();
            var so = new SerializedObject(view);
            so.FindProperty("_text").objectReferenceValue = text;
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static GameObject BuildJournal()
        {
            GameObject root = Canvas("UI_RumorJournal", 25);
            var panel = Box("Panel", root.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300, 820), CoreBackground);
            var outline = panel.AddComponent<Outline>();
            outline.effectColor = CorePrimary;
            outline.effectDistance = new Vector2(3, -3);
            TMP_Text title = Label("Title", panel.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(50, -100), new Vector2(-50, -30), 40, FontStyles.Bold, CorePrimary);
            TMP_Text question = Label("Question", panel.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(50, -160), new Vector2(-50, -105), 30, FontStyles.Italic, CoreText);
            TMP_Text clues = Label("Clues", panel.transform, Vector2.zero, Vector2.one, new Vector2(50, 90), new Vector2(-50, -180), 28, FontStyles.Normal, CoreText);
            clues.alignment = TextAlignmentOptions.TopLeft;
            clues.lineSpacing = 18f;
            TMP_Text footer = Label("Footer", panel.transform, Vector2.zero, new Vector2(1, 0), new Vector2(50, 25), new Vector2(-50, 80), 24, FontStyles.Normal, CorePrimary);
            footer.alignment = TextAlignmentOptions.Right;
            RumorJournalView view = root.AddComponent<RumorJournalView>();
            var so = new SerializedObject(view);
            so.FindProperty("_panel").objectReferenceValue = panel;
            so.FindProperty("_titleText").objectReferenceValue = title;
            so.FindProperty("_questionText").objectReferenceValue = question;
            so.FindProperty("_cluesText").objectReferenceValue = clues;
            so.FindProperty("_footerText").objectReferenceValue = footer;
            so.ApplyModifiedPropertiesWithoutUndo();
            panel.SetActive(false);
            return root;
        }

        private static GameObject Canvas(string name, int order)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return root;
        }

        private static GameObject Box(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var image = go.GetComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            return go;
        }

        private static TMP_Text Label(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, float size, FontStyles style, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            var text = go.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.fontStyle = style;
            text.color = colour;
            text.richText = true;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.text = "";
            return text;
        }

        private static void Save(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }
    }
}
