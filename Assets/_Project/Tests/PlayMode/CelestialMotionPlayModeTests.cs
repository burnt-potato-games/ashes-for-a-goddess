// AI-assisted: Claude Code, 04.12.2026, Play Mode tests for UI_CelestialMotion: the frame videos play to the end, the kit's mattes blend scene A and B where the matte PNGs say, the loading ritual loops until the load is done, the Opening waits for a key; optional screenshots (Phase 15 Celestial motion). Reviewed by: pending.
#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Ashes.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Ashes.Tests
{
    /// <summary>
    /// Needs UI_CelestialMotion (Ashes > UI > Build Celestial Motion). ASHES_SHOT_DIR = folder for screenshots;
    /// ASHES_REF_A / ASHES_REF_B = optional PNGs used as scene A / B in the screenshots (the kit's sample scenes).
    /// </summary>
    public class CelestialMotionPlayModeTests
    {
        private const string PrefabPath = "Assets/_Project/UI/UI_CelestialMotion.prefab";
        private static readonly Color SceneAColour = new Color(0.85f, 0.25f, 0.2f, 1f);
        private static readonly Color SceneBColour = new Color(0.15f, 0.3f, 0.85f, 1f);

        private CelestialMotion _motion;
        private Camera _camera;
        private RenderTexture _rt;
        private GameObject _background;
        private Texture2D _sceneA;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, "Run Ashes > UI > Build Celestial Motion first.");
            _motion = Object.Instantiate(prefab).GetComponent<CelestialMotion>();
            _rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            _camera = new GameObject("ShotCamera").AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = SceneBColour;
            _camera.targetTexture = _rt;

            // Scene B: the "live game" under the motion canvas (a plain colour, or the kit's sample scene B).
            _background = new GameObject("SceneB", typeof(Canvas));
            var bgCanvas = _background.GetComponent<Canvas>();
            bgCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            bgCanvas.worldCamera = _camera;
            bgCanvas.planeDistance = 5f;
            bgCanvas.sortingOrder = -10;
            Texture refB = LoadRef("ASHES_REF_B");
            if (refB != null)
            {
                var raw = new GameObject("B", typeof(RectTransform), typeof(RawImage));
                raw.transform.SetParent(_background.transform, false);
                var r = (RectTransform)raw.transform;
                r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
                raw.GetComponent<RawImage>().texture = refB;
            }

            var canvas = _motion.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 1f;

            _sceneA = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var pixels = new Color[16];
            for (int i = 0; i < 16; i++) pixels[i] = SceneAColour;
            _sceneA.SetPixels(pixels);
            _sceneA.Apply();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            // At once, so the next test's copy is the only one (CelestialMotion keeps a single instance).
            if (_motion != null) Object.DestroyImmediate(_motion.gameObject);
            if (_camera != null) Object.Destroy(_camera.gameObject);
            if (_background != null) Object.Destroy(_background);
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); }
            if (_sceneA != null) Object.Destroy(_sceneA);
        }

        private static Texture LoadRef(string variable)
        {
            string path = System.Environment.GetEnvironmentVariable(variable);
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            var tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes(path));
            return tex;
        }

        private Texture SceneA => LoadRef("ASHES_REF_A") ?? _sceneA;

        private IEnumerator WaitForFrame(long frame, float timeout = 12f)
        {
            float until = Time.realtimeSinceStartup + timeout;
            while (_motion.Frame < frame && Time.realtimeSinceStartup < until) yield return null;
            Assert.GreaterOrEqual(_motion.Frame, frame, "the video reached frame " + frame);
        }

        private IEnumerator WaitUntilDone(float timeout = 15f)
        {
            float until = Time.realtimeSinceStartup + timeout;
            while (_motion.Current != null && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsNull(_motion.Current, "the animation ended");
        }

        // Renders the camera and returns the colour at (x, y from the top) of the 1920×1080 frame; saves a PNG if asked.
        private Color Render(int x, int yFromTop, string shotName = null)
        {
            _camera.Render();
            RenderTexture.active = _rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Color c = tex.GetPixel(x, 1079 - yFromTop);
            string folder = System.Environment.GetEnvironmentVariable("ASHES_SHOT_DIR");
            if (shotName != null && !string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder, shotName + ".png"), tex.EncodeToPNG());
            }
            Object.Destroy(tex);
            return c;
        }

        private static void AssertColour(Color expected, Color actual, string what)
        {
            Assert.AreEqual(expected.r, actual.r, 0.12f, what + " (red)");
            Assert.AreEqual(expected.g, actual.g, 0.12f, what + " (green)");
            Assert.AreEqual(expected.b, actual.b, 0.12f, what + " (blue)");
        }

        [UnityTest]
        public IEnumerator Eclipse_ShowsSceneAFirst_AndSceneBAtTheEnd_LikeTheMatte()
        {
            bool started = false, finished = false;
            _motion.Started += c => started = c == CelestialClip.Eclipse;
            _motion.Finished += c => finished = c == CelestialClip.Eclipse;
            _motion.Play(CelestialClip.Eclipse, SceneA);
            yield return WaitForFrame(2);
            Assert.IsTrue(started);
            bool refs = LoadRef("ASHES_REF_A") != null;
            Color early = Render(150, 150, "Motion_Eclipse_0_SceneA");
            if (!refs) AssertColour(SceneAColour, early, "frame ~2 at (150,150): matte R=255 → scene A");
            yield return WaitForFrame(60);
            Render(150, 150, "Motion_Eclipse_1_Totality");
            yield return WaitForFrame(82);
            Render(150, 150, "Motion_Eclipse_2_IrisRing");
            yield return WaitForFrame(132);
            Color late = Render(150, 150, "Motion_Eclipse_3_SceneB");
            if (!refs) AssertColour(SceneBColour, late, "frame ~132 at (150,150): matte G=255 → scene B");
            yield return WaitUntilDone();
            Assert.IsTrue(finished);
            Color after = Render(960, 540);
            if (!refs) AssertColour(SceneBColour, after, "nothing left over the game after the end");
        }

        [UnityTest]
        public IEnumerator EmberBurn_BurnsSceneAAway()
        {
            _motion.Play(CelestialClip.EmberBurn, SceneA);
            yield return WaitForFrame(2);
            bool refs = LoadRef("ASHES_REF_A") != null;
            Color early = Render(1700, 150, "Motion_Burn_0");
            if (!refs) AssertColour(SceneAColour, early, "top right burns last: still scene A");
            yield return WaitForFrame(50);
            Render(1700, 150, "Motion_Burn_1_Edge");
            yield return WaitForFrame(104);
            Color late = Render(1700, 150, "Motion_Burn_2_SceneB");
            if (!refs) AssertColour(SceneBColour, late, "burnt away: scene B");
            yield return WaitUntilDone();
        }

        [UnityTest]
        public IEnumerator AstrolabeIris_ClosesToDark_AndOpensOnSceneB()
        {
            _motion.Play(CelestialClip.AstrolabeIris, SceneA);
            yield return WaitForFrame(CelestialMotion.IrisClosedFrame - 6);
            Render(960, 540, "Motion_Iris_0_Closing");
            yield return WaitForFrame(CelestialMotion.IrisClosedFrame + 2);
            Render(960, 540, "Motion_Iris_1_Closed");
            yield return WaitForFrame(92);
            Color late = Render(960, 540, "Motion_Iris_2_Open");
            if (LoadRef("ASHES_REF_A") == null) AssertColour(SceneBColour, late, "open on scene B");
            yield return WaitUntilDone();
        }

        [UnityTest]
        public IEnumerator LoadingRitual_LoopsWhileLoading_ShowsLiveText_ThenReveals()
        {
            bool loadStarted = false, done = false;
            _motion.LoadWithRitual(() => loadStarted = true, () => 0.4f, () => done, "Sama'zar");
            float startBy = Time.realtimeSinceStartup + 3f;
            while (!loadStarted && Time.realtimeSinceStartup < startBy) yield return null;
            Assert.IsTrue(loadStarted, "the load starts once the ritual is ready to play");
            yield return WaitForFrame(100);
            TMP_Text percent = null, proverb = null;
            foreach (TMP_Text t in _motion.GetComponentsInChildren<TMP_Text>(false))
            {
                if (t.name == "Percent") percent = t;
                if (t.name == "Proverb") proverb = t;
            }
            Assert.IsNotNull(percent);
            Assert.IsTrue(proverb.text.Contains("last light"));
            Render(960, 540, "Motion_Loading_0_Ritual");
            // Still loading after the kit's 6 s: the dust keeps circling and the % stays under the real progress.
            float until = Time.realtimeSinceStartup + 8f;
            bool looped = false;
            long highest = 0;
            while (Time.realtimeSinceStartup < until)
            {
                highest = System.Math.Max(highest, _motion.Frame);
                if (highest >= CelestialMotion.LoadingLoopTo - 5 && _motion.Frame >= 0 && _motion.Frame < CelestialMotion.LoadingLoopTo - 30) looped = true;
                yield return null;
            }
            Assert.IsTrue(looped, "looped back while the scene was loading");
            Assert.AreEqual(CelestialClip.LoadingRitual, _motion.Current);
            Assert.LessOrEqual(int.Parse(percent.text.TrimEnd('%')), 40, "shows no more than the real progress (40 %)");
            done = true;
            yield return WaitForFrame(CelestialMotion.LoadingBurstFrame + 3);
            Assert.AreEqual("100%", percent.text);
            Render(960, 540, "Motion_Loading_1_Burst");
            yield return WaitUntilDone();
        }

        [UnityTest]
        public IEnumerator GameFlow_NightfallPlaysEclipse_NextChapterBurns_RestartDoesNot()
        {
            string folder = Path.Combine(Path.GetTempPath(), "AshesMotion_" + System.Guid.NewGuid().ToString("N"));
            var gm = new GameObject("P_GameManager").AddComponent<Ashes.Core.GameManager>();
            gm.Mode = Ashes.Core.StartMode.NewGame;
            gm.UseSaveFolder(folder);
            try
            {
                yield return null; // GameManager.Start: Chapter 1, day
                // In the scenes the GameManager exists before the motion; here it came later, so bind now.
                typeof(CelestialMotion).GetMethod("Bind", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(_motion, null);
                CelestialClip? seen = null;
                _motion.Started += c => seen = c;

                gm.Flow.ForceNightfall();
                float until = Time.realtimeSinceStartup + 3f;
                while (seen == null && Time.realtimeSinceStartup < until) yield return null;
                Assert.AreEqual(CelestialClip.Eclipse, seen, "nightfall plays the Eclipse");
                yield return WaitUntilDone();

                seen = null;
                gm.Flow.Advance(); // night → key scene
                gm.Flow.Advance(); // key scene → ending: the last frames are captured as scene A
                for (int i = 0; i < 5; i++) yield return null;
                Assert.AreEqual(Ashes.Core.DayPhase.Ending, gm.Flow.Phase);
                gm.Flow.Advance(); // ending → Chapter 2
                until = Time.realtimeSinceStartup + 3f;
                while (seen == null && Time.realtimeSinceStartup < until) yield return null;
                Assert.AreEqual(2, gm.Flow.Chapter);
                Assert.AreEqual(CelestialClip.EmberBurn, seen, "the next chapter burns in");
                yield return WaitUntilDone();

                seen = null;
                gm.Flow.RestartChapter(); // Caught: the meter's own fade, no burn
                for (int i = 0; i < 30; i++) yield return null;
                Assert.IsNull(seen, "a restart of the same chapter plays nothing");
            }
            finally
            {
                Object.DestroyImmediate(gm.gameObject);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator TitleScene_PlaysTheOpeningFirst_ThenShowsTheMenu()
        {
            typeof(CelestialMotion).GetProperty("OpeningPlayed").SetValue(null, false); // a fresh session
            // Additive, so the test scene (camera) stays; unloaded again at the end.
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Title", UnityEngine.SceneManagement.LoadSceneMode.Additive);
            yield return null;
            yield return null;
            TitleMenu menu = Object.FindFirstObjectByType<TitleMenu>();
            Assert.IsNotNull(menu, "the Title scene has its menu");
            float until = Time.realtimeSinceStartup + 4f;
            while (_motion.Current != CelestialClip.Opening && Time.realtimeSinceStartup < until) yield return null;
            Assert.AreEqual(CelestialClip.Opening, _motion.Current, "the title starts with the Opening");
            var group = menu.GetComponent<CanvasGroup>();
            Assert.IsNotNull(group);
            Assert.AreEqual(0f, group.alpha, "the menu waits for the Opening");
            yield return WaitForFrame(CelestialMotion.OpeningPressAnyKeyFrame + 4);
            Render(960, 540, "Title_Opening_PressAnyKey");
            _motion.PressAnyKey();
            yield return WaitUntilDone(5f);
            Assert.AreEqual(1f, group.alpha, "after a key the menu shows");
            Assert.IsTrue(group.interactable);
            if (Ashes.Core.GameManager.Instance != null) Object.DestroyImmediate(Ashes.Core.GameManager.Instance.gameObject);
            yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync("Title");
        }

        [UnityTest]
        public IEnumerator Opening_PlaysToTheTitle_WaitsForAKey_ThenReveals()
        {
            bool revealed = false;
            Assert.IsTrue(_motion.PlayOpening(() => revealed = true));
            yield return WaitForFrame(105);
            Render(960, 540, "Motion_Opening_0_SunIgnites");
            yield return WaitForFrame(250);
            Render(960, 540, "Motion_Opening_1_Title");
            float until = Time.realtimeSinceStartup + 2.5f;
            while (Time.realtimeSinceStartup < until) yield return null;
            Assert.AreEqual(CelestialClip.Opening, _motion.Current, "keeps breathing until a key");
            Assert.IsFalse(revealed);
            _motion.PressAnyKey();
            yield return WaitUntilDone(5f);
            Assert.IsTrue(revealed);
            Assert.IsTrue(CelestialMotion.OpeningPlayed);
        }
    }
}
#endif
