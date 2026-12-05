// AI-assisted: Claude Code, 04.12.2026, Play Mode test for the journal book: found clues as wax-sealed rows (newest first, NEW until read), tabs, scrolling, the chapter page; optional screenshot (Phase 15 Celestial step 9; replaces the Relic letters test). Reviewed by: pending.
#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Ashes.Core;
using Ashes.Data;
using Ashes.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Ashes.Tests
{
    /// <summary>Needs UI_RumorJournal with the book (Ashes > UI > Build Journal Book).</summary>
    public class JournalBookPlayModeTests
    {
        private RumorJournalView _view;
        private GameObject _gm;
        private Camera _camera;
        private RenderTexture _rt;
        private string _folder;

        [TearDown]
        public void TearDown()
        {
            if (_view != null) Object.DestroyImmediate(_view.gameObject);
            if (_gm != null) Object.DestroyImmediate(_gm);
            if (_camera != null) Object.Destroy(_camera.gameObject);
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); }
            if (_folder != null && Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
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
        public IEnumerator Book_ShowsSealedClues_Tabs_Scrolling_AndNewUntilRead()
        {
            _folder = Path.Combine(Path.GetTempPath(), "AshesBook_" + System.Guid.NewGuid().ToString("N"));
            var gm = new GameObject("P_GameManager").AddComponent<GameManager>();
            gm.Mode = StartMode.NewGame;
            gm.UseSaveFolder(_folder);
            gm.UseClues(AssetDatabase.LoadAssetAtPath<ClueTable>("Assets/_Project/Data/SO_Clues.asset"));
            _gm = gm.gameObject;
            yield return null;
            foreach ((string id, string holder) in new[] { ("ch1_nura_disappears", "Nura"), ("ch1_guards_blade", "Guards at the lattice screen"),
                         ("ch1_omar_kings_door", "Omar"), ("ch1_tariq_soldier_walk", "Tariq"), ("ch1_nura_lantern_house", "Nura") })
                Assert.AreEqual(ClueAddResult.Added, gm.AddClue(id, holder));

            _view = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/UI/UI_RumorJournal.prefab")).GetComponent<RumorJournalView>();
            _rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            _camera = new GameObject("ShotCamera").AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.16f, 0.08f, 0.12f);
            _camera.targetTexture = _rt;
            var canvas = _view.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 1f;
            yield return null;

            _view.Open();
            JournalBookView book = _view.GetComponentInChildren<JournalBookView>(true);
            Assert.IsNotNull(book, "the journal is the book");
            Assert.IsTrue(book.Opening, "the book opens with its motion");
            Assert.AreEqual(JournalBookView.RowsShown, book.RowCount, "five clues: four rows on the page");
            Assert.AreEqual("All", book.Filters[0]);
            CollectionAssert.Contains(book.Filters.ToList(), "Overheard");
            TMP_Text first = book.GetComponentsInChildren<TMP_Text>().First(t => t.name == "Text" && t.transform.parent.name.StartsWith("Clue "));
            StringAssert.Contains("ch1_nura_lantern_house", first.transform.parent.name, "newest first");
            Assert.IsTrue(first.transform.parent.Find("Meta/New").gameObject.activeSelf, "not read yet: NEW");
            yield return Wait(1.9f);
            Assert.IsFalse(book.Opening);
            Shot("Journal_Book");

            _view.Scroll(1);
            Assert.AreEqual(1, book.FirstRow, "W / S scroll");
            _view.Turn(1);
            Assert.AreEqual(1, book.Filter, "A / D change the tab");
            Assert.AreEqual(0, book.FirstRow);
            yield return Wait(0.6f);

            _view.Close();
            _view.Open();
            yield return null;
            Transform row = book.transform.GetComponentsInChildren<Transform>().First(t => t.name.StartsWith("Clue "));
            Assert.IsFalse(row.Find("Meta/New").gameObject.activeSelf, "read once: no longer NEW");
            Assert.AreEqual(5, _view.Seen.Count);
        }
    }
}
#endif
