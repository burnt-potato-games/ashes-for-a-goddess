// AI-assisted: Codex, 18.12.2026, verify independent Display navigation. Reviewer: pending.
// AI-assisted: Claude Code, 04.12.2026, Play Mode tests for the Celestial pause menu: Esc freezes and resumes the game, pages, Settings values, Title Settings-only mode; optional screenshots (Phase 15). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, the AI choice sits on its own Settings tab. Reviewed by: pending.
// AI-assisted: Codex, 18.12.2026, graphics navigation and exploration input regression checks. Reviewer: pending.
#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using Ashes.Core;
using Ashes.Dialogue;
using Ashes.Player;
using Ashes.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Ashes.Tests
{
    /// <summary>
    /// Needs UI_PauseMenu (Ashes > UI > Build Celestial Pause Menu). Set the environment variable ASHES_SHOT_DIR to a folder
    /// to also save 1920×1080 screenshots of each page.
    /// </summary>
    public class PauseMenuPlayModeTests
    {
        private const string PrefabPath = "Assets/_Project/UI/UI_PauseMenu.prefab";
        private string _saveFolder;
        private float _volumeBefore;
        private AIMode _modeBefore;
        private GameObject _scene;

        [SetUp]
        public void SetUp()
        {
            _volumeBefore = GameSettings.Volume;
            _modeBefore = GameSettings.AIMode;
            _saveFolder = Path.Combine(Path.GetTempPath(), "AshesPause_" + System.Guid.NewGuid().ToString("N"));
            _scene = new GameObject("PauseTestRoot");
        }

        [TearDown]
        public void TearDown()
        {
            GameSettings.Volume = _volumeBefore;
            GameSettings.AIMode = _modeBefore;
            GameSettings.Save();
            Time.timeScale = 1f;
            AudioListener.pause = false;
            foreach (PauseMenu menu in Object.FindObjectsByType<PauseMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.Destroy(menu.gameObject);
            if (GameManager.Instance != null) Object.Destroy(GameManager.Instance.gameObject);
            if (_scene != null) Object.Destroy(_scene);
            if (Directory.Exists(_saveFolder)) Directory.Delete(_saveFolder, true);
        }

        private PlayerInputRouter MakeRouter()
        {
            var go = new GameObject("Router");
            go.SetActive(false);
            go.transform.SetParent(_scene.transform);
            var router = go.AddComponent<PlayerInputRouter>();
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Input/IA_Ashes.inputactions");
            typeof(PlayerInputRouter).GetField("_actions", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(router, asset);
            go.SetActive(true);
            return router;
        }

        private PauseMenu MakeMenu(bool settingsOnly)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, "Run Ashes > UI > Build Celestial Pause Menu first.");
            var holder = new GameObject("Holder");
            holder.SetActive(false);
            GameObject instance = Object.Instantiate(prefab, holder.transform);
            PauseMenu menu = instance.GetComponent<PauseMenu>();
            typeof(PauseMenu).GetField("_settingsOnly", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(menu, settingsOnly);
            instance.transform.SetParent(null);
            Object.Destroy(holder);
            return menu;
        }

        private void MakeGame()
        {
            var gm = new GameObject("P_GameManager").AddComponent<GameManager>();
            gm.Mode = StartMode.NewGame;
            gm.UseSaveFolder(_saveFolder);
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.transform.SetParent(_scene.transform);
        }

        private static IEnumerator Realtime(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static CrescentMenuItem[] VisibleItems(PauseMenu menu)
        {
            var list = new System.Collections.Generic.List<CrescentMenuItem>();
            foreach (CrescentMenuItem item in menu.GetComponentsInChildren<CrescentMenuItem>(false)) list.Add(item);
            return list.ToArray();
        }

        private static string Title(PauseMenu menu)
        {
            foreach (TMP_Text t in menu.GetComponentsInChildren<TMP_Text>(false)) if (t.name == "Title") return t.text;
            return null;
        }

        [UnityTest]
        public IEnumerator Esc_FreezesTheGame_ShowsTheCrescent_AndResumeGivesItBack()
        {
            MakeGame();
            PlayerInputRouter router = MakeRouter();
            PauseMenu menu = MakeMenu(false);
            yield return null; // Start: chapter 1 begins
            Assert.AreEqual(InputMode.Exploration, router.Mode);

            // Esc as the player presses it: the router's Pause event.
            typeof(PlayerInputRouter).GetMethod("OnPause", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(router, new object[] { default(InputAction.CallbackContext) });
            yield return Realtime(0.7f);
            Assert.IsTrue(menu.IsOpen);
            Assert.AreEqual(0f, Time.timeScale, "frozen");
            Assert.IsTrue(AudioListener.pause);
            Assert.AreEqual(InputMode.None, router.Mode, "gameplay input off while paused");
            Assert.AreEqual("PAUSED", Title(menu));
            CrescentMenuItem[] items = VisibleItems(menu);
            Assert.AreEqual(4, items.Length);
            Assert.AreEqual("Resume", items[0].Text);
            Assert.AreEqual("Quit to Title", items[3].Text);
            Assert.IsTrue(items[2].Interactable, "Restart Chapter works outside conversations");
            yield return Shot(menu, "Pause_1_Main");

            items[1].Button.onClick.Invoke(); // Settings
            yield return Realtime(0.3f);
            Assert.AreEqual("SETTINGS", Title(menu));
            Slider slider = menu.GetComponentInChildren<Slider>(false);
            Assert.IsNotNull(slider);
            slider.value = 0.35f;
            Assert.AreEqual(0.35f, GameSettings.Volume, 1e-4f);
            Assert.AreEqual(0.35f, AudioListener.volume, 1e-4f);
            yield return Shot(menu, "Pause_2_Settings");
            SettingsTabs tabs = menu.GetComponentInChildren<SettingsTabs>(true);
            Assert.IsNotNull(tabs, "the Settings page has its tabs");
            Assert.AreEqual(4, tabs.Controls().Count - 1, "Audio: master, music, sound effects, voices");
            tabs.Show(SettingsTab.Graphics, true);
            Assert.IsFalse(tabs.Controls().Exists(control => control.name == "BorderlessFullscreen"));
            yield return Shot(menu, "Pause_2b_Graphics");
            tabs.Show(SettingsTab.Display, true);
            Assert.IsTrue(tabs.Controls().Exists(control => control.name == "BorderlessFullscreen"));
            yield return Shot(menu, "Pause_Display");
            tabs.Show(SettingsTab.AI, true);
            yield return Shot(menu, "Pause_2c_AI");
            tabs.Show(SettingsTab.Audio, false);

            menu.Back();
            yield return null;
            Assert.AreEqual("PAUSED", Title(menu), "Esc on a page goes back to the main page");
            VisibleItems(menu)[3].Button.onClick.Invoke(); // Quit to Title → confirm
            yield return Realtime(0.3f);
            Assert.AreEqual("LEAVE?", Title(menu));
            Assert.AreEqual(2, VisibleItems(menu).Length);
            yield return Shot(menu, "Pause_3_ConfirmQuit");
            menu.Back();
            yield return null;

            menu.Back(); // resume
            yield return Realtime(0.8f);
            Assert.IsFalse(menu.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(AudioListener.pause);
            Assert.AreEqual(InputMode.Exploration, router.Mode);
        }

        [UnityTest]
        public IEnumerator AIMode_ChosenInSettings_IsSavedAndShownInTheStatusLine()
        {
            MakeGame();
            MakeRouter();
            PauseMenu menu = MakeMenu(false);
            yield return null;
            menu.Open();
            yield return Realtime(0.6f);
            VisibleItems(menu)[1].Button.onClick.Invoke();
            yield return null;
            menu.GetComponentInChildren<SettingsTabs>(true).Show(SettingsTab.AI, false); // the AI choice has its own tab (15.12)
            Button offline = null;
            foreach (Button b in menu.GetComponentsInChildren<Button>(false)) if (b.name == "Offline") offline = b;
            Assert.IsNotNull(offline);
            offline.onClick.Invoke();
            Assert.AreEqual(AIMode.Offline, GameSettings.AIMode);
            Assert.AreEqual(AIMode.Offline, (AIMode)PlayerPrefs.GetInt(GameSettings.AIModeKey));
            TMP_Text status = null;
            foreach (TMP_Text t in menu.GetComponentsInChildren<TMP_Text>(false)) if (t.name == "Status") status = t;
            Assert.AreEqual("AI: offline, pre-written dialogue", status.text);
        }

        [UnityTest]
        public IEnumerator LongCount_ShowsTheChaptersNight_Cells_AndMoon()
        {
            MakeGame();
            MakeRouter();
            PauseMenu menu = MakeMenu(false);
            yield return null;
            GameManager.Instance.Flow.StartChapter(2);
            menu.Open();
            yield return Realtime(1.5f);
            AstrolabeView astrolabe = menu.GetComponentInChildren<AstrolabeView>(false);
            Assert.IsNotNull(astrolabe, "the Long Count shows while a chapter runs");
            Assert.AreEqual(9, astrolabe.Night, "Chapter 2 = night IX (22 nights to the festival)");
            TMP_Text count = null;
            foreach (TMP_Text t in astrolabe.GetComponentsInChildren<TMP_Text>()) if (t.name == "Count") count = t;
            Assert.AreEqual("NIGHT IX OF XXX", count.text);
            int cells = 0;
            foreach (Transform c in astrolabe.transform.Find("L2_Cells")) cells++;
            Assert.AreEqual(9, cells, "eight nights passed and tonight");
            Assert.IsTrue(astrolabe.transform.Find("L4_Moon6Lit").gameObject.activeSelf, "waning half moon lit");
            Assert.IsFalse(astrolabe.transform.Find("L4_Moon4Lit").gameObject.activeSelf);
            yield return Shot(menu, "Pause_4_LongCount_Ch2");
            menu.Back();
            yield return Realtime(0.8f);
        }

        [UnityTest]
        public IEnumerator TitleSettings_DoesNotPauseTheGame_AndBackClosesIt()
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.transform.SetParent(_scene.transform);
            PauseMenu menu = MakeMenu(true);
            yield return null;
            menu.Open();
            yield return Realtime(0.6f);
            Assert.IsTrue(menu.IsOpen);
            Assert.AreEqual(1f, Time.timeScale, "the title is not frozen");
            Assert.AreEqual("SETTINGS", Title(menu));
            Assert.AreEqual(1, VisibleItems(menu).Length, "only Back");
            yield return Shot(menu, "Title_Settings");
            menu.Back();
            yield return Realtime(0.8f);
            Assert.IsFalse(menu.IsOpen);
        }

        [Test]
        public void Exploration_CrouchAndJump_StopInConversation()
        {
            var router = MakeRouter();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                Assert.AreEqual(InputMode.Exploration, router.Mode);
                InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                InputSystem.Update();
                Assert.IsFalse(router.ConsumeJumpPress(), "Start with Space released before testing its rising edge.");
                InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(Key.LeftCtrl, Key.Space));
                InputSystem.Update();
                Assert.AreSame(keyboard, Keyboard.current);
                Assert.IsTrue(keyboard.spaceKey.isPressed, "Space is down");
                Assert.IsTrue(keyboard.leftCtrlKey.isPressed, "Synthetic keyboard state must be processed before reading actions.");
                Assert.IsTrue(router.CrouchHeld);
                Assert.IsTrue(router.ConsumeJumpPress());
                Assert.IsFalse(router.ConsumeJumpPress(), "Holding Space must not cause repeated jumps.");
                router.SetMode(InputMode.Conversation);
                Assert.IsFalse(router.CrouchHeld);
                Assert.IsFalse(router.ConsumeJumpPress());
            }
            finally
            {
                router.gameObject.SetActive(false);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [Test]
        public void ImmediateConversationEnd_DoesNotRestartGestures()
        {
            var npc = _scene.AddComponent<Ashes.Gameplay.TalkableNPC>();
            var player = new GameObject("Player");
            player.transform.SetParent(_scene.transform);
            player.AddComponent<PlayerMovement>();
            void EndImmediately(Ashes.Gameplay.TalkableNPC speaker) => speaker.EndScene();
            Ashes.Gameplay.TalkableNPC.SceneStarted += EndImmediately;
            try
            {
                var acts = Ashes.Gameplay.CharacterActs.On(_scene);
                npc.Interact(player);
                Assert.IsFalse(npc.InConversation);
                Assert.IsFalse((bool)typeof(Ashes.Gameplay.CharacterActs).GetField("_talking", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(acts));
            }
            finally { Ashes.Gameplay.TalkableNPC.SceneStarted -= EndImmediately; }
        }

        // ------------------------------------------------------------ screenshots (only with ASHES_SHOT_DIR)
        private static IEnumerator Shot(PauseMenu menu, string name)
        {
            string folder = System.Environment.GetEnvironmentVariable("ASHES_SHOT_DIR");
            if (string.IsNullOrEmpty(folder)) yield break;
            Directory.CreateDirectory(folder);
            var canvas = menu.GetComponent<Canvas>();
            var camGo = new GameObject("ShotCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x3A, 0x22, 0x3A, 0xFF); // stands in for the live scene behind the dim
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            RenderMode before = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            Canvas.ForceUpdateCanvases();
            yield return null;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
            canvas.renderMode = before;
            canvas.worldCamera = null;
            Object.Destroy(tex);
            Object.Destroy(camGo);
            rt.Release();
            Object.Destroy(rt);
        }
    }
}
#endif
