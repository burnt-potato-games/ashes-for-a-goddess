// AI-assisted: Claude Code, 04.12.2026, Play Mode tests for the Celestial Night Survived screen: live text, the bar's fill, the seal stamp, waiting for a key, notices waiting under it; optional screenshots (Phase 15 Celestial step 5). Reviewed by: pending.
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
    /// <summary>Needs UI_NightSurvived (Ashes > UI > Build Celestial Night Survived). ASHES_SHOT_DIR = screenshot folder.</summary>
    public class NightSurvivedPlayModeTests
    {
        private NightSurvivedView _view;
        private Camera _camera;
        private RenderTexture _rt;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/UI/UI_NightSurvived.prefab");
            Assert.IsNotNull(prefab, "Run Ashes > UI > Build Celestial Night Survived first.");
            _view = Object.Instantiate(prefab).GetComponent<NightSurvivedView>();
            _rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            _camera = new GameObject("ShotCamera").AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color32(0x2C, 0x22, 0x40, 0xFF); // the Throne Hall at night, roughly
            _camera.targetTexture = _rt;
            var canvas = _view.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 1f;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            if (_view != null) Object.DestroyImmediate(_view.gameObject);
            if (_camera != null) Object.Destroy(_camera.gameObject);
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); }
        }

        private IEnumerator WaitForTime(float seconds, float timeout = 15f)
        {
            float until = Time.realtimeSinceStartup + timeout;
            while (_view.Time01 < seconds && Time.realtimeSinceStartup < until) yield return null;
            Assert.GreaterOrEqual(_view.Time01, seconds);
        }

        private void Shot(string name)
        {
            string folder = System.Environment.GetEnvironmentVariable("ASHES_SHOT_DIR");
            if (string.IsNullOrEmpty(folder)) return;
            _camera.Render();
            RenderTexture.active = _rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        private string TextOf(string name)
        {
            foreach (TMP_Text t in _view.GetComponentsInChildren<TMP_Text>(true)) if (t.name == name) return t.text;
            return null;
        }

        [UnityTest]
        public IEnumerator AfterTheDance_ShowsTheNight_TheLine_TheAccuracy_ThenWaitsForAKey()
        {
            bool done = false;
            _view.StartCoroutine(Run(() => done = true));
            yield return WaitForTime(1.2f);
            Assert.IsTrue(NightSurvivedView.AnyShowing);
            Assert.AreEqual("NIGHT III SURVIVED", TextOf("L3_Title"));
            StringAssert.Contains("roars", TextOf("L4_Line"));
            Assert.AreEqual("87%", TextOf("Value"));
            Assert.AreEqual("III", TextOf("Numeral"));
            Shot("Survived_0_Plate");
            yield return WaitForTime(2.3f);
            Shot("Survived_1_BarFilling");
            yield return WaitForTime(3.2f);
            Image fill = null;
            foreach (Image i in _view.GetComponentsInChildren<Image>(true)) if (i.name == "L6_Fill") fill = i;
            float pad = 80f / 1066f;
            Assert.AreEqual(pad + 0.87f * (1f - 2f * pad), fill.fillAmount, 0.01f, "filled to 87 %");
            yield return WaitForTime(4.0f);
            Shot("Survived_2_SealStamped");
            yield return WaitForTime(5.4f);
            Shot("Survived_3_Waiting");
            Assert.IsFalse(done, "waits for a key");
            _view.Continue();
            float until = Time.realtimeSinceStartup + 3f;
            while (!done && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsTrue(done);
            Assert.IsFalse(NightSurvivedView.AnyShowing);
        }

        private IEnumerator Run(System.Action onDone)
        {
            yield return _view.Play(3, "The hall falls silent, then roars. Vashir watches you over his cup.", 0.87f);
            onDone();
        }
    }
}
#endif
