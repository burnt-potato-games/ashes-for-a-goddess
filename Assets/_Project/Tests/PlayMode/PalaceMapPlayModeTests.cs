// AI-assisted: Codex, 18.12.2026, check map buttons, location defaults and switching pages. Reviewer: pending.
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

            // AI-assisted: Codex, 19.12.2026, exercise the rotated map with Palace's actual landmark positions. Reviewer: pending.
            var markers = new GameObject("MARKERS");
            markers.transform.SetParent(_gm.transform);
            var map = new GameObject("MAP").transform;
            map.SetParent(markers.transform);
            void Landmark(string label, float x, float z)
            {
                var marker = new GameObject(label).transform;
                marker.SetParent(map);
                marker.position = new Vector3(x, 0, z);
            }
            Landmark("CARAVAN REST", -114.046f, -89.003f);
            Landmark("THE LONG ROAD", 4.31f, -83.92f);
            Landmark("THE CRIMSON ZENITH", 163.74f, 57.5f);
            Landmark("TEMPLE OF THE LAST SPRING", -8.46f, -153.43f);
            Landmark("GATE OF SAMA'ZAR", 0.37f, -232.59f);
            Landmark("GUARD POST", 10.53f, -287.34f);
            Landmark("GARDEN OF DUSK", 1.04f, -325.21f);
            Landmark("KING'S CHAMBER", 2.42f, -393.31f);
            Landmark("THRONE HALL", 1.61f, -361f);
            Landmark("HALL OF DANCERS", 41.2f, -340.78f);
            Landmark("SERVANTS' WAY", -21.62f, -396.59f);
            Landmark("VEIL TERRACE", -20.24f, -332.52f);
            Landmark("DANCERS' QUARTERS", 26.28f, -412.96f);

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
                bool shouldBeSealed = i.name == "Pin_KingsChamber" || i.name == "Pin_LanternHouse" || i.name == "Pin_KING'SCHAMBER";
                StringAssert.Contains(shouldBeSealed ? "PinSealed" : "PinOpen", i.sprite.name, i.name);
            }
            TMP_Text title = null;
            foreach (TMP_Text t in _map.GetComponentsInChildren<TMP_Text>(true)) if (t.name == "Title") title = t;
            Assert.AreEqual("SAMA'ZAR · NIGHT IX", title.text);
            // AI-assisted: Codex, 19.12.2026, verify page alignment and world north. Reviewer: pending.
            void CheckPage(string frameName, Vector2 north)
            {
                var chart = _map.transform.Find("Map/Chart");
                var frame = (RectTransform)chart.Find(frameName);
                Assert.That(frame.anchoredPosition.x, Is.EqualTo(0f).Within(0.1f));
                var compass = (RectTransform)chart.Find("Compass");
                var letter = (RectTransform)compass.Find("N");
                Vector2 axis = compass.localRotation * letter.anchoredPosition;
                Assert.Greater(Vector2.Dot(axis.normalized, north), 0.999f);
                Assert.That(Quaternion.Angle(letter.rotation, chart.rotation), Is.LessThan(0.1f));
                Assert.IsFalse(chart.Find("Background").gameObject.activeSelf);
                // Sample only the rose, excluding the four letters that can render on their own.
                Canvas.ForceUpdateCanvases();
                _camera.Render();
                Vector3 center = _camera.WorldToScreenPoint(compass.position);
                var previous = RenderTexture.active;
                var sample = new Texture2D(96, 96, TextureFormat.RGB24, false);
                try
                {
                    RenderTexture.active = _rt;
                    sample.ReadPixels(new Rect(Mathf.Round(center.x) - 48, Mathf.Round(center.y) - 48, 96, 96), 0, 0);
                    int gold = 0;
                    foreach (Color32 pixel in sample.GetPixels32())
                        if (pixel.r > 140 && pixel.g > 85 && pixel.r > pixel.b + 30) gold++;
                    Assert.Greater(gold, 300, "The compass rose must be visible between the letters.");
                }
                finally
                {
                    RenderTexture.active = previous;
                    Object.Destroy(sample);
                }
            }
            CheckPage("LevelMap_Frame", Vector2.left);
            Shot("Map_0_Chapter2");
            var rest = (RectTransform)_map.transform.Find("Map/Chart/Pin_CARAVANREST");
            Assert.That(rest.anchoredPosition.x, Is.EqualTo(0f).Within(1f));
            Assert.Less(rest.anchoredPosition.y, -360f);
            Assert.IsFalse(_map.PalacePage);
            _map.transform.Find("Map/Chart/PalaceTab").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsTrue(_map.PalacePage);
            Assert.IsFalse(_map.transform.Find("Map/Chart/LevelMap_Frame").gameObject.activeSelf);
            CheckPage("PalaceInset_Frame", Vector2.down);
            Shot("Map_Palace");
            var guard = (RectTransform)_map.transform.Find("Map/Chart/Pin_GUARDPOST");
            Assert.Less(guard.anchoredPosition.y, -300f);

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
            var player = new GameObject("Test player");
            player.transform.SetParent(_gm.transform);
            player.transform.position = new Vector3(0, 0, -350);
            player.AddComponent<Ashes.Player.PlayerMovement>();
            _map.Open();
            Assert.IsTrue(_map.PalacePage);
            _map.ShowPage(false);
            Assert.IsFalse(_map.PalacePage);
            _map.Close();
            player.transform.position = Vector3.zero;
            _map.Open();
            Assert.IsFalse(_map.PalacePage);
            _map.Close();
        }
    }
}
#endif
