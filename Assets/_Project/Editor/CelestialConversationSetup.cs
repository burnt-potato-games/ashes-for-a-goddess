// AI-assisted: Claude Code, 04.12.2026, rebuilds UI_Conversation in the Celestial look inside the prefab (the scenes keep their links): the heading like the HUD's goal line, the portrait before the kit's turning orbits, the veil text box with its name plate, gem replies and buttons that rise in, the history on the Relic parchment (Phase 15 Celestial step 8; the speech icon by the turns: step 9). Reviewed by: pending.
using System.Linq;
using Ashes.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Ashes.EditorTools.CelestialUiParts;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; UI &gt; Build Celestial Conversation. Keeps the same ConversationView fields, so the conversation logic is
    /// unchanged; only the look and the entrances are new. Run Ashes &gt; UI &gt; Build Celestial HUD first (it makes the art).
    /// </summary>
    public static class CelestialConversationSetup
    {
        public const string PrefabPath = "Assets/_Project/UI/UI_Conversation.prefab";
        private const string PortraitFolder = "Assets/_Project/Art/Portraits";
        private static readonly Color Ink = new Color32(0x3A, 0x20, 0x16, 0xFF);
        private static readonly Color InkTitle = new Color32(0x6B, 0x1E, 0x2E, 0xFF);

        [MenuItem("Ashes/UI/Build Celestial Conversation")]
        public static void Run()
        {
            if (AssetDatabase.LoadAssetAtPath<Sprite>(CelestialHudArt.VeilFrame) == null) CelestialHudArt.Run();
            PrepareImports();
            UiKitSetup.MakeFonts();
            Build();
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes UI] Celestial conversation built into UI_Conversation.");
        }

        private static void Build()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            ConversationView view = root.GetComponent<ConversationView>();
            Material portraitMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/UI/M_UI_FeatheredPortrait.mat");

            RectTransform screen = Box("Screen", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image dim = screen.gameObject.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.02f, 0.04f, 0.18f);
            CelestialUiParts.Image(Box("Veil", screen, Vector2.zero, new Vector2(1f, 0.62f), Vector2.zero, Vector2.zero).gameObject, CelestialHudArt.BottomVeil, UnityEngine.UI.Image.Type.Simple, false);

            // Heading, top left: the chapter and its question, as on the HUD.
            Vector2 topLeft = new Vector2(0f, 1f);
            RectTransform head = Box("Heading", screen, topLeft, topLeft, new Vector2(0, -200), new Vector2(1000, 0));
            CelestialUiParts.Image(Box("Fade", head, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject, CelestialHudArt.SideFade, UnityEngine.UI.Image.Type.Simple, false);
            Vector2 medal = new Vector2(80f, -78f);
            Image halo = CelestialUiParts.Image(At("Halo", head, topLeft, medal, new Vector2(124, 124)).gameObject, GlyphRing);
            halo.color = new Color(1f, 1f, 1f, 0.6f);
            SetSpin(halo.gameObject, 120f);
            CelestialUiParts.Image(At("Medallion", head, topLeft, medal, new Vector2(80, 80)).gameObject, Node);
            CelestialUiParts.Image(At("Gem", head, topLeft, medal, new Vector2(64, 64)).gameObject, GemSelected);
            RectTransform rule = Box("Rule", head, topLeft, topLeft, Vector2.zero, Vector2.zero);
            rule.pivot = new Vector2(0f, 0.5f); rule.sizeDelta = new Vector2(600, 82); rule.anchoredPosition = new Vector2(128, -82);
            CelestialUiParts.Image(rule.gameObject, GoldRule);
            TMP_Text title = Label("Title", head, Cinzel, 17, GoldHi, TextAlignmentOptions.BottomLeft, topLeft, new Vector2(1, 1), new Vector2(142, -70), new Vector2(-20, -22), 22f);
            title.fontStyle = FontStyles.UpperCase;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            TMP_Text goal = Label("Goal", head, CormorantItalic, 26, Pale, TextAlignmentOptions.TopLeft, topLeft, new Vector2(1, 1), new Vector2(142, -150), new Vector2(-20, -94));
            RiseIn(head.gameObject, 0.1f, new Vector2(0f, 14f), 0.6f);

            // Turns, top right.
            RectTransform turnsBox = Box("Turns", screen, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-420, -92), new Vector2(-34, -30));
            IconMedallion("Icon", turnsBox, new Vector2(1, 0.5f), new Vector2(-28, 0), 56f, "Speak"); // the kit's speech icon (step 9)
            TMP_Text turns = Label("TurnsText", turnsBox, Cinzel, 16, GoldHi, TextAlignmentOptions.MidlineRight, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-60, 0), 18f);
            turns.fontStyle = FontStyles.UpperCase;
            turns.textWrappingMode = TextWrappingModes.NoWrap;
            RiseIn(turnsBox.gameObject, 0.2f, new Vector2(0f, 14f), 0.6f);

            // Portrait on the right before the kit's slowly turning orbits; its lower edge tucks behind the text box.
            RectTransform portraitArea = Box("PortraitArea", screen, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-640, 170), new Vector2(-70, 930));
            portraitArea.localScale = new Vector3(0.72f, 0.72f, 1f); // Merve 10.12: about 28% smaller, still pinned bottom-right with the shoulders behind the text box
            portraitArea.anchoredPosition = new Vector2(-270f, 424f);
            Image orbits = CelestialUiParts.Image(At("Orbits", portraitArea, new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(860, 860)).gameObject, HeroOrbits);
            orbits.color = new Color(1f, 1f, 1f, 0.42f);
            orbits.preserveAspect = true;
            SetSpin(orbits.gameObject, 240f);
            Glow(At("Glow", portraitArea, new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(760, 760)).gameObject, 0.22f);
            Image portrait = Box("Portrait", portraitArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            portrait.material = portraitMaterial;
            RiseIn(portraitArea.gameObject, 0.15f, new Vector2(40f, 0f), 0.75f);

            // The text box with its name plate: only the latest line.
            RectTransform box = Box("DialogueBox", screen, Vector2.zero, new Vector2(1, 0), new Vector2(40, 150), new Vector2(-40, 330));
            Frame(box.gameObject, 0.94f);
            RectTransform plate = Box("NamePlate", box, new Vector2(0, 1), new Vector2(0, 1), new Vector2(54, -26), new Vector2(374, 32));
            Frame(plate.gameObject, 1f);
            CelestialUiParts.Image(At("GemL", plate, new Vector2(0, 0.5f), new Vector2(2, 0), new Vector2(40, 40)).gameObject, GemSelected);
            CelestialUiParts.Image(At("GemR", plate, new Vector2(1, 0.5f), new Vector2(-2, 0), new Vector2(40, 40)).gameObject, GemSelected);
            TMP_Text nameText = Label("Name", plate, Cinzel, 21, GoldHi, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(30, 0), new Vector2(-30, 0), 16f);
            nameText.fontStyle = FontStyles.UpperCase;
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            TMP_Text line = Label("Line", box, Cormorant, 29, Pale, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.one, new Vector2(66, 34), new Vector2(-66, -48));
            line.richText = true;
            line.lineSpacing = 4f;
            TMP_Text thinking = Label("Thinking", box, CormorantItalic, 19, GoldHi, TextAlignmentOptions.BottomRight, Vector2.zero, new Vector2(1, 0), new Vector2(66, 20), new Vector2(-66, 48));
            RiseIn(box.gameObject, 0.05f, new Vector2(0f, -26f), 0.6f);
            TMP_Text hint = Label("Hint", screen, CormorantItalic, 20, new Color(Pale.r, Pale.g, Pale.b, 0.9f), TextAlignmentOptions.BottomLeft,
                Vector2.zero, new Vector2(1, 0), new Vector2(430, 338), new Vector2(-660, 372));

            // Reply choices: three gem buttons under the box; each rises in a little after the one before it.
            var buttons = new Button[3];
            var labels = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                buttons[i] = GemButton("Reply" + (i + 1), screen, "", Cormorant, 21, true, true, false, out labels[i], 52f);
                var r = (RectTransform)buttons[i].transform;
                r.anchorMin = new Vector2(i / 3f, 0); r.anchorMax = new Vector2((i + 1) / 3f, 0);
                r.offsetMin = new Vector2(i == 0 ? 40 : 10, 84); r.offsetMax = new Vector2(i == 2 ? -40 : -10, 140);
                labels[i].enableAutoSizing = true; labels[i].fontSizeMin = 15; labels[i].fontSizeMax = 21;
                RiseIn(buttons[i].gameObject, 0.08f * i, new Vector2(0f, -14f), 0.45f);
            }

            // Bottom row: the typing box, the counter, Send, History, Leave.
            RectTransform inputRect = Box("Input", screen, Vector2.zero, new Vector2(1, 0), new Vector2(40, 18), new Vector2(-870, 74));
            Image inputFrame = Frame(inputRect.gameObject, 0.9f);
            inputFrame.raycastTarget = true;
            TMP_InputField input = inputRect.gameObject.AddComponent<TMP_InputField>();
            RectTransform area = Box("Text Area", inputRect, Vector2.zero, Vector2.one, new Vector2(34, 8), new Vector2(-30, -8));
            area.gameObject.AddComponent<RectMask2D>();
            TMP_Text placeholder = Label("Placeholder", area, CormorantItalic, 20, new Color(Pale.r, Pale.g, Pale.b, 0.5f), TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            placeholder.text = "Say something, or type 1, 2 or 3...";
            placeholder.textWrappingMode = TextWrappingModes.NoWrap;
            TMP_Text typed = Label("Text", area, Cormorant, 20, Pale, TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            typed.textWrappingMode = TextWrappingModes.NoWrap;
            input.textViewport = area;
            input.textComponent = typed;
            input.placeholder = placeholder;
            input.characterLimit = 200;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.caretColor = GoldHi;
            input.customCaretColor = true;
            input.selectionColor = new Color(StarGold.r, StarGold.g, StarGold.b, 0.3f);
            input.fontAsset = typed.font;
            TMP_Text counter = Label("Counter", screen, Cinzel, 13, GoldHi, TextAlignmentOptions.Center, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-866, 18), new Vector2(-770, 74), 8f);
            counter.text = "0 / 200";
            Button send = RowButton("Send", screen, "Send", false, -760, -590);
            Button history = RowButton("History", screen, "History", false, -580, -330);
            Button leave = RowButton("Leave", screen, "Leave", true, -320, -40);
            TMP_Text leaveLabel = leave.GetComponentInChildren<TMP_Text>();

            // History: the whole conversation on the Relic parchment.
            RectTransform historyPanel = Box("HistoryPanel", screen, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image historyDim = historyPanel.gameObject.AddComponent<Image>();
            historyDim.color = new Color(0.03f, 0.02f, 0.04f, 0.72f);
            RectTransform sheet = Box("Parchment", historyPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-560, -400), new Vector2(560, 330));
            CelestialUiParts.Image(sheet.gameObject, Parchment);
            TMP_Text historyTitle = Label("Title", sheet, Deco, 30, InkTitle, TextAlignmentOptions.Center, new Vector2(0, 1), new Vector2(1, 1), new Vector2(80, -170), new Vector2(-80, -112), 10f);
            historyTitle.text = "History"; // Merve 05.12: on the paper, not on its torn edge over the dark
            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollGo.transform.SetParent(sheet, false);
            var scrollRect = (RectTransform)scrollGo.transform;
            scrollRect.anchorMin = Vector2.zero; scrollRect.anchorMax = Vector2.one;
            scrollRect.offsetMin = new Vector2(110, 120); scrollRect.offsetMax = new Vector2(-110, -180);
            scrollGo.GetComponent<Image>().color = new Color(0, 0, 0, 0.01f);
            scrollGo.AddComponent<RectMask2D>();
            RectTransform content = Box("Content", scrollGo.transform, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            content.pivot = new Vector2(0.5f, 1f);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = true; layout.childControlWidth = true; layout.childForceExpandHeight = false;
            TMP_Text log = Label("Log", content, Cormorant, 24, Ink, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            log.richText = true;
            ScrollRect scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            Button close = GemButton("Close", sheet, "Close", Cinzel, 18, true, false, false, out TMP_Text closeLabel, 46f);
            closeLabel.characterSpacing = 14f;
            closeLabel.fontStyle = FontStyles.UpperCase;
            var closeRect = (RectTransform)close.transform;
            closeRect.anchorMin = closeRect.anchorMax = new Vector2(0.5f, 0f);
            closeRect.sizeDelta = new Vector2(210, 54);
            closeRect.anchoredPosition = new Vector2(0, 66);
            RiseIn(sheet.gameObject, 0f, new Vector2(0f, -24f), 0.5f, 0.96f);
            historyPanel.gameObject.SetActive(false);

            Set(view, "_root", screen.gameObject);
            Set(view, "_titleText", title);
            Set(view, "_goalText", goal);
            Set(view, "_turnsText", turns);
            Set(view, "_nameText", nameText);
            Set(view, "_scroll", scroll);
            Set(view, "_dialogueText", log);
            Set(view, "_thinkingText", thinking);
            Set(view, "_lineText", line);
            Set(view, "_hintText", hint);
            Set(view, "_historyPanel", historyPanel.gameObject);
            Set(view, "_historyButton", history);
            Set(view, "_historyCloseButton", close);
            Set(view, "_portrait", portrait);
            Set(view, "_emotionText", null);
            SetArray(view, "_replyButtons", buttons);
            SetArray(view, "_replyLabels", labels);
            Set(view, "_input", input);
            Set(view, "_inputCounter", counter);
            Set(view, "_sendButton", send);
            Set(view, "_leaveButton", leave);
            Set(view, "_leaveLabel", leaveLabel);
            Sprite[] sprites = AssetDatabase.FindAssets("T_Portrait_ t:Sprite", new[] { PortraitFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(g))).Where(s => s != null).OrderBy(s => s.name).ToArray();
            SetArray(view, "_portraits", sprites);
            screen.gameObject.SetActive(false);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // A framed gem button held to the bottom right (x from the right edge).
        private static Button RowButton(string name, Transform parent, string text, bool danger, float left, float right)
        {
            Button button = GemButton(name, parent, text, Cinzel, 18, true, false, danger, out TMP_Text label, 48f);
            label.fontStyle = FontStyles.UpperCase;
            label.characterSpacing = 14f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var r = (RectTransform)button.transform;
            r.anchorMin = r.anchorMax = new Vector2(1, 0);
            r.offsetMin = new Vector2(left, 18); r.offsetMax = new Vector2(right, 74);
            return button;
        }

        private static void SetSpin(GameObject go, float secondsPerTurn)
        {
            CelestialSpin spin = go.AddComponent<CelestialSpin>();
            var so = new SerializedObject(spin);
            so.FindProperty("_secondsPerTurn").floatValue = secondsPerTurn;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
