// AI-assisted: Claude Code, 04.12.2026, Play Mode test for the Celestial title: the menu row (New Game, Continue, Settings, Quit as crescent items), Continue dimmed without a save; optional screenshot (Phase 15 Celestial step 7). Reviewed by: pending.
#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Ashes.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Ashes.Tests
{
    /// <summary>Needs the Celestial UI_TitleMenu (Ashes > UI > Build Celestial Title).</summary>
    public class CelestialTitlePlayModeTests
    {
        private TitleMenu _menu;
        private Camera _camera;
        private RenderTexture _rt;

        [TearDown]
        public void TearDown()
        {
            if (_menu != null) Object.DestroyImmediate(_menu.gameObject);
            if (_camera != null) Object.Destroy(_camera.gameObject);
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); }
        }

        [UnityTest]
        public IEnumerator Title_ShowsTheMenuRow_UnderTheOpeningsTitle_ContinueDimmedWithoutASave()
        {
            _menu = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/UI/UI_TitleMenu.prefab")).GetComponent<TitleMenu>();
            _rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            _camera = new GameObject("ShotCamera").AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.black;
            _camera.targetTexture = _rt;
            var canvas = _menu.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 1f;
            yield return null;
            yield return new WaitForSecondsRealtime(2.5f); // embers rise

            CrescentMenuItem[] items = _menu.GetComponentsInChildren<CrescentMenuItem>(true);
            Assert.AreEqual(4, items.Length);
            Assert.IsFalse(items[2].gameObject.activeSelf, "no Settings page in this bare test: Settings hides (the Title scene has one)");
            items[2].gameObject.SetActive(true); // show it for the screenshot
            Assert.AreEqual("New Game", items[0].Text);
            Assert.AreEqual("Continue", items[1].Text);
            Assert.AreEqual("Settings", items[2].Text);
            Assert.AreEqual("Quit", items[3].Text);
            Assert.IsFalse(items[1].Interactable, "no save: Continue is dimmed");
            Assert.IsTrue(items[0].Interactable);
            Assert.IsNotNull(_menu.transform.Find("Stage/TitleArt"), "the Opening's finished title is the picture");

            string folder = System.Environment.GetEnvironmentVariable("ASHES_SHOT_DIR");
            if (!string.IsNullOrEmpty(folder))
            {
                UnityEngine.EventSystems.EventSystem es = new GameObject("ES", typeof(UnityEngine.EventSystems.EventSystem)).GetComponent<UnityEngine.EventSystems.EventSystem>();
                es.SetSelectedGameObject(items[0].gameObject); // light the first gem like keyboard focus
                yield return new WaitForSecondsRealtime(0.6f);
                _camera.Render();
                RenderTexture.active = _rt;
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder, "Title_Celestial.png"), tex.EncodeToPNG());
                Object.Destroy(tex);
                Object.Destroy(es.gameObject);
            }
        }
    }
}
#endif
