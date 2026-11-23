// AI-assisted: Claude Code, 23.11.2026, applies Merve's UI kit and character portraits: sprite import settings (9-slice borders), the new conversation screen (latest line only, History on parchment, arch portrait that changes with the emotion, kit buttons) and the kit look for the HUD, chapter card, toast and Rumor Journal; rewires Palace and Test. Reviewed by: pending.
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
        private static readonly string[] Scenes = { "Assets/_Project/Scenes/Palace.unity", "Assets/_Project/Scenes/Test.unity" };

        // Tokens from Docs/design.md 1.1.
        private static readonly Color CorePrimary = new Color32(0xC9, 0xA2, 0x5B, 0xFF);   // Old gold
        private static readonly Color CoreText = new Color32(0xF1, 0xE3, 0xC8, 0xFF);      // Moon cream
        private static readonly Color CoreSecondary = new Color32(0x6B, 0x1E, 0x2E, 0xFF); // Burgundy
        private static readonly Color Ink = new Color32(0x3A, 0x20, 0x16, 0xFF);           // dark ink on parchment
        private static readonly Color InnerPanel = new Color32(0x1A, 0x0B, 0x16, 0xC8);    // darker panel behind text
        private static readonly Color PortraitBacking = new Color32(0x2A, 0x14, 0x26, 0xFF); // Night plum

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

            // Top left: chapter heading and the question on a framed plaque.
            RectTransform head = Box("Heading", screen, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -150), new Vector2(980, -24));
            Img(head.gameObject, Kit("UI_Frame_Dialogue"), Color.white, Image.Type.Sliced);
            TMP_Text title = Label("Title", head, Vector2.zero, Vector2.one, new Vector2(48, 58), new Vector2(-40, -22), 32, FontStyles.Bold, CorePrimary);
            TMP_Text goal = Label("Goal", head, Vector2.zero, Vector2.one, new Vector2(48, 20), new Vector2(-40, -66), 24, FontStyles.Italic, CoreText);

            // Top right: hourglass + turns left.
            RectTransform turnsBox = Box("Turns", screen, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-940, -100), new Vector2(-560, -30));
            Icon("Hourglass", turnsBox, "UI_Icon_Hourglass", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, -36), new Vector2(46, 36));
            TMP_Text turns = Label("TurnsText", turnsBox, Vector2.zero, Vector2.one, new Vector2(58, 0), Vector2.zero, 28, FontStyles.Bold, CoreText);
            turns.alignment = TextAlignmentOptions.MidlineLeft;

            // Portrait in the arch frame (behind the dialogue box), its face changes with the emotion.
            RectTransform arch = Box("PortraitArch", screen, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-520, 200), new Vector2(-60, 1000));
            RectTransform mask = Box("Mask", arch, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image maskImage = Img(mask.gameObject, Kit("UI_Mask_Arch"), Color.white);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Img(Box("Backing", mask, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject, null, PortraitBacking);
            // 600x800 portraits: full height, centred, sides cut by the arch.
            RectTransform portraitRect = Box("Portrait", mask, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            portraitRect.pivot = new Vector2(0.5f, 1f);
            portraitRect.sizeDelta = new Vector2(600, 800);
            portraitRect.anchoredPosition = new Vector2(0, -40);
            Image portrait = Img(portraitRect.gameObject, null, Color.white);
            portrait.preserveAspect = true;
            Img(Box("Frame", arch, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject, Kit("UI_Frame_Portrait"), Color.white);

            // Bottom: the dialogue box with the name plate, only the latest line.
            RectTransform box = Box("DialogueBox", screen, new Vector2(0, 0), new Vector2(1, 0), new Vector2(40, 120), new Vector2(-40, 360));
            Img(box.gameObject, Kit("UI_Frame_Dialogue"), Color.white, Image.Type.Sliced);
            Img(Box("Inner", box, Vector2.zero, Vector2.one, new Vector2(34, 30), new Vector2(-34, -30)).gameObject, null, InnerPanel);
            RectTransform plate = Box("NamePlate", box, new Vector2(0, 1), new Vector2(0, 1), new Vector2(70, -30), new Vector2(470, 108));
            Image plateImage = Img(plate.gameObject, Kit("UI_Plate_Name"), Color.white);
            plateImage.preserveAspect = true;
            TMP_Text nameText = Label("Name", plate, Vector2.zero, Vector2.one, new Vector2(60, 18), new Vector2(-60, -18), 32, FontStyles.Bold, CorePrimary);
            nameText.alignment = TextAlignmentOptions.Center;
            TMP_Text line = Label("Line", box, Vector2.zero, Vector2.one, new Vector2(80, 40), new Vector2(-80, -56), 31, FontStyles.Normal, CoreText);
            line.alignment = TextAlignmentOptions.TopLeft;
            line.richText = true;
            line.lineSpacing = 6f;
            TMP_Text thinking = Label("Thinking", box, new Vector2(0, 0), new Vector2(1, 0), new Vector2(80, 26), new Vector2(-80, 62), 22, FontStyles.Italic, CorePrimary);
            thinking.alignment = TextAlignmentOptions.BottomRight;
            TMP_Text hint = Label("Hint", screen, new Vector2(0, 0), new Vector2(1, 0), new Vector2(60, 366), new Vector2(-560, 410), 24, FontStyles.Italic, CoreText);
            hint.alignment = TextAlignmentOptions.BottomLeft;

            // Reply choices: kit bars, stacked above the box on the left.
            var buttons = new Button[3];
            var labels = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                float y = 720 - i * 84;
                buttons[i] = KitButton("Reply" + (i + 1), screen, new Vector2(60, y - 36), new Vector2(980, y + 36), "", 24, out labels[i]);
                labels[i].alignment = TextAlignmentOptions.MidlineLeft;
                labels[i].margin = new Vector4(56, 0, 48, 0);
            }

            // Typing row under the box, History and Leave on the right.
            RectTransform inputRect = Box("Input", screen, Vector2.zero, Vector2.zero, new Vector2(60, 34), new Vector2(1060, 102));
            Img(inputRect.gameObject, Kit("UI_Button_Pressed"), Color.white, Image.Type.Sliced);
            TMP_InputField input = inputRect.gameObject.AddComponent<TMP_InputField>();
            RectTransform area = Box("Text Area", inputRect, Vector2.zero, Vector2.one, new Vector2(52, 8), new Vector2(-48, -8));
            area.gameObject.AddComponent<RectMask2D>();
            TMP_Text placeholder = Label("Placeholder", area, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 24, FontStyles.Italic, new Color(CoreText.r, CoreText.g, CoreText.b, 0.55f));
            placeholder.text = "Say something, or type 1, 2 or 3...";
            placeholder.textWrappingMode = TextWrappingModes.NoWrap;
            TMP_Text typed = Label("Text", area, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 24, FontStyles.Normal, CoreText);
            typed.textWrappingMode = TextWrappingModes.NoWrap;
            input.textViewport = area;
            input.textComponent = typed;
            input.placeholder = placeholder;
            input.characterLimit = 200;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.caretColor = CoreText;
            input.customCaretColor = true;
            input.fontAsset = typed.font;
            TMP_Text counter = Label("Counter", screen, Vector2.zero, Vector2.zero, new Vector2(1070, 34), new Vector2(1200, 102), 18, FontStyles.Normal, CoreText);
            counter.text = "0 / 200";
            Button send = KitButton("Send", screen, new Vector2(1200, 34), new Vector2(1400, 102), "Send", 24, out _);
            Button history = KitButton("History", screen, new Vector2(1420, 34), new Vector2(1640, 102), "History", 24, out TMP_Text historyLabel);
            historyLabel.margin = new Vector4(46, 0, 10, 0);
            Icon("Icon", history.transform, "UI_Icon_Book", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, -24), new Vector2(66, 24));
            Button leave = KitButton("Leave", screen, new Vector2(1660, 34), new Vector2(1880, 102), "Leave", 24, out TMP_Text leaveLabel);
            leaveLabel.margin = new Vector4(46, 0, 10, 0);
            Icon("Icon", leave.transform, "UI_Icon_Door", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(28, -24), new Vector2(64, 24));

            // History: the whole conversation on parchment.
            RectTransform historyPanel = Box("HistoryPanel", screen, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Img(historyPanel.gameObject, null, new Color(0f, 0f, 0f, 0.6f));
            RectTransform sheet = Box("Parchment", historyPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-620, -500), new Vector2(620, 300));
            Img(sheet.gameObject, Kit("UI_Panel_Parchment"), Color.white, Image.Type.Sliced);
            TMP_Text historyTitle = Label("Title", sheet, new Vector2(0, 1), new Vector2(1, 1), new Vector2(80, -110), new Vector2(-80, -40), 38, FontStyles.Bold, CoreSecondary);
            historyTitle.alignment = TextAlignmentOptions.Center;
            historyTitle.text = "History";
            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollGo.transform.SetParent(sheet, false);
            var scrollRect = scrollGo.GetComponent<RectTransform>();
            scrollRect.anchorMin = Vector2.zero; scrollRect.anchorMax = Vector2.one;
            scrollRect.offsetMin = new Vector2(90, 110); scrollRect.offsetMax = new Vector2(-90, -120);
            scrollGo.GetComponent<Image>().color = new Color(0, 0, 0, 0.01f);
            scrollGo.AddComponent<RectMask2D>();
            RectTransform content = Box("Content", scrollGo.transform, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            content.pivot = new Vector2(0.5f, 1f);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = true; layout.childControlWidth = true; layout.childForceExpandHeight = false;
            TMP_Text log = Label("Log", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 26, FontStyles.Normal, Ink);
            log.alignment = TextAlignmentOptions.TopLeft;
            log.richText = true;
            ScrollRect scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            Button close = KitButton("Close", sheet, new Vector2(0, 0), new Vector2(0, 0), "Close", 24, out _);
            var closeRect = close.GetComponent<RectTransform>();
            closeRect.anchorMin = closeRect.anchorMax = new Vector2(0.5f, 0f);
            closeRect.offsetMin = new Vector2(-120, 40); closeRect.offsetMax = new Vector2(120, 104);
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

        // ---------------------------------------------------------------- HUD, card, toast, journal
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
                    rect.offsetMin = new Vector2(24, -150); rect.offsetMax = new Vector2(1140, -14);
                }
                Transform tag = root.transform.Find("TimeTag");
                if (tag != null) { var r = (RectTransform)tag; r.offsetMin = new Vector2(118, -76); r.offsetMax = new Vector2(760, -40); }
                Transform goal = root.transform.Find("Goal");
                if (goal != null) { var r = (RectTransform)goal; r.offsetMin = new Vector2(70, -128); r.offsetMax = new Vector2(1100, -80); }
                Transform moonT = root.transform.Find("Moon");
                Image moon = moonT != null ? moonT.GetComponent<Image>() : Icon("Moon", root.transform, "UI_Moon_Full", new Vector2(0, 1), new Vector2(0, 1), new Vector2(70, -82), new Vector2(110, -42));
                moon.raycastTarget = false;
                if (backing != null) moon.transform.SetSiblingIndex(backing.GetSiblingIndex() + 1);
                var view = root.GetComponent<GoalLineView>();
                var so = new SerializedObject(view);
                so.FindProperty("_moonImage").objectReferenceValue = moon;
                SetArray(so, "_moonSprites", new Object[] { Kit("UI_Moon_Full"), Kit("UI_Moon_WaningHalf"), Kit("UI_Moon_Dark"), Kit("UI_Moon_WaxingHalf"), Kit("UI_Moon_AlmostFull") });
                so.ApplyModifiedPropertiesWithoutUndo();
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
                    if (layout != null) layout.padding = new RectOffset(80, 80, 70, 70);
                }
            });
        }

        private static void SkinToast()
        {
            Edit("Assets/_Project/UI/UI_Toast.prefab", root =>
            {
                Transform panel = root.transform.Find("Panel");
                if (panel == null) return;
                var image = panel.GetComponent<Image>();
                image.sprite = Kit("UI_Frame_Dialogue"); image.type = Image.Type.Sliced; image.color = Color.white;
                ((RectTransform)panel).sizeDelta = new Vector2(1180, 130);
                Transform text = panel.Find("Text");
                if (text != null) { var r = (RectTransform)text; r.offsetMin = new Vector2(56, 20); r.offsetMax = new Vector2(-56, -20); }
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
                var outline = panel.GetComponent<Outline>();
                if (outline != null) Object.DestroyImmediate(outline);
                foreach (TMP_Text t in panel.GetComponentsInChildren<TMP_Text>(true))
                {
                    t.color = t.name == "Title" || t.name == "Footer" ? CoreSecondary : Ink;
                    var r = t.rectTransform;
                    r.offsetMin = new Vector2(Mathf.Max(r.offsetMin.x, 90), r.offsetMin.y);
                    r.offsetMax = new Vector2(Mathf.Min(r.offsetMax.x, -90), r.offsetMax.y);
                }
                Transform title = panel.Find("Title");
                if (title != null && title.Find("Icon") == null)
                {
                    Icon("Icon", title, "UI_Icon_Book", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(-70, -28), new Vector2(-14, 28));
                }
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
            var image = go.GetComponent<Image>() ?? go.AddComponent<Image>();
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

        private static TMP_Text Label(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, float size, FontStyles style, Color colour)
        {
            RectTransform rect = Box(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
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
