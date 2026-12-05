// AI-assisted: Claude Code, 04.12.2026, Play Mode tests for the Celestial notice in UI_Toast: the kit timeline per kind with its tag and badge, queued lines, waiting under the Chapter Reveal, "Night falls" at nightfall; optional screenshots (Phase 15 Celestial step 4). Reviewed by: pending.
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
    /// <summary>Needs UI_Toast with the notice (Ashes > UI > Build Celestial Notice). ASHES_SHOT_DIR = screenshot folder.</summary>
    public class CelestialNoticePlayModeTests
    {
        private ToastView _toast;
        private CelestialNoticeView _notice;
        private Camera _camera;
        private RenderTexture _rt;
        private GameObject _gm;
        private string _saveFolder;

        private IEnumerator Make(bool withGame)
        {
            if (withGame)
            {
                _saveFolder = Path.Combine(Path.GetTempPath(), "AshesNotice_" + System.Guid.NewGuid().ToString("N"));
                var gm = new GameObject("P_GameManager").AddComponent<GameManager>();
                gm.Mode = StartMode.NewGame;
                gm.UseSaveFolder(_saveFolder);
                _gm = gm.gameObject;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/UI/UI_Toast.prefab");
            _toast = Object.Instantiate(prefab).GetComponent<ToastView>();
            _notice = _toast.GetComponentInChildren<CelestialNoticeView>(true);
            Assert.IsNotNull(_notice, "Run Ashes > UI > Build Celestial Notice first.");
            _rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            _camera = new GameObject("ShotCamera").AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color32(0x3E, 0x2A, 0x3C, 0xFF); // a dusky palace stand-in
            _camera.targetTexture = _rt;
            var canvas = _toast.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 1f;
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            if (_toast != null) Object.DestroyImmediate(_toast.gameObject);
            if (_camera != null) Object.Destroy(_camera.gameObject);
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); }
            if (_gm != null) Object.DestroyImmediate(_gm);
            if (_saveFolder != null && Directory.Exists(_saveFolder)) Directory.Delete(_saveFolder, true);
        }

        private IEnumerator WaitForTime(float seconds, float timeout = 15f)
        {
            float until = Time.realtimeSinceStartup + timeout;
            while (_notice.Time01 < seconds && Time.realtimeSinceStartup < until) yield return null;
            Assert.GreaterOrEqual(_notice.Time01, seconds, "the notice reached " + seconds + " s");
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

        private string Tag()
        {
            foreach (TMP_Text t in _notice.GetComponentsInChildren<TMP_Text>(true)) if (t.transform.parent.name == "L4_Tag") return t.gameObject.activeInHierarchy ? t.text : "";
            return null;
        }

        private string Line()
        {
            foreach (TMP_Text t in _notice.GetComponentsInChildren<TMP_Text>(true)) if (t.name == "L6_Line") return t.text;
            return null;
        }

        private Sprite Badge()
        {
            foreach (Image i in _notice.GetComponentsInChildren<Image>(true)) if (i.name == "L5_Badge") return i.sprite;
            return null;
        }

        [UnityTest]
        public IEnumerator SecretOverheard_PlaysTheKitTimeline_WithTheEarBadge_ThenDissolves()
        {
            yield return Make(false);
            ToastView.Show("Nura keeps <color=#FBE6A8><b>a second key</b></color> to the dancers' court.", NoticeKind.Secret);
            yield return WaitForTime(0.6f);
            Shot("Notice_0_GlidingIn");
            yield return WaitForTime(2.5f);
            Assert.AreEqual("SECRET OVERHEARD", Tag());
            StringAssert.Contains("a second key", Line());
            StringAssert.Contains("CnBadge", Badge().name, "the kit's ear badge");
            Shot("Notice_1_Secret");
            yield return WaitForTime(4.0f);
            Shot("Notice_2_Dissolving");
            float until = Time.realtimeSinceStartup + 3f;
            while (_toast.Current != "" && Time.realtimeSinceStartup < until) yield return null;
            Assert.AreEqual("", _toast.Current, "gone after the dissolve");
        }

        [UnityTest]
        public IEnumerator EveryKind_GetsItsTagAndBadge_QueuedOneAfterAnother()
        {
            yield return Make(false);
            ToastView.Show("Nura: Zafir leaves after every dance.\n<size=72%><color=#BFAE8E>Tab · Rumor Journal</color></size>", NoticeKind.Clue);
            ToastView.Show("The hall falls silent, then roars. Vashir watches you over his cup.", NoticeKind.Favor);
            ToastView.Show("Perform in the Throne Hall", NoticeKind.Night);
            ToastView.Show("Zafir's head turns, just slightly. Did he see you?");
            string[] tags = { "NEW CLUE", "FAVOR OF THE KING", "NIGHT FALLS", "" };
            string[] badges = { "Notice1Badge", "Notice2Badge", "Notice3Badge", "BadgeBlank" };
            string[] shots = { "Notice_3_Clue", "Notice_4_Favor", "Notice_5_Night", "Notice_6_Plain" };
            for (int i = 0; i < tags.Length; i++)
            {
                float until = Time.realtimeSinceStartup + 8f;
                while (Tag() != tags[i] && Time.realtimeSinceStartup < until) yield return null;
                yield return WaitForTime(2.2f);
                Assert.AreEqual(tags[i], Tag());
                StringAssert.Contains(badges[i], Badge().name);
                Shot(shots[i]);
                if (i < tags.Length - 1) Assert.Greater(_toast.Waiting + 1, 0);
                // wait until this one is over
                until = Time.realtimeSinceStartup + 8f;
                while (_notice.Time01 >= 0f && Time.realtimeSinceStartup < until) yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ANotice_WaitsUnderTheChapterReveal()
        {
            yield return Make(false);
            var reveal = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/UI/UI_ChapterReveal.prefab")).GetComponent<ChapterRevealView>();
            try
            {
                reveal.Show(ChapterDefaults.All()[1]);
                yield return null;
                ToastView.Show("You change into your practice clothes.");
                float until = Time.realtimeSinceStartup + 2f;
                while (Time.realtimeSinceStartup < until) yield return null;
                Assert.Less(_notice.Time01, 0f, "no notice while the reveal covers the screen");
                yield return WaitForTime(0.5f, 10f);
                Assert.IsFalse(ChapterRevealView.AnyShowing, "it played after the reveal");
            }
            finally
            {
                Object.DestroyImmediate(reveal.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator Nightfall_ShowsTheNightGoal_AsNightFalls()
        {
            yield return Make(true);
            GameManager gm = GameManager.Instance;
            Assert.IsNotNull(gm);
            gm.Flow.ForceNightfall();
            float until = Time.realtimeSinceStartup + 3f;
            while (_toast.CurrentKind != NoticeKind.Night && Time.realtimeSinceStartup < until) yield return null;
            Assert.AreEqual(NoticeKind.Night, _toast.CurrentKind);
            Assert.AreEqual(gm.Flow.Info.NightGoal, _toast.Current);
        }
    }
}
#endif
