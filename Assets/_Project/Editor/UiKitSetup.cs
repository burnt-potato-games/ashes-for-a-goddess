// AI-assisted: Claude Code, 23.11.2026, applies Merve's UI kit and character portraits: sprite import settings (9-slice borders), the new conversation screen (latest line only, History on parchment, arch portrait that changes with the emotion, kit buttons) and the kit look for the HUD, chapter card, toast and Rumor Journal; rewires Palace and Test. Reviewed by: pending.
// 11.12.2026: repo cleanup, the Test scene was removed from the scene list.
using System.Collections.Generic;
using System.Linq;
using Ashes.Gameplay;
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
    /// Ashes &gt; UI &gt; Apply UI Kit. Run it after Ashes &gt; Setup &gt; Phase 5/8/9 (those rebuild the plain prefabs).
    /// The pieces were cut from Merve's UI Kit sheets (23.11) into Assets/_Project/UI/Kit and the portraits into
    /// Assets/_Project/Art/Portraits (T_Portrait_&lt;Id&gt;_&lt;emotion&gt;). Safe to run again.
    /// </summary>
    public static class UiKitSetup
    {
        public const string KitFolder = "Assets/_Project/UI/Kit";
        private const string PortraitFolder = "Assets/_Project/Art/Portraits";
        private const string ConversationPrefab = "Assets/_Project/UI/UI_Conversation.prefab";
        private static readonly string[] Scenes = { "Assets/_Project/Scenes/Palace.unity" };

        // Tokens from Docs/Design/design.md 1.1.
        private static readonly Color CorePrimary = new Color32(0xC9, 0xA2, 0x5B, 0xFF);   // Old gold
        private static readonly Color CoreText = new Color32(0xF1, 0xE3, 0xC8, 0xFF);      // Moon cream
        private static readonly Color CoreSecondary = new Color32(0x6B, 0x1E, 0x2E, 0xFF); // Burgundy
        private static readonly Color GoalText = new Color32(0xE6, 0xD6, 0xBA, 0xFF);     // goal line: Moon cream, a touch softer than the gold title
        private static readonly Color Ink = new Color32(0x3A, 0x20, 0x16, 0xFF);           // dark ink on parchment
        private static readonly Color InnerPanel = new Color32(0x1A, 0x0B, 0x16, 0xC8);    // darker panel behind text
        private const string PortraitShader = "Ashes/UI/FeatheredPortrait";
        private const string PortraitMaterialPath = "Assets/_Project/UI/M_UI_FeatheredPortrait.mat";

        // 9-slice borders in pixels (left, bottom, right, top) for the stretchable pieces.
        private static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            ["UI_Frame_Dialogue"] = new Vector4(48, 48, 48, 48),
            ["UI_Button_Normal"] = new Vector4(42, 14, 42, 14),
            ["UI_Button_Hover"] = new Vector4(42, 14, 42, 14),
            ["UI_Button_Pressed"] = new Vector4(42, 14, 42, 14),
            ["UI_Button_Disabled"] = new Vector4(42, 14, 42, 14),
            ["UI_Panel_Parchment"] = new Vector4(40, 58, 58, 40),
        };

        [MenuItem("Ashes/UI/Apply UI Kit")]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConfigureImports();
            MakeFonts();
            BuildConversation();
            SkinHud();
            SkinChapterCard();
            SkinToast();
            SkinJournal();
            foreach (string path in Scenes) RewireConversation(path);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes UI] UI kit applied: conversation, HUD, chapter card, toast, Rumor Journal; Palace and Test rewired.");
        }

        // ---------------------------------------------------------------- import
        public static void ConfigureImports()
        {
            foreach (string folder in new[] { KitFolder, PortraitFolder })
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                    string name = System.IO.Path.GetFileNameWithoutExtension(path);
                    Vector4 border = Borders.TryGetValue(name, out Vector4 b) ? b : Vector4.zero;
                    bool changed = ti.textureType != TextureImporterType.Sprite || ti.spriteBorder != border || ti.mipmapEnabled;
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    var settings = new TextureImporterSettings();
                    ti.ReadTextureSettings(settings);
                    if (settings.spriteMeshType != SpriteMeshType.FullRect) { settings.spriteMeshType = SpriteMeshType.FullRect; changed = true; }
                    ti.SetTextureSettings(settings);
                    ti.spriteBorder = border;
                    ti.mipmapEnabled = false;
                    ti.alphaIsTransparency = true;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                    if (changed) ti.SaveAndReimport();
                }
            }
        }

        /// <summary>
        /// The soft-edged portrait material. Merve 24.11: strong fade on the left and right, soft fade at the bottom
        /// into the dialogue box, top crisp. Apply UI Kit sets these values each run.
        /// </summary>
        private static Material PortraitMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(PortraitMaterialPath);
            if (mat == null)
            {
                Shader shader = Shader.Find(PortraitShader);
                if (shader == null) { Debug.LogWarning("[Ashes UI] Missing shader " + PortraitShader); return null; }
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, PortraitMaterialPath);
            }
            mat.SetFloat("_FeatherSide", 0.22f);
            mat.SetFloat("_FeatherTop", 0f);
            mat.SetFloat("_FeatherBottom", 0.3f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Sprite Kit(string name)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(KitFolder + "/" + name + ".png");
            if (s == null) Debug.LogWarning("[Ashes UI] Missing kit sprite " + name);
            return s;
        }

        // ---------------------------------------------------------------- conversation
        private static void BuildConversation()
        {
            var root = new GameObject("UI_Conversation", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            ConversationView view = root.AddComponent<ConversationView>();

            RectTransform screen = Box("Screen", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Img(screen.gameObject, null, new Color(0f, 0f, 0f, 0.25f));

            // Visual-novel layout (Merve 23.11, round 2): smaller, nothing overlaps, choices under the text box.
            // Top left: chapter heading and the question on a framed plaque.
            RectTransform head = Box("Heading", screen, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -112), new Vector2(760, -20));
            Img(head.gameObject, Kit("UI_Frame_Dialogue"), Color.white, Image.Type.Sliced);
            TMP_Text title = Label("Title", head, Vector2.zero, Vector2.one, new Vector2(40, 44), new Vector2(-34, -16), 22, FontStyles.Bold, CorePrimary, true);
            TMP_Text goal = Label("Goal", head, Vector2.zero, Vector2.one, new Vector2(40, 14), new Vector2(-34, -50), 20, FontStyles.Normal, GoalText);

            // Next to it: hourglass + turns left.
            RectTransform turnsBox = Box("Turns", screen, new Vector2(0, 1), new Vector2(0, 1), new Vector2(780, -92), new Vector2(1060, -40));
            Icon("Hourglass", turnsBox, "UI_Icon_Hourglass", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, -24), new Vector2(30, 24));
            TMP_Text turns = Label("TurnsText", turnsBox, Vector2.zero, Vector2.one, new Vector2(40, 0), Vector2.zero, 20, FontStyles.Bold, CoreText, true);
            turns.alignment = TextAlignmentOptions.MidlineLeft;

            // Portrait (VN style, round 3): about half the screen high on the right; its lower edge tucks behind the text box.
            // Round 4 (Merve 24.11, "remove the border for portraits"): no arch. The whole 600x800 art at its own aspect,
            // about 55% of the screen high, with soft feathered left/right/top edges (Ashes/UI/FeatheredPortrait);
            // the bottom 150 px tuck behind the text box.
            RectTransform portraitRect = Box("Portrait", screen, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-640, 170), new Vector2(-70, 930));
            Image portrait = Img(portraitRect.gameObject, null, Color.white);
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            portrait.material = PortraitMaterial();

            // The text box with the name plate on its top edge: only the latest line.
            RectTransform box = Box("DialogueBox", screen, new Vector2(0, 0), new Vector2(1, 0), new Vector2(40, 150), new Vector2(-40, 322));
            Img(box.gameObject, Kit("UI_Frame_Dialogue"), Color.white, Image.Type.Sliced);
            Img(Box("Inner", box, Vector2.zero, Vector2.one, new Vector2(30, 26), new Vector2(-30, -26)).gameObject, null, InnerPanel);
            RectTransform plate = Box("NamePlate", box, new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -24), new Vector2(320, 66));
            Image plateImage = Img(plate.gameObject, Kit("UI_Plate_Name"), Color.white);
            plateImage.preserveAspect = true;
            TMP_Text nameText = Label("Name", plate, Vector2.zero, Vector2.one, new Vector2(40, 12), new Vector2(-40, -12), 22, FontStyles.Bold, CorePrimary, true);
            nameText.alignment = TextAlignmentOptions.Center;
            TMP_Text line = Label("Line", box, Vector2.zero, Vector2.one, new Vector2(64, 34), new Vector2(-64, -50), 26, FontStyles.Normal, CoreText);
            line.alignment = TextAlignmentOptions.TopLeft;
            line.richText = true;
            line.lineSpacing = 4f;
            TMP_Text thinking = Label("Thinking", box, new Vector2(0, 0), new Vector2(1, 0), new Vector2(64, 22), new Vector2(-64, 48), 16, FontStyles.Italic, CorePrimary);
            thinking.alignment = TextAlignmentOptions.BottomRight;
            TMP_Text hint = Label("Hint", screen, new Vector2(0, 0), new Vector2(1, 0), new Vector2(360, 330), new Vector2(-660, 362), 17, FontStyles.Italic, CoreText);
            hint.alignment = TextAlignmentOptions.BottomLeft;

            // Reply choices: three kit bars in a row under the text box.
            var buttons = new Button[3];
            var labels = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                // Each answer takes a third of the width, so the row fits 16:9 and 16:10 alike.
                buttons[i] = KitButton("Reply" + (i + 1), screen, Vector2.zero, Vector2.zero, "", 20, out labels[i]);
                RectTransform replyRect = (RectTransform)buttons[i].transform;
                replyRect.anchorMin = new Vector2(i / 3f, 0); replyRect.anchorMax = new Vector2((i + 1) / 3f, 0);
                replyRect.offsetMin = new Vector2(i == 0 ? 40 : 10, 88); replyRect.offsetMax = new Vector2(i == 2 ? -40 : -10, 138);
                labels[i].alignment = TextAlignmentOptions.MidlineLeft;
                labels[i].margin = new Vector4(40, 0, 34, 0);
                labels[i].textWrappingMode = TextWrappingModes.Normal;
                labels[i].enableAutoSizing = true;
                labels[i].fontSizeMin = 15;
                labels[i].fontSizeMax = 20;
            }

            // Bottom row: typing box, Send, History and Leave.
            // The typing box stretches; the counter and buttons hold to the right edge, so nothing runs off at 16:10.
            RectTransform inputRect = Box("Input", screen, Vector2.zero, new Vector2(1, 0), new Vector2(40, 22), new Vector2(-860, 72));
            Img(inputRect.gameObject, Kit("UI_Button_Pressed"), Color.white, Image.Type.Sliced);
            TMP_InputField input = inputRect.gameObject.AddComponent<TMP_InputField>();
            RectTransform area = Box("Text Area", inputRect, Vector2.zero, Vector2.one, new Vector2(42, 6), new Vector2(-40, -6));
            area.gameObject.AddComponent<RectMask2D>();
            TMP_Text placeholder = Label("Placeholder", area, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 17, FontStyles.Italic, new Color(CoreText.r, CoreText.g, CoreText.b, 0.55f));
            placeholder.text = "Say something, or type 1, 2 or 3...";
            placeholder.textWrappingMode = TextWrappingModes.NoWrap;
            TMP_Text typed = Label("Text", area, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 17, FontStyles.Normal, CoreText);
            typed.textWrappingMode = TextWrappingModes.NoWrap;
            input.textViewport = area;
            input.textComponent = typed;
            input.placeholder = placeholder;
            input.characterLimit = 200;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.caretColor = CoreText;
            input.customCaretColor = true;
            input.fontAsset = typed.font;
            TMP_Text counter = Label("Counter", screen, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-854, 22), new Vector2(-760, 72), 13, FontStyles.Normal, CoreText);
            counter.text = "0 / 200";
            Button send = KitButton("Send", screen, new Vector2(-750, 22), new Vector2(-580, 72), "Send", 19, out _);
            Button history = KitButton("History", screen, new Vector2(-540, 22), new Vector2(-300, 72), "History", 19, out TMP_Text historyLabel);
            historyLabel.margin = new Vector4(34, 0, 8, 0);
            Icon("Icon", history.transform, "UI_Icon_Book", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(22, -17), new Vector2(50, 17));
            Button leave = KitButton("Leave", screen, new Vector2(-280, 22), new Vector2(-40, 72), "Leave", 19, out TMP_Text leaveLabel);
            foreach (Button rightButton in new[] { send, history, leave })
            {
                var rr = (RectTransform)rightButton.transform;
                Vector2 min = rr.offsetMin, max = rr.offsetMax;
                rr.anchorMin = rr.anchorMax = new Vector2(1, 0);
                rr.offsetMin = min; rr.offsetMax = max;
            }
            leaveLabel.margin = new Vector4(34, 0, 8, 0);
            Icon("Icon", leave.transform, "UI_Icon_Door", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, -17), new Vector2(48, 17));

            // History: the whole conversation on parchment (below the toasts, above the bottom row).
            RectTransform historyPanel = Box("HistoryPanel", screen, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Img(historyPanel.gameObject, null, new Color(0f, 0f, 0f, 0.6f));
            RectTransform sheet = Box("Parchment", historyPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-520, -380), new Vector2(520, 290));
            Img(sheet.gameObject, Kit("UI_Panel_Parchment"), Color.white, Image.Type.Sliced);
            TMP_Text historyTitle = Label("Title", sheet, new Vector2(0, 1), new Vector2(1, 1), new Vector2(70, -86), new Vector2(-70, -34), 28, FontStyles.Bold, CoreSecondary, true);
            historyTitle.alignment = TextAlignmentOptions.Center;
            historyTitle.text = "History";
            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollGo.transform.SetParent(sheet, false);
            var scrollRect = scrollGo.GetComponent<RectTransform>();
            scrollRect.anchorMin = Vector2.zero; scrollRect.anchorMax = Vector2.one;
            scrollRect.offsetMin = new Vector2(76, 92); scrollRect.offsetMax = new Vector2(-76, -96);
            scrollGo.GetComponent<Image>().color = new Color(0, 0, 0, 0.01f);
            scrollGo.AddComponent<RectMask2D>();
            RectTransform content = Box("Content", scrollGo.transform, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            content.pivot = new Vector2(0.5f, 1f);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = true; layout.childControlWidth = true; layout.childForceExpandHeight = false;
            TMP_Text log = Label("Log", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 23, FontStyles.Normal, Ink);
            log.alignment = TextAlignmentOptions.TopLeft;
            log.richText = true;
            ScrollRect scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            Button close = KitButton("Close", sheet, new Vector2(0, 0), new Vector2(0, 0), "Close", 18, out _);
            var closeRect = close.GetComponent<RectTransform>();
            closeRect.anchorMin = closeRect.anchorMax = new Vector2(0.5f, 0f);
            closeRect.offsetMin = new Vector2(-95, 30); closeRect.offsetMax = new Vector2(95, 80);
            historyPanel.gameObject.SetActive(false);
            var so = new SerializedObject(view);
            Set(so, "_root", screen.gameObject);
            Set(so, "_titleText", title);
            Set(so, "_goalText", goal);
            Set(so, "_turnsText", turns);
            Set(so, "_nameText", nameText);
            Set(so, "_scroll", scroll);
            Set(so, "_dialogueText", log);
            Set(so, "_thinkingText", thinking);
            Set(so, "_lineText", line);
            Set(so, "_hintText", hint);
            Set(so, "_historyPanel", historyPanel.gameObject);
            Set(so, "_historyButton", history);
            Set(so, "_historyCloseButton", close);
            Set(so, "_portrait", portrait);
            Set(so, "_emotionText", null);
            SetArray(so, "_replyButtons", buttons);
            SetArray(so, "_replyLabels", labels);
            Set(so, "_input", input);
            Set(so, "_inputCounter", counter);
            Set(so, "_sendButton", send);
            Set(so, "_leaveButton", leave);
            Set(so, "_leaveLabel", leaveLabel);
            Sprite[] sprites = AssetDatabase.FindAssets("T_Portrait_ t:Sprite", new[] { PortraitFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(g))).Where(s => s != null).OrderBy(s => s.name).ToArray();
            SetArray(so, "_portraits", sprites);
            so.ApplyModifiedPropertiesWithoutUndo();
            screen.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, ConversationPrefab);
            Object.DestroyImmediate(root);
            Debug.Log("[Ashes UI] UI_Conversation rebuilt with " + sprites.Length + " portraits.");
        }

        // Replaces the scene's UI_Conversation with a fresh instance and points the ConversationController at it.
        private static void RewireConversation(string scenePath)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            ConversationController controller = Object.FindFirstObjectByType<ConversationController>(FindObjectsInactive.Include);
            if (controller == null) { Debug.Log("[Ashes UI] " + scene.name + ": no ConversationController, skipped."); return; }
            foreach (GameObject old in scene.GetRootGameObjects().Where(g => g.name == "UI_Conversation").ToList()) Object.DestroyImmediate(old);
            var ui = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ConversationPrefab), scene);
            ui.name = "UI_Conversation";
            var so = new SerializedObject(controller);
            so.FindProperty("_view").objectReferenceValue = ui.GetComponent<ConversationView>();
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Ashes UI] " + scene.name + ": UI_Conversation replaced and wired.");
        }

        // ---------------------------------------------------------------- HUD, card, toast, journal (smaller, VN style, round 2)
        private static void SkinHud()
        {
            Edit("Assets/_Project/UI/UI_HUD.prefab", root =>
            {
                Transform backing = root.transform.Find("GoalBacking");
                if (backing != null)
                {
                    var image = backing.GetComponent<Image>();
                    image.sprite = Kit("UI_Frame_Dialogue"); image.type = Image.Type.Sliced; image.color = Color.white;
                    var rect = (RectTransform)backing;
                    rect.offsetMin = new Vector2(20, -112); rect.offsetMax = new Vector2(780, -16);
                }
                Transform tag = root.transform.Find("TimeTag");
                if (tag != null) { var r = (RectTransform)tag; r.offsetMin = new Vector2(92, -60); r.offsetMax = new Vector2(740, -32); ((TMP_Text)tag.GetComponent<TMP_Text>()).fontSize = 17; }
                Transform goal = root.transform.Find("Goal");
                if (goal != null) { var r = (RectTransform)goal; r.offsetMin = new Vector2(52, -100); r.offsetMax = new Vector2(750, -62); var gt = goal.GetComponent<TMP_Text>(); gt.fontSize = 22; gt.fontStyle = FontStyles.Normal; gt.color = GoalText; }
                Transform moonT = root.transform.Find("Moon");
                Image moon = moonT != null ? moonT.GetComponent<Image>() : Icon("Moon", root.transform, "UI_Moon_Full", new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, Vector2.zero);
                var moonRect = (RectTransform)moon.transform;
                moonRect.offsetMin = new Vector2(54, -64); moonRect.offsetMax = new Vector2(84, -30);
                moon.raycastTarget = false;
                if (backing != null) moon.transform.SetSiblingIndex(backing.GetSiblingIndex() + 1);
                var view = root.GetComponent<GoalLineView>();
                var so = new SerializedObject(view);
                so.FindProperty("_moonImage").objectReferenceValue = moon;
                SetArray(so, "_moonSprites", new Object[] { Kit("UI_Moon_Full"), Kit("UI_Moon_WaningHalf"), Kit("UI_Moon_Dark"), Kit("UI_Moon_WaxingHalf"), Kit("UI_Moon_AlmostFull") });
                so.ApplyModifiedPropertiesWithoutUndo();

                // Key hints, top right (otome style, Merve 24.11): the book with "Tab" under it opens the Rumor Journal.
                Transform oldHints = root.transform.Find("KeyHints");
                if (oldHints != null) Object.DestroyImmediate(oldHints.gameObject);
                RectTransform hints = Box("KeyHints", root.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-120, -116), new Vector2(-28, -18));
                Image hitArea = Img(hints.gameObject, null, new Color(0, 0, 0, 0));
                hitArea.raycastTarget = true;
                var button = hints.gameObject.AddComponent<Button>();
                button.targetGraphic = hitArea;
                hints.gameObject.AddComponent<KeyHintButton>();
                Image book = Icon("Journal", hints, "UI_Icon_Book", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-28, -64), new Vector2(28, -4));
                book.raycastTarget = false;
                TMP_Text key = Label("Key", hints, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 30), 17, FontStyles.Bold, CoreText, true);
                key.alignment = TextAlignmentOptions.Center;
                key.text = "Tab";
                key.outlineWidth = 0.2f;
                key.outlineColor = new Color32(0x1A, 0x0B, 0x16, 0xFF);

                // Phase 10: the guards' Suspicion eye under the goal plaque (hidden at 0, a gold bar fills under it).
                Transform oldEye = root.transform.Find("Suspicion");
                if (oldEye != null) Object.DestroyImmediate(oldEye.gameObject);
                RectTransform eyeBox = Box("Suspicion", root.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -186), new Vector2(330, -122));
                CanvasGroup eyeGroup = eyeBox.gameObject.AddComponent<CanvasGroup>();
                eyeGroup.alpha = 0f; eyeGroup.blocksRaycasts = false; eyeGroup.interactable = false;
                Image eye = Icon("Eye", eyeBox, "UI_Icon_Eye", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, -30), new Vector2(60, 30));
                eye.raycastTarget = false;
                Image track = Img(Box("Track", eyeBox, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(70, -8), new Vector2(0, 8)).gameObject, null, new Color32(0x1A, 0x0B, 0x16, 0xC8));
                track.raycastTarget = false;
                Image fill = Img(Box("Fill", track.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject, null, CorePrimary);
                fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillAmount = 0f; fill.raycastTarget = false;
                var suspicion = eyeBox.gameObject.AddComponent<SuspicionView>();
                var eyeSo = new SerializedObject(suspicion);
                Set(eyeSo, "_group", eyeGroup);
                Set(eyeSo, "_icon", eye);
                Set(eyeSo, "_fill", fill);
                Set(eyeSo, "_calm", Kit("UI_Icon_Eye"));
                Set(eyeSo, "_alert", Kit("UI_Icon_EyeAlert"));
                eyeSo.ApplyModifiedPropertiesWithoutUndo();
                ApplyFonts(root);
                key.font = GameFont(true) ?? key.font;
            });
        }

        private static void SkinChapterCard()
        {
            Edit("Assets/_Project/UI/UI_ChapterCard.prefab", root =>
            {
                foreach (Image image in root.GetComponentsInChildren<Image>(true).Where(i => i.name == "Panel"))
                {
                    image.sprite = Kit("UI_Frame_Dialogue"); image.type = Image.Type.Sliced; image.color = Color.white;
                    var layout = image.GetComponent<VerticalLayoutGroup>();
                    if (layout != null) { layout.padding = new RectOffset(70, 70, 50, 50); layout.spacing = 14f; }
                }
                foreach (TMP_Text t in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    t.fontSize = t.name == "Heading" ? 34 : t.name == "Question" ? 22 : 20;
                }
                ApplyFonts(root);
            });
        }

        // The toast sits below the HUD plaque (top left) and the conversation heading, so they never overlap.
        private static void SkinToast()
        {
            Edit("Assets/_Project/UI/UI_Toast.prefab", root =>
            {
                Transform panel = root.transform.Find("Panel");
                if (panel == null) return;
                var image = panel.GetComponent<Image>();
                image.sprite = Kit("UI_Frame_Dialogue"); image.type = Image.Type.Sliced; image.color = Color.white;
                var rect = (RectTransform)panel;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                rect.sizeDelta = new Vector2(860, 88);
                rect.anchoredPosition = new Vector2(80, -180);
                Transform text = panel.Find("Text");
                if (text != null)
                {
                    var r = (RectTransform)text; r.offsetMin = new Vector2(44, 14); r.offsetMax = new Vector2(-44, -14);
                    var tmp = text.GetComponent<TMP_Text>();
                    tmp.fontSize = 22; tmp.enableAutoSizing = true; tmp.fontSizeMin = 16; tmp.fontSizeMax = 22;
                }
                ApplyFonts(root);
            });
        }

        private static void SkinJournal()
        {
            Edit("Assets/_Project/UI/UI_RumorJournal.prefab", root =>
            {
                Transform panel = root.transform.Find("Panel");
                if (panel == null) return;
                var image = panel.GetComponent<Image>();
                image.sprite = Kit("UI_Panel_Parchment"); image.type = Image.Type.Sliced; image.color = Color.white;
                ((RectTransform)panel).sizeDelta = new Vector2(1040, 660);
                var outline = panel.GetComponent<Outline>();
                if (outline != null) Object.DestroyImmediate(outline);
                foreach (TMP_Text t in panel.GetComponentsInChildren<TMP_Text>(true))
                {
                    t.color = t.name == "Title" || t.name == "Footer" ? CoreSecondary : Ink;
                    var r = t.rectTransform;
                    switch (t.name)
                    {
                        case "Title": t.fontSize = 28; r.offsetMin = new Vector2(120, -96); r.offsetMax = new Vector2(-80, -40); break;
                        case "Question": t.fontSize = 24; r.offsetMin = new Vector2(80, -146); r.offsetMax = new Vector2(-80, -100); break;
                        case "Clues": t.fontSize = 23; t.lineSpacing = 12f; r.offsetMin = new Vector2(80, 90); r.offsetMax = new Vector2(-80, -160); break;
                        case "Footer": t.fontSize = 17; r.offsetMin = new Vector2(80, 34); r.offsetMax = new Vector2(-110, 80); break;
                    }
                }
                Transform title = panel.Find("Title");
                if (title != null)
                {
                    Transform icon = title.Find("Icon");
                    Image img = icon != null ? icon.GetComponent<Image>() : Icon("Icon", title, "UI_Icon_Book", new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
                    var ir = (RectTransform)img.transform; ir.offsetMin = new Vector2(-50, -20); ir.offsetMax = new Vector2(-12, 20);
                }
                ApplyFonts(root);
            });
        }

        // ---------------------------------------------------------------- helpers
        private static void Edit(string prefabPath, System.Action<GameObject> change)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null) { Debug.LogWarning("[Ashes UI] Missing " + prefabPath); return; }
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try { change(root); PrefabUtility.SaveAsPrefabAsset(root, prefabPath); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static RectTransform Box(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
            return rect;
        }

        private static Image Img(GameObject go, Sprite sprite, Color colour, Image.Type type = Image.Type.Simple)
        {
            var image = (go.TryGetComponent(out Image existingImage) ? existingImage : go.AddComponent<Image>());
            image.sprite = sprite;
            image.color = colour;
            image.type = sprite != null ? type : Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        private static Image Icon(string name, Transform parent, string sprite, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            Image image = Img(Box(name, parent, anchorMin, anchorMax, offsetMin, offsetMax).gameObject, Kit(sprite), Color.white);
            image.preserveAspect = true;
            return image;
        }

        // ---------------------------------------------------------------- fonts (Cinzel for names and titles, EB Garamond for text)
        public const string FontFolder = "Assets/_Project/UI/Fonts";
        public const string HeadingFontPath = FontFolder + "/F_Cinzel SDF.asset";
        public const string BodyFontPath = FontFolder + "/F_EBGaramond SDF.asset";
        public const string BodyItalicFontPath = FontFolder + "/F_EBGaramond-Italic SDF.asset";

        /// <summary>The game's TMP font (heading or body), or null while the fonts are not in the project yet (TMP default then).</summary>
        public static TMP_FontAsset GameFont(bool heading)
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(heading ? HeadingFontPath : BodyFontPath);
        }

        /// <summary>Builds the TMP font assets from the .ttf files in UI/Fonts (dynamic atlas, so any character works).</summary>
        public static void MakeFonts()
        {
            foreach ((string ttf, string asset) in new[] { (FontFolder + "/Cinzel.ttf", HeadingFontPath), (FontFolder + "/EBGaramond.ttf", BodyFontPath), (FontFolder + "/EBGaramond-Italic.ttf", BodyItalicFontPath) })
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>(ttf);
                if (font == null) { Debug.Log("[Ashes UI] No " + ttf + " yet; TMP's default font stays."); continue; }
                if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(asset) != null) continue;
                TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                fa.name = System.IO.Path.GetFileNameWithoutExtension(asset);
                AssetDatabase.CreateAsset(fa, asset);
                if (fa.atlasTextures != null) foreach (Texture2D tex in fa.atlasTextures) { if (tex != null) { tex.name = fa.name + " Atlas"; AssetDatabase.AddObjectToAsset(tex, fa); } }
                if (fa.material != null) { fa.material.name = fa.name + " Material"; AssetDatabase.AddObjectToAsset(fa.material, fa); }
                AssetDatabase.SaveAssets();
                Debug.Log("[Ashes UI] Font asset " + asset);
            }
            // Real italics for EB Garamond (goal lines, hints, the "is thinking" line) instead of slanted regular.
            TMP_FontAsset body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath);
            TMP_FontAsset italic = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyItalicFontPath);
            if (body != null && italic != null && body.fontWeightTable != null && body.fontWeightTable.Length > 4 && body.fontWeightTable[4].italicTypeface != italic)
            {
                body.fontWeightTable[4].italicTypeface = italic;
                EditorUtility.SetDirty(body);
                AssetDatabase.SaveAssets();
            }
        }

        // Text objects that use the heading font (names, titles, tags); everything else uses the body font.
        private static readonly HashSet<string> HeadingNames = new HashSet<string> { "Title", "Heading", "Name", "TimeTag", "TurnsText" };

        private static void ApplyFonts(GameObject root)
        {
            TMP_FontAsset heading = GameFont(true), body = GameFont(false);
            foreach (TMP_Text t in root.GetComponentsInChildren<TMP_Text>(true))
            {
                TMP_FontAsset f = HeadingNames.Contains(t.name) ? heading : body;
                if (f != null) t.font = f;
            }
        }

        private static TMP_Text Label(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, float size, FontStyles style, Color colour, bool heading = false)
        {
            RectTransform rect = Box(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = GameFont(heading);
            if (font != null) text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = colour;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.raycastTarget = false;
            text.text = "";
            return text;
        }
        /// <summary>A kit bar button with sprite swap: normal, glowing on hover, dark when pressed, grey when disabled.</summary>
        private static Button KitButton(string name, Transform parent, Vector2 min, Vector2 max, string label, float size, out TMP_Text labelText)
        {
            RectTransform rect = Box(name, parent, Vector2.zero, Vector2.zero, min, max);
            Image image = Img(rect.gameObject, Kit("UI_Button_Normal"), Color.white, Image.Type.Sliced);
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.SpriteSwap;
            button.targetGraphic = image;
            button.spriteState = new SpriteState
            {
                highlightedSprite = Kit("UI_Button_Hover"),
                selectedSprite = Kit("UI_Button_Hover"),
                pressedSprite = Kit("UI_Button_Pressed"),
                disabledSprite = Kit("UI_Button_Disabled"),
            };
            labelText = Label("Label", rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, size, FontStyles.Normal, CoreText);
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.text = label;
            return button;
        }

        private static void Set(SerializedObject so, string field, Object value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogError("[Ashes UI] Field not found: " + field); return; }
            p.objectReferenceValue = value;
        }

        private static void SetArray(SerializedObject so, string field, Object[] values)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogError("[Ashes UI] Field not found: " + field); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
