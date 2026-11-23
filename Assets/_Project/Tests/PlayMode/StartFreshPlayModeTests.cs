// AI-assisted: Claude Code, 23.11.2026, Play Mode tests for the editor's Start Fresh On Play switch: a level played directly starts a new game when it is on and continues the save when it is off (Phase 9 playtest fix). Reviewed by: pending.
using System.Collections;
using System.IO;
using Ashes.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Ashes.Tests
{
    public class StartFreshPlayModeTests
    {
        private string _folder;
        private bool _before;

        [SetUp]
        public void SetUp()
        {
            _before = GameManager.StartFreshInEditor;
            _folder = Path.Combine(Path.GetTempPath(), "AshesStartFresh_" + System.Guid.NewGuid().ToString("N"));
            var saved = new AshesSaveData { Chapter = 2 };
            saved.FoundClues.Add("ch1_nura_disappears");
            saved.SpentScenes.Add("Ch1_NuraDay");
            new SaveSystem(_folder).Save(saved);
        }

        [TearDown]
        public void TearDown()
        {
            GameManager.StartFreshInEditor = _before;
            if (GameManager.Instance != null) Object.Destroy(GameManager.Instance.gameObject);
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        private GameManager Make()
        {
            var gm = new GameObject("P_GameManager").AddComponent<GameManager>();
            gm.Mode = StartMode.ContinueOrNewGame;
            gm.UseSaveFolder(_folder);
            return gm;
        }

        [UnityTest]
        public IEnumerator On_StartsANewGame_AtTheChapter1Morning()
        {
            GameManager.StartFreshInEditor = true;
            GameManager gm = Make();
            yield return null; // Start
            Assert.AreEqual(1, gm.Flow.Chapter);
            Assert.AreEqual(DayPhase.Day, gm.Flow.Phase);
            Assert.AreEqual(0, gm.State.FoundClues.Count);
            Assert.AreEqual(0, gm.State.SpentScenes.Count);
        }

        [UnityTest]
        public IEnumerator Off_ContinuesTheSave()
        {
            GameManager.StartFreshInEditor = false;
            GameManager gm = Make();
            yield return null; // Start
            Assert.AreEqual(2, gm.Flow.Chapter);
            CollectionAssert.Contains(gm.State.SpentScenes, "Ch1_NuraDay");
        }
    }
}
