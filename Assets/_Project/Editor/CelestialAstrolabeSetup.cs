// AI-assisted: Claude Code, 04.12.2026, builds the Long Count astrolabe for UI_PauseMenu from the Celestial kit's astrolabe layers (cropped, placed by their 2x canvas rects) (Phase 15 Celestial step 6a). Reviewed by: pending.
using Ashes.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Part of Ashes &gt; UI &gt; Build Celestial Pause Menu. The kit's astrolabe layers (10_Components/01_Astrolabe, 1280 px 2x
    /// canvases) were cropped to their content into Assets/_Project/UI/Celestial/Astrolabe (T_Astro_*); the rects below are
    /// where each crop sat on the 2x canvas (x, y, w, h, y down), so stacking them rebuilds the kit's astrolabe exactly.
    /// </summary>
    public static class CelestialAstrolabeSetup
    {
        public const string ArtFolder = CelestialPauseSetup.CelestialFolder + "/Astrolabe";
        public const float DisplayCanvas = 720f;            // the 2x canvas (1280 px) shown at 720 px
        public const float Scale = DisplayCanvas / 1280f;

        private static readonly Vector4 Ring = new Vector4(51, 50, 1178, 1180);
        private static readonly Vector4 CellPast = new Vector4(614, 73, 157, 132);
        private static readonly Vector4 CellTonight = new Vector4(598, 58, 189, 162);
        private static readonly Vector4 Glyphs = new Vector4(168, 168, 944, 944);
        private static readonly Vector4 Words = new Vector4(371, 371, 537, 538);
        private static readonly Vector4 Needle = new Vector4(572, 150, 136, 656);
        private static readonly Vector4[] MoonDim =
        {
            new Vector4(539, 207, 202, 201), new Vector4(774, 304, 202, 202), new Vector4(872, 539, 201, 202), new Vector4(774, 774, 202, 202),
            new Vector4(539, 872, 202, 201), new Vector4(304, 774, 202, 202), new Vector4(207, 539, 201, 202), new Vector4(304, 304, 202, 202),
        };
        private static readonly Vector4[] MoonLit =
        {
            new Vector4(532, 200, 216, 216), new Vector4(767, 297, 216, 216), new Vector4(864, 532, 216, 216), new Vector4(767, 767, 216, 216),
            new Vector4(532, 864, 216, 216), new Vector4(297, 767, 216, 216), new Vector4(200, 532, 216, 216), new Vector4(297, 297, 216, 216),
        };

        private static readonly Color GoldHi = new Color32(0xFB, 0xE6, 0xA8, 0xFF);
        private static readonly Color ParchDim = new Color32(0xBF, 0xAE, 0x8E, 0xFF);

        public static void ConfigureSprites()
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
        }

        private static Sprite Art(string name)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/T_Astro_" + name + ".png");
            if (s == null) Debug.LogWarning("[Ashes UI] Missing astrolabe sprite " + name);
            return s;
        }

        /// <summary>Builds the astrolabe and its captions left of the crescent; returns the view and its fade group.</summary>
        public static AstrolabeView Build(Transform parent, out CanvasGroup group)
        {
            ConfigureSprites();
            Material kit = CelestialChapterRevealSetup.KitImageMaterial();
            var go = new GameObject("LongCount", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var root = (RectTransform)go.transform;
            root.anchorMin = root.anchorMax = new Vector2(0f, 0.5f);
            root.sizeDelta = new Vector2(DisplayCanvas, DisplayCanvas);
            root.anchoredPosition = new Vector2(560f, 70f);
            group = go.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.alpha = 0f;

            Piece("L1_Ring", root, Art("L1OuterRingStatic"), Ring, kit);
            var cellsGo = new GameObject("L2_Cells", typeof(RectTransform));
            cellsGo.transform.SetParent(root, false);
            var cells = (RectTransform)cellsGo.transform;
            cells.anchorMin = cells.anchorMax = new Vector2(0.5f, 0.5f);
            cells.sizeDelta = Vector2.zero;
            RectTransform glyphs = Piece("L3_Glyphs", root, Art("L3GlyphRingSpin220s"), Glyphs, kit);
            var lit = new Image[8];
            for (int i = 0; i < 8; i++) Piece("L4_Moon" + i + "Dim", root, Art("L4MoonPhase" + i + "Dim"), MoonDim[i], kit);
            for (int i = 0; i < 8; i++)
            {
                lit[i] = Piece("L4_Moon" + i + "Lit", root, Art("L4MoonPhase" + i + "Lit"), MoonLit[i], kit).GetComponent<Image>();
                lit[i].gameObject.SetActive(false);
            }
            RectTransform words = Piece("L5_Words", root, Art("L5WordRingRev140s"), Words, kit);
            RectTransform needle = Piece("L6_Needle", root, Art("L6NeedlePivotCentre"), Needle, kit);
            // The needle turns on the astrolabe's centre (640, 640 on the 2x canvas).
            Vector2 centrePivot = new Vector2((640f - Needle.x) / Needle.z, 1f - (640f - Needle.y) / Needle.w);
            Vector2 offset = new Vector2((centrePivot.x - needle.pivot.x) * needle.sizeDelta.x, (centrePivot.y - needle.pivot.y) * needle.sizeDelta.y);
            needle.pivot = centrePivot;
            needle.anchoredPosition += offset;

            TMP_Text label = Caption("Label", root, -330f, UiKitSetup.HeadingFontPath, 17f, ParchDim, 40f);
            label.text = "THE LONG COUNT";
            TMP_Text count = Caption("Count", root, -372f, UiKitSetup.HeadingFontPath, 34f, GoldHi, 24f);
            count.text = "NIGHT IX OF XXX";
            TMP_Text line = Caption("Line", root, -430f, CelestialChapterRevealSetup.CormorantPath, 27f, ParchDim, 0f);
            line.fontStyle = FontStyles.Italic;
            line.rectTransform.sizeDelta = new Vector2(760f, 80f);
            line.textWrappingMode = TextWrappingModes.Normal;

            AstrolabeView view = go.AddComponent<AstrolabeView>();
            var so = new SerializedObject(view);
            so.FindProperty("_cells").objectReferenceValue = cells;
            so.FindProperty("_cellPast").objectReferenceValue = Art("L2NightCellPast");
            so.FindProperty("_cellTonight").objectReferenceValue = Art("L2NightCellTonight");
            so.FindProperty("_cellRect").vector4Value = CellPast;
            so.FindProperty("_tonightRect").vector4Value = CellTonight;
            so.FindProperty("_canvasScale").floatValue = Scale;
            SerializedProperty moons = so.FindProperty("_moonsLit");
            moons.arraySize = 8;
            for (int i = 0; i < 8; i++) moons.GetArrayElementAtIndex(i).objectReferenceValue = lit[i];
            so.FindProperty("_glyphRing").objectReferenceValue = glyphs;
            so.FindProperty("_wordRing").objectReferenceValue = words;
            so.FindProperty("_needle").objectReferenceValue = needle;
            so.FindProperty("_count").objectReferenceValue = count;
            so.FindProperty("_line").objectReferenceValue = line;
            so.FindProperty("_material").objectReferenceValue = kit;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // A crop at its place on the 2x canvas, scaled to the display size, around the astrolabe's centre.
        private static RectTransform Piece(string name, RectTransform parent, Sprite sprite, Vector4 r, Material material)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(r.z, r.w) * Scale;
            rect.anchoredPosition = new Vector2(r.x + r.z * 0.5f - 640f, -(r.y + r.w * 0.5f - 640f)) * Scale;
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.material = material;
            image.raycastTarget = false;
            return rect;
        }

        private static TMP_Text Caption(string name, RectTransform parent, float y, string fontPath, float size, Color colour, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(760f, 50f);
            rect.anchoredPosition = new Vector2(0f, y);
            var text = go.AddComponent<TextMeshProUGUI>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if (font != null) text.font = font;
            text.fontSize = size;
            text.color = colour;
            text.characterSpacing = spacing;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }
    }
}
