// AI-assisted: Claude Code, 04.12.2026, builds UI_NightSurvived from the Celestial kit's Night Survived layers (positions and pivots from layers.json) with live text and the objective track; adds it to Palace and Test (Phase 15 Celestial step 5). Reviewed by: pending.
// 11.12.2026: repo cleanup, the Test scene was removed from the scene list.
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
    /// Ashes &gt; UI &gt; Build Celestial Night Survived. Art in Assets/_Project/UI/Celestial/NightSurvived: the kit's layers L1
    /// (plate), L2 (crest), L7 (brush stroke), L9 (rays), the objective track (10_Components/08_NightSurvived) and
    /// T_Survived_SealBlank (L8 with its "XII" painted over by a lit disc in the seal's own tones). Safe to run again.
    /// </summary>
    public static class CelestialNightSurvivedSetup
    {
        public const string ArtFolder = CelestialPauseSetup.CelestialFolder + "/NightSurvived";
        public const string PrefabPath = "Assets/_Project/UI/UI_NightSurvived.prefab";
        private const string ObjectName = "UI_NightSurvived";
        private static readonly string[] Scenes = { "Assets/_Project/Scenes/Palace.unity" };

        private static readonly Color GoldHi = new Color32(0xFB, 0xE6, 0xA8, 0xFF);
        private static readonly Color Pale = new Color32(0xF6, 0xED, 0xD2, 0xE6);
        private static readonly Color ParchDim = new Color32(0xBF, 0xAE, 0x8E, 0xFF);
        private static readonly Color SealText = new Color32(0xFF, 0xF4, 0xD6, 0xFF);

        [MenuItem("Ashes/UI/Build Celestial Night Survived")]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConfigureSprites();
            UiKitSetup.MakeFonts();
            BuildPrefab();
            foreach (string path in Scenes) AddToScene(path);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes UI] Celestial Night Survived built (UI_NightSurvived) and added to Palace and Test.");
        }

        private static void ConfigureSprites()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                bool changed = ti.textureType != TextureImporterType.Sprite || ti.mipmapEnabled;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                var settings = new TextureImporterSettings();
                ti.ReadTextureSettings(settings);
                if (settings.spriteMeshType != SpriteMeshType.FullRect) { settings.spriteMeshType = SpriteMeshType.FullRect; changed = true; }
                ti.SetTextureSettings(settings);
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                if (changed) ti.SaveAndReimport();
            }
        }

        private static Sprite Art(string name, string folder = ArtFolder)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "/" + name + ".png");
            if (s == null) Debug.LogWarning("[Ashes UI] Missing Night Survived sprite " + name);
            return s;
        }

        private static void BuildPrefab()
        {
            var root = new GameObject(ObjectName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 45; // over the dance lanes and the HUD, under the pause menu
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            Material kit = CelestialChapterRevealSetup.KitImageMaterial();
            Material additive = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/UI/M_UI_Additive.mat");

            var screenGo = new GameObject("Screen", typeof(RectTransform), typeof(CanvasGroup));
            screenGo.transform.SetParent(root.transform, false);
            Stretch((RectTransform)screenGo.transform);
            var screenGroup = screenGo.GetComponent<CanvasGroup>();
            screenGroup.alpha = 0f;
            screenGroup.blocksRaycasts = false;
            var dimGo = new GameObject("Dim", typeof(RectTransform), typeof(Image));
            dimGo.transform.SetParent(screenGo.transform, false);
            Stretch((RectTransform)dimGo.transform);
            Image dim = dimGo.GetComponent<Image>();
            dim.color = new Color(0, 0, 0, 0);

            var stageGo = new GameObject("Stage", typeof(RectTransform));
            stageGo.transform.SetParent(screenGo.transform, false);
            var stage = (RectTransform)stageGo.transform;
            stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(1920, 1080);

            // L10: everything that shakes when the seal lands.
            RectTransform group = Rect("L10_Group", stage, 0, 0, 0, 0, 1920, 1080, 0.5f, 0.52f);

            // L1 plate and its children (L2 crest with L9 rays behind it, L3 title, L4 line, L5 bar with L6 fill).
            RectTransform plate = Rect("L1_Plate", group, 0, 0, 433, 290, 1055, 417, 0.4995f, 0.4994f);
            var plateGroup = plate.gameObject.AddComponent<CanvasGroup>();
            Img(plate, Art("T_Survived_L1_NsPlate"), kit);

            RectTransform crest = Rect("L2_Crest", plate, 433, 290, 877, 189, 165, 185, 0.503f, 0.5508f);
            var crestGroup = crest.gameObject.AddComponent<CanvasGroup>();
            RectTransform rays = Rect("L9_Rays", crest, 877, 189, 833, 164, 254, 254, 0.5f, 0.5f);
            Img(rays, Art("T_Survived_L9_Rays"), kit);
            RectTransform crestArt = Rect("Crest", crest, 877, 189, 877, 189, 165, 185, 0.5f, 0.5f);
            Img(crestArt, Art("T_Survived_L2_NsCrest"), kit);

            TMP_Text title = TextAt("L3_Title", plate, 433, 290, 960, 414.8f, 900, 44, UiKitSetup.HeadingFontPath, 26f, GoldHi, TextAlignmentOptions.Center);
            title.characterSpacing = 30f;
            title.text = "NIGHT III SURVIVED";
            TMP_Text quote = TextAt("L4_Line", plate, 433, 290, 960, 512, 820, 100, CelestialChapterRevealSetup.CormorantPath, 33f, Pale, TextAlignmentOptions.Center);
            quote.fontStyle = FontStyles.Italic;
            quote.textWrappingMode = TextWrappingModes.Normal;

            RectTransform bar = Rect("L5_Bar", plate, 433, 290, 518, 600, 881, 50, 0.5f, 0.5f);
            var barGroup = bar.gameObject.AddComponent<CanvasGroup>();
            TMP_Text label = TextAt("Label", bar, 518, 600, 590, 625, 150, 30, UiKitSetup.HeadingFontPath, 18f, ParchDim, TextAlignmentOptions.Left);
            label.characterSpacing = 25f;
            label.text = "THE DANCE";
            RectTransform track = Rect("Track", bar, 518, 600, 1008.5f - 392.5f, 624.5f - 63.5f, 785, 127, 0.5f, 0.5f);
            Img(track, Art("T_Cel_Survived_ObjectiveTrackEmpty_2x"), kit);
            RectTransform fillRect = Rect("L6_Fill", bar, 518, 600, 1008.5f - 392.5f, 624.5f - 63.5f, 785, 127, 0.5f, 0.5f);
            Image fill = Img(fillRect, Art("T_Cel_Survived_ObjectiveTrackFill_2x"), kit);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            TMP_Text value = TextAt("Value", bar, 518, 600, 1366, 625, 90, 34, CelestialChapterRevealSetup.CormorantPath, 26f, Pale, TextAlignmentOptions.Right);
            value.text = "87%";

            // L7 brush stroke and L8 seal (with its glow behind it).
            RectTransform brushRect = Rect("L7_Brush", group, 0, 0, 422, 697, 1081, 105, 0.4977f, 0.4838f);
            Image brush = Img(brushRect, Art("T_Survived_L7_NsBrush"), kit);
            brush.type = Image.Type.Filled;
            brush.fillMethod = Image.FillMethod.Horizontal;
            brush.fillOrigin = (int)Image.OriginHorizontal.Left;
            RectTransform seal = Rect("L8_Seal", group, 0, 0, 884, 687, 152, 152, 0.5f, 0.5013f);
            var sealGroup = seal.gameObject.AddComponent<CanvasGroup>();
            RectTransform glowRect = Rect("Glow", seal, 884, 687, 884 - 70, 687 - 70, 292, 292, 0.5f, 0.5f);
            Image glow = Img(glowRect, Art("T_Particle_Glow_Gold_256"), additive);
            glow.color = new Color(1f, 0.71f, 0.35f, 0f);
            RectTransform sealArt = Rect("Seal", seal, 884, 687, 884, 687, 152, 152, 0.5f, 0.5f);
            Img(sealArt, Art("T_Survived_SealBlank"), kit);
            TMP_Text sealText = TextAt("Numeral", seal, 884, 687, 960, 761, 120, 70, CelestialChapterRevealSetup.DecoFontPath, 40f, SealText, TextAlignmentOptions.Center);
            sealText.text = "III";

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
            pSo.FindProperty("_additive").objectReferenceValue = additive;
            pSo.ApplyModifiedPropertiesWithoutUndo();

            NightSurvivedView view = root.AddComponent<NightSurvivedView>();
            var so = new SerializedObject(view);
            so.FindProperty("_root").objectReferenceValue = screenGroup;
            so.FindProperty("_dim").objectReferenceValue = dim;
            so.FindProperty("_group").objectReferenceValue = group;
            so.FindProperty("_plate").objectReferenceValue = plate;
            so.FindProperty("_plateGroup").objectReferenceValue = plateGroup;
            so.FindProperty("_crest").objectReferenceValue = crest;
            so.FindProperty("_crestGroup").objectReferenceValue = crestGroup;
            so.FindProperty("_rays").objectReferenceValue = rays;
            so.FindProperty("_title").objectReferenceValue = title;
            so.FindProperty("_quote").objectReferenceValue = quote;
            so.FindProperty("_bar").objectReferenceValue = barGroup;
            so.FindProperty("_barFill").objectReferenceValue = fill;
            so.FindProperty("_barValue").objectReferenceValue = value;
            so.FindProperty("_brush").objectReferenceValue = brush;
            so.FindProperty("_seal").objectReferenceValue = seal;
            so.FindProperty("_sealGroup").objectReferenceValue = sealGroup;
            so.FindProperty("_sealText").objectReferenceValue = sealText;
            so.FindProperty("_sealGlow").objectReferenceValue = glow;
            so.FindProperty("_particles").objectReferenceValue = particles;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>A rect at the kit's (x, y) top-left (stage px) inside a parent whose kit top-left is (px0, py0); pivot y from the top.</summary>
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

        /// <summary>Text centred at the kit's (cx, cy).</summary>
        private static TMP_Text TextAt(string name, Transform parent, float px0, float py0, float cx, float cy, float w, float h, string fontPath, float size, Color colour, TextAlignmentOptions align)
        {
            RectTransform rect = Rect(name, parent, px0, py0, cx - w * 0.5f, cy - h * 0.5f, w, h, 0.5f, 0.5f);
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

        private static void AddToScene(string path)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (GameObject old in scene.GetRootGameObjects())
            {
                if (old.name == ObjectName) Object.DestroyImmediate(old);
            }
            var view = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), scene);
            view.name = ObjectName;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
