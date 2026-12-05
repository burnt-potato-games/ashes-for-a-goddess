// AI-assisted: Claude Code, 04.12.2026, builds the Celestial dance screen UI_Dance (veil board, night and title, drawing rule, star-gold lane threads, ring targets with glow and sparkle, gem notes, gold bursts) and points the Palace's DanceMinigame at it (Phase 15 Celestial step 8). Reviewed by: pending.
using Ashes.Gameplay;
using Ashes.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Ashes.EditorTools.CelestialUiParts;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; UI &gt; Build Celestial Dance Screen. Makes UI/UI_Dance.prefab and sets it on the Palace's DanceMinigame
    /// (_screenPrefab); without it the dance keeps its plain screen. Safe to run again.
    /// </summary>
    public static class CelestialDanceSetup
    {
        public const string PrefabPath = "Assets/_Project/UI/UI_Dance.prefab";
        private const string PalacePath = "Assets/_Project/Scenes/Palace.unity";
        private static readonly string[] Arrows = { "←", "↑", "↓", "→" };

        [MenuItem("Ashes/UI/Build Celestial Dance Screen")]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<Sprite>(CelestialHudArt.LaneGlow) == null) CelestialHudArt.Run();
            PrepareImports();
            UiKitSetup.MakeFonts();
            DanceScreenView prefab = Build();
            Wire(prefab);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes UI] Celestial dance screen built (UI_Dance) and set on the Palace's DanceMinigame.");
        }

        private static DanceScreenView Build()
        {
            var root = new GameObject("UI_Dance", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            DanceScreenView view = root.AddComponent<DanceScreenView>();
            Vector2 mid = new Vector2(0.5f, 0.5f);

            RectTransform board = At("Board", root.transform, mid, Vector2.zero, new Vector2(4 * DanceScreenView.LaneWidth + 112, 990));
            CanvasGroup boardGroup = board.gameObject.AddComponent<CanvasGroup>();
            boardGroup.blocksRaycasts = false;
            Frame(Box("Frame", board, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject, 0.9f);
            Glow(At("TopGlow", board, new Vector2(0.5f, 1f), new Vector2(0, -120), new Vector2(560, 300)).gameObject, 0.16f);

            TMP_Text night = Label("Night", board, Cinzel, 15, GoldHi, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-260, -78), new Vector2(260, -46), 30f);
            night.text = "NIGHT I";
            TMP_Text title = Label("Title", board, Deco, 36, GoldHi, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-300, -132), new Vector2(300, -76), 2f);
            title.text = "The King's Dance";
            RectTransform rule = At("Rule", board, new Vector2(0.5f, 1f), new Vector2(0, -146), new Vector2(480, 66));
            Image ruleImage = CelestialUiParts.Image(rule.gameObject, GoldRule, UnityEngine.UI.Image.Type.Filled);
            ruleImage.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            TMP_Text score = Label("Score", board, Cinzel, 20, Pale, TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-120, -196), new Vector2(120, -164), 10f);

            RectTransform lanes = At("Lanes", board, mid, Vector2.zero, new Vector2(4 * DanceScreenView.LaneWidth, 900));
            TMP_FontAsset arrowFont = TMP_Settings.defaultFontAsset;
            var laneLines = new RectTransform[4];
            var targets = new RectTransform[4];
            var glows = new Image[4];
            var sparkles = new RectTransform[4];
            float top = DanceScreenView.TopLineY + 40f, bottom = DanceScreenView.HitLineY - 70f;
            for (int i = 0; i < 4; i++)
            {
                RectTransform line = At("Lane" + (i + 1), lanes, mid, new Vector2(DanceScreenView.LaneX(i + 1), top), new Vector2(44, top - bottom));
                line.pivot = new Vector2(0.5f, 1f);
                line.anchoredPosition = new Vector2(DanceScreenView.LaneX(i + 1), top);
                CelestialUiParts.Image(line.gameObject, CelestialHudArt.LaneGlow, UnityEngine.UI.Image.Type.Simple, false).color = new Color(1f, 1f, 1f, 0.55f);
                laneLines[i] = line;
            }
            CelestialUiParts.Image(At("HitLine", lanes, mid, new Vector2(0, DanceScreenView.HitLineY), new Vector2(4 * DanceScreenView.LaneWidth + 70, 70)).gameObject, GoldRule);
            for (int i = 0; i < 4; i++)
            {
                Vector2 at = new Vector2(DanceScreenView.LaneX(i + 1), DanceScreenView.HitLineY);
                glows[i] = Glow(At("Glow" + (i + 1), lanes, mid, at, new Vector2(230, 230)).gameObject);
                RectTransform target = At("Target" + (i + 1), lanes, mid, at, new Vector2(112, 112));
                CelestialUiParts.Image(target.gameObject, Node);
                TMP_Text arrow = Label("Arrow", target, null, 34, GoldHi, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                if (arrowFont != null) arrow.font = arrowFont;
                arrow.fontStyle = FontStyles.Bold;
                arrow.text = Arrows[i];
                targets[i] = target;
            }
            for (int i = 0; i < 4; i++)
            {
                Vector2 at = new Vector2(DanceScreenView.LaneX(i + 1), DanceScreenView.HitLineY);
                Image sparkle = CelestialUiParts.Image(At("Sparkle" + (i + 1), lanes, mid, at, new Vector2(170, 170)).gameObject, GemSparkle);
                sparkle.rectTransform.localScale = Vector3.zero;
                sparkles[i] = sparkle.rectTransform;
            }

            RectTransform fx = At("Particles", root.transform, mid, Vector2.zero, new Vector2(1920, 1080));
            CelestialParticles particles = fx.gameObject.AddComponent<CelestialParticles>();
            var pSo = new SerializedObject(particles);
            pSo.FindProperty("_gold").objectReferenceValue = Art(ParticleFolder + "/T_Particle_Glow_Gold_64.png");
            pSo.FindProperty("_star").objectReferenceValue = Art(ParticleFolder + "/T_Particle_Glow_Star_64.png");
            pSo.FindProperty("_ember").objectReferenceValue = Art(ParticleFolder + "/T_Particle_Glow_Ember_64.png");
            pSo.FindProperty("_rose").objectReferenceValue = Art(ParticleFolder + "/T_Particle_Glow_Rose_64.png");
            pSo.FindProperty("_additive").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/UI/M_UI_Additive.mat");
            pSo.FindProperty("_maxParticles").intValue = 200;
            pSo.ApplyModifiedPropertiesWithoutUndo();

            Set(view, "_board", boardGroup);
            Set(view, "_lanes", lanes);
            SetArray(view, "_laneLines", laneLines);
            SetArray(view, "_targets", targets);
            SetArray(view, "_targetGlows", glows);
            SetArray(view, "_targetSparkles", sparkles);
            Set(view, "_headerRule", ruleImage);
            Set(view, "_nightText", night);
            Set(view, "_scoreText", score);
            Set(view, "_particles", particles);
            Set(view, "_noteSprite", Art(GemNormal));
            Set(view, "_noteLitSprite", Art(GemSelected));
            Set(view, "_arrowFont", arrowFont);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return saved.GetComponent<DanceScreenView>();
        }

        // Sets the screen on the Palace's DanceMinigame (the only scene with a dance).
        private static void Wire(DanceScreenView built)
        {
            Scene scene = EditorSceneManager.OpenScene(PalacePath, OpenSceneMode.Single);
            // Opening a scene unloads unreferenced assets: load the prefab again by path after it.
            DanceScreenView prefab = AssetDatabase.LoadAssetAtPath<DanceScreenView>(PrefabPath);
            if (prefab == null) { Debug.LogError("[Ashes UI] UI_Dance has no DanceScreenView; the dance keeps its plain screen."); return; }
            int wired = 0;
            foreach (DanceMinigame dance in Object.FindObjectsByType<DanceMinigame>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(dance);
                so.FindProperty("_screenPrefab").objectReferenceValue = prefab;
                so.ApplyModifiedPropertiesWithoutUndo();
                wired++;
            }
            if (wired == 0) { Debug.LogWarning("[Ashes UI] No DanceMinigame in Palace (Ashes > Level > Add Dance Stage first)."); return; }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
