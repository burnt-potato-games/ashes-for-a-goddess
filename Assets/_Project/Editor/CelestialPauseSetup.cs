// AI-assisted: Claude Code, 04.12.2026, builds UI_PauseMenu from the Celestial kit (crescent panel, gold rim, gems, sparkle, radio and track pieces) and adds it to Palace, Test and Title (Phase 15 Pause and Settings; the Long Count astrolabe: step 6a). Reviewed by: pending.
// 11.12.2026: repo cleanup, the Test scene was removed from the scene list.
using Ashes.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; UI &gt; Build Celestial Pause Menu. The textures were copied from Tuana's Celestial kit v0.3
    /// (10_Components/05_CrescentPauseMenu and a few shared pieces) into Assets/_Project/UI/Celestial.
    /// The crescent is laid out on the kit's 1920×1080 design canvas, anchored to the right edge; the positions below
    /// were measured from the textures so the gold rim sits exactly on the panel's curved edge (Docs/Production/PROGRESS.md 04.12).
    /// Safe to run again: the prefab and the scene objects are replaced.
    /// </summary>
    public static class CelestialPauseSetup
    {
        public const string CelestialFolder = "Assets/_Project/UI/Celestial";
        public const string PrefabPath = "Assets/_Project/UI/UI_PauseMenu.prefab";
        private const string ObjectName = "UI_PauseMenu";
        private static readonly string[] GameScenes = { "Assets/_Project/Scenes/Palace.unity" };
        private const string TitleScene = "Assets/_Project/Scenes/Title.unity";

        // Celestial tokens (00_Foundations/tokens/celestial_tokens.json and the kit page).
        private static readonly Color Abyss = new Color32(0x07, 0x05, 0x0A, 0x00);
        private static readonly Color GiltTop = new Color32(0xFF, 0xF3, 0xC4, 0xFF);
        private static readonly Color GiltBottom = new Color32(0xC4, 0x95, 0x3F, 0xFF);
        private static readonly Color ParchDim = new Color32(0xBF, 0xAE, 0x8E, 0xFF);

        // Measured layout (1920×1080, x right, y down; centre points). Scale: 1080 / 1228 px of panel art at 2x.
        private static readonly Rect PanelRect = new Rect(1356.2f, 540.9f, 1268.2f, 1222.5f);
        private static readonly Rect RimRect = new Rect(793.4f, 540.0f, 1495.2f, 1697.4f);
        private static readonly Vector2 ArcCentre = new Vector2(846.1f, 540f);
        private static readonly Vector2 ArcRadii = new Vector2(620.9f, 747.6f);
        private const float TitleX = 1677f;
        private const float ColumnX = 1690f;  // settings and confirm content, inside the panel's gold frame
        private const float ColumnW = 340f;
        private const float GemInset = 40f;

        [MenuItem("Ashes/UI/Build Celestial Pause Menu")]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConfigureImports();
            UiKitSetup.MakeFonts();
            BuildPrefab();
            AddSettingsButtonToTitlePrefab();
            foreach (string path in GameScenes) AddToScene(path, false);
            AddToScene(TitleScene, true);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes UI] Celestial pause menu built (UI_PauseMenu) and added to Palace, Test and Title (Settings only).");
        }

        // ---------------------------------------------------------------- import
        public static void ConfigureImports()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { CelestialFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                bool changed = ti.textureType != TextureImporterType.Sprite || ti.mipmapEnabled || ti.maxTextureSize < 2048;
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

        private static Sprite Cel(string name)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(CelestialFolder + "/" + name + ".png");
            if (s == null) Debug.LogWarning("[Ashes UI] Missing Celestial sprite " + name);
            return s;
        }

        // ---------------------------------------------------------------- prefab
        private static void BuildPrefab()
        {
            var root = new GameObject(ObjectName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100; // above the HUD, toast, journal and conversation
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f; // the crescent is laid out by height; wider screens show more dimmed scene

            GameObject screen = Stretch("Root", root.transform);
            var dim = screen.AddComponent<Image>();
            dim.color = Abyss;
            dim.raycastTarget = true; // the frozen scene can't be clicked

            // The Long Count astrolabe (step 6a) on the left, under the crescent.
            AstrolabeView astrolabe = CelestialAstrolabeSetup.Build(screen.transform, out CanvasGroup astrolabeGroup);

            GameObject crescent = new GameObject("Crescent", typeof(RectTransform), typeof(CanvasGroup));
            crescent.transform.SetParent(screen.transform, false);
            var cRect = (RectTransform)crescent.transform;
            cRect.anchorMin = cRect.anchorMax = new Vector2(1f, 0.5f);
            cRect.pivot = new Vector2(1f, 0.5f);
            cRect.sizeDelta = new Vector2(1920, 1080);

            Picture("Panel", crescent.transform, Cel("T_Cel_Crescent_CrescentPanel_2x"), PanelRect);
            Picture("Rim", crescent.transform, Cel("T_Cel_Crescent_CrescentRim_2x"), RimRect);

            TMP_Text title = Text("Title", crescent.transform, new Rect(TitleX, 112, 560, 96), 66, true, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            title.enableVertexGradient = true;
            title.colorGradient = new VertexGradient(GiltTop, GiltTop, GiltBottom, GiltBottom);
            title.characterSpacing = 4f;
            title.text = "PAUSED";
            TMP_Text subtitle = Text("Subtitle", crescent.transform, new Rect(TitleX, 176, 560, 36), 19, true, FontStyles.Normal, ParchDim, TextAlignmentOptions.Center);
            subtitle.characterSpacing = 30f;
            Image rule = Picture("GoldRule", crescent.transform, Cel("T_Cel_Notice_NoticeGoldRule_2x"), new Rect(TitleX, 214, 440, 60));
            rule.color = new Color(1f, 1f, 1f, 0.75f);

            var items = new CrescentMenuItem[5];
            for (int i = 0; i < items.Length; i++) items[i] = Item(crescent.transform, i);

            // Settings page
            GameObject settings = Stretch("SettingsPage", crescent.transform);
            Heading("VolumeLabel", settings.transform, "VOLUME", 262);
            TMP_Text volumeValue = Text("VolumeValue", settings.transform, new Rect(ColumnX, 262, ColumnW, 36), 24, false, FontStyles.Normal, CrescentMenuItem.Pale, TextAlignmentOptions.Right);
            Slider slider = VolumeSlider(settings.transform, out Image fill);
            Image sep = Picture("Rule", settings.transform, Cel("T_Cel_Notice_NoticeGoldRule_2x"), new Rect(ColumnX, 382, ColumnW, 46));
            sep.color = new Color(1f, 1f, 1f, 0.55f);
            Heading("AILabel", settings.transform, "CONVERSATIONS", 428);
            Button online = Radio("Online", settings.transform, "Online · the built-in AI", 478, out Image onlineRadio);
            Button offline = Radio("Offline", settings.transform, "Offline · written lines only", 532, out Image offlineRadio);
            // EB Garamond's italic face is linked by UiKitSetup.MakeFonts, so Italic uses the real italic.
            TMP_Text status = Text("Status", settings.transform, new Rect(ColumnX, 590, ColumnW, 40), 22, false, FontStyles.Italic, ParchDim, TextAlignmentOptions.Left);
            settings.SetActive(false);

            // Confirm page
            GameObject confirm = Stretch("ConfirmPage", crescent.transform);
            TMP_Text confirmText = Text("Text", confirm.transform, new Rect(ColumnX, 420, 360, 260), 28, false, FontStyles.Normal, CrescentMenuItem.Pale, TextAlignmentOptions.Center);
            confirmText.textWrappingMode = TextWrappingModes.Normal;
            confirm.SetActive(false);

            PauseMenu menu = root.AddComponent<PauseMenu>();
            var so = new SerializedObject(menu);
            so.FindProperty("_root").objectReferenceValue = screen;
            so.FindProperty("_dim").objectReferenceValue = dim;
            so.FindProperty("_crescent").objectReferenceValue = cRect;
            so.FindProperty("_crescentGroup").objectReferenceValue = crescent.GetComponent<CanvasGroup>();
            so.FindProperty("_title").objectReferenceValue = title;
            so.FindProperty("_subtitle").objectReferenceValue = subtitle;
            SerializedProperty list = so.FindProperty("_items");
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            so.FindProperty("_arcCentre").vector2Value = ArcCentre;
            so.FindProperty("_arcRadii").vector2Value = ArcRadii;
            so.FindProperty("_gemInset").floatValue = GemInset;
            so.FindProperty("_settingsPage").objectReferenceValue = settings;
            so.FindProperty("_volumeSlider").objectReferenceValue = slider;
            so.FindProperty("_volumeFill").objectReferenceValue = fill;
            so.FindProperty("_volumeValue").objectReferenceValue = volumeValue;
            so.FindProperty("_onlineButton").objectReferenceValue = online;
            so.FindProperty("_onlineRadio").objectReferenceValue = onlineRadio;
            so.FindProperty("_offlineButton").objectReferenceValue = offline;
            so.FindProperty("_offlineRadio").objectReferenceValue = offlineRadio;
            so.FindProperty("_radioOn").objectReferenceValue = Cel("T_Cel_Chapter_DifficultyRadioOn_2x");
            so.FindProperty("_radioOff").objectReferenceValue = Cel("T_Cel_Chapter_DifficultyRadioOff_2x");
            so.FindProperty("_statusText").objectReferenceValue = status;
            so.FindProperty("_confirmPage").objectReferenceValue = confirm;
            so.FindProperty("_confirmText").objectReferenceValue = confirmText;
            so.FindProperty("_astrolabe").objectReferenceValue = astrolabe;
            so.FindProperty("_astrolabeGroup").objectReferenceValue = astrolabeGroup;
            so.ApplyModifiedPropertiesWithoutUndo();

            screen.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }

        private static CrescentMenuItem Item(Transform parent, int index)
        {
            var go = new GameObject("Item" + (index + 1), typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(760, 84);
            Vector2 gem = CrescentLayout.GemPosition(index, 5, 1080f, ArcCentre, ArcRadii);
            rect.anchoredPosition = new Vector2(gem.x + GemInset, -gem.y);
            var hit = go.GetComponent<Image>();
            hit.color = new Color(0, 0, 0, 0); // invisible hit area for the mouse
            var button = go.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;

            TMP_Text label = Text("Label", go.transform, default, 34, true, FontStyles.Normal, CrescentMenuItem.Pale, TextAlignmentOptions.Right);
            var lRect = label.rectTransform;
            lRect.anchorMin = Vector2.zero;
            lRect.anchorMax = Vector2.one;
            lRect.pivot = new Vector2(0.5f, 0.5f);
            lRect.offsetMin = Vector2.zero;
            lRect.offsetMax = new Vector2(-(GemInset + 46f), 0f);
            label.characterSpacing = 6f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.text = "Item";

            Image gemImage = RightPicture("Gem", go.transform, Cel("T_Cel_Crescent_GemNormal_2x"), 170f);
            Image sparkle = RightPicture("Sparkle", go.transform, Cel("T_Cel_Crescent_GemSparkle_2x"), 190f);
            sparkle.rectTransform.localScale = Vector3.zero;

            CrescentMenuItem item = go.AddComponent<CrescentMenuItem>();
            var so = new SerializedObject(item);
            so.FindProperty("_label").objectReferenceValue = label;
            so.FindProperty("_gem").objectReferenceValue = gemImage;
            so.FindProperty("_sparkle").objectReferenceValue = sparkle;
            so.FindProperty("_gemNormal").objectReferenceValue = Cel("T_Cel_Crescent_GemNormal_2x");
            so.FindProperty("_gemSelected").objectReferenceValue = Cel("T_Cel_Crescent_GemSelected_2x");
            so.ApplyModifiedPropertiesWithoutUndo();
            return item;
        }

        private static Slider VolumeSlider(Transform parent, out Image fill)
        {
            var go = new GameObject("VolumeSlider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, new Rect(ColumnX, 318, ColumnW, 56));
            Image track = Picture("Track", go.transform, Cel("T_Cel_Survived_ObjectiveTrackEmpty_2x"), default);
            StretchRect(track.rectTransform, 0f);
            track.raycastTarget = true; // click anywhere on the track
            fill = Picture("Fill", go.transform, Cel("T_Cel_Survived_ObjectiveTrackFill_2x"), default);
            StretchRect(fill.rectTransform, 0f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;

            float pad = ColumnW * 80f / 1066f;
            GameObject area = Stretch("HandleArea", go.transform);
            ((RectTransform)area.transform).offsetMin = new Vector2(pad, 0f);
            ((RectTransform)area.transform).offsetMax = new Vector2(-pad, 0f);
            Image handle = Picture("Handle", area.transform, Cel("T_Cel_Crescent_GemNormal_2x"), default);
            var hRect = handle.rectTransform;
            hRect.anchorMin = new Vector2(0f, 0.5f);
            hRect.anchorMax = new Vector2(0f, 0.5f);
            hRect.sizeDelta = new Vector2(84f, 84f);
            handle.raycastTarget = true;

            var slider = go.GetComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.handleRect = hRect;
            slider.targetGraphic = handle;
            slider.transition = Selectable.Transition.SpriteSwap;
            slider.spriteState = new SpriteState
            {
                highlightedSprite = Cel("T_Cel_Crescent_GemSelected_2x"),
                selectedSprite = Cel("T_Cel_Crescent_GemSelected_2x"),
                pressedSprite = Cel("T_Cel_Crescent_GemSelected_2x"),
            };
            return slider;
        }

        private static Button Radio(string name, Transform parent, string label, float y, out Image radio)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, new Rect(ColumnX, y, ColumnW, 50));
            var hit = go.GetComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            radio = Picture("Radio", go.transform, null, default);
            var rRect = radio.rectTransform;
            rRect.anchorMin = rRect.anchorMax = new Vector2(0f, 0.5f);
            rRect.sizeDelta = new Vector2(104f, 104f); // the ring is about a third of the padded texture
            rRect.anchoredPosition = new Vector2(24f, 0f);
            TMP_Text text = Text("Label", go.transform, default, 25, false, FontStyles.Normal, Color.white, TextAlignmentOptions.Left);
            var tRect = text.rectTransform;
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = new Vector2(62f, 0f);
            tRect.offsetMax = Vector2.zero;
            text.text = label;
            var button = go.GetComponent<Button>();
            button.targetGraphic = text;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = CrescentMenuItem.Pale,
                highlightedColor = CrescentMenuItem.GoldHi,
                selectedColor = CrescentMenuItem.GoldHi,
                pressedColor = CrescentMenuItem.GoldHi,
                disabledColor = CrescentMenuItem.Ash,
                colorMultiplier = 1f,
                fadeDuration = 0.12f,
            };
            return button;
        }

        private static void Heading(string name, Transform parent, string text, float y)
        {
            TMP_Text t = Text(name, parent, new Rect(ColumnX, y, ColumnW, 36), 21, true, FontStyles.Normal, CrescentMenuItem.GoldHi, TextAlignmentOptions.Left);
            t.characterSpacing = 20f;
            t.text = text;
        }

        // ---------------------------------------------------------------- scenes
        private static void AddToScene(string path, bool settingsOnly)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (GameObject old in scene.GetRootGameObjects())
            {
                if (old.name == ObjectName) Object.DestroyImmediate(old);
            }
            var menu = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), scene);
            menu.name = ObjectName;
            if (settingsOnly)
            {
                var so = new SerializedObject(menu.GetComponent<PauseMenu>());
                so.FindProperty("_settingsOnly").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
                SceneManager.MoveGameObjectToScene(eventSystem, scene);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Gives UI_TitleMenu a Settings button between Continue and Quit (DayNightSetup builds it too).</summary>
        private static void AddSettingsButtonToTitlePrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(DayNightSetup.TitleMenuPath);
            TitleMenu title = root.GetComponent<TitleMenu>();
            var so = new SerializedObject(title);
            SerializedProperty settingsProp = so.FindProperty("_settingsButton");
            var quit = so.FindProperty("_quitButton").objectReferenceValue as Button;
            if (settingsProp.objectReferenceValue == null && quit != null)
            {
                GameObject copy = Object.Instantiate(quit.gameObject, quit.transform.parent);
                copy.name = "Settings";
                copy.transform.SetSiblingIndex(quit.transform.GetSiblingIndex());
                var copyRect = (RectTransform)copy.transform;
                var quitRect = (RectTransform)quit.transform;
                copyRect.anchoredPosition = quitRect.anchoredPosition;
                quitRect.anchoredPosition += new Vector2(0f, -90f);
                TMP_Text text = copy.GetComponentInChildren<TMP_Text>();
                if (text != null) text.text = "Settings";
                settingsProp.objectReferenceValue = copy.GetComponent<Button>();
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(root, DayNightSetup.TitleMenuPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ---------------------------------------------------------------- helpers
        private static GameObject Stretch(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            StretchRect((RectTransform)go.transform, 0f);
            return go;
        }

        private static void StretchRect(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        /// <summary>Centre (x, y down) and size on the 1920×1080 crescent canvas.</summary>
        private static void Place(RectTransform rect, Rect centreAndSize)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = centreAndSize.size;
            rect.anchoredPosition = new Vector2(centreAndSize.x, -centreAndSize.y);
        }

        private static Image Picture(string name, Transform parent, Sprite sprite, Rect centreAndSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            if (centreAndSize.size != Vector2.zero) Place((RectTransform)go.transform, centreAndSize);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            image.preserveAspect = false;
            return image;
        }

        // A square picture centred on the item's gem point (GemInset left of the item's right edge).
        private static Image RightPicture(string name, Transform parent, Sprite sprite, float size)
        {
            Image image = Picture(name, parent, sprite, default);
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = new Vector2(-GemInset, 0f);
            return image;
        }

        private static TMP_Text Text(string name, Transform parent, Rect centreAndSize, float size, bool heading, FontStyles style, Color colour, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            if (centreAndSize.size != Vector2.zero) Place((RectTransform)go.transform, centreAndSize);
            var text = go.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = UiKitSetup.GameFont(heading);
            if (font != null) text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = colour;
            text.alignment = align;
            text.richText = true;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.text = "";
            return text;
        }
    }
}
