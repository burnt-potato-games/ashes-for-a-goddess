// AI-assisted: Claude Code, 04.12.2026, Play Mode test for the Celestial palace map: pins open or sealed for the chapter, the sealed parchment, open and close; optional screenshots (Phase 15 Celestial step 6c). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, the Crimson Zenith pin is open by day (polish list C4). Reviewed by: pending.
#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Ashes.Core;
using Ashes.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Ashes.Tests
{
    /// <summary>Needs UI_PalaceMap (Ashes > UI > Build Celestial Palace Map).</summary>
    public class PalaceMapPlayModeTests
    {
        private PalaceMapView _map;
        private GameObject _gm;
        private Camera _camera;
        private RenderTexture _rt;
        private string _folder;

        [TearDown]
        public void TearDown()
        {
            if (_map != null) Object.DestroyImmediate(_map.gameObject);
            if (_gm != null) Object.DestroyImmediate(_gm);
            if (_camera != null) Object.Destroy(_camera.gameObject);
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); }
            if (_folder != null && Directory.Exists(_folder)) Directory.Delete(_folder, true);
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

        [UnityTest]
        public IEnumerator Map_SealsTheKingsChamberTempleAndLanternHouse_InChapter2()
        {
            _folder = Path.Combine(Path.GetTempPath(), "AshesMap_" + System.Guid.NewGuid().ToString("N"));
            var gm = new GameObject("P_GameManager").AddComponent<GameManager>();
            gm.Mode = StartMode.NewGame;
            gm.UseSaveFolder(_folder);
            _gm = gm.gameObject;
            yield return null;
            gm.Flow.StartChapter(2);

            _map = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/UI/UI_PalaceMap.prefab")).GetComponent<PalaceMapView>();
            _rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            _camera = new GameObject("ShotCamera").AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.black;
            _camera.targetTexture = _rt;
            var canvas = _map.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 1f;
            yield return null;

            _map.Open();
            yield return null;
            Assert.IsTrue(_map.IsOpen);
            foreach (Image i in _map.GetComponentsInChildren<Image>(true))
            {
                if (!i.name.StartsWith("Pin_")) continue;
                // 15.12 (polish C4): the Crimson Zenith is open by day for prayer and shut only at night.
                bool shouldBeSealed = i.name == "Pin_KingsChamber" || i.name == "Pin_LanternHouse";
                StringAssert.Contains(shouldBeSealed ? "PinSealed" : "PinOpen", i.sprite.name, i.name);
            }
            TMP_Text title = null;
            foreach (TMP_Text t in _map.GetComponentsInChildren<TMP_Text>(true)) if (t.name == "Title") title = t;
            Assert.AreEqual("SAMA'ZAR · NIGHT IX", title.text);
            Shot("Map_0_Chapter2");

            PalaceMapView.Pin kings = null;
            foreach (var p in (PalaceMapView.Pin[])typeof(PalaceMapView).GetField("_pins", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(_map))
                if (p.Place == MapPlace.KingsChamber) kings = p;
            _map.ShowNotice(kings);
            yield return null;
            Transform notice = _map.transform.Find("Map/Chart/SealedNotice");
            Assert.IsTrue(notice.gameObject.activeSelf, "the sealed parchment shows");
            StringAssert.Contains("King's Chamber is sealed", notice.GetComponentInChildren<TMP_Text>().text);
            Shot("Map_1_SealedNotice");

            _map.Close();
            Assert.IsFalse(_map.IsOpen);
        }
    }
}
#endif
