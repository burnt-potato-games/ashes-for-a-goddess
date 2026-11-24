// AI-assisted: Claude Code, 23.11.2026, Edit Mode tests for the chapter intro: Chapter 1's goal line starts with "Find Nura" and switches to the question after the intro; other characters keep their clue questions back until then (Phase 9 playtest fix). Reviewed by: pending.
using System.Collections.Generic;
using System.Linq;
using Ashes.Core;
using Ashes.Data;
using Ashes.Dialogue;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class ChapterIntroTests
    {
        [Test]
        public void Chapter1_StartsWithTheIntroGoal_ThenTheQuestion()
        {
            var flow = new ChapterFlow();
            flow.StartChapter(1);
            ChapterInfo info = flow.Info;
            Assert.IsTrue(info.HasIntro);
            Assert.AreEqual("Ch1_NuraDay", info.IntroSceneId);
            StringAssert.StartsWith("Find Nura", flow.GoalLine(true));
            Assert.AreEqual("Why does the other dancer carry a blade?", flow.GoalLine(false));
            StringAssert.Contains("blade", info.IntroMoment);
            Assert.AreEqual("intro_done_ch1", info.IntroFlag);
        }

        [Test]
        public void ChaptersWithoutAnIntro_KeepTheirQuestion()
        {
            var flow = new ChapterFlow();
            flow.StartChapter(2);
            Assert.IsFalse(flow.Info.HasIntro);
            Assert.AreEqual(flow.Info.Question, flow.GoalLine(true));
        }

        [Test]
        public void AtNight_TheIntroGoalIsNeverShown()
        {
            var flow = new ChapterFlow();
            flow.StartChapter(1);
            flow.ForceNightfall();
            Assert.AreEqual(DayPhase.Night, flow.Phase);
            Assert.AreEqual(flow.Info.NightGoal, flow.GoalLine(true));
        }

        [Test]
        public void BeforeTheIntro_OnlyTheIntroCharacterCanBeTalkedTo()
        {
            Assert.IsTrue(Ashes.Gameplay.ConversationController.TalkAllowedDuringIntro(true, "Ch1_NuraDay", "Ch1_NuraDay"));
            Assert.IsFalse(Ashes.Gameplay.ConversationController.TalkAllowedDuringIntro(true, "Ch1_NuraDay", "Ch1_OmarDay"));
            Assert.IsFalse(Ashes.Gameplay.ConversationController.TalkAllowedDuringIntro(true, "Ch1_NuraDay", "Ch1_ZafirKeyScene"));
            Assert.IsTrue(Ashes.Gameplay.ConversationController.TalkAllowedDuringIntro(false, "", "Ch1_OmarDay"), "after the intro everyone opens up");
        }

        [Test]
        public void LockedCharacter_OffersNoClueQuestion_AndGivesNoClue()
        {
            var clues = new List<ClueData>
            {
                new ClueData { Id = "ch1_omar_kings_door", Chapter = 1, Holder = "Omar", Source = ClueSource.Talk,
                    JournalText = "Omar: Zafir has been seen near the King's Chamber at night.", Topic = "Have you seen Zafir at night?", PromptHint = "H" },
            };
            CharacterCard omar = TestData.Zafir();
            omar.Id = "Omar";
            omar.DisplayName = "Omar";
            SceneCard scene = TestData.Ch1Scene();
            scene.Id = "Ch1_OmarDay";
            scene.Beats.Clear();
            scene.StockSuggestions = new List<string> { "Can I help you carry that?", "What do the nobles talk about?", "Have you worked here long?" };
            var lines = new List<FallbackLine> { new FallbackLine { Id = "o1", Character = "Omar", Type = FallbackType.Content, Line = "Busy day." } };
            var client = new LLMClient(null, new OfflineLLMProvider(lines), 6f) { Mode = AIMode.Offline };

            var locked = new SceneDirector(client, omar, scene, "lore", clues) { AuthoredCluesOnly = true, CluesLocked = true };
            var found = new List<string>();
            locked.ClueFound += id => found.Add(id);
            locked.Start();
            Assert.IsFalse(locked.Suggestions.Contains("Have you seen Zafir at night?"));
            locked.SubmitAsync("Have you seen Zafir at night?").GetAwaiter().GetResult();
            CollectionAssert.IsEmpty(found, "no clue before the intro");

            var open = new SceneDirector(client, omar, scene, "lore", clues) { AuthoredCluesOnly = true };
            open.Start();
            Assert.AreEqual("Have you seen Zafir at night?", open.Suggestions.First());
        }
    }
}
