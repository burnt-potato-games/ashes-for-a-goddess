// AI-assisted: Claude Code, 04.12.2026, rebuilds UI_HUD and UI_InteractPrompt in the Celestial look: the goal line with its moon medallion, turning glyph ring, drawing gold rule and glint; key hints as gem buttons; the Suspicion meter with the watching-sun crest and the objective track; the prompt as a diamond keycap and a veil tag (Phase 15 Celestial step 8; kit icons in medallions on the key hints: step 9). Reviewed by: pending.
using Ashes.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Ashes.EditorTools.CelestialUiParts;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; UI &gt; Build Celestial HUD. Rebuilds the children of UI_HUD and UI_InteractPrompt inside the prefabs (the
    /// scenes keep their instances and links). Run Ashes &gt; UI &gt; Generate Celestial HUD Art first (Run does). Safe to run again.
    /// </summary>
    public static class CelestialHudSetup
    {
        public const string HudPath = "Assets/_Project/UI/UI_HUD.prefab";
        public const string PromptPath = "Assets/_Project/UI/UI_InteractPrompt.prefab";
        private const string AstroFolder = Folder + "/Astrolabe";
        private const string Crest = Folder + "/NightSurvived/T_Survived_L2_NsCrest.png";

        [MenuItem("Ashes/UI/Build Celestial HUD")]
        public static void Run()
        {
            CelestialHudArt.Run();
            PrepareImports();
            var ti = AssetImporter.GetAtPath(Crest) as TextureImporter;
            if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.mipmapEnabled))
            {
                ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.mipmapEnabled = false; ti.SaveAndReimport();
            }
            UiKitSetup.MakeFonts();
            BuildHud();
            BuildPrompt();
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes UI] Celestial HUD and interact prompt built.");
        }

        private static void Clear(GameObject root)
        {
            for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
        }

        // ------------------------------------------------------------------ HUD
        private static void BuildHud()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(HudPath);
            Clear(root);
            Vector2 topLeft = new Vector2(0f, 1f);

            // The goal line, top left.
            Image veil = CelestialUiParts.Image(Box("Veil", root.transform, topLeft, topLeft, new Vector2(0, -230), new Vector2(1000, 0)).gameObject, CelestialHudArt.SideFade, UnityEngine.UI.Image.Type.Simple, false);
            veil.color = Color.white;

            Vector2 medal = new Vector2(80f, -78f);
            Image halo = CelestialUiParts.Image(At("Halo", root.transform, topLeft, medal, new Vector2(124, 124)).gameObject, CelestialUiParts.GlyphRing);
            halo.color = new Color(1f, 1f, 1f, 0.6f);
            CelestialUiParts.Image(At("Medallion", root.transform, topLeft, medal, new Vector2(80, 80)).gameObject, Node);
            Image moon = CelestialUiParts.Image(At("Moon", root.transform, topLeft, medal, new Vector2(54, 54)).gameObject, AstroFolder + "/T_Astro_L4MoonPhase4Lit.png");
            moon.preserveAspect = true;

            RectTransform rule = Box("Rule", root.transform, topLeft, topLeft, Vector2.zero, Vector2.zero);
            rule.pivot = new Vector2(0f, 0.5f);
            rule.sizeDelta = new Vector2(600, 82);
            rule.anchoredPosition = new Vector2(128, -82);
            Image ruleImage = CelestialUiParts.Image(rule.gameObject, GoldRule, UnityEngine.UI.Image.Type.Filled);
            ruleImage.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            ruleImage.fillOrigin = 0;
            Image glint = CelestialUiParts.Image(At("Glint", root.transform, topLeft, new Vector2(128, -82), new Vector2(46, 46)).gameObject, GemSparkle);
            glint.rectTransform.localScale = Vector3.zero;

            RectTransform text = Box("Text", root.transform, topLeft, topLeft, new Vector2(142, -150), new Vector2(980, -22));
            CanvasGroup textGroup = text.gameObject.AddComponent<CanvasGroup>();
            textGroup.blocksRaycasts = false;
            TMP_Text timeTag = Label("TimeTag", text, Cinzel, 17, GoldHi, TextAlignmentOptions.BottomLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -48), new Vector2(0, 0), 22f);
            timeTag.fontStyle = FontStyles.UpperCase;
            timeTag.textWrappingMode = TextWrappingModes.NoWrap;
            TMP_Text goal = Label("Goal", text, CormorantItalic, 27, Pale, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(0, -72));
            goal.outlineWidth = 0.12f;
            goal.outlineColor = new Color32(0x07, 0x05, 0x0A, 0xC0);

            GoalLineView view = root.GetComponent<GoalLineView>();
            var moons = new Object[8];
            for (int i = 0; i < 8; i++) moons[i] = Art(AstroFolder + "/T_Astro_L4MoonPhase" + i + "Lit.png");
            Set(view, "_goalText", goal);
            Set(view, "_timeTagText", timeTag);
            Set(view, "_moonImage", moon);
            SetArray(view, "_celestialMoons", moons);
            Set(view, "_rule", ruleImage);
            Set(view, "_glint", glint.rectTransform);
            Set(view, "_textGroup", textGroup);
            Set(view, "_halo", halo.rectTransform);

            // The guards' Suspicion under the goal: the watching-sun crest, a breathing glow, the objective track.
            RectTransform eyeBox = Box("Suspicion", root.transform, topLeft, topLeft, new Vector2(34, -262), new Vector2(540, -170));
            CanvasGroup eyeGroup = eyeBox.gameObject.AddComponent<CanvasGroup>();
            eyeGroup.alpha = 0f; eyeGroup.blocksRaycasts = false; eyeGroup.interactable = false;
            Vector2 left = new Vector2(0f, 0.5f);
            Image glow = Glow(At("Glow", eyeBox, left, new Vector2(46, 0), new Vector2(150, 150)).gameObject);
            Image eye = CelestialUiParts.Image(At("Eye", eyeBox, left, new Vector2(46, 0), new Vector2(92, 92)).gameObject, Crest);
            eye.preserveAspect = true;
            Label("Word", eyeBox, Cinzel, 13, GoldHi, TextAlignmentOptions.BottomLeft, left, new Vector2(1, 0.5f), new Vector2(104, 8), new Vector2(0, 34), 26f).text = "SUSPICION";
            RectTransform track = Box("Track", eyeBox, left, left, new Vector2(94, -38), new Vector2(434, 18));
            CelestialUiParts.Image(track.gameObject, TrackEmpty);
            Image fill = CelestialUiParts.Image(Box("Fill", track, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject, TrackFill, UnityEngine.UI.Image.Type.Filled);
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;
            SuspicionView suspicion = eyeBox.gameObject.AddComponent<SuspicionView>();
            Set(suspicion, "_group", eyeGroup);
            Set(suspicion, "_icon", eye);
            Set(suspicion, "_fill", fill);
            Set(suspicion, "_calm", Art(Crest));
            Set(suspicion, "_alert", Art(Crest));
            Set(suspicion, "_glow", glow);

            // Key hints, top right: gem buttons (the pause menu's items) that do what the key does.
            Hint(root.transform, "JournalHint", "TAB", "Journal", "Scroll", KeyHintButton.HintAction.Journal, 0);
            Hint(root.transform, "MapHint", "M", "Palace Map", "Coin", KeyHintButton.HintAction.Map, 1);

            PrefabUtility.SaveAsPrefabAsset(root, HudPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void Hint(Transform parent, string name, string key, string verb, string icon, KeyHintButton.HintAction action, int row)
        {
            Button button = GemButton(name, parent, "<color=#F2CF86><size=72%><cspace=0.2em>" + key + "</cspace></size></color>   " + verb,
                Cormorant, 21, true, false, false, out TMP_Text label, 50f);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = new Vector2(276, 58);
            // The kit icon in its medallion on the left (step 9), the label after it.
            IconMedallion("Icon", button.transform, new Vector2(0f, 0.5f), new Vector2(30f, 0f), 54f, icon);
            label.rectTransform.offsetMin = new Vector2(64f, label.rectTransform.offsetMin.y);
            // Merve 05.12: side by side, the Map (M) to the left of the Journal (TAB).
            rect.anchoredPosition = new Vector2(-34 - row * 290, -30);
            KeyHintButton hint = button.gameObject.AddComponent<KeyHintButton>();
            var so = new SerializedObject(hint);
            so.FindProperty("_action").enumValueIndex = (int)action;
            so.ApplyModifiedPropertiesWithoutUndo();
            RiseIn(button.gameObject, 0.3f + 0.12f * row, new Vector2(24f, 0f), 0.6f);
        }

        // ------------------------------------------------------------------ interact prompt
        private static void BuildPrompt()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PromptPath);
            Clear(root);
            var rootRect = (RectTransform)root.transform;
            rootRect.sizeDelta = new Vector2(220f, 64f); // the size the scenes keep as an instance override
            root.transform.localScale = Vector3.one * 0.005f; // 220 px = 1.1 m wide

            RectTransform panel = Box("Panel", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            CanvasGroup group = panel.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.alpha = 0f;

            Frame(Box("Tag", panel, Vector2.zero, Vector2.one, new Vector2(34, 10), new Vector2(0, -10)).gameObject, 0.95f).pixelsPerUnitMultiplier = 2.2f; // the frame's border at this small size
            TMP_Text label = Label("Label", panel, Cormorant, 19, Pale, TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.one, new Vector2(76, 10), new Vector2(-14, -10));
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true; label.fontSizeMin = 12; label.fontSizeMax = 19;
            label.text = "Talk";

            Vector2 left = new Vector2(0f, 0.5f);
            RectTransform keycap = At("Keycap", panel, left, new Vector2(36, 0), new Vector2(64, 64));
            CelestialUiParts.Image(keycap.gameObject, Badge);
            TMP_Text key = Label("Key", keycap, Cinzel, 20, GoldHi, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, 2));
            key.fontStyle = FontStyles.Bold;
            key.text = InteractPromptView.Key;
            Image sparkle = CelestialUiParts.Image(At("Sparkle", panel, left, new Vector2(36, 0), new Vector2(76, 76)).gameObject, GemSparkle);
            sparkle.rectTransform.localScale = Vector3.zero;

            InteractPromptView view = root.GetComponent<InteractPromptView>();
            Set(view, "_panel", panel.gameObject);
            Set(view, "_label", label);
            Set(view, "_keyText", key);
            Set(view, "_group", group);
            Set(view, "_keycap", keycap);
            Set(view, "_sparkle", sparkle.rectTransform);
            panel.gameObject.SetActive(false);

            PrefabUtility.SaveAsPrefabAsset(root, PromptPath);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}

namespace Ashes.EditorTools
{
    /// <summary>Ashes &gt; UI &gt; Build Celestial Everyday UI: the HUD and prompt, the conversation, the dance screen, the notice and the journal book in one go.</summary>
    public static class CelestialEverydaySetup
    {
        [MenuItem("Ashes/UI/Build Celestial Everyday UI (HUD, Prompt, Conversation, Dance, Notice, Journal Book)")]
        public static void RunAll()
        {
            if (!Application.isBatchMode && !UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CelestialHudSetup.Run();
            CelestialConversationSetup.Run();
            CelestialDanceSetup.Run();
            CelestialNoticeSetup.Run();        // the kit icons on its blank badges (step 9)
            CelestialBookJournalSetup.Run();   // the journal book (step 9)
        }
    }
}
