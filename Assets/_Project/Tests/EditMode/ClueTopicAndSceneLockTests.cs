// AI-assisted: Claude Code, 23.11.2026, Edit Mode tests for the Phase 9 fix: a side character's own clue topic as a choice and the authored clue answer (online and offline), the one-talk-per-day lock and its save copy, the scene repeat line. Reviewed by: pending.
using System.Collections.Generic;
using System.Linq;
using Ashes.Core;
using Ashes.Data;
using Ashes.Dialogue;
using Ashes.Gameplay;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class ClueTopicAndSceneLockTests
    {
        private static readonly List<FallbackLine> Lines = new List<FallbackLine>
        {
            new FallbackLine { Id = "n1", Character = "Nura", Type = FallbackType.Content, Line = "Mm. Next question." },
            new FallbackLine { Id = "n2", Character = "Nura", Type = FallbackType.Content, Line = "Ask someone else." },
        };

        private static List<ClueData> Clues() => new List<ClueData>
        {
            new ClueData { Id = "ch1_nura_disappears", Chapter = 1, Holder = "Nura", Source = ClueSource.Talk,
                JournalText = "Nura: Zafir never misses a dance, and he is never there after it.", Topic = "Where does Zafir go after the dance?", PromptHint = "HINT" },
            new ClueData { Id = "ch1_nura_lantern_house", Chapter = 1, Holder = "Nura", Source = ClueSource.Talk,
                JournalText = "Nura: Zafir asked about the Lantern House.", Topic = "Why would Zafir ask about the Lantern House?", PromptHint = "HINT2",
                RequiresClue = ClueData.AnyOtherClue },
            new ClueData { Id = "ch1_omar_kings_door", Chapter = 1, Holder = "Omar", Source = ClueSource.Talk,
                JournalText = "Omar: Zafir has been seen near the King's Chamber at night.", Topic = "Have you seen Zafir at night?", PromptHint = "HINT3" },
        };

        private static CharacterCard Nura()
        {
            CharacterCard card = TestData.Zafir();
            card.Id = "Nura";
            card.DisplayName = "Nura";
            card.TurnLimit = 5;
            return card;
        }

        private static SceneDirector Director(ILLMProvider model = null, IEnumerable<string> known = null)
        {
            SceneCard scene = TestData.Ch1Scene();
            scene.Id = "Ch1_NuraDay";
            scene.TurnLimit = 5;
            scene.Beats.Clear();
            scene.StockSuggestions = new List<string> { "What can you tell me about Zafir?", "Who leads the dances here?", "What does the king like to see?" };
            LLMClient client = model != null
                ? new LLMClient(model, new OfflineLLMProvider(Lines), 6f)
                : new LLMClient(null, new OfflineLLMProvider(Lines), 6f) { Mode = AIMode.Offline };
            return new SceneDirector(client, Nura(), scene, "lore", Clues(), null, null, known);
        }

        private static TurnReply Say(SceneDirector d, string line) => d.SubmitAsync(line).GetAwaiter().GetResult();

        [Test]
        public void OwnClueTopic_IsTheFirstChoice_LockedClueIsNot()
        {
            SceneDirector d = Director();
            d.Start();
            Assert.AreEqual("Where does Zafir go after the dance?", d.Suggestions[0]);
            Assert.IsFalse(d.Suggestions.Contains("Why would Zafir ask about the Lantern House?"), "needs another clue first");
            Assert.IsFalse(d.Suggestions.Contains("Have you seen Zafir at night?"), "Omar's clue is not Nura's");
        }

        [Test]
        public void PickingTheTopic_Offline_GivesTheClue_WithTheAuthoredLine()
        {
            SceneDirector d = Director();
            var found = new List<string>();
            var said = new List<string>();
            d.ClueFound += id => found.Add(id);
            d.LinePosted += (who, text) => said.Add(who + ": " + text);
            d.Start();
            TurnReply r = d.PickSuggestionAsync(0).GetAwaiter().GetResult();
            Assert.IsNotNull(r);
            CollectionAssert.AreEqual(new[] { "ch1_nura_disappears" }, found);
            Assert.AreEqual("Nura: Zafir never misses a dance, and he is never there after it.", said.Last());
            Assert.AreEqual(1, d.TurnsUsed);
            // The second clue unlocks after any other clue and becomes the first choice.
            Assert.AreEqual("Why would Zafir ask about the Lantern House?", d.Suggestions[0]);
        }

        [Test]
        public void PickingTheTopic_Online_GivesTheClue_WithoutAskingTheModel()
        {
            var model = new CountingModel();
            SceneDirector d = Director(model);
            var found = new List<string>();
            d.ClueFound += id => found.Add(id);
            d.Start();
            Say(d, "Where does Zafir go after the dance?");
            CollectionAssert.AreEqual(new[] { "ch1_nura_disappears" }, found);
            Assert.AreEqual(0, model.Calls);
        }

        [Test]
        public void TypedLine_WithTheTopicWords_GivesTheClue_ButAVagueOneDoesNot()
        {
            SceneDirector d = Director();
            var found = new List<string>();
            d.ClueFound += id => found.Add(id);
            d.Start();
            Say(d, "What can you tell me about Zafir?");
            CollectionAssert.IsEmpty(found, "one topic word is not enough");
            Say(d, "so where does zafir go after dancing?");
            CollectionAssert.AreEqual(new[] { "ch1_nura_disappears" }, found);
        }

        [Test]
        public void AnAlreadyFoundClue_IsNotOfferedOrGivenAgain()
        {
            SceneDirector d = Director(null, new[] { "ch1_nura_disappears" });
            var found = new List<string>();
            d.ClueFound += id => found.Add(id);
            d.Start();
            Assert.AreEqual("Why would Zafir ask about the Lantern House?", d.Suggestions[0]);
            Say(d, "Where does Zafir go after the dance?");
            CollectionAssert.IsEmpty(found);
        }

        [Test]
        public void ModelFlaggedClue_StillCounts()
        {
            var model = new CountingModel("{\"reply\":\"He slips away.\",\"emotion\":\"neutral\",\"clues\":[\"ch1_nura_disappears\"],\"suggestions\":[\"a\",\"b\",\"c\"]}");
            SceneDirector d = Director(model);
            var found = new List<string>();
            d.ClueFound += id => found.Add(id);
            d.Start();
            Say(d, "Anything strange about the new dancers?");
            CollectionAssert.AreEqual(new[] { "ch1_nura_disappears" }, found);
            Assert.AreEqual(1, model.Calls);
        }

        [Test]
        public void SideCharacter_ModelGetsNoClueHints_AndItsFlaggedCluesAreIgnored()
        {
            var model = new CountingModel("{\"reply\":\"He slips away.\",\"emotion\":\"neutral\",\"clues\":[\"ch1_nura_disappears\"],\"suggestions\":[\"a\",\"b\",\"c\"]}");
            SceneDirector d = Director(model);
            d.AuthoredCluesOnly = true;
            var found = new List<string>();
            d.ClueFound += id => found.Add(id);
            d.Start();
            Say(d, "Anything strange about the new dancers?");
            CollectionAssert.IsEmpty(found, "model-flagged clue ids do not count for side characters");
            string system = model.Last.Messages[0].Content;
            string last = model.Last.Messages[model.Last.Messages.Count - 1].Content;
            StringAssert.Contains(PromptBuilder.NoInventedFactsRule, system);
            StringAssert.DoesNotContain("Something you can reveal", last);
            StringAssert.DoesNotContain("HINT", last);
            // The clue question is still offered after a free-typed turn, and still gives the clue.
            Assert.AreEqual("Where does Zafir go after the dance?", d.Suggestions[0]);
            d.PickSuggestionAsync(0).GetAwaiter().GetResult();
            CollectionAssert.AreEqual(new[] { "ch1_nura_disappears" }, found);
        }

        [Test]
        public void Prompt_AsksToAnswerSahrasLastLineFirst_WithTheWholeHistoryInOrder()
        {
            var model = new CountingModel();
            SceneDirector d = Director(model);
            d.AuthoredCluesOnly = true;
            d.Start();
            Say(d, "Hello Nura.");
            Say(d, "but he does not look like a dancer");
            List<LLMMessage> messages = model.Last.Messages;
            Assert.AreEqual("system", messages[0].Role);
            StringAssert.Contains("Answer what Sahra just said, directly and first", messages[0].Content);
            // opener (assistant), Sahra's first line (user), Nura's reply (assistant), then the new line (user).
            CollectionAssert.AreEqual(new[] { "system", "assistant", "user", "assistant", "user" }, messages.Select(m => m.Role).ToArray());
            StringAssert.StartsWith("Following me after the dance", messages[1].Content);
            Assert.AreEqual("Model line.", messages[3].Content);
            Assert.AreEqual("Hello Nura.", messages[2].Content);
            StringAssert.EndsWith(PromptBuilder.AnswerFirstNote + "\n## Sahra says\nbut he does not look like a dancer", messages[4].Content);
        }

        [Test]
        public void SpokenLine_DropsTheSpeakerName()
        {
            var clue = new ClueData { Holder = "Omar", JournalText = "Omar: Zafir has been seen near the King's Chamber at night." };
            Assert.AreEqual("Zafir has been seen near the King's Chamber at night.", SceneDirector.SpokenClueLine(clue, Nura()));
            var group = new ClueData { Holder = "Guards at the lattice screen", JournalText = "Two guards: someone saw a blade." };
            Assert.AreEqual("Two guards: someone saw a blade.", SceneDirector.SpokenClueLine(group, Nura()));
        }

        [Test]
        public void SceneLock_OnlyAfterATurn_AndNotForKeyScenes()
        {
            Assert.IsTrue(ConversationController.ShouldLockScene(SceneOutcome.ForcedClose, 5, false));
            Assert.IsTrue(ConversationController.ShouldLockScene(SceneOutcome.ForcedClose, 1, false), "Leave after one turn");
            Assert.IsFalse(ConversationController.ShouldLockScene(SceneOutcome.Left, 0, false), "Leave before talking keeps it open");
            Assert.IsFalse(ConversationController.ShouldLockScene(SceneOutcome.ForcedClose, 3, true), "key scenes keep their own rules");
        }

        [Test]
        public void HeldTalk_OpensAgain_WhenANewClueUnlocked()
        {
            // Nura gave her first clue: nothing new until another clue is found.
            Assert.IsFalse(ConversationController.HasNewClueFor("Nura", 1, Clues().Where(c => c.Id != "ch1_nura_lantern_house").ToList(), new List<string> { "ch1_nura_disappears" }));
            // Her second clue needs any other clue: with only her own first clue it is already unlocked ("any other" = any other than itself).
            Assert.IsTrue(ConversationController.HasNewClueFor("Nura", 1, Clues(), new List<string> { "ch1_nura_disappears" }));
            // Everything she holds found: stays closed.
            Assert.IsFalse(ConversationController.HasNewClueFor("Nura", 1, Clues(), new List<string> { "ch1_nura_disappears", "ch1_nura_lantern_house" }));
            // Omar before his clue: has something new.
            Assert.IsTrue(ConversationController.HasNewClueFor("Omar", 1, Clues(), new List<string>()));
        }

        [Test]
        public void SpentScenes_AreCopiedByTheCheckpoint()
        {
            var state = new AshesSaveData();
            state.SpentScenes.Add("Ch1_NuraDay");
            AshesSaveData checkpoint = state.Clone();
            state.SpentScenes.Add("Ch1_OmarDay");
            CollectionAssert.AreEqual(new[] { "Ch1_NuraDay" }, checkpoint.SpentScenes);
        }

        [Test]
        public void RepeatLine_FromTheSceneCard_OrTheGenericLine()
        {
            Assert.AreEqual("Go and stretch.", ConversationController.RepeatLine(new SceneCard { RepeatLine = " Go and stretch. " }));
            Assert.AreEqual(ConversationController.GenericRepeatLine, ConversationController.RepeatLine(new SceneCard()));
        }

        [Test]
        public void Import_ReadsTheRepeatLineColumn()
        {
            const string csv = "Id,Chapter,TurnLimit,Characters,Opener,RepeatLine\nCh1_NuraDay,1,5,Nura,Hello,\"Go and stretch, new girl.\"\n";
            var errors = new List<string>();
            List<SceneCard> scenes = DataImport.Scenes(csv, "Scene,Id,Rule,Required\n", errors);
            Assert.AreEqual("Go and stretch, new girl.", scenes[0].RepeatLine);
        }

        /// <summary>A model that counts calls and answers with one fixed JSON reply.</summary>
        private sealed class CountingModel : ILLMProvider
        {
            private readonly string _json;
            public int Calls;
            public LLMRequest Last;

            public CountingModel(string json = "{\"reply\":\"Model line.\",\"emotion\":\"neutral\",\"suggestions\":[\"a\",\"b\",\"c\"]}")
            {
                _json = json;
            }

            public string Name => "counting";
            public bool IsReady => true;

            public System.Threading.Tasks.Task<LLMResult> SendAsync(LLMRequest request, System.Action<string> onToken, System.Threading.CancellationToken cancellationToken)
            {
                if (request.MaxTokens == 1)
                {
                    return System.Threading.Tasks.Task.FromResult(new LLMResult { Success = true, Text = "" }); // warm-up
                }
                Calls++;
                Last = request;
                onToken?.Invoke(_json);
                return System.Threading.Tasks.Task.FromResult(new LLMResult { Success = true, Text = _json });
            }
        }
    }
}
