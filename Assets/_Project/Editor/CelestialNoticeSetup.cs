// AI-assisted: Claude Code, 04.12.2026, puts the Celestial kit's notice into UI_Toast: plate, rule, crescent, tag, badges and live line at the kit's positions, with its particles (Phase 15 Celestial step 4; a kit icon on the blank badge: step 9). Reviewed by: pending.
using Ashes.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; UI &gt; Build Celestial Notice. Art in Assets/_Project/UI/Celestial/Notice: the kit's notice layers
    /// (11_Motion/08_CelestialNotice/layers L1, L2, L3, L5) and its blank tag and badges (10_Components/06_CelestialNotices).
    /// The notice sits top right in the kit's 1920×1080 stage pixels; the components are drawn at 1.5× their 1x size,
    /// which is the scale the kit's notice uses. UI_Toast keeps its ToastView (every caller is unchanged); its old plain
    /// panel is switched off. Safe to run again.
    /// </summary>
    public static class CelestialNoticeSetup
    {
        public const string ArtFolder = CelestialPauseSetup.CelestialFolder + "/Notice";
        private const string ToastPath = "Assets/_Project/UI/UI_Toast.prefab";

        private static readonly Color GoldHi = new Color32(0xFB, 0xE6, 0xA8, 0xFF);
        private static readonly Color Pale = new Color32(0xF6, 0xED, 0xD2, 0xFF);

        [MenuItem("Ashes/UI/Build Celestial Notice")]
        public static void Run()
        {
            ConfigureSprites();
            UiKitSetup.MakeFonts();
            BuildIntoToast();
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes UI] Celestial notice built into UI_Toast.");
        }

        private static void ConfigureSprites()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                // The blank tag stretches to its text: 9-slice borders keep the diamonds at the ends (2x pixels).
                Vector4 border = path.Contains("NoticeTagBlank") ? new Vector4(130, 100, 130, 100) : Vector4.zero;
                bool changed = ti.textureType != TextureImporterType.Sprite || ti.mipmapEnabled || ti.spriteBorder != border;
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
            // The rose glow for the dissolve lives with the other particle sprites.
            string rose = CelestialChapterRevealSetup.ArtFolder + "/T_Particle_Glow_Rose_64.png";
            var rti = AssetImporter.GetAtPath(rose) as TextureImporter;
            if (rti != null && rti.textureType != TextureImporterType.Sprite)
            {
                rti.textureType = TextureImporterType.Sprite;
                rti.mipmapEnabled = false;
                rti.SaveAndReimport();
            }
        }

        private static Sprite Art(string name, string folder = ArtFolder)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "/" + name + ".png");
            if (s == null) Debug.LogWarning("[Ashes UI] Missing notice sprite " + name);
            return s;
        }

        private static void BuildIntoToast()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(ToastPath);
            Transform old = root.transform.Find("Notice");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            foreach (Transform child in root.transform) child.gameObject.SetActive(false); // the old plain panel

            // The kit's stage, held to the top-right corner of the screen.
            var stageGo = new GameObject("Notice", typeof(RectTransform));
            stageGo.transform.SetParent(root.transform, false);
            var stage = (RectTransform)stageGo.transform;
            stage.anchorMin = stage.anchorMax = new Vector2(1f, 1f);
            stage.pivot = new Vector2(1f, 1f);
            stage.sizeDelta = new Vector2(1920, 1080);
            stage.anchoredPosition = new Vector2(0f, -64f); // Merve 05.12: below the Map / Journal buttons (now side by side)
            Material kit = CelestialChapterRevealSetup.KitImageMaterial();

            // L1 plate (parent of everything that moves with it).
            RectTransform plate = Rect("L1_Plate", stage, 0, 0, 1133, 53, 767, 255, 0.5004f, 0.5134f);
            var plateGroup = plate.gameObject.AddComponent<CanvasGroup>();
            plateGroup.blocksRaycasts = false;
            Img(plate, Art("T_Notice_L1_StNotice"), kit);

            RectTransform rule = Rect("L2_Rule", plate, 1133, 53, 1159, 244, 715, 25, 0.5004f, 0.506f);
            Img(rule, Art("T_Notice_L2_CnRule"), kit);
            RectTransform sun = Rect("L3_Sun", plate, 1133, 53, 1170, 76, 158, 157, 0.3664f, 0.3414f);
            Img(sun, Art("T_Notice_L3_CnSun"), kit);
            var sunGroup = sun.gameObject.AddComponent<CanvasGroup>();

            // L4 tag: the blank tag (9-slice, 1.5×) centred where the kit's tag is, live Cinzel text.
            RectTransform tag = Rect("L4_Tag", plate, 1133, 53, 1516.5f - 200f, 76f - 79.5f, 400, 159, 0.5f, 0.5f);
            Image tagImage = Img(tag, Art("T_Cel_Notice_NoticeTagBlank_2x"), kit);
            tagImage.type = Image.Type.Sliced;
            tagImage.pixelsPerUnitMultiplier = 2f / 1.5f;
            var tagGroup = tag.gameObject.AddComponent<CanvasGroup>();
            TMP_Text tagText = Label("Text", tag, UiKitSetup.HeadingFontPath, 19f, GoldHi);
            tagText.characterSpacing = 22f;
            tagText.alignment = TextAlignmentOptions.Center;
            tagText.text = "NEW CLUE";

            // L5 badge: centred on the kit's badge (1517, 257); the art carries the diamond's 45°.
            RectTransform badge = Rect("L5_Badge", plate, 1133, 53, 1517f - 97.5f, 257f - 97.5f, 195, 195, 0.5f, 0.5f);
            Image badgeImage = Img(badge, Art("T_Cel_Notice_NoticeBadgeBlank_2x"), kit);
            // A kit icon on the blank badge (Phase 15 step 9), in the kit's pale gold.
            CelestialBookJournalSetup.Import(CelestialBookJournalSetup.IconFolder, false);
            RectTransform glyphRect = Rect("L5_Glyph", badge, 0, 0, 97.5f - 28f, 97.5f - 28f, 56, 56, 0.5f, 0.5f); // centred on the badge
            Image badgeGlyph = Img(glyphRect, AssetDatabase.LoadAssetAtPath<Sprite>(CelestialBookJournalSetup.IconFolder + "/T_Icon_Ember.png"), kit);
            badgeGlyph.color = new Color32(0xFB, 0xE6, 0xA8, 0xFF);
            badgeGlyph.enabled = false;

            // L6 line: live Cormorant Garamond, pale, up to three lines.
            RectTransform lineRect = Rect("L6_Line", plate, 1133, 53, 1345, 108, 470, 116, 0f, 0.5f); // the kit's text starts at x 1345, clear of the rays
            TMP_Text line = lineRect.gameObject.AddComponent<TextMeshProUGUI>();
            var cormorant = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(CelestialChapterRevealSetup.CormorantPath);
            if (cormorant != null) line.font = cormorant;
            line.fontSize = 29f;
            line.enableAutoSizing = true;
            line.fontSizeMin = 20f;
            line.fontSizeMax = 29f;
            line.color = Pale;
            line.alignment = TextAlignmentOptions.MidlineLeft;
            line.textWrappingMode = TextWrappingModes.Normal;
            line.lineSpacing = 2f;
            line.raycastTarget = false;
            line.text = "Nura keeps <color=#FBE6A8><b>a second key</b></color> to the dancers' court.";

            var particlesGo = new GameObject("Particles", typeof(RectTransform));
            particlesGo.transform.SetParent(stage, false);
            var pRect = (RectTransform)particlesGo.transform;
            pRect.anchorMin = pRect.anchorMax = new Vector2(0.5f, 0.5f);
            pRect.sizeDelta = new Vector2(1920, 1080);
            CelestialParticles particles = particlesGo.AddComponent<CelestialParticles>();
            var pSo = new SerializedObject(particles);
            string pFolder = CelestialChapterRevealSetup.ArtFolder;
            pSo.FindProperty("_gold").objectReferenceValue = Art("T_Particle_Glow_Gold_64", pFolder);
            pSo.FindProperty("_star").objectReferenceValue = Art("T_Particle_Glow_Star_64", pFolder);
            pSo.FindProperty("_ember").objectReferenceValue = Art("T_Particle_Glow_Ember_64", pFolder);
            pSo.FindProperty("_rose").objectReferenceValue = Art("T_Particle_Glow_Rose_64", pFolder);
            pSo.FindProperty("_additive").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/UI/M_UI_Additive.mat");
            pSo.ApplyModifiedPropertiesWithoutUndo();

            CelestialNoticeView view = stageGo.AddComponent<CelestialNoticeView>();
            var so = new SerializedObject(view);
            so.FindProperty("_plate").objectReferenceValue = plate;
            so.FindProperty("_plateGroup").objectReferenceValue = plateGroup;
            so.FindProperty("_rule").objectReferenceValue = rule;
            so.FindProperty("_sun").objectReferenceValue = sun;
            so.FindProperty("_sunGroup").objectReferenceValue = sunGroup;
            so.FindProperty("_tag").objectReferenceValue = tag;
            so.FindProperty("_tagGroup").objectReferenceValue = tagGroup;
            so.FindProperty("_tagText").objectReferenceValue = tagText;
            so.FindProperty("_badge").objectReferenceValue = badge;
            so.FindProperty("_badgeImage").objectReferenceValue = badgeImage;
            so.FindProperty("_line").objectReferenceValue = line;
            so.FindProperty("_particles").objectReferenceValue = particles;
            so.FindProperty("_badgeJournal").objectReferenceValue = Art("T_Cel_Notice_Notice1Badge_2x");
            so.FindProperty("_badgeSun").objectReferenceValue = Art("T_Cel_Notice_Notice2Badge_2x");
            so.FindProperty("_badgeMoon").objectReferenceValue = Art("T_Cel_Notice_Notice3Badge_2x");
            so.FindProperty("_badgeEar").objectReferenceValue = Art("T_Notice_L5_CnBadge");
            so.FindProperty("_badgeBlank").objectReferenceValue = Art("T_Cel_Notice_NoticeBadgeBlank_2x");
            so.FindProperty("_badgeGlyph").objectReferenceValue = badgeGlyph;
            so.FindProperty("_glyphEye").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(CelestialBookJournalSetup.IconFolder + "/T_Icon_Eye.png");
            so.FindProperty("_glyphEmber").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(CelestialBookJournalSetup.IconFolder + "/T_Icon_Ember.png");
            so.ApplyModifiedPropertiesWithoutUndo();

            ToastView toast = root.GetComponent<ToastView>();
            var tSo = new SerializedObject(toast);
            tSo.FindProperty("_notice").objectReferenceValue = view;
            tSo.ApplyModifiedPropertiesWithoutUndo();
            stageGo.SetActive(false);

            PrefabUtility.SaveAsPrefabAsset(root, ToastPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        /// <summary>
        /// A rect at the kit's (x, y) top-left (stage pixels), inside a parent whose own kit top-left is (px0, py0);
        /// pivot y is measured from the top like CSS.
        /// </summary>
        private static RectTransform Rect(string name, Transform parent, float px0, float py0, float x, float y, float w, float h, float pivotX, float pivotY)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(pivotX, 1f - pivotY);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x - px0 + pivotX * w, -(y - py0 + pivotY * h));
            return rect;
        }

        private static Image Img(RectTransform rect, Sprite sprite, Material material)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.material = material;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Label(string name, RectTransform parent, string fontPath, float size, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = go.AddComponent<TextMeshProUGUI>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if (font != null) text.font = font;
            text.fontSize = size;
            text.color = colour;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }
    }
}
