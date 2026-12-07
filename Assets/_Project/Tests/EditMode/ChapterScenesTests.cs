// AI-assisted: Claude Code, 25.11.2026, Edit Mode tests for per-chapter conversations (Phase 13): each character's scene follows the chapter; the project's Chapter 2 data is complete. Reviewed by: pending.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ashes.Core;
using Ashes.Data;
using Ashes.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class ChapterScenesTests
    {
        private static SceneCard S(string id, int chapter, string who) => new SceneCard { Id = id, Chapter = chapter, Characters = new List<string> { who } };

        private static readonly List<SceneCard> Scenes = new List<SceneCard>
        {
            S("Ch1_NuraDay", 1, "Nura"), S("Ch1_ZafirKeyScene", 1, "Zafir"),
            S("Ch2_NuraDay", 2, "Nura"), S("Ch2_ZafirRehearsal", 2, "Zafir"),
        };

        [Test]
        public void EachCharacter_GetsTheirSceneOfTheCurrentChapter()
        {
            Assert.AreEqual("Ch1_NuraDay", Ashes.Gameplay.ConversationController.PickScene(Scenes, "Nura", 1, "Ch1_ZafirKeyScene", "Ch1_NuraDay").Id);
            Assert.AreEqual("Ch2_NuraDay", Ashes.Gameplay.ConversationController.PickScene(Scenes, "Nura", 2, "Ch2_ZafirRehearsal", "Ch1_NuraDay").Id);
            Assert.AreEqual("Ch2_ZafirRehearsal", Ashes.Gameplay.ConversationController.PickScene(Scenes, "zafir", 2, "Ch2_ZafirRehearsal", "Ch1_ZafirKeyScene").Id);
            Assert.IsNull(Ashes.Gameplay.ConversationController.PickScene(Scenes, "Omar", 2, "Ch2_ZafirRehearsal", "Ch1_OmarDay"), "no Chapter 2 scene: a short line, not the Chapter 1 talk");
        }

        [Test]
        public void Chapter3_AudienceBeforeTheDance_PrivateFloorOnlyInChapters3And6()
        {
            ChapterInfo ch3 = ChapterDefaults.All().First(c => c.Number == 3);
            Assert.AreEqual("Ch3_VashirAudience", ch3.NightSceneId);
            Assert.IsFalse(Ashes.Gameplay.ConversationController.NightDanceOpen(ch3, false), "the audience comes first");
            Assert.IsTrue(Ashes.Gameplay.ConversationController.NightDanceOpen(ch3, true));
            Assert.IsTrue(Ashes.Gameplay.ConversationController.NightDanceOpen(ChapterDefaults.All().First(c => c.Number == 2), false), "no audience in Chapter 2");
            Assert.IsFalse(DanceRules.StageServes(0, new[] { 3, 6 }, 3), "Throne Hall floor");
            Assert.IsTrue(DanceRules.StageServes(0, new[] { 3, 6 }, 2));
            Assert.IsFalse(DanceRules.StageServes(0, new[] { 3, 6 }, 7), "no dance in the ghost palace");
            Assert.IsTrue(DanceRules.StageServes(3, null, 3), "King's Chamber floor");
            Assert.IsFalse(DanceRules.StageServes(3, null, 4));
        }

        [Test]
        public void ProjectData_Chapter2_HasDayScenes_TheKeyScene_AndSixClues()
        {
            string folder = Path.Combine(Application.dataPath, "_Project/Data/CSV");
            var errors = new List<string>();
            List<SceneCard> scenes = DataImport.Scenes(File.ReadAllText(Path.Combine(folder, "Scenes.csv")), File.ReadAllText(Path.Combine(folder, "SceneBeats.csv")), errors);
            List<ClueData> clues = DataImport.Clues(File.ReadAllText(Path.Combine(folder, "Clues.csv")), errors);
            CollectionAssert.IsEmpty(errors);
            ChapterInfo ch2 = ChapterDefaults.All().First(c => c.Number == 2);
            Assert.IsTrue(scenes.Any(s => s.Id == ch2.KeySceneId && s.Beats.Count == 2));
            Assert.IsTrue(scenes.Any(s => s.Id == ch2.IntroSceneId));
            foreach (string who in new[] { "Idris", "Omar", "Aisha", "Tariq", "Ilyas" })
                Assert.IsNotNull(Ashes.Gameplay.ConversationController.PickScene(scenes, who, 2, ch2.KeySceneId, ""), who);
            Assert.AreEqual(6, clues.Count(c => c.Chapter == 2));
            Assert.AreEqual(1, clues.Count(c => c.Chapter == 2 && c.Source == ClueSource.DanceReward));
            Assert.AreEqual(6, clues.Count(c => c.Chapter == 3));
            Assert.IsTrue(scenes.Any(s => s.Id == "Ch3_VashirAudience" && s.Beats.Count == 2));
            Assert.IsTrue(scenes.Any(s => s.Id == "Ch3_ZafirFountain" && s.Beats.Count == 2));
            Assert.AreEqual(6, clues.Count(c => c.Chapter == 4));
            Assert.IsTrue(scenes.Any(s => s.Id == "Ch4_ZafirKnife" && s.Beats.Count == 2));
            ChapterInfo ch4 = ChapterDefaults.All().First(c => c.Number == 4);
            Assert.AreEqual("Ch4_OmarMorning", ch4.IntroSceneId);
            Assert.IsTrue(scenes.Any(s => s.Id == ch4.IntroSceneId));
            Assert.AreEqual("Ch4_OmarMorning", Ashes.Gameplay.ConversationController.PickScene(scenes, "Omar", 4, ch4.KeySceneId, "", ch4.IntroSceneId, true).Id, "the morning visit first");
            Assert.AreEqual("Ch4_OmarDay", Ashes.Gameplay.ConversationController.PickScene(scenes, "Omar", 4, ch4.KeySceneId, "", ch4.IntroSceneId, false).Id, "then his day scene");
        }
    }
}
