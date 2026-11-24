// AI-assisted: Claude Code, 24.11.2026, Edit Mode tests for clue topics said to their subject: talking to Zafir, a found clue's choice addresses him as "you", and at most one clue topic shows among the 3 choices (Merve 24.11). Reviewed by: pending.
using System.Collections.Generic;
using System.Linq;
using Ashes.Data;
using Ashes.Dialogue;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class ClueTopicToSubjectTests
    {
        private static List<ClueData> Clues() => new List<ClueData>
        {
            new ClueData { Id = "ch1_nura_disappears", Chapter = 1, Holder = "Nura", Source = ClueSource.Talk, JournalText = "j1", PromptHint = "h",
                Topic = "Where does Zafir go after the dance?", Subject = "Zafir", ToSubject = "Where do you go after the dance? You're never there." },
            new ClueData { Id = "ch1_omar_kings_door", Chapter = 1, Holder = "Omar", Source = ClueSource.Talk, JournalText = "j2", PromptHint = "h",
                Topic = "Have you seen Zafir at night?", Subject = "Zafir", ToSubject = "You've been seen near the King's Chamber at night." },
            new ClueData { Id = "ch1_tariq_soldier_walk", Chapter = 1, Holder = "Tariq", Source = ClueSource.Talk, JournalText = "j3", PromptHint = "h",
                Topic = "Zafir doesn't move like a dancer.", Subject = "Zafir", ToSubject = "You walk like a soldier, not a dancer." },
        };

        private static readonly List<string> Stock = new List<string> { "Why the blade?", "Little Ember?", "Keep my secret and I'll keep yours." };

        private static SceneDirector ZafirDirector(string cardId = "Zafir")
        {
            CharacterCard card = TestData.Zafir();
            card.Id = cardId;
            card.DisplayName = cardId;
            SceneCard scene = TestData.Ch1Scene();
            scene.Beats.Clear();
            scene.StockSuggestions = new List<string>(Stock);
            var lines = new List<FallbackLine> { new FallbackLine { Id = "z1", Character = cardId, Type = FallbackType.Content, Line = "Hm." } };
            var client = new LLMClient(null, new OfflineLLMProvider(lines), 6f) { Mode = AIMode.Offline };
            var found = new[] { "ch1_nura_disappears", "ch1_omar_kings_door", "ch1_tariq_soldier_walk" };
            return new SceneDirector(client, card, scene, "lore", Clues(), null, null, found);
        }

        [Test]
        public void TopicFor_UsesTheYouLine_OnlyForTheSubject()
        {
            ClueData clue = Clues()[0];
            Assert.AreEqual("Where do you go after the dance? You're never there.", clue.TopicFor("Zafir"));
            Assert.AreEqual("Where do you go after the dance? You're never there.", clue.TopicFor("zafir"));
            Assert.AreEqual("Where does Zafir go after the dance?", clue.TopicFor("Omar"));
            Assert.AreEqual("Where does Zafir go after the dance?", new ClueData { Topic = "Where does Zafir go after the dance?", Subject = "Zafir" }.TopicFor("Zafir"),
                "no ToSubject line: the plain topic");
        }

        [Test]
        public void TalkingToZafir_AtMostOneClueTopic_SaidToHisFace()
        {
            SceneDirector d = ZafirDirector();
            d.Start();
            Assert.AreEqual(3, d.Suggestions.Count);
            List<string> you = Clues().Select(c => c.ToSubject).ToList();
            List<string> plain = Clues().Select(c => c.Topic).ToList();
            Assert.AreEqual(1, d.Suggestions.Count(s => you.Contains(s)), "one clue topic, in the second person");
            Assert.IsFalse(d.Suggestions.Any(s => plain.Contains(s)), "never his name to his face");
            Assert.AreEqual(2, d.Suggestions.Count(s => Stock.Contains(s)), "the other two are the scene's own lines");
        }

        [Test]
        public void TalkingToSomeoneElse_KeepsThePlainTopic_StillOnlyOne()
        {
            SceneDirector d = ZafirDirector("Aisha");
            d.Start();
            Assert.AreEqual(1, d.Suggestions.Count(s => Clues().Any(c => c.Topic == s)));
            Assert.IsFalse(d.Suggestions.Any(s => Clues().Any(c => c.ToSubject == s)));
        }

        [Test]
        public void ClueCsv_SubjectColumns_AreImported()
        {
            string csv = "Id,Chapter,Holder,Source,JournalText,Topic,PromptHint,RequiresClue,Subject,ToSubject\n" +
                         "ch1_x,1,Nura,talk,Nura: x,Where does Zafir go?,h,,Zafir,\"Where do you go, then?\"\n";
            List<ClueData> clues = DataImport.Clues(csv, new List<string>());
            Assert.AreEqual("Zafir", clues[0].Subject);
            Assert.AreEqual("Where do you go, then?", clues[0].ToSubject);
        }
    }
}
