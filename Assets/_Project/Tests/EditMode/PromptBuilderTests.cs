// AI-assisted: Claude Code, 17.11.2026, Edit Mode tests for PromptBuilder: order, secrets by chapter, history, input cut, clue hints (Phase 4; state in the last message, facts, history blocks: Phase 6). Reviewed by: pending.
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
        public void SystemPrompt_PartsInFixedOrder_StateGoesInTheLastMessage()
        {
            var state = new PromptState();
            state.Memories.Add("MEMORY_ONE");
            LLMRequest request = PromptBuilder.Build(TestData.Zafir(), Lore, TestData.Ch1Scene(), state, null, "Hello");
            string prompt = request.Messages[0].Content;
            int character = prompt.IndexOf("## Character");
            int world = prompt.IndexOf("## World");
            int scene = prompt.IndexOf("## Scene");
            int format = prompt.IndexOf("## Reply format");
            Assert.That(character, Is.GreaterThanOrEqualTo(0));
            Assert.That(world, Is.GreaterThan(character));
            Assert.That(scene, Is.GreaterThan(world));
            Assert.That(format, Is.GreaterThan(scene));
            StringAssert.DoesNotContain("## State", prompt);
            StringAssert.Contains("You are Zafir (he/him)", prompt);
            StringAssert.Contains(Lore, prompt);
            string last = request.Messages[request.Messages.Count - 1].Content;
            StringAssert.Contains("MEMORY_ONE", last);
            StringAssert.EndsWith("## Sahra says\nHello", last);
        }

        [Test]
        public void SystemPrompt_StaysTheSame_WhenStateChanges()
        {
            var a = new PromptState();
            var b = new PromptState();
            b.Values["trust"] = 90;
            LLMRequest first = PromptBuilder.Build(TestData.Zafir(), Lore, TestData.Ch1Scene(), a, null, "x");
            LLMRequest second = PromptBuilder.Build(TestData.Zafir(), Lore, TestData.Ch1Scene(), b, null, "x");
            Assert.AreEqual(first.Messages[0].Content, second.Messages[0].Content);
            Assert.AreNotEqual(first.Messages[1].Content, second.Messages[1].Content);
        }

        [Test]
        public void SceneFacts_AreInThePrompt()
        {
            SceneCard scene = TestData.Ch1Scene();
            scene.Facts = "FACT_KNIFE only Zafir has a knife";
            StringAssert.Contains("Facts right now: FACT_KNIFE", PromptBuilder.BuildSystemPrompt(TestData.Zafir(), Lore, scene));
        }

        [Test]
        public void HistoryWindow_SlidesInBlocks()
        {
            Assert.AreEqual(0, PromptBuilder.HistoryStart(8));
            Assert.AreEqual(4, PromptBuilder.HistoryStart(9));
            Assert.AreEqual(4, PromptBuilder.HistoryStart(12));
            Assert.AreEqual(8, PromptBuilder.HistoryStart(13));
        }

        [Test]
        public void Secrets_OnlyFromTheirChapter()
        {
            string ch1 = PromptBuilder.BuildSystemPrompt(TestData.Zafir(), Lore, TestData.Ch1Scene(1));
            string ch4 = PromptBuilder.BuildSystemPrompt(TestData.Zafir(), Lore, TestData.Ch1Scene(4));
            StringAssert.Contains("SECRET_CH1", ch1);
            StringAssert.DoesNotContain("SECRET_CH4", ch1);
            StringAssert.Contains("SECRET_CH4", ch4);
        }

        [Test]
        public void ReplyFormat_ListsEmotionsBeatsDeltasAndPronouns()
        {
            string prompt = PromptBuilder.Build(TestData.Zafir(), Lore, TestData.Ch1Scene(), null, null, "x").Messages.Last().Content
                            + PromptBuilder.BuildSystemPrompt(TestData.Zafir(), Lore, TestData.Ch1Scene());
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
            StringAssert.EndsWith("NEW LINE", request.Messages.Last().Content);
            Assert.AreEqual("Zafir", request.CharacterId);
            Assert.AreEqual("Ch1_ZafirKeyScene", request.SceneId);
        }

        [Test]
        public void PlayerLine_IsCutTo200Characters()
        {
            LLMRequest request = PromptBuilder.Build(TestData.Zafir(), Lore, TestData.Ch1Scene(), null, null, new string('a', 300));
            string last = request.Messages.Last().Content;
            Assert.AreEqual(200, last.Substring(last.LastIndexOf('\n') + 1).Length);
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
            string last = PromptBuilder.Build(TestData.Zafir(), Lore, TestData.Ch1Scene(), state, null, "x").Messages.Last().Content;
            StringAssert.Contains("Something you can reveal: HINT_X", last);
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
