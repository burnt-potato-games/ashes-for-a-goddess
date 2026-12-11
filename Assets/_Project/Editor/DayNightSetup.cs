// AI-assisted: Claude Code, 22.11.2026, one-click Phase 8 setup: flow prefabs, night Volume profile, HUD goal line, chapter card, title menu, Test scene wiring (Phase 8; readable night HUD, card without the verse gap: Phase 8 fix; Settings button on the title: Phase 15, 04.12.2026). Reviewed by: pending.
// 11.12.2026: repo cleanup, the Test scene was removed; the Test scene step now logs a warning and skips.
using Ashes.Core;
using Ashes.Gameplay;
using Ashes.Level;
using Ashes.Player;
using Ashes.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes > Setup > Phase 8 Day Night Flow: builds the prefabs and wires the Test and Title scenes (saved).
    /// Ashes > Level > Add Day Night Flow To Open Scene: the same objects in the open scene (e.g. Palace),
    /// marked as changed but not saved, so the level designer checks and saves it herself.
    /// Safe to run again: old flow objects are replaced, spawn points that exist are kept.
    /// </summary>
    public static class DayNightSetup
    {
        private const string GameplayFolder = "Assets/_Project/Prefabs/Gameplay";
        private const string UiFolder = "Assets/_Project/UI";
        private const string NightProfilePath = "Assets/_Project/Settings/URP/VP_Night.asset";
        private const string TestScenePath = "Assets/_Project/Scenes/Test.unity";
        private const string TitleScenePath = "Assets/_Project/Scenes/Title.unity";

        private const string FlowName = "DayNight";
        private const string HudName = "UI_HUD";
        private const string CardName = "UI_ChapterCard";
        private const string TitleMenuName = "UI_TitleMenu";

        public static string GameManagerPath => GameplayFolder + "/P_GameManager.prefab";
        public static string NpcSpawnPath => GameplayFolder + "/P_NPCSpawnPoint.prefab";
        public static string PlayerSpawnPath => GameplayFolder + "/P_PlayerSpawnPoint.prefab";
        public static string RestrictedZonePath => GameplayFolder + "/P_RestrictedZone.prefab";
        public static string PhaseTriggerPath => GameplayFolder + "/P_PhaseTrigger.prefab";
        public static string HudPath => UiFolder + "/UI_HUD.prefab";
        public static string CardPath => UiFolder + "/UI_ChapterCard.prefab";
        public static string TitleMenuPath => UiFolder + "/UI_TitleMenu.prefab";

        // Tokens from Docs/Design/design.md 1.1.
        private static readonly Color CorePrimary = new Color32(0xC9, 0xA2, 0x5B, 0xFF);    // Old gold
        private static readonly Color CoreSecondary = new Color32(0x6B, 0x1E, 0x2E, 0xFF);  // Burgundy
        private static readonly Color CoreBackground = new Color32(0x2A, 0x14, 0x26, 0xE6); // Night plum
        private static readonly Color CoreText = new Color32(0xF1, 0xE3, 0xC8, 0xFF);       // Moon cream

        [MenuItem("Ashes/Setup/Phase 8 Day Night Flow")]
        public static void Run()
        {
            BuildAssets();
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("[Ashes Setup] Scenes not changed: the open scene was not saved.");
                return;
            }
            bool hasTest = AssetDatabase.LoadAssetAtPath<SceneAsset>(TestScenePath) != null;
            if (hasTest)
            {
                Scene test = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
                AddFlowToScene(test, true);
                EditorSceneManager.SaveScene(test);
            }
            else
            {
                Debug.LogWarning("[Ashes Setup] Test scene step skipped: " + TestScenePath + " was removed (11.12.2026).");
            }
            Scene title = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);
            AddTitleMenu(title);
            EditorSceneManager.SaveScene(title);
            if (hasTest) EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
            Debug.Log("[Ashes Setup] Phase 8 ready: prefabs in " + GameplayFolder + " and " + UiFolder + ", Test and Title scenes wired.");
        }

        [MenuItem("Ashes/Level/Add Day Night Flow To Open Scene")]
        public static void AddToOpenScene()
        {
            BuildAssets();
            Scene scene = SceneManager.GetActiveScene();
            AddFlowToScene(scene, scene.path == TestScenePath);
            Debug.Log("[Ashes Setup] Day/night flow added to " + scene.name + ". Check the spawn points and the King's Chamber box, then save the scene.");
        }

        /// <summary>Prefabs, UI prefabs and the night Volume profile (rebuilt each run).</summary>
        public static void BuildAssets()
        {
            EnsureFolder(GameplayFolder);
            EnsureFolder(UiFolder);
            NightProfile();

            var manager = new GameObject("P_GameManager");
            manager.AddComponent<GameManager>();
            Save(manager, GameManagerPath);

            var npcSpawn = new GameObject("P_NPCSpawnPoint");
            npcSpawn.AddComponent<NPCSpawnPoint>();
            Save(npcSpawn, NpcSpawnPath);

            var playerSpawn = new GameObject("P_PlayerSpawnPoint");
            playerSpawn.AddComponent<PlayerSpawnPoint>();
            Save(playerSpawn, PlayerSpawnPath);

            var zone = new GameObject("P_RestrictedZone");
            var box = zone.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(10f, 4f, 10f);
            box.center = new Vector3(0f, 2f, 0f);
            zone.AddComponent<RestrictedZone>();
            Save(zone, RestrictedZonePath);

            var trigger = new GameObject("P_PhaseTrigger");
            var triggerBox = trigger.AddComponent<BoxCollider>();
            triggerBox.isTrigger = true;
            triggerBox.size = new Vector3(1f, 2f, 1f);
            triggerBox.center = new Vector3(0f, 1f, 0f);
            trigger.AddComponent<PhaseTrigger>();
            Save(trigger, PhaseTriggerPath);

            Save(BuildHud(), HudPath);
            Save(BuildCard(), CardPath);
            Save(BuildTitleMenu(), TitleMenuPath);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Adds GameManager, DayNightManager, night Volume, bell, HUD, chapter card, Sahra's spawn and NPC spawn points.</summary>
        public static void AddFlowToScene(Scene scene, bool placeholderTriggers)
        {
            foreach (GameObject old in scene.GetRootGameObjects())
            {
                if (old.name == FlowName || old.name == HudName || old.name == CardName) Object.DestroyImmediate(old);
            }

            var flow = new GameObject(FlowName);
            SceneManager.MoveGameObjectToScene(flow, scene);
            DayNightManager manager = flow.AddComponent<DayNightManager>();

            var volumeGo = new GameObject("NightVolume");
            volumeGo.transform.SetParent(flow.transform, false);
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.weight = 0f;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(NightProfilePath);

            var bellGo = new GameObject("NightfallBell (MISSING: bell sound)");
            bellGo.transform.SetParent(flow.transform, false);
            var bell = bellGo.AddComponent<AudioSource>();
            bell.playOnAwake = false;
            bell.spatialBlend = 0.6f;
            bell.maxDistance = 80f;

            PlayerMovement sahra = Object.FindFirstObjectByType<PlayerMovement>();
            Light sun = RenderSettings.sun;
            if (sun == null)
            {
                foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    if (light.type == LightType.Directional) { sun = light; break; }
                }
            }
            var so = new SerializedObject(manager);
            so.FindProperty("_player").objectReferenceValue = sahra;
            so.FindProperty("_sun").objectReferenceValue = sun;
            so.FindProperty("_nightVolume").objectReferenceValue = volume;
            so.FindProperty("_bell").objectReferenceValue = bell;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (Object.FindFirstObjectByType<GameManager>() == null)
            {
                var gm = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GameManagerPath), scene);
                gm.transform.SetParent(null);
            }

            var spawns = Group(scene, "SpawnPoints");
            if (Object.FindFirstObjectByType<PlayerSpawnPoint>() == null && sahra != null)
            {
                var spawn = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerSpawnPath), scene);
                spawn.name = "PlayerSpawn_DancersQuarters";
                spawn.transform.SetParent(spawns, false);
                spawn.transform.SetPositionAndRotation(sahra.transform.position, Quaternion.Euler(0f, sahra.transform.eulerAngles.y, 0f));
            }
            AddNpcSpawnPoints(scene, spawns);

            if (placeholderTriggers && sahra != null)
            {
                Vector3 ahead = sahra.transform.position + sahra.transform.right * 2.5f;
                Trigger(scene, flow.transform, "GoToPerform", ahead, PhaseTrigger.TriggerMode.PressE, "Go to perform", DayPhase.Day);
                Trigger(scene, flow.transform, "FinishDance (placeholder, Phase 11)", ahead, PhaseTrigger.TriggerMode.PressE, "Finish the dance (placeholder)", DayPhase.Night);
            }

            EnsureEventSystem(scene);
            var hud = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HudPath), scene);
            hud.name = HudName;
            var card = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CardPath), scene);
            card.name = CardName;
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static void AddTitleMenu(Scene scene)
        {
            foreach (GameObject old in scene.GetRootGameObjects())
            {
                if (old.name == TitleMenuName) Object.DestroyImmediate(old);
            }
            GameManager existing = Object.FindFirstObjectByType<GameManager>();
            if (existing == null)
            {
                var gm = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GameManagerPath), scene);
                existing = gm.GetComponent<GameManager>();
            }
            var so = new SerializedObject(existing);
            so.FindProperty("_startMode").enumValueIndex = (int)StartMode.WaitForTitle;
            so.ApplyModifiedPropertiesWithoutUndo();
            EnsureEventSystem(scene);
            var menu = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(TitleMenuPath), scene);
            menu.name = TitleMenuName;
            EditorSceneManager.MarkSceneDirty(scene);
        }

        // One spawn point per talkable character where it stands now: Chapter 1, every phase.
        private static void AddNpcSpawnPoints(Scene scene, Transform parent)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(NpcSpawnPath);
            NPCSpawnPoint[] existing = Object.FindObjectsByType<NPCSpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (TalkableNPC npc in Object.FindObjectsByType<TalkableNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                bool hasPoint = false;
                foreach (NPCSpawnPoint point in existing) hasPoint |= point.Character == npc.gameObject;
                if (hasPoint) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                go.name = "Spawn_" + npc.CharacterId + "_Ch1";
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(npc.transform.position, Quaternion.Euler(0f, npc.transform.eulerAngles.y, 0f));
                NPCSpawnPoint spawn = go.GetComponent<NPCSpawnPoint>();
                var so = new SerializedObject(spawn);
                so.FindProperty("_character").objectReferenceValue = npc.gameObject;
                so.FindProperty("_fromChapter").intValue = 1;
                so.FindProperty("_toChapter").intValue = 1;
                so.FindProperty("_phases").intValue = (int)DayPhaseMask.All;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void Trigger(Scene scene, Transform parent, string name, Vector3 position, PhaseTrigger.TriggerMode mode, string prompt, DayPhase phase)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PhaseTriggerPath), scene);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var so = new SerializedObject(go.GetComponent<PhaseTrigger>());
            so.FindProperty("_mode").enumValueIndex = (int)mode;
            so.FindProperty("_prompt").stringValue = prompt;
            so.FindProperty("_phase").enumValueIndex = (int)phase;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform Group(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name) return root.transform;
            }
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go.transform;
        }

        private static void NightProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(NightProfilePath);
            if (profile != null) return; // keep the team's tweaks
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, NightProfilePath);
            ColorAdjustments colour = profile.Add<ColorAdjustments>(true);
            colour.postExposure.Override(-0.1f);
            colour.saturation.Override(-15f);
            colour.colorFilter.Override(new Color(0.78f, 0.8f, 1f));
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.3f);
            vignette.color.Override(new Color32(0x2A, 0x14, 0x26, 0xFF));
            foreach (VolumeComponent component in profile.components)
            {
                component.name = component.GetType().Name;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
        }

        private static GameObject BuildHud()
        {
            GameObject root = Canvas("UI_HUD", 5);
            GoalLineView view = root.AddComponent<GoalLineView>();
            // Night plum backing so the goal and the "Night 1" tag stay readable on the dark night palace.
            var backing = new GameObject("GoalBacking", typeof(RectTransform), typeof(Image));
            backing.transform.SetParent(root.transform, false);
            var backingRect = backing.GetComponent<RectTransform>();
            backingRect.anchorMin = backingRect.anchorMax = new Vector2(0, 1);
            backingRect.offsetMin = new Vector2(40, -130);
            backingRect.offsetMax = new Vector2(1120, -26);
            backing.GetComponent<Image>().color = new Color32(0x2A, 0x14, 0x26, 0xB3);
            backing.GetComponent<Image>().raycastTarget = false;
            TMP_Text tag = Text("TimeTag", root.transform, new Vector2(0, 1), new Vector2(60, -70), new Vector2(700, -36), 22, FontStyles.Bold, CorePrimary);
            TMP_Text goal = Text("Goal", root.transform, new Vector2(0, 1), new Vector2(60, -118), new Vector2(1100, -72), 28, FontStyles.Italic, CoreText);
            var so = new SerializedObject(view);
            so.FindProperty("_goalText").objectReferenceValue = goal;
            so.FindProperty("_timeTagText").objectReferenceValue = tag;
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static GameObject BuildCard()
        {
            GameObject root = Canvas("UI_ChapterCard", 20);
            root.AddComponent<CanvasGroup>();
            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(1200, 360);
            panel.GetComponent<Image>().color = CoreBackground;
            var outline = panel.AddComponent<Outline>();
            outline.effectColor = CorePrimary;
            outline.effectDistance = new Vector2(3, -3);
            TMP_Text heading = Centered("Heading", panel.transform, 110, 46, FontStyles.Bold, CorePrimary);
            TMP_Text verse = Centered("Verse", panel.transform, 20, 28, FontStyles.Italic, CoreText);
            TMP_Text question = Centered("Question", panel.transform, -100, 32, FontStyles.Normal, CoreText);
            // A layout group closes the gap when the verse is empty (ChapterCardView hides it).
            var layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 50, 50);
            layout.spacing = 24f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            panel.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ChapterCardView view = root.AddComponent<ChapterCardView>();
            var so = new SerializedObject(view);
            so.FindProperty("_headingText").objectReferenceValue = heading;
            so.FindProperty("_verseText").objectReferenceValue = verse;
            so.FindProperty("_questionText").objectReferenceValue = question;
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static GameObject BuildTitleMenu()
        {
            GameObject root = Canvas("UI_TitleMenu", 0);
            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(root.transform, false);
            var rect = background.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            background.GetComponent<Image>().color = new Color32(0x2A, 0x14, 0x26, 0xFF);
            TMP_Text title = Centered("Title", root.transform, 260, 72, FontStyles.Bold, CorePrimary);
            title.text = "Ashes for a Goddess";
            var resources = new TMP_DefaultControls.Resources();
            Button newGame = TitleButton(resources, root.transform, "NewGame", "New Game", 40);
            Button continueGame = TitleButton(resources, root.transform, "Continue", "Continue", -50);
            Button settings = TitleButton(resources, root.transform, "Settings", "Settings", -140);
            Button quit = TitleButton(resources, root.transform, "Quit", "Quit", -230);
            TitleMenu menu = root.AddComponent<TitleMenu>();
            var so = new SerializedObject(menu);
            so.FindProperty("_newGameButton").objectReferenceValue = newGame;
            so.FindProperty("_continueButton").objectReferenceValue = continueGame;
            so.FindProperty("_settingsButton").objectReferenceValue = settings; // opens UI_PauseMenu's Settings page (Phase 15)
            so.FindProperty("_quitButton").objectReferenceValue = quit;
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static Button TitleButton(TMP_DefaultControls.Resources resources, Transform parent, string name, string label, float y)
        {
            GameObject go = TMP_DefaultControls.CreateButton(resources);
            go.name = name;
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(420, 70);
            rect.anchoredPosition = new Vector2(0, y);
            go.GetComponent<Image>().color = CoreSecondary;
            TMP_Text text = go.GetComponentInChildren<TMP_Text>();
            text.text = label;
            text.color = CoreText;
            text.fontSize = 30;
            return go.GetComponent<Button>();
        }

        private static GameObject Canvas(string name, int order)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return root;
        }

        // Top-left anchored text box in 1920×1080 reference pixels.
        private static TMP_Text Text(string name, Transform parent, Vector2 anchor, Vector2 offsetMin, Vector2 offsetMax, float size, FontStyles style, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            var text = go.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.fontStyle = style;
            text.color = colour;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.text = "";
            return text;
        }

        private static TMP_Text Centered(string name, Transform parent, float y, float size, FontStyles style, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(1120, 90);
            rect.anchoredPosition = new Vector2(0, y);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.fontStyle = style;
            text.color = colour;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.text = "";
            return text;
        }

        private static void EnsureEventSystem(Scene scene)
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            SceneManager.MoveGameObjectToScene(eventSystem, scene);
        }

        private static void Save(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
