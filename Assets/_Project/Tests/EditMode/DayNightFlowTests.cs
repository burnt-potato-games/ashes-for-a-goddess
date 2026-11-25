// AI-assisted: Claude Code, 22.11.2026, Edit Mode tests for the chapter flow, the checkpoint save, spawn / dressing rules and the light blend (Phase 8; nightfall needs the clues: Phase 9). Reviewed by: pending.
using System.Collections.Generic;
using System.IO;
using Ashes.Core;
using Ashes.Level;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class ChapterFlowTests
    {
        [Test]
        public void Chapter1_RunsDayNightKeySceneEnding_ThenChapter2()
        {
            var flow = new ChapterFlow();
            var phases = new List<DayPhase>();
            var started = new List<int>();
            flow.PhaseChanged += (_, phase) => phases.Add(phase);
            flow.ChapterStarted += info => started.Add(info.Number);

            flow.StartChapter(1);
            Assert.AreEqual(DayPhase.Day, flow.Phase);
            Assert.AreEqual("Why does the other dancer carry a blade?", flow.GoalLine());
            Assert.AreEqual("Day 1 · Morning", flow.TimeTag());

            Assert.IsTrue(flow.TryNightfall(3, true));
            Assert.AreEqual(DayPhase.Night, flow.Phase);
            Assert.AreEqual("Perform in the Throne Hall", flow.GoalLine());
            Assert.AreEqual("Night 1", flow.TimeTag());

            Assert.IsTrue(flow.CompleteNight());
            Assert.AreEqual(DayPhase.KeyScene, flow.Phase);
            Assert.IsFalse(flow.CompleteKeyScene("Ch2_ZafirRehearsal"), "another chapter's scene does not count");
            Assert.IsTrue(flow.CompleteKeyScene("ch1_zafirkeyscene"), "ids are not case sensitive");
            Assert.AreEqual(DayPhase.Ending, flow.Phase);

            Assert.AreEqual(2, flow.CompleteEnding());
            Assert.AreEqual(DayPhase.Day, flow.Phase);
            Assert.AreEqual("Why are the guards searching the dancers?", flow.GoalLine());
            CollectionAssert.AreEqual(new[] { 1, 2 }, started);
            CollectionAssert.AreEqual(new[] { DayPhase.Day, DayPhase.Night, DayPhase.KeyScene, DayPhase.Ending, DayPhase.Day }, phases);
        }

        [Test]
        public void Nightfall_ByRequiredClues_OrByChoice_OnlyByDay()
        {
            Assert.IsFalse(ChapterFlow.CanNightfall(DayPhase.Day, 2, 3, false));
            Assert.IsTrue(ChapterFlow.CanNightfall(DayPhase.Day, 3, 3, false));
            Assert.IsFalse(ChapterFlow.CanNightfall(DayPhase.Day, 2, 3, true), "Go to perform needs the clues too (Phase 9)");
            Assert.IsTrue(ChapterFlow.CanNightfall(DayPhase.Day, 3, 3, true), "Go to perform");
            Assert.IsTrue(ChapterFlow.CanNightfall(DayPhase.Day, 0, 0, true), "Chapters 6-7: Go to perform at once");
            Assert.IsFalse(ChapterFlow.CanNightfall(DayPhase.Day, 0, 0, false), "chapters without clues never fall by themselves");
            Assert.IsFalse(ChapterFlow.CanNightfall(DayPhase.Night, 6, 3, true));

            var flow = new ChapterFlow();
            flow.StartChapter(1);
            Assert.IsFalse(flow.TryNightfall(2, false));
            Assert.AreEqual(DayPhase.Day, flow.Phase);
            Assert.IsTrue(flow.TryNightfall(3, false));
            Assert.IsFalse(flow.TryNightfall(3, true), "already night");
        }

        [Test]
        public void StepsOutOfOrder_AreIgnored()
        {
            var flow = new ChapterFlow();
            Assert.IsFalse(flow.TryNightfall(3, true), "not started");
            flow.StartChapter(1);
            Assert.IsFalse(flow.CompleteNight());
            Assert.IsFalse(flow.CompleteKeyScene("Ch1_ZafirKeyScene"));
            Assert.AreEqual(1, flow.CompleteEnding());
            Assert.AreEqual(DayPhase.Day, flow.Phase);
        }

        [Test]
        public void Chapter7_HasNoDayAndNoKeyScene_ThenTheFlowFinishes()
        {
            var flow = new ChapterFlow();
            bool finished = false;
            flow.Finished += () => finished = true;
            flow.StartChapter(7);
            Assert.AreEqual(DayPhase.Night, flow.Phase);
            Assert.IsTrue(flow.CompleteNight());
            Assert.AreEqual(DayPhase.Ending, flow.Phase);
            Assert.AreEqual(ChapterDefaults.Epilogue, flow.CompleteEnding());
            Assert.IsTrue(finished);
            Assert.IsTrue(flow.IsFinished);
            Assert.IsFalse(flow.IsRunning);
        }

        [Test]
        public void Advance_WalksAllSevenChapters()
        {
            var flow = new ChapterFlow();
            flow.StartChapter(1);
            int steps = 0;
            while (flow.IsRunning && steps < 100)
            {
                flow.Advance();
                steps++;
            }
            Assert.IsTrue(flow.IsFinished);
            Assert.AreEqual(6 * 4 + 2, steps, "chapters 1–6: four steps each; chapter 7: night → ending → done");
        }

        [Test]
        public void Restart_GoesBackToTheChapterMorning()
        {
            var flow = new ChapterFlow();
            flow.StartChapter(3);
            Assert.IsTrue(flow.ForceNightfall());
            int starts = 0;
            flow.ChapterStarted += _ => starts++;
            flow.RestartChapter();
            Assert.AreEqual(3, flow.Chapter);
            Assert.AreEqual(DayPhase.Day, flow.Phase);
            Assert.AreEqual(1, starts);
            StringAssert.StartsWith("Vashir holds audience", flow.Info.NightGoal, "Chapter 3: the audience comes before the private dance");
        }

        [Test]
        public void UnknownChapter_FallsBackToTheFirst()
        {
            var flow = new ChapterFlow();
            flow.StartChapter(42);
            Assert.AreEqual(1, flow.Chapter);
        }

        [Test]
        public void Defaults_HaveSevenChapters_WithTheirKeyScenes()
        {
            List<ChapterInfo> all = ChapterDefaults.All();
            Assert.AreEqual(7, all.Count);
            for (int i = 0; i < all.Count; i++) Assert.AreEqual(i + 1, all[i].Number);
            Assert.AreEqual("Chapter 1 · The Garden of Dusk", all[0].Heading);
            Assert.AreEqual("Ch1_ZafirKeyScene", all[0].KeySceneId);
            Assert.AreEqual(0, all[5].RequiredClues);
            Assert.IsFalse(all[6].HasKeyScene);
        }
    }

    public class SaveSystemTests
    {
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "AshesSaveTests_" + System.Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [Test]
        public void SaveThenLoad_KeepsEverything()
        {
            var saves = new SaveSystem(_folder);
            Assert.IsFalse(saves.HasSave);
            var data = new AshesSaveData { Chapter = 3, Ch2HidingPlace = "costume chest" };
            data.Values["Zafir"] = new Dictionary<string, int> { { "trust", 42 }, { "affection", 17 } };
            data.FoundClues.Add("ch1_nura_never_after");
            data.StoryFlags.Add("knife_taken");
            data.Memories["Zafir"] = new List<string> { "She held my knife like she had done it before." };
            data.PlayerLines[1] = "Then tell me why you need a blade to dance.";
            saves.Save(data);

            Assert.IsTrue(saves.HasSave);
            Assert.IsFalse(File.Exists(saves.FilePath + ".tmp"), "the temp file is moved into place");
            Assert.IsTrue(saves.TryLoad(out AshesSaveData loaded), saves.LastError);
            Assert.AreEqual(3, loaded.Chapter);
            Assert.AreEqual(42, loaded.Values["zafir"]["trust"], "character ids are not case sensitive after loading");
            CollectionAssert.AreEqual(new[] { "ch1_nura_never_after" }, loaded.FoundClues);
            CollectionAssert.AreEqual(new[] { "knife_taken" }, loaded.StoryFlags);
            Assert.AreEqual("She held my knife like she had done it before.", loaded.Memories["Zafir"][0]);
            Assert.AreEqual("Then tell me why you need a blade to dance.", loaded.PlayerLines[1]);
            Assert.AreEqual("costume chest", loaded.Ch2HidingPlace);
            Assert.IsNotEmpty(loaded.SavedAtUtc);
        }

        [Test]
        public void SavingAgain_Overwrites()
        {
            var saves = new SaveSystem(_folder);
            saves.Save(new AshesSaveData { Chapter = 1 });
            saves.Save(new AshesSaveData { Chapter = 2 });
            Assert.IsTrue(saves.TryLoad(out AshesSaveData loaded));
            Assert.AreEqual(2, loaded.Chapter);
        }

        [Test]
        public void BrokenOrNewerFile_IsRefused_AndKept()
        {
            var saves = new SaveSystem(_folder);
            Directory.CreateDirectory(_folder);
            File.WriteAllText(saves.FilePath, "{ not json");
            Assert.IsFalse(saves.TryLoad(out _));
            StringAssert.Contains("could not be read", saves.LastError);
            Assert.IsTrue(File.Exists(saves.FilePath));

            File.WriteAllText(saves.FilePath, "{ \"Version\": 99, \"Chapter\": 2 }");
            Assert.IsFalse(saves.TryLoad(out _));
            StringAssert.Contains("newer", saves.LastError);
        }

        [Test]
        public void ChapterOutOfRange_IsClamped()
        {
            var saves = new SaveSystem(_folder);
            Directory.CreateDirectory(_folder);
            File.WriteAllText(saves.FilePath, "{ \"Version\": 1, \"Chapter\": 0 }");
            Assert.IsTrue(saves.TryLoad(out AshesSaveData loaded));
            Assert.AreEqual(1, loaded.Chapter);
        }

        [Test]
        public void Clone_IsDeep()
        {
            var data = new AshesSaveData();
            data.Values["Zafir"] = new Dictionary<string, int> { { "trust", 10 } };
            data.FoundClues.Add("a");
            AshesSaveData copy = data.Clone();
            data.Values["Zafir"]["trust"] = 99;
            data.FoundClues.Add("b");
            Assert.AreEqual(10, copy.Values["Zafir"]["trust"]);
            Assert.AreEqual(1, copy.FoundClues.Count);
        }

        [Test]
        public void Delete_RemovesTheSave()
        {
            var saves = new SaveSystem(_folder);
            saves.Save(new AshesSaveData());
            saves.Delete();
            Assert.IsFalse(saves.HasSave);
            Assert.IsFalse(saves.TryLoad(out _));
        }
    }

    public class ChapterRulesTests
    {
        private sealed class Filter : IChapterFilter
        {
            public Filter(string name, int from, int to, DayPhaseMask phases)
            {
                Name = name;
                FromChapter = from;
                ToChapter = to;
                Phases = phases;
            }

            public string Name { get; }
            public int FromChapter { get; }
            public int ToChapter { get; }
            public DayPhaseMask Phases { get; }
        }

        [Test]
        public void Matches_ChapterRangeAndPhase()
        {
            Assert.IsTrue(ChapterRules.Matches(4, 0, DayPhaseMask.All, 5, DayPhase.Day), "banners from Chapter 4 on");
            Assert.IsFalse(ChapterRules.Matches(4, 0, DayPhaseMask.All, 3, DayPhase.Day));
            Assert.IsTrue(ChapterRules.Matches(5, 5, DayPhaseMask.All, 5, DayPhase.Night), "plum blossoms in Chapter 5");
            Assert.IsFalse(ChapterRules.Matches(5, 5, DayPhaseMask.All, 6, DayPhase.Night));
            Assert.IsTrue(ChapterRules.Matches(0, 0, DayPhaseMask.Night, 2, DayPhase.Night), "night-only lantern light");
            Assert.IsFalse(ChapterRules.Matches(0, 0, DayPhaseMask.Night, 2, DayPhase.Day));
            Assert.IsFalse(ChapterRules.Matches(0, 0, DayPhaseMask.None, 1, DayPhase.Day));
        }

        [Test]
        public void Pick_PrefersTheNarrowestPoint_AndNoneHidesTheCharacter()
        {
            var always = new Filter("always", 0, 0, DayPhaseMask.All);
            var ch1Day = new Filter("ch1 day", 1, 1, DayPhaseMask.Day);
            var ch1Night = new Filter("ch1 night", 1, 1, DayPhaseMask.Night | DayPhaseMask.KeyScene);
            var points = new List<Filter> { always, ch1Day, ch1Night };

            Assert.AreSame(ch1Day, ChapterRules.Pick(points, 1, DayPhase.Day));
            Assert.AreSame(ch1Night, ChapterRules.Pick(points, 1, DayPhase.KeyScene));
            Assert.AreSame(always, ChapterRules.Pick(points, 2, DayPhase.Day));
            Assert.IsNull(ChapterRules.Pick(new List<Filter> { ch1Day }, 2, DayPhase.Day));
        }

        [Test]
        public void PhaseMask_HasOneBitPerPhase()
        {
            Assert.AreEqual(DayPhaseMask.Day, DayPhase.Day.ToMask());
            Assert.AreEqual(DayPhaseMask.Ending, DayPhase.Ending.ToMask());
            Assert.IsTrue(DayPhaseMask.All.Includes(DayPhase.KeyScene));
        }
    }

    public class LightingPresetTests
    {
        [Test]
        public void Lerp_BlendsValues_AndSwitchesSkyboxHalfway()
        {
            var daySky = new Material(Shader.Find("Hidden/InternalErrorShader"));
            var nightSky = new Material(Shader.Find("Hidden/InternalErrorShader"));
            LightingPreset day = LightingPreset.DefaultDay;
            LightingPreset night = LightingPreset.DefaultNight;
            day.Skybox = daySky;
            night.Skybox = nightSky;

            LightingPreset start = LightingPreset.Lerp(day, night, 0f);
            LightingPreset middle = LightingPreset.Lerp(day, night, 0.5f);
            LightingPreset end = LightingPreset.Lerp(day, night, 1f);

            Assert.AreEqual(day.SunIntensity, start.SunIntensity, 1e-4f);
            Assert.AreEqual((day.SunIntensity + night.SunIntensity) / 2f, middle.SunIntensity, 1e-4f);
            Assert.AreEqual(night.SunIntensity, end.SunIntensity, 1e-4f);
            Assert.AreEqual(0.5f, middle.NightVolumeWeight, 1e-4f);
            Assert.AreSame(daySky, LightingPreset.Lerp(day, night, 0.49f).Skybox);
            Assert.AreSame(nightSky, middle.Skybox);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(night.SunEuler), Quaternion.Euler(end.SunEuler)), 0.1f);
            Assert.AreEqual(night.AmbientIntensity, LightingPreset.Lerp(day, night, 5f).AmbientIntensity, 1e-4f, "t is clamped");

            Object.DestroyImmediate(daySky);
            Object.DestroyImmediate(nightSky);
        }

        [Test]
        public void Ease_StartsAndEndsSoftly()
        {
            Assert.AreEqual(0f, LightingPreset.Ease(0f), 1e-5f);
            Assert.AreEqual(0.5f, LightingPreset.Ease(0.5f), 1e-5f);
            Assert.AreEqual(1f, LightingPreset.Ease(1f), 1e-5f);
            Assert.Less(LightingPreset.Ease(0.1f), 0.1f);
        }
    }
}
