// AI-assisted: Claude Code, 04.12.2026, builds the kit's journal book ("What I have learned") into UI_RumorJournal: the wine-leather book and parchment pages rendered from the kit page, live titles, tabs, wax-sealed clue rows with glyphs, id lines and NEW tags, the chapter page with moons, verse and divider (Phase 15 Celestial step 9). Reviewed by: pending.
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
    /// Ashes &gt; UI &gt; Build Journal Book. The book's art was rendered from the kit page's own CSS and SVG symbols
    /// (UI/Celestial/Book, UI/Celestial/Icons); the text stays live. Replaces the letters page of UI_RumorJournal
    /// (Ashes &gt; UI &gt; Build Celestial Rumor Journal brings the letters back). Safe to run again.
    /// </summary>
    public static class CelestialBookJournalSetup
    {
        public const string BookFolder = CelestialPauseSetup.CelestialFolder + "/Book";
        public const string IconFolder = CelestialPauseSetup.CelestialFolder + "/Icons";
        public const string MonoFontPath = UiKitSetup.FontFolder + "/F_IBMPlexMono SDF.asset";
        private const string JournalPath = "Assets/_Project/UI/UI_RumorJournal.prefab";

        // The kit's book colours.
        private static readonly Color Ink = new Color32(0x2B, 0x15, 0x08, 0xFF);
        private static readonly Color TitleInk = new Color32(0x4A, 0x1A, 0x0A, 0xFF);
        private static readonly Color Umber = new Color32(0x8A, 0x5A, 0x1C, 0xFF);
        private static readonly Color MetaInk = new Color32(0x6B, 0x4A, 0x1E, 0xFF);
        private static readonly Color DeepInk = new Color32(0x3A, 0x12, 0x0A, 0xFF);
        private static readonly Color Wine = new Color32(0x8A, 0x1A, 0x22, 0xFF);
        private static readonly Color Rule = new Color32(0x4A, 0x1A, 0x0A, 0x38);

        [MenuItem("Ashes/UI/Build Journal Book")]
        public static void Run()
        {
            Import(BookFolder, true);
            Import(IconFolder, false);
            UiKitSetup.MakeFonts();
            MakeMonoFont();
            Build();
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes UI] Journal book built into UI_RumorJournal.");
        }

        // Sprites, no mipmaps; the tab pills get 9-slice ends.
        public static void Import(string folder, bool pills)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                Vector4 border = pills && path.Contains("Pill") ? new Vector4(30, 0, 30, 0) : Vector4.zero;
                // These folders are new in step 9: one sprite per texture (the project default is a sheet), so the pills' 9-slice
                // borders apply. Nothing older points at them, and the builders link them again right after.
                if (ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Single && !ti.mipmapEnabled && ti.spriteBorder == border) continue;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.spriteBorder = border;
                ti.maxTextureSize = 4096;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
        }

        private static void MakeMonoFont()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MonoFontPath) != null) return;
            var font = AssetDatabase.LoadAssetAtPath<Font>(UiKitSetup.FontFolder + "/IBMPlexMono-Regular.ttf");
            if (font == null) { Debug.LogWarning("[Ashes UI] No IBMPlexMono-Regular.ttf; the id lines use Cormorant."); return; }
            TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = "F_IBMPlexMono SDF";
            AssetDatabase.CreateAsset(fa, MonoFontPath);
            if (fa.atlasTextures != null) foreach (Texture2D tex in fa.atlasTextures) { if (tex != null) { tex.name = fa.name + " Atlas"; AssetDatabase.AddObjectToAsset(tex, fa); } }
            if (fa.material != null) { fa.material.name = fa.name + " Material"; AssetDatabase.AddObjectToAsset(fa.material, fa); }
            AssetDatabase.SaveAssets();
        }

        private static Sprite Book(string name) => Art(BookFolder + "/" + name + ".png");

        // A point on the book in the kit page's CSS pixels (x from the left, y from the top of the 1440×720 book).
        private static RectTransform OnBook(string name, Transform book, float x, float y, float w, float h, Vector2? pivot = null)
        {
            RectTransform rect = Box(name, book, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, Vector2.zero);
            rect.pivot = pivot ?? new Vector2(0, 1);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, -y);
            return rect;
        }

        private static TMP_Text Text(string name, Transform book, float x, float y, float w, float h, TMP_FontAsset font, float size, Color colour,
            TextAlignmentOptions align, float spacing = 0f, FontStyles style = FontStyles.Normal)
        {
            RectTransform rect = OnBook(name, book, x, y, w, h);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size;
            text.color = colour;
            text.alignment = align;
            text.characterSpacing = spacing;
            text.fontStyle = style;
            text.raycastTarget = false;
            return text;
        }

        private static void Build()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(JournalPath);
            RumorJournalView view = root.GetComponent<RumorJournalView>();
            var oldPanel = new SerializedObject(view).FindProperty("_panel").objectReferenceValue as GameObject;
            if (oldPanel != null) Object.DestroyImmediate(oldPanel);
            foreach (string stale in new[] { "Relics", "Book" })
            {
                Transform t = root.transform.Find(stale);
                if (t != null) Object.DestroyImmediate(t.gameObject);
            }
            TMP_FontAsset mono = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MonoFontPath) ?? Cormorant;

            // The panel: the room dims, the book sits in the middle (1440×720 CSS pixels of the kit, shown at 1.18×).
            var panel = new GameObject("Book", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            var panelRect = (RectTransform)panel.transform;
            panelRect.anchorMin = Vector2.zero; panelRect.anchorMax = Vector2.one; panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;
            Image dim = panel.GetComponent<Image>();
            dim.color = new Color(0.03f, 0.01f, 0.03f, 0.78f);
            dim.raycastTarget = true;
            JournalBookView bookView = panel.AddComponent<JournalBookView>();

            RectTransform book = At("Pages", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 14), new Vector2(1440, 720));
            book.localScale = Vector3.one * 1.18f;
            CanvasGroup bookGroup = book.gameObject.AddComponent<CanvasGroup>();
            Image bookImage = book.gameObject.AddComponent<Image>();
            bookImage.sprite = Book("T_Book_Blank");
            bookImage.material = CelestialChapterRevealSetup.KitImageMaterial();
            bookImage.raycastTarget = false;

            // Left page ------------------------------------------------------------------------------
            TMP_Text title = Text("Title", book, 72, 44, 600, 52, Deco, 34, TitleInk, TextAlignmentOptions.TopLeft);
            title.text = "What I have learned";
            TMP_Text sub = Text("Sub", book, 74, 96, 600, 22, Cinzel, 13, Umber, TextAlignmentOptions.TopLeft, 24f, FontStyles.Bold);

            RectTransform tabs = OnBook("Tabs", book, 72, 132, 620, 32);
            var tabLayout = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 8; tabLayout.childControlWidth = true; tabLayout.childControlHeight = true;
            tabLayout.childForceExpandWidth = false; tabLayout.childForceExpandHeight = false;
            var tabGo = new GameObject("TabTemplate", typeof(RectTransform), typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup));
            tabGo.transform.SetParent(tabs, false);
            Image tabImage = tabGo.GetComponent<Image>();
            tabImage.sprite = Book("T_Book_PillOff");
            tabImage.type = UnityEngine.UI.Image.Type.Sliced;
            tabImage.pixelsPerUnitMultiplier = 2f;
            var tabButton = tabGo.GetComponent<Button>();
            tabButton.transition = Selectable.Transition.None;
            var tabPad = tabGo.GetComponent<HorizontalLayoutGroup>();
            tabPad.padding = new RectOffset(16, 16, 5, 5); tabPad.childControlWidth = true; tabPad.childControlHeight = true;
            tabPad.childForceExpandWidth = false; tabPad.childForceExpandHeight = false; // a pill is as wide as its word, like the kit
            var tabLabel = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            tabLabel.transform.SetParent(tabGo.transform, false);
            tabLabel.font = Cinzel; tabLabel.fontSize = 13; tabLabel.fontStyle = FontStyles.Bold; tabLabel.characterSpacing = 8f;
            tabLabel.color = TitleInk; tabLabel.alignment = TextAlignmentOptions.Center; tabLabel.textWrappingMode = TextWrappingModes.NoWrap;
            tabLabel.raycastTarget = false;
            tabGo.SetActive(false);

            RectTransform rows = OnBook("Rows", book, 72, 182, 620, 470);
            // One clue row (a template the view copies): the rule above it, the wax seal with its glyph, the words, the id line.
            var rowGo = new GameObject("RowTemplate", typeof(RectTransform), typeof(CanvasGroup));
            rowGo.transform.SetParent(rows, false);
            var row = (RectTransform)rowGo.transform;
            row.anchorMin = row.anchorMax = new Vector2(0, 1); row.pivot = new Vector2(0, 1);
            row.sizeDelta = new Vector2(620, 116);
            Image line = Box("Line", row, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -1), Vector2.zero).gameObject.AddComponent<Image>();
            line.color = Rule; line.raycastTarget = false;
            RectTransform seal = At("Seal", row, new Vector2(0, 1), new Vector2(28, -46), new Vector2(58, 58));
            CelestialUiParts.Image(seal.gameObject, BookFolder + "/T_Book_Wax_Violet.png");
            Image glyph = CelestialUiParts.Image(At("Glyph", seal, new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(26, 26)).gameObject, IconFolder + "/T_Icon_Scroll.png");
            glyph.color = new Color(1f, 0.85f, 0.77f, 0.92f);
            TMP_Text rowText = Label("Text", row, Cormorant, 22, Ink, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(76, -78), new Vector2(0, -12));
            rowText.lineSpacing = -4f;
            rowText.overflowMode = TextOverflowModes.Ellipsis;
            TMP_Text meta = Label("Meta", row, mono, 12.5f, MetaInk, TextAlignmentOptions.MidlineLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(76, -104), new Vector2(0, -82));
            meta.textWrappingMode = TextWrappingModes.NoWrap;
            meta.overflowMode = TextOverflowModes.Ellipsis;
            Image newTag = CelestialUiParts.Image(At("New", meta.transform, new Vector2(0, 0.5f), new Vector2(-34, 0), new Vector2(54, 22)).gameObject, BookFolder + "/T_Book_NewTag.png");
            newTag.preserveAspect = true;
            rowGo.SetActive(false);

            TMP_Text empty = Text("Empty", book, 72, 200, 600, 80, CormorantItalic, 22, MetaInk, TextAlignmentOptions.TopLeft);
            TMP_Text more = Text("More", book, 72, 662, 600, 22, mono, 12, MetaInk, TextAlignmentOptions.TopLeft);

            // Right page: the chapter --------------------------------------------------------------
            RectTransform chapterRect = OnBook("Chapter", book, 728, 0, 696, 720);
            CanvasGroup chapterGroup = chapterRect.gameObject.AddComponent<CanvasGroup>();
            chapterGroup.blocksRaycasts = false;
            TMP_Text chLabel = Text("ChapterLabel", chapterRect, 48, 100, 600, 24, Cinzel, 14, Umber, TextAlignmentOptions.Center, 34f, FontStyles.Bold);
            TMP_Text chTitle = Text("ChapterTitle", chapterRect, 28, 128, 640, 60, Deco, 40, DeepInk, TextAlignmentOptions.Center);
            chTitle.textWrappingMode = TextWrappingModes.NoWrap;
            chTitle.enableAutoSizing = true; chTitle.fontSizeMin = 26; chTitle.fontSizeMax = 40;
            TMP_Text nights = Text("Nights", chapterRect, 48, 192, 600, 34, CormorantItalic, 23, Wine, TextAlignmentOptions.Center);
            Image moonGlow = Glow(OnBook("MoonGlow", chapterRect, 0, 0, 86, 86, new Vector2(0.5f, 0.5f)).gameObject);
            var moons = new Image[7];
            for (int i = 0; i < 7; i++)
            {
                RectTransform m = OnBook("Moon" + (i + 1), chapterRect, 348 + (i - 3) * 44f, 262, 34, 34, new Vector2(0.5f, 0.5f));
                moons[i] = CelestialUiParts.Image(m.gameObject, BookFolder + "/T_Book_NewMoon.png");
            }
            TMP_Text verse = Text("Verse", chapterRect, 88, 300, 520, 110, CormorantItalic, 24, Ink, TextAlignmentOptions.Top);
            verse.lineSpacing = 6f;
            RectTransform divider = OnBook("Divider", chapterRect, 348, 430, 560, 28, new Vector2(0.5f, 0.5f));
            CelestialUiParts.Image(divider.gameObject, BookFolder + "/T_Book_Divider.png").preserveAspect = true;
            TMP_Text status = Text("Status", chapterRect, 98, 462, 500, 84, Cormorant, 30, MetaInk, TextAlignmentOptions.Top); // the diamonds large, the words at 70%

            RectTransform ribbon = OnBook("Ribbon", book, 1345, 8, 40, 150);
            CelestialUiParts.Image(ribbon.gameObject, BookFolder + "/T_Book_Ribbon.png");

            // Key hints under the book.
            TMP_Text keys = Label("Keys", panel.transform, mono, 15, new Color(Pale.r, Pale.g, Pale.b, 0.8f), TextAlignmentOptions.Center,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-500, 40), new Vector2(500, 70), 4f);
            keys.text = "A · D  tabs      W · S  scroll      TAB  close";

            Object[] icons = AssetDatabase.FindAssets("T_Icon_ t:Sprite", new[] { IconFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(s => s != null && s.texture.name != "T_Icon_Medallion").Cast<Object>().ToArray();
            Set(bookView, "_book", book);
            Set(bookView, "_bookGroup", bookGroup);
            Set(bookView, "_ribbon", ribbon);
            Set(bookView, "_title", title);
            Set(bookView, "_sub", sub);
            Set(bookView, "_tabs", tabs);
            Set(bookView, "_tabTemplate", tabGo);
            Set(bookView, "_rows", rows);
            Set(bookView, "_rowTemplate", rowGo);
            Set(bookView, "_empty", empty);
            Set(bookView, "_more", more);
            Set(bookView, "_chapterGroup", chapterGroup);
            Set(bookView, "_chapterLabel", chLabel);
            Set(bookView, "_chapterTitle", chTitle);
            Set(bookView, "_nights", nights);
            SetArray(bookView, "_moons", moons);
            Set(bookView, "_moonGlow", moonGlow);
            Set(bookView, "_verse", verse);
            Set(bookView, "_status", status);
            SetArray(bookView, "_seals", new Object[] { Book("T_Book_Wax_Violet"), Book("T_Book_Wax_Ruby"), Book("T_Book_Wax_Amber"), Book("T_Book_Wax_Teal") });
            SetArray(bookView, "_icons", icons);
            Set(bookView, "_moonFull", Book("T_Book_FullMoon"));
            Set(bookView, "_moonHalf", Book("T_Book_HalfMoon"));
            Set(bookView, "_moonNew", Book("T_Book_NewMoon"));
            Set(bookView, "_moonBlood", Book("T_Book_BloodMoon"));
            Set(bookView, "_tabOn", Book("T_Book_PillOn"));
            Set(bookView, "_tabOff", Book("T_Book_PillOff"));

            // The journal now shows the book: the letters' fields are cleared.
            var so = new SerializedObject(view);
            so.FindProperty("_panel").objectReferenceValue = panel;
            foreach (string field in new[] { "_titleText", "_questionText", "_cluesText", "_footerText", "_letter", "_letterGroup", "_letterText",
                         "_signatureText", "_countText", "_pipsText", "_prevButton", "_nextButton" })
                so.FindProperty(field).objectReferenceValue = null;
            so.FindProperty("_book").objectReferenceValue = bookView;
            so.ApplyModifiedPropertiesWithoutUndo();
            panel.SetActive(false);

            PrefabUtility.SaveAsPrefabAsset(root, JournalPath);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
