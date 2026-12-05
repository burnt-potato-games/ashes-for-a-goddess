// AI-assisted: Claude Code, 04.12.2026, Play Mode tests for the Celestial Chapter Reveal: live text per chapter, neighbour stars, the 7 s timeline with its particles, the fade back to the game; optional screenshots of every chapter (Phase 15 Celestial step 3). Reviewed by: pending.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Ashes.Core;
using Ashes.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Ashes.Tests
{
    /// <summary>Needs UI_ChapterReveal (Ashes > UI > Build Celestial Chapter Reveal). ASHES_SHOT_DIR = screenshot folder.</summary>
    public class ChapterRevealPlayModeTests
    {
        private const string PrefabPath = "Assets/_Project/UI/UI_ChapterReveal.prefab";
        private ChapterRevealView _view;
        private Camera _camera;
        private RenderTexture _rt;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, "Run Ashes > UI > Build Celestial Chapter Reveal first.");
            _view = Object.Instantiate(prefab).GetComponent<ChapterRevealView>();
            _rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            _camera = new GameObject("ShotCamera").AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.25f, 0.35f, 0.3f); // stands in for the palace behind the reveal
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

        private IEnumerator WaitForTime(float seconds, float timeout = 12f)
        {
            float until = Time.realtimeSinceStartup + timeout;
            while (_view.Time01 < seconds && Time.realtimeSinceStartup < until) yield return null;
            Assert.GreaterOrEqual(_view.Time01, seconds, "the reveal reached " + seconds + " s");
        }

        private Color Shot(string name, int x = 960, int yFromTop = 540)
        {
            _camera.Render();
            RenderTexture.active = _rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Color c = tex.GetPixel(x, 1079 - yFromTop);
            string folder = System.Environment.GetEnvironmentVariable("ASHES_SHOT_DIR");
            if (name != null && !string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
            }
            Object.Destroy(tex);
            return c;
        }

        private TMP_Text Find(string objectName, string childName = null)
        {
            foreach (TMP_Text t in _view.GetComponentsInChildren<TMP_Text>(true))
            {
                if (childName == null && t.name == objectName) return t;
                if (childName != null && t.name == childName && t.transform.parent.name == objectName) return t;
            }
            return null;
        }

        private bool Active(string objectName)
        {
            foreach (Transform t in _view.GetComponentsInChildren<Transform>(true)) if (t.name == objectName) return t.gameObject.activeSelf;
            return false;
        }

        [UnityTest]
        public IEnumerator Chapter3_ShowsItsNumeral_Neighbours_Name_AndFadesBackToTheGame()
        {
            List<ChapterInfo> chapters = ChapterDefaults.All();
            ChapterInfo info = chapters[2];
            bool finished = false;
            _view.Finished += () => finished = true;
            _view.Show(info);
            yield return WaitForTime(0.1f);
            Color dark = Shot("Reveal_Ch3_0_Start");
            Assert.Less(dark.g, 0.15f, "the dark stage covers the game from the start");
            Assert.AreEqual("III", Find("L14_Numeral", "Numeral").text);
            Assert.AreEqual("III", Find("L6_Medallion", "Numeral").text);
            Assert.AreEqual("II", Find("L3_NodePrevious", "Numeral").text);
            Assert.AreEqual("IV", Find("L4_NodeNext", "Numeral").text);
            Assert.AreEqual("I", Find("L5_NodeBefore", "Numeral").text);
            Assert.AreEqual(info.Title.ToUpperInvariant(), Find("L16_Name").text);
            Assert.AreEqual(ChapterRevealView.SubLine(info), Find("L17_Line").text);
            yield return WaitForTime(1.9f);
            Shot("Reveal_Ch3_1_MedallionBurst");
            yield return WaitForTime(2.6f);
            Shot("Reveal_Ch3_2_Writing");
            yield return WaitForTime(4.8f);
            Shot("Reveal_Ch3_3_Full");
            float until = Time.realtimeSinceStartup + 4f;
            while (!finished && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsTrue(finished, "ends after 7 s");
            Assert.IsFalse(_view.IsShowing);
            Color after = Shot(null);
            Assert.Greater(after.g, 0.3f, "the game shows again after the fade");
        }

        [UnityTest]
        public IEnumerator FirstAndLastChapter_HideTheStarsThatDoNotExist()
        {
            List<ChapterInfo> chapters = ChapterDefaults.All();
            _view.Show(chapters[0]);
            yield return WaitForTime(0.1f);
            Assert.IsFalse(Active("L3_NodePrevious"), "no chapter before 1");
            Assert.IsFalse(Active("L5_NodeBefore"));
            Assert.IsTrue(Active("L4_NodeNext"));
            Assert.AreEqual("II", Find("L4_NodeNext", "Numeral").text);
            _view.Show(chapters[6]);
            yield return WaitForTime(0.1f);
            Assert.IsFalse(Active("L4_NodeNext"), "no chapter after 7");
            Assert.AreEqual("VI", Find("L3_NodePrevious", "Numeral").text);
            Assert.AreEqual("VII", Find("L14_Numeral", "Numeral").text);
        }

        [UnityTest]
        public IEnumerator EveryChapter_RendersFullyRevealed()
        {
            string folder = System.Environment.GetEnvironmentVariable("ASHES_SHOT_DIR");
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("Set ASHES_SHOT_DIR to render the seven chapters.");
            foreach (ChapterInfo info in ChapterDefaults.All())
            {
                _view.Show(info);
                yield return WaitForTime(4.8f);
                Shot("Reveal_All_Ch" + info.Number);
            }
        }
    }
}
#endif
