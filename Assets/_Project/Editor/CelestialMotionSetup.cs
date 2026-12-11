// AI-assisted: Claude Code, 04.12.2026, builds UI_CelestialMotion: video import settings for the Celestial frame videos (alpha kept, no transcoding), the stage background, the matte and overlay materials, the loading ritual's live text, and adds it to Title, Palace and Test (Phase 15 Celestial motion). Reviewed by: pending.
// 11.12.2026: repo cleanup, the Test scene was removed from the scene list.
using Ashes.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; UI &gt; Build Celestial Motion. The videos in Assets/_Project/UI/Celestial/Motion were encoded from
    /// Tuana's frame sequences (Celestial kit v0.3, 11_Motion) with ffmpeg: VP8 WebM with alpha, 30 fps, a keyframe every
    /// second; transitions stack the overlay (top) and the matte (bottom) in one 1920×2160 video. Safe to run again.
    /// </summary>
    public static class CelestialMotionSetup
    {
        public const string MotionFolder = CelestialPauseSetup.CelestialFolder + "/Motion";
        public const string PrefabPath = "Assets/_Project/UI/UI_CelestialMotion.prefab";
        private const string ObjectName = "UI_CelestialMotion";
        private const string StagePath = CelestialPauseSetup.CelestialFolder + "/T_Cel_StageVoid.png";
        private const string OverlayMaterialPath = "Assets/_Project/UI/M_UI_CelestialOverlay.mat";
        private const string BlendMaterialPath = "Assets/_Project/UI/M_UI_CelestialBlend.mat";
        private static readonly string[] Scenes = { "Assets/_Project/Scenes/Title.unity", "Assets/_Project/Scenes/Palace.unity" };

        private static readonly Color StageCentre = new Color32(0x12, 0x0D, 0x13, 0xFF); // StageVoidCentre
        private static readonly Color StageEdge = new Color32(0x05, 0x04, 0x06, 0xFF);   // StageVoidEdge
        private static readonly Color Starlight = new Color32(0xFF, 0xF1, 0xC9, 0xFF);

        [MenuItem("Ashes/UI/Build Celestial Motion")]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConfigureVideos();
            MakeStage();
            UiKitSetup.MakeFonts();
            BuildPrefab();
            foreach (string path in Scenes) AddToScene(path);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes UI] Celestial motion built (UI_CelestialMotion) and added to Title, Palace and Test.");
        }

        public static void ConfigureVideos()
        {
            // By file, not by asset type: a clip whose first import failed is not a VideoClip yet.
            foreach (string file in System.IO.Directory.GetFiles(MotionFolder, "*.webm"))
            {
                string path = file.Replace('\\', '/');
                if (AssetDatabase.LoadAssetAtPath<VideoClip>(path) == null) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var importer = AssetImporter.GetAtPath(path) as VideoClipImporter;
                if (importer == null) { Debug.LogWarning("[Ashes UI] Not a video: " + path); continue; }
                VideoImporterTargetSettings settings = importer.defaultTargetSettings;
                bool changed = settings.enableTranscoding || !importer.keepAlpha;
                settings.enableTranscoding = false; // play Tuana's VP8 frames as they are
                importer.defaultTargetSettings = settings;
                importer.keepAlpha = true;
                importer.importAudio = false;
                if (changed) importer.SaveAndReimport();
            }
        }

        // The kit's stage: a dark radial void (StageVoidCentre → StageVoidEdge) behind the Opening.
        private static void MakeStage()
        {
            if (AssetDatabase.LoadAssetAtPath<Sprite>(StagePath) != null) return;
            const int w = 480, h = 270;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - w * 0.5f) / (w * 0.5f), dy = (y - h * 0.5f) / (h * 0.5f);
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx * 0.7f + dy * dy));
                    tex.SetPixel(x, y, Color.Lerp(StageCentre, StageEdge, d * d * (3f - 2f * d)));
                }
            }
            System.IO.File.WriteAllBytes(StagePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(StagePath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(StagePath);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single; // one sprite; the other builders keep it Single, so its id never changes
            ti.mipmapEnabled = false;
            ti.SaveAndReimport();
        }

        private static Material MakeMaterial(string path, int mode)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Ashes/UI/CelestialMotion"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetFloat("_Mode", mode);
            mat.SetFloat("_SrcBlend", (float)BlendMode.One);
            mat.SetFloat("_DstBlend", mode == 0 ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.SrcAlpha);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildPrefab()
        {
            var root = new GameObject(ObjectName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(VideoPlayer));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500; // above every other UI, the pause menu included
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            var player = root.GetComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;

            Image stage = Full<Image>("Stage", root.transform);
            stage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(StagePath);
            stage.color = new Color(1, 1, 1, 0);
            stage.raycastTarget = true;
            RawImage hold = Full<RawImage>("HoldSceneA", root.transform);
            hold.raycastTarget = true;
            RawImage blend = Full<RawImage>("MatteBlend", root.transform);
            blend.material = MakeMaterial(BlendMaterialPath, 1);
            blend.raycastTarget = false;
            RawImage overlay = Full<RawImage>("Overlay", root.transform);
            overlay.material = MakeMaterial(OverlayMaterialPath, 0);
            overlay.raycastTarget = true; // nothing underneath can be clicked while an animation plays

            // The loading ritual's live text (the kit's baked "THE THRONE HALL", "55%" and proverb were cut from the frames).
            var textGo = new GameObject("LoadingText", typeof(RectTransform), typeof(CanvasGroup));
            textGo.transform.SetParent(root.transform, false);
            var textRect = (RectTransform)textGo.transform;
            textRect.anchorMin = textRect.anchorMax = new Vector2(0.5f, 0.5f);
            textRect.sizeDelta = new Vector2(1920, 1080);
            textGo.GetComponent<CanvasGroup>().blocksRaycasts = false;

            var ringGo = new GameObject("Ring", typeof(RectTransform));
            ringGo.transform.SetParent(textGo.transform, false);
            ((RectTransform)ringGo.transform).sizeDelta = Vector2.zero;
            RingText ring = ringGo.AddComponent<RingText>();
            var ringSo = new SerializedObject(ring);
            ringSo.FindProperty("_font").objectReferenceValue = UiKitSetup.GameFont(true);
            ringSo.ApplyModifiedPropertiesWithoutUndo();

            TMP_Text percent = Label("Percent", textGo.transform, new Vector2(0, 0), new Vector2(240, 80), 56, false, FontStyles.Normal, Starlight);
            TMP_Text proverb = Label("Proverb", textGo.transform, new Vector2(0, -350), new Vector2(1536, 56), 28, false, FontStyles.Italic, new Color(0.96f, 0.93f, 0.82f, 0.9f));
            textGo.SetActive(false);

            CelestialMotion motion = root.AddComponent<CelestialMotion>();
            var so = new SerializedObject(motion);
            so.FindProperty("_player").objectReferenceValue = player;
            so.FindProperty("_hold").objectReferenceValue = hold;
            so.FindProperty("_blend").objectReferenceValue = blend;
            so.FindProperty("_overlay").objectReferenceValue = overlay;
            so.FindProperty("_stage").objectReferenceValue = stage;
            so.FindProperty("_loadingText").objectReferenceValue = textGo.GetComponent<CanvasGroup>();
            so.FindProperty("_ring").objectReferenceValue = ring;
            so.FindProperty("_percent").objectReferenceValue = percent;
            so.FindProperty("_proverb").objectReferenceValue = proverb;
            so.FindProperty("_opening").objectReferenceValue = Clip("Opening");
            so.FindProperty("_eclipse").objectReferenceValue = Clip("Eclipse");
            so.FindProperty("_emberBurn").objectReferenceValue = Clip("EmberBurn");
            so.FindProperty("_iris").objectReferenceValue = Clip("AstrolabeIris");
            so.FindProperty("_loading").objectReferenceValue = Clip("LoadingRitual");
            so.ApplyModifiedPropertiesWithoutUndo();

            foreach (Graphic g in new Graphic[] { stage, hold, blend, overlay }) g.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }

        private static VideoClip Clip(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<VideoClip>(MotionFolder + "/V_Cel_" + name + ".webm");
            if (clip == null) Debug.LogWarning("[Ashes UI] Missing Celestial video V_Cel_" + name);
            return clip;
        }

        private static T Full<T>(string name, Transform parent) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(T));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return go.GetComponent<T>();
        }

        private static TMP_Text Label(string name, Transform parent, Vector2 position, Vector2 size, float fontSize, bool heading, FontStyles style, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var text = go.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = UiKitSetup.GameFont(heading);
            if (font != null) text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = colour;
            text.alignment = TextAlignmentOptions.Center;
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
            var motion = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), scene);
            motion.name = ObjectName;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
