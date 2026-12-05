// AI-assisted: Claude Code, 04.12.2026, turns UI_RumorJournal into the Celestial kit's Relic Viewer: header, gold rule, the chapter question, the torn parchment letter with its signer, arrows, diamonds and the footer (Phase 15 Celestial step 6b). Reviewed by: pending.
using Ashes.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; UI &gt; Build Celestial Rumor Journal. Art in Assets/_Project/UI/Celestial/Relic (the kit's
    /// 10_Components/10_RelicViewer: torn parchment without text, arrows) plus the notice's gold rule and the stage. The
    /// page is laid out like the kit's "Relics · Letters" panel on the 1920×1080 canvas. RumorJournalView keeps its Tab
    /// toggle; the old panel is replaced. Run it after Ashes &gt; UI &gt; Apply UI Kit (which skins the old panel).
    /// </summary>
    public static class CelestialRelicJournalSetup
    {
        public const string ArtFolder = CelestialPauseSetup.CelestialFolder + "/Relic";
        private const string JournalPath = "Assets/_Project/UI/UI_RumorJournal.prefab";

        private static readonly Color GoldHi = new Color32(0xFB, 0xE6, 0xA8, 0xFF);
        private static readonly Color Gold = new Color32(0xF2, 0xCF, 0x86, 0x5A);
        private static readonly Color Pale = new Color32(0xF6, 0xED, 0xD2, 0xF0);
        private static readonly Color ParchDim = new Color32(0xBF, 0xAE, 0x8E, 0xFF);
        private static readonly Color Ink = new Color32(0x3B, 0x29, 0x21, 0xFF);

        [MenuItem("Ashes/UI/Build Celestial Rumor Journal")]
        public static void Run()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder }))
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (ti.textureType == TextureImporterType.Sprite && !ti.mipmapEnabled) continue;
                ti.textureType = TextureImporterType.Sprite;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
            UiKitSetup.MakeFonts();
            Build();
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes UI] Celestial Rumor Journal (Relic Viewer) built into UI_RumorJournal.");
        }

        private static Sprite Art(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) Debug.LogWarning("[Ashes UI] Missing journal sprite " + path);
            return s;
        }

        private static void Build()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(JournalPath);
            RumorJournalView view = root.GetComponent<RumorJournalView>();
            var so = new SerializedObject(view);
            var oldPanel = so.FindProperty("_panel").objectReferenceValue as GameObject;
            if (oldPanel != null) Object.DestroyImmediate(oldPanel);
            Transform stale = root.transform.Find("Relics");
            if (stale != null) Object.DestroyImmediate(stale.gameObject);
            Material kit = CelestialChapterRevealSetup.KitImageMaterial();

            var panel = new GameObject("Relics", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            Stretch((RectTransform)panel.transform, 0f);
            Image back = panel.GetComponent<Image>();
            back.sprite = Art(CelestialPauseSetup.CelestialFolder + "/T_Cel_StageVoid.png");
            back.color = new Color(1f, 1f, 1f, 0.97f);
            back.raycastTarget = true;
            // The kit panel's thin gold frame.
            Frame(panel.transform, 28f, Gold);

            var stageGo = new GameObject("Stage", typeof(RectTransform));
            stageGo.transform.SetParent(panel.transform, false);
            var stage = (RectTransform)stageGo.transform;
            stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(1920, 1080);

            TMP_Text title = Text("Title", stage, 150, 150, 1000, 50, UiKitSetup.HeadingFontPath, 30f, GoldHi, TextAlignmentOptions.Left);
            title.characterSpacing = 24f;
            TMP_Text count = Text("Count", stage, 1170, 150, 600, 50, CelestialChapterRevealSetup.CormorantPath, 28f, ParchDim, TextAlignmentOptions.Right);
            Image rule = Picture("Rule", stage, Art(CelestialPauseSetup.CelestialFolder + "/T_Cel_Notice_NoticeGoldRule_2x.png"), 960, 214, 1660, 60, kit);
            rule.color = new Color(1f, 1f, 1f, 0.7f);
            TMP_Text question = Text("Question", stage, 260, 232, 1400, 50, CelestialChapterRevealSetup.CormorantPath, 32f, Pale, TextAlignmentOptions.Center);
            question.fontStyle = FontStyles.Italic;

            // The letter: the kit's torn parchment (1.67× the kit's 1x size), the clue in ink, signed bottom right.
            var letterGo = new GameObject("Letter", typeof(RectTransform), typeof(CanvasGroup));
            letterGo.transform.SetParent(stage, false);
            var letter = (RectTransform)letterGo.transform;
            letter.anchorMin = letter.anchorMax = new Vector2(0.5f, 0.5f);
            letter.sizeDelta = new Vector2(1002, 563);
            letter.anchoredPosition = new Vector2(0f, -35f);
            Image parchment = letterGo.AddComponent<Image>();
            parchment.sprite = Art(ArtFolder + "/T_Cel_Relic_TornParchmentNotext_2x.png");
            parchment.material = kit;
            parchment.raycastTarget = false;
            TMP_Text body = Child("Body", letter, new Vector2(0f, 35f), new Vector2(760f, 270f), CelestialChapterRevealSetup.CormorantPath, 40f, Ink, TextAlignmentOptions.TopLeft);
            body.fontStyle = FontStyles.Italic;
            body.textWrappingMode = TextWrappingModes.Normal;
            body.enableAutoSizing = true;
            body.fontSizeMin = 28f;
            body.fontSizeMax = 40f;
            body.lineSpacing = 6f;
            TMP_Text signer = Child("Signer", letter, new Vector2(160f, -150f), new Vector2(440f, 60f), CelestialChapterRevealSetup.CormorantPath, 44f, Ink, TextAlignmentOptions.Right);
            signer.fontStyle = FontStyles.Italic;

            Button prev = Arrow("Prev", stage, 150, Art(ArtFolder + "/T_Cel_Relic_ArrowPrev_2x.png"), kit);
            Button next = Arrow("Next", stage, 1770, Art(ArtFolder + "/T_Cel_Relic_ArrowNext_2x.png"), kit);

            TMP_Text pips = Text("Pips", stage, 460, 862, 1000, 50, UiKitSetup.BodyFontPath, 40f, ParchDim, TextAlignmentOptions.Center);
            TMP_Text footer = Text("Footer", stage, 460, 925, 1000, 40, CelestialChapterRevealSetup.CormorantPath, 27f, ParchDim, TextAlignmentOptions.Center);
            TMP_Text hint = Text("Hint", stage, 460, 972, 1000, 36, UiKitSetup.HeadingFontPath, 17f, new Color(ParchDim.r, ParchDim.g, ParchDim.b, 0.8f), TextAlignmentOptions.Center);
            hint.characterSpacing = 30f;
            hint.text = "<color=#FBE6A8>A · D</color>  TURN     <color=#FBE6A8>TAB</color>  CLOSE";

            so.FindProperty("_panel").objectReferenceValue = panel;
            so.FindProperty("_titleText").objectReferenceValue = title;
            so.FindProperty("_questionText").objectReferenceValue = question;
            so.FindProperty("_cluesText").objectReferenceValue = null;
            so.FindProperty("_footerText").objectReferenceValue = footer;
            so.FindProperty("_letter").objectReferenceValue = letter;
            so.FindProperty("_letterGroup").objectReferenceValue = letterGo.GetComponent<CanvasGroup>();
            so.FindProperty("_letterText").objectReferenceValue = body;
            so.FindProperty("_signatureText").objectReferenceValue = signer;
            so.FindProperty("_countText").objectReferenceValue = count;
            so.FindProperty("_pipsText").objectReferenceValue = pips;
            so.FindProperty("_prevButton").objectReferenceValue = prev;
            so.FindProperty("_nextButton").objectReferenceValue = next;
            so.ApplyModifiedPropertiesWithoutUndo();
            panel.SetActive(false);

            PrefabUtility.SaveAsPrefabAsset(root, JournalPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private static void Frame(Transform parent, float inset, Color colour)
        {
            (string name, Vector2 min, Vector2 max, Vector2 size)[] sides =
            {
                ("Top", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1)), ("Bottom", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1)),
                ("Left", new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 0)), ("Right", new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0)),
            };
            foreach (var s in sides)
            {
                var go = new GameObject("Frame" + s.name, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = s.min;
                rect.anchorMax = s.max;
                bool horizontal = s.size.y > 0f;
                rect.sizeDelta = horizontal ? new Vector2(-2f * inset, 1.5f) : new Vector2(1.5f, -2f * inset);
                rect.anchoredPosition = horizontal ? new Vector2(0f, s.min.y > 0.5f ? -inset : inset) : new Vector2(s.min.x > 0.5f ? -inset : inset, 0f);
                var image = go.GetComponent<Image>();
                image.color = colour;
                image.raycastTarget = false;
            }
        }

        // Kit stage pixels: (x, y) top-left, size; y down.
        private static RectTransform Place(string name, Transform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x + w * 0.5f, -(y + h * 0.5f));
            return rect;
        }

        private static Image Picture(string name, Transform parent, Sprite sprite, float cx, float cy, float w, float h, Material material)
        {
            RectTransform rect = Place(name, parent, cx - w * 0.5f, cy - h * 0.5f, w, h);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.material = material;
            image.raycastTarget = false;
            return image;
        }

        private static Button Arrow(string name, Transform parent, float cx, Sprite sprite, Material material)
        {
            Image image = Picture(name, parent, sprite, cx, 540f + 35f, 124f, 124f, material);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.colors = new ColorBlock
            {
                normalColor = new Color(1f, 1f, 1f, 0.85f),
                highlightedColor = Color.white,
                pressedColor = GoldHi,
                selectedColor = Color.white,
                disabledColor = new Color(1f, 1f, 1f, 0.2f),
                colorMultiplier = 1f,
                fadeDuration = 0.12f,
            };
            return button;
        }

        private static TMP_Text Text(string name, Transform parent, float x, float y, float w, float h, string fontPath, float size, Color colour, TextAlignmentOptions align)
        {
            RectTransform rect = Place(name, parent, x, y, w, h);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if (font != null) text.font = font;
            text.fontSize = size;
            text.color = colour;
            text.alignment = align;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        private static TMP_Text Child(string name, RectTransform parent, Vector2 centre, Vector2 size, string fontPath, float fontSize, Color colour, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = centre;
            var text = go.AddComponent<TextMeshProUGUI>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if (font != null) text.font = font;
            text.fontSize = fontSize;
            text.color = colour;
            text.alignment = align;
            text.raycastTarget = false;
            return text;
        }
    }
}
