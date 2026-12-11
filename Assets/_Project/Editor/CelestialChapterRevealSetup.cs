// AI-assisted: Claude Code, 04.12.2026, builds UI_ChapterReveal from the Celestial kit's Chapter Reveal layers (positions and pivots from layers.json), the kit fonts for its live text, the chapter skies and the glow particles; adds it to Palace and Test (Phase 15 Celestial step 3). Reviewed by: pending.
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
    /// Ashes &gt; UI &gt; Build Celestial Chapter Reveal. Art in Assets/_Project/UI/Celestial/ChapterReveal comes from Tuana's
    /// kit (11_Motion/05_ChapterReveal/layers and 10_Components/04_ChapterOrbit). Two textures were made from kit layers:
    /// T_Chapter_NodeBlank (L3 with its numeral painted over by the node's own fill) and T_Chapter_MedallionFrame (L6 with
    /// the sky and the "III" cut out inside the gold ring, r &lt; 143.5 px). Positions are the kit's 1920×1080 stage pixels
    /// (x right, y down); pivots are layers.json's pivot_normalized_in_texture. Safe to run again.
    /// </summary>
    public static class CelestialChapterRevealSetup
    {
        public const string ArtFolder = CelestialPauseSetup.CelestialFolder + "/ChapterReveal";
        public const string PrefabPath = "Assets/_Project/UI/UI_ChapterReveal.prefab";
        private const string ObjectName = "UI_ChapterReveal";
        private const string AdditivePath = "Assets/_Project/UI/M_UI_Additive.mat";
        private static readonly string[] Scenes = { "Assets/_Project/Scenes/Palace.unity" };

        public const string DecoFontPath = UiKitSetup.FontFolder + "/F_CinzelDecorative SDF.asset";
        public const string CormorantPath = UiKitSetup.FontFolder + "/F_CormorantGaramond SDF.asset";
        public const string CormorantItalicPath = UiKitSetup.FontFolder + "/F_CormorantGaramond-Italic SDF.asset";

        private static readonly Color GoldHi = new Color32(0xFB, 0xE6, 0xA8, 0xFF);
        private static readonly Color MedallionText = new Color32(0xFF, 0xF4, 0xD6, 0xFF);
        private static readonly Color ParchDim = new Color32(0xBF, 0xAE, 0x8E, 0xFF);
        private static readonly Color GiltTop = new Color32(0xFF, 0xF3, 0xC4, 0xFF);
        private static readonly Color GiltBottom = new Color32(0xB8, 0x86, 0x38, 0xFF);

        [MenuItem("Ashes/UI/Build Celestial Chapter Reveal")]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConfigureSprites();
            UiKitSetup.MakeFonts();
            MakeFonts();
            BuildPrefab();
            foreach (string path in Scenes) AddToScene(path);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes UI] Celestial Chapter Reveal built (UI_ChapterReveal) and added to Palace and Test.");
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
                ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                if (changed) ti.SaveAndReimport();
            }
        }

        private static void MakeFonts()
        {
            foreach ((string ttf, string asset) in new[]
            {
                (UiKitSetup.FontFolder + "/CinzelDecorative-Bold.ttf", DecoFontPath),
                (UiKitSetup.FontFolder + "/CormorantGaramond-Medium.ttf", CormorantPath),
                (UiKitSetup.FontFolder + "/CormorantGaramond-MediumItalic.ttf", CormorantItalicPath),
            })
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>(ttf);
                if (font == null || AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(asset) != null) continue;
                TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                fa.name = System.IO.Path.GetFileNameWithoutExtension(asset);
                AssetDatabase.CreateAsset(fa, asset);
                if (fa.atlasTextures != null) foreach (Texture2D tex in fa.atlasTextures) { if (tex != null) { tex.name = fa.name + " Atlas"; AssetDatabase.AddObjectToAsset(tex, fa); } }
                if (fa.material != null) { fa.material.name = fa.name + " Material"; AssetDatabase.AddObjectToAsset(fa.material, fa); }
                AssetDatabase.SaveAssets();
            }
            TMP_FontAsset regular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(CormorantPath);
            TMP_FontAsset italic = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(CormorantItalicPath);
            if (regular != null && italic != null && regular.fontWeightTable != null && regular.fontWeightTable.Length > 4 && regular.fontWeightTable[4].italicTypeface != italic)
            {
                regular.fontWeightTable[4].italicTypeface = italic;
                EditorUtility.SetDirty(regular);
                AssetDatabase.SaveAssets();
            }
        }

        private static Sprite Art(string name)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/" + name + ".png");
            if (s == null) Debug.LogWarning("[Ashes UI] Missing Chapter Reveal sprite " + name);
            return s;
        }

        public const string KitImagePath = "Assets/_Project/UI/M_UI_KitImage.mat";

        public static Material KitImageMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(KitImagePath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Ashes/UI/KitImage"));
                AssetDatabase.CreateAsset(mat, KitImagePath);
            }
            return mat;
        }

        private static Material Additive()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(AdditivePath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Ashes/UI/Additive"));
                AssetDatabase.CreateAsset(mat, AdditivePath);
            }
            return mat;
        }

        // ---------------------------------------------------------------- prefab
        private static void BuildPrefab()
        {
            var root = new GameObject(ObjectName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40; // above the HUD and toast, under the pause menu (100) and the Celestial motion (500)
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;

            var revealGo = new GameObject("Reveal", typeof(RectTransform), typeof(CanvasGroup));
            revealGo.transform.SetParent(root.transform, false);
            Stretch((RectTransform)revealGo.transform);
            var group = revealGo.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            var bg = new GameObject("Stage", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(revealGo.transform, false);
            Stretch((RectTransform)bg.transform);
            Image background = bg.GetComponent<Image>();
            background.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CelestialPauseSetup.CelestialFolder + "/T_Cel_StageVoid.png");

            // The kit's 1920×1080 stage, centred; wider screens show more of the dark stage at the sides.
            var stage = new GameObject("Layers", typeof(RectTransform));
            stage.transform.SetParent(revealGo.transform, false);
            var stageRect = (RectTransform)stage.transform;
            stageRect.anchorMin = stageRect.anchorMax = new Vector2(0.5f, 0.5f);
            stageRect.sizeDelta = new Vector2(1920, 1080);
            Transform s = stage.transform;

            RectTransform line = Picture("L1_Line", s, Art("T_Chapter_L1_CrLine"), 0, 603, 1920, 5, 0.5f, 0.46f).rectTransform;
            Image orbitsImage = Picture("L2_Orbits", s, Art("T_Chapter_L2_Rot"), 539, 0, 1302, 1080, 0.1501f, 0.01f);
            var orbitsGroup = orbitsImage.gameObject.AddComponent<CanvasGroup>();

            RectTransform before = Node("L5_NodeBefore", s, 205, 541, out TMP_Text beforeText);
            RectTransform previous = Node("L3_NodePrevious", s, 627, 541, out TMP_Text previousText);
            RectTransform next = Node("L4_NodeNext", s, 1587, 541, out TMP_Text nextText);

            // L6 medallion: the chapter's sky inside the kit's frame (sky radius 158 px in the 476 px texture → 143.5 px).
            RectTransform medallion = Group("L6_Medallion", s, 986, 400, 409, 409, 0.4998f, 0.5007f);
            medallion.gameObject.AddComponent<CanvasGroup>();
            Image sky = Child<Image>("Sky", medallion, 432.3f, 432.3f);
            sky.sprite = Art("T_Cel_Chapter_ChapterNode3ArtOnly_2x");
            Image frame = Child<Image>("Frame", medallion, 409f, 409f);
            frame.sprite = Art("T_Chapter_MedallionFrame");
            TMP_Text medallionText = Text("Numeral", medallion, Vector2.zero, new Vector2(300, 140), DecoFontPath, 107.5f, MedallionText, TextAlignmentOptions.Center);
            medallionText.text = "III";

            Image greatC = Picture("L7_GreatC", s, Art("T_Chapter_L7_CC"), 141, 230, 153, 148, 0.4843f, 0.5696f);
            greatC.type = Image.Type.Filled;
            greatC.fillMethod = Image.FillMethod.Horizontal;
            greatC.fillOrigin = (int)Image.OriginHorizontal.Left;

            var letters = new RectTransform[6];
            (string name, int x, int y, int w, int h, float px, float py)[] l =
            {
                ("L8_h", 294, 282, 64, 93, 0.5101f, 0.5638f), ("L9_a", 361, 322, 50, 54, 0.4461f, 0.2303f),
                ("L10_p", 407, 322, 63, 76, 0.5317f, 0.1637f), ("L11_t", 474, 315, 40, 62, 0.4668f, 0.3135f),
                ("L12_e", 515, 322, 47, 55, 0.5034f, 0.2261f), ("L13_r", 563, 322, 46, 53, 0.5146f, 0.2347f),
            };
            string[] files = { "T_Chapter_L8_ChH", "T_Chapter_L9_ChA", "T_Chapter_L10_ChP", "T_Chapter_L11_ChT", "T_Chapter_L12_ChE", "T_Chapter_L13_ChR" };
            for (int i = 0; i < 6; i++) letters[i] = Picture(l[i].name, s, Art(files[i]), l[i].x, l[i].y, l[i].w, l[i].h, l[i].px, l[i].py).rectTransform;

            // L14/L15 the chapter numeral: Cormorant Garamond Medium 6.4cqw (122.9 px), gilt, baseline at y ≈ 374 like "hapter".
            RectTransform numeralGroup = Group("L14_Numeral", s, 638, 255, 700, 170, 0f, 0.5f);
            numeralGroup.gameObject.AddComponent<CanvasGroup>();
            TMP_Text numeral = Text("Numeral", numeralGroup, Vector2.zero, new Vector2(700, 170), CormorantPath, 122.9f, Color.white, TextAlignmentOptions.Left);
            var nRect = numeral.rectTransform;
            nRect.anchorMin = Vector2.zero; nRect.anchorMax = Vector2.one; nRect.offsetMin = nRect.offsetMax = Vector2.zero;
            numeral.enableVertexGradient = true;
            numeral.colorGradient = new VertexGradient(GiltTop, GiltTop, GiltBottom, GiltBottom);
            numeral.text = "III";

            // L16 name: Cinzel 1.8cqw, letter spacing .3em, Gold Hi. L17 line: Cormorant italic 1.7cqw, Parchment dim, max 40cqw.
            TMP_Text name = TextAt("L16_Name", s, 142, 443, 1200, 52, UiKitSetup.HeadingFontPath, 34.56f, GoldHi, TextAlignmentOptions.Left);
            name.characterSpacing = 30f;
            name.text = "THE GARDEN OF DUSK";
            TMP_Text sub = TextAt("L17_Line", s, 142, 691, 768, 120, CormorantPath, 32.64f, ParchDim, TextAlignmentOptions.TopLeft);
            sub.fontStyle = FontStyles.Italic;
            sub.textWrappingMode = TextWrappingModes.Normal;

            var particlesGo = new GameObject("Particles", typeof(RectTransform));
            particlesGo.transform.SetParent(stage.transform, false);
            var pRect = (RectTransform)particlesGo.transform;
            pRect.anchorMin = pRect.anchorMax = new Vector2(0.5f, 0.5f);
            pRect.sizeDelta = new Vector2(1920, 1080);
            CelestialParticles particles = particlesGo.AddComponent<CelestialParticles>();
            var pSo = new SerializedObject(particles);
            pSo.FindProperty("_gold").objectReferenceValue = Art("T_Particle_Glow_Gold_64");
            pSo.FindProperty("_star").objectReferenceValue = Art("T_Particle_Glow_Star_64");
            pSo.FindProperty("_ember").objectReferenceValue = Art("T_Particle_Glow_Ember_64");
            pSo.FindProperty("_additive").objectReferenceValue = Additive();
            pSo.ApplyModifiedPropertiesWithoutUndo();

            // Kit art blends like the kit's sRGB render (faint glows stay faint); the particles keep their additive material.
            Material kitImage = KitImageMaterial();
            foreach (Image image in stage.GetComponentsInChildren<Image>(true)) image.material = kitImage;

            ChapterRevealView view = root.AddComponent<ChapterRevealView>();
            var so = new SerializedObject(view);
            so.FindProperty("_root").objectReferenceValue = group;
            so.FindProperty("_background").objectReferenceValue = background;
            so.FindProperty("_line").objectReferenceValue = line;
            so.FindProperty("_orbits").objectReferenceValue = orbitsImage.rectTransform;
            so.FindProperty("_orbitsGroup").objectReferenceValue = orbitsGroup;
            so.FindProperty("_nodeBefore").objectReferenceValue = before;
            so.FindProperty("_nodePrevious").objectReferenceValue = previous;
            so.FindProperty("_nodeNext").objectReferenceValue = next;
            so.FindProperty("_nodeBeforeText").objectReferenceValue = beforeText;
            so.FindProperty("_nodePreviousText").objectReferenceValue = previousText;
            so.FindProperty("_nodeNextText").objectReferenceValue = nextText;
            so.FindProperty("_medallion").objectReferenceValue = medallion;
            so.FindProperty("_medallionArt").objectReferenceValue = sky;
            so.FindProperty("_medallionText").objectReferenceValue = medallionText;
            so.FindProperty("_greatC").objectReferenceValue = greatC;
            SerializedProperty letterProp = so.FindProperty("_letters");
            letterProp.arraySize = 6;
            for (int i = 0; i < 6; i++) letterProp.GetArrayElementAtIndex(i).objectReferenceValue = letters[i];
            so.FindProperty("_numeralGroup").objectReferenceValue = numeralGroup;
            so.FindProperty("_numeralText").objectReferenceValue = numeral;
            so.FindProperty("_nameText").objectReferenceValue = name;
            so.FindProperty("_subText").objectReferenceValue = sub;
            so.FindProperty("_particles").objectReferenceValue = particles;
            SerializedProperty skies = so.FindProperty("_skies");
            skies.arraySize = 5;
            for (int i = 0; i < 5; i++) skies.GetArrayElementAtIndex(i).objectReferenceValue = Art("T_Cel_Chapter_ChapterNode" + (i + 1) + "ArtOnly_2x");
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }

        // A kit node: the blank ring (L3 without its numeral) and a live Cinzel Decorative numeral (1.6cqw, Gold Hi).
        private static RectTransform Node(string name, Transform parent, int x, int y, out TMP_Text numeral)
        {
            RectTransform node = Group(name, parent, x, y, 128, 128, 0.5f, 0.5f);
            node.gameObject.AddComponent<CanvasGroup>();
            Image ring = Child<Image>("Ring", node, 128f, 128f);
            ring.sprite = Art("T_Chapter_NodeBlank");
            numeral = Text("Numeral", node, new Vector2(0f, 2f), new Vector2(96, 60), DecoFontPath, 30.7f, GoldHi, TextAlignmentOptions.Center);
            return node;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>A rect at the kit's (x, y) top-left with its size and pivot (pivot y measured from the top, like CSS).</summary>
        private static RectTransform Group(string name, Transform parent, float x, float y, float w, float h, float px, float py)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(px, 1f - py);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x + px * w, -(y + py * h));
            return rect;
        }

        private static Image Picture(string name, Transform parent, Sprite sprite, float x, float y, float w, float h, float px, float py)
        {
            RectTransform rect = Group(name, parent, x, y, w, h, px, py);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private static T Child<T>(string name, RectTransform parent, float w, float h) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(T));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(w, h);
            T g = go.GetComponent<T>();
            g.raycastTarget = false;
            return g;
        }

        private static TMP_Text Text(string name, RectTransform parent, Vector2 centre, Vector2 size, string fontPath, float fontSize, Color colour, TextAlignmentOptions align)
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
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        private static TMP_Text TextAt(string name, Transform parent, float x, float y, float w, float h, string fontPath, float fontSize, Color colour, TextAlignmentOptions align)
        {
            RectTransform rect = Group(name, parent, x, y, w, h, 0f, 0.5f);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if (font != null) text.font = font;
            text.fontSize = fontSize;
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
            var reveal = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), scene);
            reveal.name = ObjectName;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
