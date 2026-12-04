// AI-assisted: Claude Code, 04.12.2026, shared parts for the Celestial HUD, prompt, conversation and dance builders: boxes, kit images with the kit material, Cinzel and Cormorant labels, the veil frame, gem buttons (CrescentMenuItem) and the entrance motion (Phase 15 Celestial step 8; kit icons in medallions: step 9). Reviewed by: pending.
using Ashes.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.EditorTools
{
    /// <summary>Building blocks so every restyled screen uses the same fonts, colours, frame and buttons.</summary>
    public static class CelestialUiParts
    {
        public const string Folder = CelestialPauseSetup.CelestialFolder;
        public const string GemNormal = Folder + "/T_Cel_Crescent_GemNormal_2x.png";
        public const string GemSelected = Folder + "/T_Cel_Crescent_GemSelected_2x.png";
        public const string GemSparkle = Folder + "/T_Cel_Crescent_GemSparkle_2x.png";
        public const string GoldRule = Folder + "/T_Cel_Notice_NoticeGoldRule_2x.png";
        public const string Node = Folder + "/ChapterReveal/T_Chapter_NodeBlank.png";
        public const string Badge = Folder + "/Notice/T_Cel_Notice_NoticeBadgeBlank_2x.png";
        public const string GlowGold = Folder + "/NightSurvived/T_Particle_Glow_Gold_256.png";
        public const string GlyphRing = Folder + "/Astrolabe/T_Astro_L3GlyphRingSpin220s.png";
        public const string HeroOrbits = Folder + "/Title/T_Cel_HeroOrbits_2x.png";
        public const string TrackEmpty = Folder + "/T_Cel_Survived_ObjectiveTrackEmpty_2x.png";
        public const string TrackFill = Folder + "/T_Cel_Survived_ObjectiveTrackFill_2x.png";
        public const string Parchment = Folder + "/Relic/T_Cel_Relic_TornParchmentNotext_2x.png";
        public const string ParticleFolder = CelestialChapterRevealSetup.ArtFolder;

        // Celestial colours (kit tokens).
        public static readonly Color StarGold = new Color32(0xF2, 0xCF, 0x86, 0xFF);
        public static readonly Color Starlight = new Color32(0xFF, 0xF1, 0xC9, 0xFF);
        public static readonly Color Pale = CrescentMenuItem.Pale;
        public static readonly Color GoldHi = CrescentMenuItem.GoldHi;
        public static readonly Color Ash = CrescentMenuItem.Ash;
        public static readonly Color RoseDawn = new Color32(0xE5, 0x8A, 0xA3, 0xFF);

        public static TMP_FontAsset Cinzel => Font(UiKitSetup.HeadingFontPath);
        public static TMP_FontAsset Deco => Font(CelestialChapterRevealSetup.DecoFontPath);
        public static TMP_FontAsset Cormorant => Font(CelestialChapterRevealSetup.CormorantPath);
        public static TMP_FontAsset CormorantItalic => Font(CelestialChapterRevealSetup.CormorantItalicPath);

        private static TMP_FontAsset Font(string path)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null) Debug.LogWarning("[Ashes UI] Missing font " + path);
            return font;
        }

        public static Sprite Art(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogWarning("[Ashes UI] Missing sprite " + path);
            return sprite;
        }

        /// <summary>Makes sure the kit textures used here import as single sprites without mipmaps.</summary>
        public static void PrepareImports()
        {
            foreach (string path in new[] { GemNormal, GemSelected, GemSparkle, GoldRule, Node, Badge, GlowGold, GlyphRing, HeroOrbits, TrackEmpty, TrackFill, Parchment })
            {
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) { Debug.LogWarning("[Ashes UI] Missing texture " + path); continue; }
                // Already a sprite: leave its mode alone (switching Single/Multiple gives the sprite a new id and breaks
                // every prefab that points at the old one).
                if (ti.textureType == TextureImporterType.Sprite) continue;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
        }

        public static RectTransform Box(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
            return rect;
        }

        /// <summary>A box of this size centred at a point (anchors at one spot).</summary>
        public static RectTransform At(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            RectTransform rect = Box(name, parent, anchor, anchor, Vector2.zero, Vector2.zero);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        public static Image Image(GameObject go, string spritePath, Image.Type type = UnityEngine.UI.Image.Type.Simple, bool kitMaterial = true)
        {
            Image image = go.GetComponent<Image>() ?? go.AddComponent<Image>();
            image.sprite = spritePath != null ? Art(spritePath) : null;
            image.type = type;
            image.raycastTarget = false;
            if (kitMaterial && spritePath != null) image.material = CelestialChapterRevealSetup.KitImageMaterial();
            return image;
        }

        /// <summary>The Celestial veil frame (9-sliced).</summary>
        public static Image Frame(GameObject go, float alpha = 1f)
        {
            Image image = Image(go, CelestialHudArt.VeilFrame, UnityEngine.UI.Image.Type.Sliced);
            image.color = new Color(1f, 1f, 1f, alpha);
            return image;
        }

        /// <summary>
        /// A kit icon in its gold medallion (the kit page's icon grid: the jewelled ring, a plum centre, the glyph in pale gold).
        /// icon is the glyph's name, e.g. "Scroll" for T_Icon_Scroll.
        /// </summary>
        public static RectTransform IconMedallion(string name, Transform parent, Vector2 anchor, Vector2 position, float size, string icon)
        {
            CelestialBookJournalSetup.Import(CelestialBookJournalSetup.IconFolder, false);
            RectTransform medal = At(name, parent, anchor, position, new Vector2(size, size));
            Image(medal.gameObject, CelestialBookJournalSetup.IconFolder + "/T_Icon_Medallion.png");
            Image glyph = Image(At("Glyph", medal, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.44f, size * 0.44f)).gameObject,
                CelestialBookJournalSetup.IconFolder + "/T_Icon_" + icon + ".png");
            glyph.color = GoldHi;
            return medal;
        }

        /// <summary>A soft glow (additive), hidden until animated.</summary>
        public static Image Glow(GameObject go, float alpha = 0f)
        {
            Image image = Image(go, GlowGold, UnityEngine.UI.Image.Type.Simple, false);
            image.material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/UI/M_UI_Additive.mat");
            image.color = new Color(1f, 1f, 1f, alpha);
            return image;
        }

        public static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, float size, Color colour, TextAlignmentOptions align,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, float spacing = 0f)
        {
            RectTransform rect = Box(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size;
            text.color = colour;
            text.alignment = align;
            text.characterSpacing = spacing;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        /// <summary>Adds the Celestial entrance to a piece.</summary>
        public static CelestialRiseIn RiseIn(GameObject go, float delay, Vector2 offset, float duration = 0.55f, float scaleFrom = 1f, bool ember = false)
        {
            CelestialRiseIn rise = go.GetComponent<CelestialRiseIn>() ?? go.AddComponent<CelestialRiseIn>();
            var so = new SerializedObject(rise);
            so.FindProperty("_delay").floatValue = delay;
            so.FindProperty("_duration").floatValue = duration;
            so.FindProperty("_offset").vector2Value = offset;
            so.FindProperty("_scaleFrom").floatValue = scaleFrom;
            so.FindProperty("_emberEase").boolValue = ember;
            so.ApplyModifiedPropertiesWithoutUndo();
            return rise;
        }

        /// <summary>
        /// A gem button: the veil frame (optional), a label and a crescent gem that lights and sparkles on hover or focus
        /// (CrescentMenuItem, the pause menu's item). gemLeft puts the gem before the label.
        /// </summary>
        public static Button GemButton(string name, Transform parent, string text, TMP_FontAsset font, float fontSize, bool framed, bool gemLeft,
            bool danger, out TMP_Text label, float gemSize = 64f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Image hit = go.GetComponent<Image>();
            if (framed) { Frame(go, 0.92f); hit.raycastTarget = true; }
            else { hit.color = new Color(0, 0, 0, 0); hit.raycastTarget = true; }
            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;

            float gemInset = framed ? 30f : 10f;
            float textInset = gemInset + gemSize * 0.55f + 8f;
            label = Label("Label", go.transform, font, fontSize, Pale, gemLeft ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight,
                Vector2.zero, Vector2.one, gemLeft ? new Vector2(textInset, 4) : new Vector2(framed ? 26 : 4, 4),
                gemLeft ? new Vector2(framed ? -22 : -4, -4) : new Vector2(-textInset, -4));
            label.text = text;

            Vector2 gemAnchor = gemLeft ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
            Vector2 gemAt = new Vector2(gemLeft ? gemInset : -gemInset, 0f);
            Image gem = Image(At("Gem", go.transform, gemAnchor, gemAt, new Vector2(gemSize, gemSize)).gameObject, GemNormal);
            Image sparkle = Image(At("Sparkle", go.transform, gemAnchor, gemAt, new Vector2(gemSize * 1.15f, gemSize * 1.15f)).gameObject, GemSparkle);
            sparkle.rectTransform.localScale = Vector3.zero;

            CrescentMenuItem item = go.AddComponent<CrescentMenuItem>();
            var so = new SerializedObject(item);
            so.FindProperty("_label").objectReferenceValue = label;
            so.FindProperty("_gem").objectReferenceValue = gem;
            so.FindProperty("_sparkle").objectReferenceValue = sparkle;
            so.FindProperty("_gemNormal").objectReferenceValue = Art(GemNormal);
            so.FindProperty("_gemSelected").objectReferenceValue = Art(GemSelected);
            so.FindProperty("_danger").boolValue = danger;
            so.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        public static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning("[Ashes UI] No field " + field + " on " + target.GetType().Name); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning("[Ashes UI] No field " + field + " on " + target.GetType().Name); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
