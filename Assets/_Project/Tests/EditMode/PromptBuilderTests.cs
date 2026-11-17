// AI-assisted: Claude Code, 17.11.2026, Edit Mode tests for PromptBuilder: order, secrets by chapter, history, input cut, clue hints (Phase 4). Reviewed by: pending.
using System.Collections.Generic;
using System.Linq;
using Ashes.Data;
using Ashes.Dialogue;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class PromptBuilderTests
    {
        private const string Lore = "LORE_TEXT Ashkar is a desert kingdom.";

        [Test]
        public void SystemPrompt_PartsInFixedOrder()
        {
            var state = new PromptState();
            state.Memories.Add("MEMORY_ONE");
            string prompt = PromptBuilder.BuildSystemPrompt(TestData.Zafir(), Lore, TestData.Ch1Scene(), state);
            int character = prompt.IndexOf("## Character");
            int world = prompt.IndexOf("## World");
            int scene = prompt.IndexOf("## Scene");
            int format = prompt.IndexOf("## Reply format");
            int stateIndex = prompt.IndexOf("## State");
            Assert.That(character, Is.GreaterThanOrEqualTo(0));
            Assert.That(world, Is.GreaterThan(character));
            Assert.That(scene, Is.GreaterThan(world));
            Assert.That(format, Is.GreaterThan(scene));
            Assert.That(stateIndex, Is.GreaterThan(format));
            StringAssert.Contains("You are Zafir (he/him)", prompt);
            StringAssert.Contains(Lore, prompt);
            StringAssert.Contains("MEMORY_ONE", prompt);
        }

        [Test]
        public void StaticPrefix_StaysTheSame_WhenStateChanges()
        {
            var a = new PromptState();
            var b = new PromptState();
            b.Values["trust"] = 90;
            string first = PromptBuilder.BuildSystemPrompt(TestData.Zafir(), Lore, TestData.Ch1Scene(), a);
            string second = PromptBuilder.BuildSystemPrompt(TestData.Zafir(), Lore, TestData.Ch1Scene(), b);
            int cut = first.IndexOf("## State");
            Assert.AreEqual(first.Substring(0, cut), second.Substring(0, cut));
            Assert.AreNotEqual(first, second);
        }

        [Test]
        public void Secrets_OnlyFromTheirChapter()
        {
            string ch1 = PromptBuilder.BuildSystemPrompt(TestData.Zafir(), Lore, TestData.Ch1Scene(1), null);
            string ch4 = PromptBuilder.BuildSystemPrompt(TestData.Zafir(), Lore, TestData.Ch1Scene(4), null);
            StringAssert.Contains("SECRET_CH1", ch1);
            StringAssert.DoesNotContain("SECRET_CH4", ch1);
            StringAssert.Contains("SECRET_CH4", ch4);
        }

        [Test]
        public void ReplyFormat_ListsEmotionsBeatsDeltasAndPronouns()
        {
            string prompt = PromptBuilder.BuildSystemPrompt(TestData.Zafir(), Lore, TestData.Ch1Scene(), null);
            StringAssert.Contains("neutral, teasing, tender, jealous, cold, angry", prompt);
            StringAssert.Contains("sahra_confronts_blade, uneasy_truce", prompt);
            StringAssert.Contains("\"trust_delta\" (integer from -8 to 8)", prompt);
            StringAssert.Contains("\"affection_delta\"", prompt);
            StringAssert.Contains("tilts his head", prompt);
            StringAssert.Contains("Your trust toward Sahra: wary", prompt);
            StringAssert.Contains("Your affection toward Sahra: cold", prompt);
        }

        [Test]
        public void History_KeepsLast8Turns_ThenTheNewLine()
        {
            var history = new List<ConversationTurn>();
            for (int i = 0; i < 12; i++)
            {
                history.Add(new ConversationTurn(i % 2 == 0, "turn" + i));
            }
            LLMRequest request = PromptBuilder.Build(TestData.Zafir(), Lore, TestData.Ch1Scene(), new PromptState(), history, "NEW LINE");
            Assert.AreEqual(1 + 8 + 1, request.Messages.Count);
            Assert.AreEqual("system", request.Messages[0].Role);
            Assert.AreEqual("turn4", request.Messages[1].Content);
            Assert.AreEqual("user", request.Messages[1].Role);
            Assert.AreEqual("assistant", request.Messages[2].Role);
            Assert.AreEqual("NEW LINE", request.Messages.Last().Content);
            Assert.AreEqual("Zafir", request.CharacterId);
            Assert.AreEqual("Ch1_ZafirKeyScene", request.SceneId);
        }

        [Test]
        public void PlayerLine_IsCutTo200Characters()
        {
            LLMRequest request = PromptBuilder.Build(TestData.Zafir(), Lore, TestData.Ch1Scene(), null, null, new string('a', 300));
            Assert.AreEqual(200, request.Messages.Last().Content.Length);
        }

        [Test]
        public void ClueHints_OnlyHolderChapterAndUnlocked()
        {
            List<ClueData> clues = TestData.Clues();
            CollectionAssert.AreEqual(new[] { "HINT_DISAPPEARS" }, PromptBuilder.ClueHintsFor("Nura", 1, clues, new List<string>()));
            CollectionAssert.AreEqual(new[] { "HINT_LANTERN" }, PromptBuilder.ClueHintsFor("Nura", 1, clues, new List<string> { "ch1_nura_disappears" }));
            Assert.IsEmpty(PromptBuilder.ClueHintsFor("Zafir", 1, clues, new List<string>()));
        }

        [Test]
        public void ClueHints_AppearInState()
        {
            var state = new PromptState();
            state.ClueHints.Add("HINT_X");
            string prompt = PromptBuilder.BuildSystemPrompt(TestData.Zafir(), Lore, TestData.Ch1Scene(), state);
            StringAssert.Contains("Something you can reveal: HINT_X", prompt);
        }

        [Test]
        public void ValueWords_FollowTheBands()
        {
            Assert.AreEqual("cold", PromptBuilder.ValueToWord(0));
            Assert.AreEqual("wary", PromptBuilder.ValueToWord(20));
            Assert.AreEqual("warming", PromptBuilder.ValueToWord(59));
            Assert.AreEqual("close", PromptBuilder.ValueToWord(60));
            Assert.AreEqual("devoted", PromptBuilder.ValueToWord(100));
        }
    }
}
