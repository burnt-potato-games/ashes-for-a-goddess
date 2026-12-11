// AI-assisted: Claude Code, 17.11.2026, one-click Phase 5 setup: builds UI_Conversation (uGUI + TextMeshPro) and wires the conversation into the Test scene (offline trees table Phase 7, 18.11.2026). Reviewed by: pending.
// 11.12.2026: repo cleanup, the Test scene was removed; the Test scene step now logs a warning and skips.
using System.Linq;
using Ashes.Data;
using Ashes.Gameplay;
using Ashes.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Menu Ashes > Setup > Phase 5 Conversation. Run Phases 1–4 first. Safe to run again: the prefab is rebuilt
    /// and the scene objects are replaced. Placeholder layout; Tuana restyles UI_Conversation per design.md.
    /// </summary>
    public static class ConversationSetup
    {
        private const string PrefabPath = "Assets/_Project/UI/UI_Conversation.prefab";
        private const string TestScenePath = "Assets/_Project/Scenes/Test.unity";
        private const string PortraitFolder = "Assets/_Project/Art/Portraits";

        // Tokens from Docs/Design/design.md 1.1.
        private static readonly Color CorePrimary = new Color32(0xC9, 0xA2, 0x5B, 0xFF);     // Core_Primary (Old gold)
        private static readonly Color CoreSecondary = new Color32(0x6B, 0x1E, 0x2E, 0xFF);   // Core_Secondary (Burgundy)
        private static readonly Color CoreBackground = new Color32(0x2A, 0x14, 0x26, 0xE6);  // Core_Background (Night plum)
        private static readonly Color CoreText = new Color32(0xF1, 0xE3, 0xC8, 0xFF);        // Core_Text (Moon cream)
        private static readonly Color Dim = new Color32(0x00, 0x00, 0x00, 0x66);

        [MenuItem("Ashes/Setup/Phase 5 Conversation")]
        public static void Run()
        {
            if (AssetDatabase.LoadAssetAtPath<CharacterTable>(CsvImporter.CharactersPath) == null)
            {
                CsvImporter.Import();
            }
            GameObject prefab = BuildPrefab();
            SetUpTestScene(prefab);
            Debug.Log("[Ashes Setup] Phase 5 conversation ready: " + PrefabPath + " and the Conversation object in the Test scene.");
        }

        private static GameObject BuildPrefab()
        {
            var tmpResources = new TMP_DefaultControls.Resources();
            var uiResources = new DefaultControls.Resources();

            var root = new GameObject("UI_Conversation", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            ConversationView view = root.AddComponent<ConversationView>();

            RectTransform screen = Rect("Screen", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            screen.gameObject.AddComponent<Image>().color = Dim;

            // Top: chapter + goal (left), turns (right)
            TMP_Text title = Text("Title", screen, new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -90), new Vector2(1200, -40), 34, FontStyles.Bold, CorePrimary);
            TMP_Text goal = Text("Goal", screen, new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -135), new Vector2(1200, -92), 26, FontStyles.Italic, CoreText);
            TMP_Text turns = Text("Turns", screen, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-700, -90), new Vector2(-60, -40), 26, FontStyles.Normal, CoreText);
            turns.alignment = TextAlignmentOptions.Right;
            TMP_Text playingAs = Text("PlayingAs", screen, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-700, -130), new Vector2(-60, -92), 20, FontStyles.Bold, CoreText);
            playingAs.alignment = TextAlignmentOptions.Right;
            playingAs.text = "PLAYING AS SAHRA";

            // Dialogue panel with scroll
            RectTransform panel = Panel("DialoguePanel", screen, new Vector2(60, 330), new Vector2(1200, 930));
            GameObject scrollGo = DefaultControls.CreateScrollView(uiResources);
            scrollGo.name = "DialogueScroll";
            scrollGo.transform.SetParent(panel, false);
            Stretch(scrollGo.GetComponent<RectTransform>(), new Vector2(20, 20), new Vector2(-20, -20));
            scrollGo.GetComponent<Image>().color = Color.clear;
            ScrollRect scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            if (scroll.horizontalScrollbar != null)
            {
                Object.DestroyImmediate(scroll.horizontalScrollbar.gameObject);
            }
            scroll.horizontalScrollbar = null;
            RectTransform content = scroll.content;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.padding = new RectOffset(10, 30, 10, 10);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            TMP_Text dialogue = Text("DialogueText", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 28, FontStyles.Normal, CoreText);
            dialogue.textWrappingMode = TextWrappingModes.Normal;
            dialogue.alignment = TextAlignmentOptions.TopLeft;
            dialogue.richText = true;

            TMP_Text thinking = Text("Thinking", screen, Vector2.zero, Vector2.zero, new Vector2(60, 280), new Vector2(1200, 325), 24, FontStyles.Italic, CoreText);

            // Portrait (right)
            RectTransform portraitFrame = Panel("PortraitFrame", screen, new Vector2(1290, 260), new Vector2(1860, 880));
            Image portrait = Rect("Portrait", portraitFrame, Vector2.zero, Vector2.one, new Vector2(12, 12), new Vector2(-12, -12)).gameObject.AddComponent<Image>();
            portrait.color = CoreSecondary;
            portrait.preserveAspect = true;
            TMP_Text nameText = Text("Name", screen, Vector2.zero, Vector2.zero, new Vector2(1290, 885), new Vector2(1860, 935), 32, FontStyles.Bold, CorePrimary);
            nameText.alignment = TextAlignmentOptions.Center;
            TMP_Text emotion = Text("Emotion", screen, Vector2.zero, Vector2.zero, new Vector2(1290, 205), new Vector2(1860, 255), 24, FontStyles.Italic, CoreText);
            emotion.alignment = TextAlignmentOptions.Center;

            // 3 reply buttons
            var buttons = new Button[3];
            var labels = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                float x = 60 + i * 385;
                buttons[i] = MakeButton(tmpResources, "Reply" + (i + 1), screen, new Vector2(x, 160), new Vector2(x + 370, 255), "", out labels[i]);
                labels[i].fontSize = 22;
                labels[i].alignment = TextAlignmentOptions.Left;
                labels[i].margin = new Vector4(14, 4, 10, 4);
            }

            // Input + Send + counter, Leave
            GameObject inputGo = TMP_DefaultControls.CreateInputField(tmpResources);
            inputGo.name = "Input";
            inputGo.transform.SetParent(screen, false);
            Place(inputGo.GetComponent<RectTransform>(), new Vector2(60, 60), new Vector2(1000, 135));
            inputGo.GetComponent<Image>().color = CoreBackground;
            Outline(inputGo);
            TMP_InputField input = inputGo.GetComponent<TMP_InputField>();
            input.characterLimit = 200;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.textComponent.color = CoreText;
            input.textComponent.fontSize = 24;
            input.caretColor = CoreText;
            input.customCaretColor = true;
            if (input.placeholder is TMP_Text placeholder)
            {
                placeholder.text = "Say something, or type 1, 2 or 3...";
                placeholder.color = new Color(CoreText.r, CoreText.g, CoreText.b, 0.5f);
                placeholder.fontSize = 24;
            }
            TMP_Text counter = Text("Counter", screen, Vector2.zero, Vector2.zero, new Vector2(60, 25), new Vector2(1000, 58), 18, FontStyles.Normal, CoreText);
            counter.text = "0 / 200";
            Button send = MakeButton(tmpResources, "Send", screen, new Vector2(1010, 60), new Vector2(1200, 135), "Send (Enter)", out _);
            Button leave = MakeButton(tmpResources, "Leave", screen, new Vector2(1660, 60), new Vector2(1860, 135), "Leave", out TMP_Text leaveLabel);

            var so = new SerializedObject(view);
            Set(so, "_root", screen.gameObject);
            Set(so, "_titleText", title);
            Set(so, "_goalText", goal);
            Set(so, "_turnsText", turns);
            Set(so, "_nameText", nameText);
            Set(so, "_scroll", scroll);
            Set(so, "_dialogueText", dialogue);
            Set(so, "_thinkingText", thinking);
            Set(so, "_portrait", portrait);
            Set(so, "_emotionText", emotion);
            SetArray(so, "_replyButtons", buttons);
            SetArray(so, "_replyLabels", labels);
            Set(so, "_input", input);
            Set(so, "_inputCounter", counter);
            Set(so, "_sendButton", send);
            Set(so, "_leaveButton", leave);
            Set(so, "_leaveLabel", leaveLabel);
            SerializedProperty portraits = so.FindProperty("_portraits");
            Sprite[] sprites = AssetDatabase.FindAssets("T_Portrait_ t:Sprite", new[] { PortraitFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(s => s != null).ToArray();
            portraits.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
            {
                portraits.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            screen.gameObject.SetActive(false);
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void SetUpTestScene(GameObject prefab)
        {
            // In batch mode there is nobody to answer the save dialog (it returns false), so skip it there.
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("[Ashes Setup] Test scene not changed: the open scene was not saved.");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TestScenePath) == null)
            {
                Debug.LogWarning("[Ashes Setup] Test scene step skipped: " + TestScenePath + " was removed (11.12.2026).");
                return;
            }
            Scene scene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
            foreach (GameObject old in scene.GetRootGameObjects())
            {
                if (old.name == "UI_Conversation" || old.name == "Conversation")
                {
                    Object.DestroyImmediate(old);
                }
            }

            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
                SceneManager.MoveGameObjectToScene(eventSystem, scene);
            }

            var ui = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            ui.name = "UI_Conversation";

            var host = new GameObject("Conversation");
            SceneManager.MoveGameObjectToScene(host, scene);
            ConversationController controller = host.AddComponent<ConversationController>();
            var so = new SerializedObject(controller);
            Set(so, "_characters", AssetDatabase.LoadAssetAtPath<CharacterTable>(CsvImporter.CharactersPath));
            Set(so, "_scenes", AssetDatabase.LoadAssetAtPath<SceneTable>(CsvImporter.ScenesPath));
            Set(so, "_clues", AssetDatabase.LoadAssetAtPath<ClueTable>(CsvImporter.CluesPath));
            Set(so, "_fallbackLines", AssetDatabase.LoadAssetAtPath<FallbackLineTable>(CsvImporter.FallbackLinesPath));
            Set(so, "_loreBible", AssetDatabase.LoadAssetAtPath<LoreBible>(CsvImporter.LoreBiblePath));
            Set(so, "_offlineTrees", AssetDatabase.LoadAssetAtPath<OfflineTreeTable>(CsvImporter.OfflineTreesPath));
            Set(so, "_view", ui.GetComponent<ConversationView>());
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }

        /// <summary>Bottom-left anchored box in 1920×1080 reference pixels.</summary>
        private static void Place(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = min;
            rect.offsetMax = max;
        }

        private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        private static RectTransform Panel(string name, Transform parent, Vector2 min, Vector2 max)
        {
            RectTransform rect = Rect(name, parent, Vector2.zero, Vector2.zero, min, max);
            rect.gameObject.AddComponent<Image>().color = CoreBackground;
            Outline(rect.gameObject);
            return rect;
        }

        private static void Outline(GameObject go)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = CorePrimary;
            outline.effectDistance = new Vector2(3, -3);
        }

        private static TMP_Text Text(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
            float size, FontStyles style, Color colour)
        {
            RectTransform rect = Rect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.fontStyle = style;
            text.color = colour;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.text = "";
            return text;
        }

        private static Button MakeButton(TMP_DefaultControls.Resources resources, string name, Transform parent, Vector2 min, Vector2 max, string label, out TMP_Text labelText)
        {
            GameObject go = TMP_DefaultControls.CreateButton(resources);
            go.name = name;
            go.transform.SetParent(parent, false);
            Place(go.GetComponent<RectTransform>(), min, max);
            go.GetComponent<Image>().color = CoreSecondary;
            Outline(go);
            Button button = go.GetComponent<Button>();
            ColorBlock colours = button.colors;
            colours.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colours.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            button.colors = colours;
            labelText = go.GetComponentInChildren<TMP_Text>();
            labelText.text = label;
            labelText.color = CoreText;
            labelText.fontSize = 24;
            labelText.textWrappingMode = TextWrappingModes.Normal;
            return button;
        }

        private static void Set(SerializedObject so, string field, Object value)
        {
            SerializedProperty property = so.FindProperty(field);
            if (property == null)
            {
                Debug.LogError("[Ashes Setup] Field not found: " + field);
                return;
            }
            property.objectReferenceValue = value;
        }

        private static void SetArray(SerializedObject so, string field, Object[] values)
        {
            SerializedProperty property = so.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }
    }
}
