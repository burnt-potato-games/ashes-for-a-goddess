// AI-assisted: Claude Code, 22.11.2026, Play Mode run of one chapter: spawns and dressing per phase, nightfall fade, ending → Chapter 2, checkpoint and Continue (Phase 8; nightfall needs the clues: Phase 9; Chapter 1 intro goal first: Phase 9 playtest fix). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, the day goal ends with the clue count since 07.12; the test reads only its start. Reviewed by: pending.
using System.Collections;
using System.IO;
using Ashes.Core;
using Ashes.Level;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Ashes.Tests
{
    public class DayNightPlayModeTests
    {
        private string _folder;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "AshesFlowTests_" + System.Guid.NewGuid().ToString("N"));
            _root = new GameObject("FlowTestRoot");
        }

        [TearDown]
        public void TearDown()
        {
            if (DayNightManager.Instance != null) Object.Destroy(DayNightManager.Instance.gameObject);
            if (GameManager.Instance != null) Object.Destroy(GameManager.Instance.gameObject);
            Object.Destroy(_root);
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [UnityTest]
        public IEnumerator Chapter1_DayToNightToNextChapter_SavesAndContinues()
        {
            var zafir = new GameObject("Zafir");
            zafir.transform.SetParent(_root.transform);
            NPCSpawnPoint dayPoint = Point("Zafir_Ch1_Day", zafir, new Vector3(0f, 0f, 5f), 1, 1, DayPhaseMask.Day);
            NPCSpawnPoint nightPoint = Point("Zafir_Ch1_Night", zafir, new Vector3(10f, 0f, 5f), 1, 1, DayPhaseMask.Night | DayPhaseMask.KeyScene);

            var lanterns = new GameObject("NightLanterns");
            lanterns.transform.SetParent(_root.transform);
            var lantern = new GameObject("Lantern");
            lantern.transform.SetParent(lanterns.transform);
            lanterns.AddComponent<ChapterDressing>().Configure(0, 0, DayPhaseMask.Night | DayPhaseMask.KeyScene);

            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(_root.transform);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.5f;

            var gm = new GameObject("P_GameManager").AddComponent<GameManager>();
            gm.Mode = StartMode.WaitForTitle;
            gm.UseSaveFolder(_folder);
            var manager = new GameObject("DayNight").AddComponent<DayNightManager>();
            yield return null; // Start

            string goal = "";
            manager.GoalChanged += (g, _) => goal = g;
            gm.NewGame();
            Assert.AreEqual(1, gm.Flow.Chapter);
            Assert.AreEqual(DayPhase.Day, gm.Flow.Phase);
            Assert.AreEqual(dayPoint.transform.position, zafir.transform.position);
            Assert.IsFalse(lantern.activeSelf, "night lanterns are off by day");
            // Chapter 1 opens with the intro goal; the question comes once the intro (Nura's talk) is done.
            StringAssert.StartsWith("Find Nura", goal);
            gm.CompleteIntro();
            StringAssert.StartsWith("Why does the other dancer carry a blade?", goal); // since 07.12 the day goal ends with the clue count
            Assert.IsTrue(gm.HasSave, "checkpoint written at chapter start");

            Assert.IsFalse(manager.GoToPerform(), "no clues yet (Phase 9)");
            Assert.AreEqual(3, manager.CluesMissing);
            Assert.IsTrue(manager.ForceNightfall());
            Assert.AreEqual(DayPhase.Night, gm.Flow.Phase);
            Assert.AreEqual(nightPoint.transform.position, zafir.transform.position);
            Assert.IsTrue(lantern.activeSelf);
            Assert.AreEqual("Perform in the Throne Hall", goal);
            Assert.IsTrue(manager.IsBusy, "the light fades");
            float start = Time.time;
            while (manager.IsBusy && Time.time - start < 10f) yield return null;
            Assert.IsFalse(manager.IsBusy);
            Assert.Less(sun.intensity, 0.8f, "night light");

            manager.Advance(); // the dance (Phase 11 placeholder)
            Assert.AreEqual(DayPhase.KeyScene, gm.Flow.Phase);
            manager.Advance(); // the key scene resolved
            Assert.AreEqual(DayPhase.Ending, gm.Flow.Phase);
            start = Time.time;
            while (gm.Flow.Chapter == 1 && Time.time - start < 10f) yield return null;
            Assert.AreEqual(2, gm.Flow.Chapter);
            Assert.AreEqual(DayPhase.Day, gm.Flow.Phase);
            Assert.IsFalse(zafir.activeSelf, "Zafir has no Chapter 2 spawn point yet, so he is hidden");
            Assert.Greater(sun.intensity, 1f, "day light again");

            // Quit and Continue: a fresh flow starts at the Chapter 2 checkpoint.
            gm.Flow.StartChapter(5);
            Assert.IsTrue(gm.Continue());
            Assert.AreEqual(5, gm.Flow.Chapter, "Continue reads the last checkpoint (Chapter 5 was just saved)");
            var saves = new SaveSystem(_folder);
            Assert.IsTrue(saves.TryLoad(out AshesSaveData data));
            Assert.AreEqual(5, data.Chapter);
        }

        [UnityTest]
        public IEnumerator Caught_RestoresTheCheckpointState()
        {
            var gm = new GameObject("P_GameManager").AddComponent<GameManager>();
            gm.Mode = StartMode.WaitForTitle;
            gm.UseSaveFolder(_folder);
            new GameObject("DayNight").AddComponent<DayNightManager>();
            yield return null;

            gm.NewGame();
            gm.SetFlag("knife_taken");
            gm.Flow.ForceNightfall();
            gm.State.FoundClues.Add("ch1_found_after_checkpoint");
            gm.RestartChapter();
            Assert.AreEqual(DayPhase.Day, gm.Flow.Phase);
            Assert.IsFalse(gm.State.FoundClues.Contains("ch1_found_after_checkpoint"));
            Assert.IsFalse(gm.HasFlag("knife_taken"), "flags set after the checkpoint are gone too");
        }

        [UnityTest]
        public IEnumerator NewClue_IsSaved_ButCaughtGoesBackToTheMorning()
        {
            var gm = new GameObject("P_GameManager").AddComponent<GameManager>();
            gm.Mode = StartMode.WaitForTitle;
            gm.UseSaveFolder(_folder);
            gm.Journal.SetCatalog(new[] { new Ashes.Data.ClueData { Id = "ch1_test_clue", Chapter = 1, Holder = "Nura", JournalText = "j" } });
            yield return null;

            gm.NewGame();
            Assert.AreEqual(ClueAddResult.Added, gm.AddClue("ch1_test_clue", "Nura"));
            Assert.IsTrue(new SaveSystem(_folder).TryLoad(out AshesSaveData saved));
            CollectionAssert.Contains(saved.FoundClues, "ch1_test_clue", "Continue keeps today's clue");
            Assert.AreEqual(1, saved.Chapter);

            gm.RestartChapter();
            Assert.IsFalse(gm.Journal.Has("ch1_test_clue"), "Caught: back to the morning checkpoint");
        }

        // AI-assisted: Codex, 20.12.2026, check the handoff to Nura across saves. Review pending.
        [UnityTest]
        public IEnumerator FirstMeeting_ContinueKeepsNuraPending_RestartRestoresArrival()
        {
            var gm = new GameObject("P_GameManager").AddComponent<GameManager>();
            gm.Mode = StartMode.WaitForTitle;
            gm.UseSaveFolder(_folder);
            yield return null;

            gm.NewGame();
            gm.CompleteFirstMeeting();
            gm.RestartChapter();
            Assert.IsFalse(gm.HasFlag(QuestRules.MetZafir));
            Assert.IsFalse(gm.HasFlag(QuestRules.AtPalace));

            gm.CompleteFirstMeeting();
            Assert.IsTrue(gm.Continue());
            Assert.IsTrue(gm.HasFlag(QuestRules.AtPalace));
            Assert.IsTrue(gm.HasFlag(QuestRules.MetZafir));
            Assert.IsTrue(gm.IntroPending);
        }

        private NPCSpawnPoint Point(string name, GameObject character, Vector3 position, int from, int to, DayPhaseMask phases)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform);
            go.transform.position = position;
            NPCSpawnPoint point = go.AddComponent<NPCSpawnPoint>();
            point.Configure(character, from, to, phases);
            return point;
        }
    }
}
