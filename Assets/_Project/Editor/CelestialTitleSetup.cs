// AI-assisted: Claude Code, 04.12.2026, rebuilds UI_TitleMenu in the Celestial look: the Opening's finished title as the picture, rising embers, and the menu as a row of crescent items (gem and sparkle) where the kit's "Press any key" was (Phase 15 Celestial step 7). Reviewed by: pending.
using Ashes.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; UI &gt; Build Celestial Title. The title picture is frame 230 of the kit's Opening overlay (7.67 s: the title,
    /// "A tale of Ashkar", the astrolabe sky and the divider, just before "Press any key" breathes in), so when the Opening
    /// fades the title underneath matches it exactly. TitleMenu keeps its buttons (New Game, Continue, Settings, Quit).
    /// Run it after Ashes &gt; Setup &gt; Phase 8 (which builds the plain title). Safe to run again.
    /// </summary>
    public static class CelestialTitleSetup
    {
        public const string ArtFolder = CelestialPauseSetup.CelestialFolder + "/Title";

        [MenuItem("Ashes/UI/Build Celestial Title")]
        public static void Run()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder }))
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (ti.textureType == TextureImporterType.Sprite && !ti.mipmapEnabled && ti.spriteImportMode == SpriteImportMode.Single) continue;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
            UiKitSetup.MakeFonts();
            Build();
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes UI] Celestial title built into UI_TitleMenu.");
        }

        private static Sprite Art(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) Debug.LogWarning("[Ashes UI] Missing title sprite " + path);
            return s;
        }

        private static void Build()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(DayNightSetup.TitleMenuPath);
            for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            var scaler = root.GetComponent<CanvasScaler>();
            if (scaler != null) { scaler.matchWidthOrHeight = 1f; scaler.referenceResolution = new Vector2(1920, 1080); }
            Material kit = CelestialChapterRevealSetup.KitImageMaterial();

            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(root.transform, false);
            var bgRect = (RectTransform)bg.transform;
            bgRect.anchorMin = Vector2.zero; bgRect.anchorMax = Vector2.one; bgRect.offsetMin = bgRect.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().sprite = Art(CelestialPauseSetup.CelestialFolder + "/T_Cel_StageVoid.png");

            var stageGo = new GameObject("Stage", typeof(RectTransform));
            stageGo.transform.SetParent(root.transform, false);
            var stage = (RectTransform)stageGo.transform;
            stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(1920, 1080);

            var artGo = new GameObject("TitleArt", typeof(RectTransform), typeof(Image));
            artGo.transform.SetParent(stage, false);
            var artRect = (RectTransform)artGo.transform;
            artRect.anchorMin = Vector2.zero; artRect.anchorMax = Vector2.one; artRect.offsetMin = artRect.offsetMax = Vector2.zero;
            Image art = artGo.GetComponent<Image>();
            art.sprite = Art(ArtFolder + "/T_Cel_Title_Art.png");
            art.material = kit;
            art.raycastTarget = false;

            var particlesGo = new GameObject("Ambience", typeof(RectTransform));
            particlesGo.transform.SetParent(stage, false);
            var pRect = (RectTransform)particlesGo.transform;
            pRect.anchorMin = pRect.anchorMax = new Vector2(0.5f, 0.5f);
            pRect.sizeDelta = new Vector2(1920, 1080);
            CelestialParticles particles = particlesGo.AddComponent<CelestialParticles>();
            var pSo = new SerializedObject(particles);
            string pFolder = CelestialChapterRevealSetup.ArtFolder;
            pSo.FindProperty("_gold").objectReferenceValue = Art(pFolder + "/T_Particle_Glow_Gold_64.png");
            pSo.FindProperty("_star").objectReferenceValue = Art(pFolder + "/T_Particle_Glow_Star_64.png");
            pSo.FindProperty("_ember").objectReferenceValue = Art(pFolder + "/T_Particle_Glow_Ember_64.png");
            pSo.FindProperty("_rose").objectReferenceValue = Art(pFolder + "/T_Particle_Glow_Rose_64.png");
            pSo.FindProperty("_additive").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/UI/M_UI_Additive.mat");
            pSo.FindProperty("_maxParticles").intValue = 160;
            pSo.ApplyModifiedPropertiesWithoutUndo();

            // The menu: a row of crescent items under the divider, where the kit's "Press any key" sat (y ≈ 912).
            var rowGo = new GameObject("Menu", typeof(RectTransform), typeof(CanvasGroup));
            rowGo.transform.SetParent(stage, false);
            var row = (RectTransform)rowGo.transform;
            row.anchorMin = row.anchorMax = new Vector2(0.5f, 0.5f);
            row.sizeDelta = new Vector2(1600f, 100f);
            row.anchoredPosition = new Vector2(0f, -372f);
            string[] labels = { "New Game", "Continue", "Settings", "Quit" };
            var buttons = new Button[4];
            for (int i = 0; i < 4; i++) buttons[i] = Item(row, labels[i], -540f + i * 360f, i == 3);
            for (int i = 0; i < 4; i++)
            {
                var nav = new Navigation { mode = Navigation.Mode.Explicit };
                nav.selectOnLeft = buttons[(i + 3) % 4];
                nav.selectOnRight = buttons[(i + 1) % 4];
                buttons[i].navigation = nav;
            }

            TitleMenu menu = root.GetComponent<TitleMenu>();
            var so = new SerializedObject(menu);
            so.FindProperty("_newGameButton").objectReferenceValue = buttons[0];
            so.FindProperty("_continueButton").objectReferenceValue = buttons[1];
            so.FindProperty("_settingsButton").objectReferenceValue = buttons[2];
            so.FindProperty("_quitButton").objectReferenceValue = buttons[3];
            so.FindProperty("_menuRow").objectReferenceValue = rowGo.GetComponent<CanvasGroup>();
            so.FindProperty("_ambience").objectReferenceValue = particles;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, DayNightSetup.TitleMenuPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // A crescent item centred at x: the label, then the gem (and its sparkle) on the right, like the pause menu.
        private static Button Item(RectTransform row, string text, float centreX, bool danger)
        {
            const float width = 330f;
            var go = new GameObject(text.Replace(" ", ""), typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(row, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(width, 84f);
            rect.anchoredPosition = new Vector2(centreX + width * 0.5f, 0f);
            var hit = go.GetComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;

            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(go.transform, false);
            var lRect = (RectTransform)labelGo.transform;
            lRect.anchorMin = Vector2.zero; lRect.anchorMax = Vector2.one;
            lRect.offsetMin = Vector2.zero; lRect.offsetMax = new Vector2(-86f, 0f);
            var label = labelGo.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = UiKitSetup.GameFont(true);
            if (font != null) label.font = font;
            label.fontSize = 27f;
            label.characterSpacing = 10f;
            label.alignment = TextAlignmentOptions.Right;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            label.text = text;

            Image gem = Square("Gem", go.transform, CelestialPauseSetup.CelestialFolder + "/T_Cel_Crescent_GemNormal_2x.png", 150f);
            Image sparkle = Square("Sparkle", go.transform, CelestialPauseSetup.CelestialFolder + "/T_Cel_Crescent_GemSparkle_2x.png", 170f);
            sparkle.rectTransform.localScale = Vector3.zero;

            CrescentMenuItem item = go.AddComponent<CrescentMenuItem>();
            var so = new SerializedObject(item);
            so.FindProperty("_label").objectReferenceValue = label;
            so.FindProperty("_gem").objectReferenceValue = gem;
            so.FindProperty("_sparkle").objectReferenceValue = sparkle;
            so.FindProperty("_gemNormal").objectReferenceValue = Art(CelestialPauseSetup.CelestialFolder + "/T_Cel_Crescent_GemNormal_2x.png");
            so.FindProperty("_gemSelected").objectReferenceValue = Art(CelestialPauseSetup.CelestialFolder + "/T_Cel_Crescent_GemSelected_2x.png");
            so.FindProperty("_danger").boolValue = danger;
            so.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        private static Image Square(string name, Transform parent, string spritePath, float size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = new Vector2(-40f, 0f);
            Image image = go.GetComponent<Image>();
            image.sprite = Art(spritePath);
            image.raycastTarget = false;
            return image;
        }
    }
}
