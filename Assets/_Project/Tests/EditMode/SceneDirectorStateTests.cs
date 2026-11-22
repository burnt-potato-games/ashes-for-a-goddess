// AI-assisted: Claude Code, 18.11.2026, Edit Mode tests for NPCBrain, the Scene Director states and the offline tree walker (Phase 7; early emotion and choices: Phase 7 playtest fix). Reviewed by: pending.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ashes.Data;
using Ashes.Dialogue;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class NPCBrainTests
    {
        private static CharacterCard Zafir()
        {
            CharacterCard card = TestData.Zafir();
            card.Values[0].Unlocks.Add(new ValueUnlock { At = 30, Id = "one_true_thing" });
            card.Values[0].HintUp = "TRUST_UP";
            card.Values[0].HintDown = "TRUST_DOWN";
            card.Values[1].HintUp = "AFFECTION_UP";
            return card;
        }

        [Test]
        public void ApplyDelta_ClampsPerTurn_AndTo0To100()
        {
            var brain = new NPCBrain(Zafir());
            Assert.AreEqual(8, brain.ApplyDelta("trust", 20), "max +8 per turn");
            Assert.AreEqual(28, brain.Get("trust"));
            Assert.AreEqual(-8, brain.ApplyDelta("Trust", -50));
            brain.Set("affection", 97);
            Assert.AreEqual(3, brain.ApplyDelta("affection", 8));
            Assert.AreEqual(100, brain.Get("affection"));
            Assert.AreEqual(0, brain.ApplyDelta("favor", 5), "Zafir has no Favor");
        }

        [Test]
        public void Unlock_FiresOnce_WhenTheValueReachesIt()
        {
            var brain = new NPCBrain(Zafir());
            var reached = new List<string>();
            brain.ThresholdReached += id => reached.Add(id);
            brain.ApplyDelta("trust", 8);
            Assert.IsEmpty(reached);
            brain.ApplyDelta("trust", 3);
            brain.ApplyDelta("trust", -5);
            brain.ApplyDelta("trust", 8);
            CollectionAssert.AreEqual(new[] { "one_true_thing" }, reached);
            Assert.IsTrue(brain.IsUnlocked("one_true_thing"));
        }

        [Test]
        public void HintLine_OnlyForClearChanges()
        {
            var brain = new NPCBrain(Zafir());
            var hints = new List<string>();
            brain.HintShown += h => hints.Add(h);
            brain.ApplyDelta("trust", 2);
            brain.ApplyDelta("trust", 3);
            brain.ApplyDelta("trust", -4);
            brain.ApplyDelta("affection", 5);
            CollectionAssert.AreEqual(new[] { "TRUST_UP", "TRUST_DOWN", "AFFECTION_UP" }, hints);
        }

        [Test]
        public void Words_Route_AndCaught()
        {
            var brain = new NPCBrain(Zafir());
            Assert.AreEqual("wary", brain.GetWord("trust"));
            Assert.AreEqual(Route.Comrade, brain.GetRoute());
            brain.Set("affection", 60);
            Assert.AreEqual(Route.Romance, brain.GetRoute());
            Assert.AreEqual("close", brain.GetWord("affection"));

            CharacterCard vashir = new CharacterCard { Id = "Vashir", DisplayName = "Vashir" };
            vashir.Values.Add(new RelationshipValueDef { Name = "suspicion", Start = 90, MaxIncrease = 10, MaxDecrease = 5 });
            var vashirBrain = new NPCBrain(vashir);
            Assert.IsFalse(vashirBrain.IsCaught);
            vashirBrain.ApplyDelta("suspicion", 25);
            Assert.AreEqual(100, vashirBrain.Get("suspicion"));
            Assert.IsTrue(vashirBrain.IsCaught);
        }
    }

    public class SceneDirectorStateTests
    {
        private static readonly List<FallbackLine> Lines = new List<FallbackLine>
        {
            new FallbackLine { Id = "c1", Character = "Zafir", Type = FallbackType.Content, Line = "Content one." },
            new FallbackLine { Id = "e1", Character = "Zafir", Type = FallbackType.Hesitate, Line = "Evasive." },
        };

        private static SceneCard Scene(int turnLimit = 11)
        {
            SceneCard scene = TestData.Ch1Scene();
            scene.TurnLimit = turnLimit;
            scene.Beats[1].FromTurn = 4;
            scene.NudgeNote = "NUDGE_NOTE";
            scene.ClosingRomance = "ROMANCE_CLOSING";
            return scene;
        }

        private static SceneDirector Director(Recording model, SceneCard scene, NPCBrain brain = null)
        {
            var client = new LLMClient(model, new OfflineLLMProvider(Lines), 6f);
            return new SceneDirector(client, TestData.Zafir(), scene, "lore", TestData.Clues(), brain);
        }

        private static void Say(SceneDirector director, string line) => director.SubmitAsync(line).GetAwaiter().GetResult();

        private const string Plain = "{\"reply\":\"Mm.\"}";
        private const string Blade = "{\"reply\":\"A blade?\",\"beats\":[\"sahra_confronts_blade\"]}";
        private const string Truce = "{\"reply\":\"A bargain.\",\"beats\":[\"uneasy_truce\"]}";

        [Test]
        public void Start_GoesFromIntroToFreeTalk()
        {
            SceneDirector director = Director(new Recording(), Scene());
            var states = new List<DirectorState>();
            director.StateChanged += s => states.Add(s);
            director.Start();
            CollectionAssert.AreEqual(new[] { DirectorState.FreeTalk }, states);
        }

        [Test]
        public void Nudge_AtTwoTurnsLeft_PutsTheNoteInThePrompt()
        {
            var model = new Recording(Blade, Plain, Plain);
            SceneDirector director = Director(model, Scene(turnLimit: 4));
            director.Start();
            Say(director, "1");
            Assert.AreEqual(DirectorState.FreeTalk, director.State);
            Say(director, "2");
            Assert.AreEqual(DirectorState.Nudge, director.State, "2 turns left");
            Say(director, "3");
            string last = model.LastUserMessage;
            StringAssert.Contains("NUDGE_NOTE", last);
            StringAssert.Contains("Both agree to keep quiet.", last, "next required beat's rule");
        }

        [Test]
        public void Nudge_AfterThreeStalledTurns_BackToFreeTalkOnANewBeat()
        {
            var model = new Recording(Plain, Plain, Plain, Blade);
            SceneDirector director = Director(model, Scene());
            director.Start();
            Say(director, "1");
            Say(director, "2");
            Assert.AreEqual(DirectorState.FreeTalk, director.State);
            Say(director, "3");
            Assert.AreEqual(DirectorState.Nudge, director.State);
            Say(director, "4");
            StringAssert.Contains("NUDGE_NOTE", model.LastUserMessage);
            Assert.AreEqual(DirectorState.FreeTalk, director.State);
            Assert.AreEqual(0, director.TurnsWithoutBeat);
        }

        [Test]
        public void Resolve_AsSoonAsRequiredBeatsAreMet_WithFullClosing_ThenNextChapter()
        {
            var model = new Recording(Blade, Plain, Plain, Truce);
            SceneDirector director = Director(model, Scene());
            var lines = new List<string>();
            SceneOutcome outcome = SceneOutcome.None;
            director.LinePosted += (who, text) => lines.Add(text);
            director.SceneEnded += o => outcome = o;
            director.Start();
            for (int i = 0; i < 4; i++) Say(director, "x" + i);
            Assert.AreEqual(SceneOutcome.Resolved, outcome);
            Assert.AreEqual("Then we have a bargain.", lines.Last());
            Assert.AreEqual(DirectorState.NextChapter, director.State);
            Assert.AreEqual(4, director.TurnsUsed, "ended before the limit of 11");
        }

        [Test]
        public void Beat_BeforeItsFromTurn_DoesNotCount()
        {
            var model = new Recording(Blade, Truce, Plain, Truce);
            SceneDirector director = Director(model, Scene());
            director.Start();
            Say(director, "1");
            Say(director, "2");
            Assert.IsFalse(director.BeatsMet.Contains("uneasy_truce"), "turn 2 < FromTurn 4");
            Say(director, "3");
            Say(director, "4");
            Assert.AreEqual(SceneOutcome.Resolved, director.Outcome);
        }

        [Test]
        public void RomanceRoute_UsesTheRomanceClosing()
        {
            CharacterCard card = TestData.Zafir();
            var brain = new NPCBrain(card);
            brain.Set("affection", 65);
            var model = new Recording(Blade, Plain, Plain, Truce);
            SceneDirector director = Director(model, Scene(), brain);
            var lines = new List<string>();
            director.LinePosted += (who, text) => lines.Add(text);
            director.Start();
            for (int i = 0; i < 4; i++) Say(director, "x" + i);
            Assert.AreEqual("ROMANCE_CLOSING", lines.Last());
        }

        [Test]
        public void ForcedClose_AtTheLimit_SetsTheMissingBeats()
        {
            var model = new Recording(Plain, Plain, Plain);
            SceneDirector director = Director(model, Scene(turnLimit: 3));
            director.Start();
            for (int i = 0; i < 3; i++) Say(director, "x" + i);
            Assert.AreEqual(SceneOutcome.ForcedClose, director.Outcome);
            CollectionAssert.AreEquivalent(new[] { "sahra_confronts_blade", "uneasy_truce" }, director.BeatsForced);
            Assert.IsTrue(director.RequiredBeatsMet(), "the story goes on");
        }

        [Test]
        public void ForceAtTurn_SetsTheBeatAtThatTurn()
        {
            SceneCard scene = Scene();
            scene.Beats.Insert(0, new BeatDef { Id = "vashir_names_her", Rule = "forced", Required = true, ForceAtTurn = 2 });
            var model = new Recording(Plain, Plain, Plain);
            SceneDirector director = Director(model, scene);
            director.Start();
            Say(director, "1");
            Assert.IsFalse(director.BeatsMet.Contains("vashir_names_her"));
            Say(director, "2");
            Assert.IsTrue(director.BeatsForced.Contains("vashir_names_her"));
        }

        [Test]
        public void Caught_AtSuspicion100()
        {
            var vashir = new CharacterCard { Id = "Vashir", DisplayName = "Vashir", Emotions = new List<string> { "serene" }, FallbackEmotion = "serene" };
            vashir.Values.Add(new RelationshipValueDef { Name = "suspicion", Start = 95, MaxIncrease = 10, MaxDecrease = 5 });
            var model = new Recording("{\"reply\":\"Interesting.\",\"suspicion_delta\":10}");
            var client = new LLMClient(model, new OfflineLLMProvider(Lines), 6f);
            var director = new SceneDirector(client, vashir, Scene(), "lore", null);
            director.Start();
            Say(director, "I lied.");
            Assert.AreEqual(SceneOutcome.Caught, director.Outcome);
            Assert.AreEqual(DirectorState.Caught, director.State);
        }

        [Test]
        public void Leave_AfterTalking_IsAForcedClose_BeforeTalking_IsLeft()
        {
            SceneDirector early = Director(new Recording(), Scene());
            early.Start();
            early.End();
            Assert.AreEqual(SceneOutcome.Left, early.Outcome);

            SceneDirector later = Director(new Recording(Plain), Scene());
            later.Start();
            Say(later, "x");
            later.End();
            Assert.AreEqual(SceneOutcome.ForcedClose, later.Outcome);
        }

        [Test]
        public void HintLine_IsPostedThroughTheDirector()
        {
            CharacterCard card = TestData.Zafir();
            card.Values[1].HintUp = "Zafir looks at you a moment too long.";
            var model = new Recording("{\"reply\":\"Oh?\",\"affection_delta\":5}");
            var client = new LLMClient(model, new OfflineLLMProvider(Lines), 6f);
            var director = new SceneDirector(client, card, Scene(), "lore", null);
            var hints = new List<string>();
            director.HintShown += h => hints.Add(h);
            director.Start();
            Say(director, "Dance with me.");
            CollectionAssert.AreEqual(new[] { "Zafir looks at you a moment too long." }, hints);
            Assert.AreEqual(15, director.Values["affection"]);
        }

        /// <summary>Scripted model that remembers the last prompt it got.</summary>
        internal sealed class Recording : ILLMProvider
        {
            private readonly Queue<string> _answers;

            public Recording(params string[] answers)
            {
                _answers = new Queue<string>(answers);
            }

            public string LastUserMessage { get; private set; } = "";
            public string Name => "recording";
            public bool IsReady => true;

            public Task<LLMResult> SendAsync(LLMRequest request, Action<string> onToken, CancellationToken cancellationToken)
            {
                if (request.MaxTokens == 1)
                {
                    return Task.FromResult(new LLMResult { Success = true, Text = "" }); // warm-up
                }
                LastUserMessage = request.Messages.Last().Content;
                string text = _answers.Count > 0 ? _answers.Dequeue() : Plain;
                onToken?.Invoke(text);
                return Task.FromResult(new LLMResult { Success = true, Text = text, FirstTokenSeconds = 0.5f });
            }
        }
    }

    public class OfflineTreeTests
    {
        private const string TreeCsv =
            "Scene,Node,Sahra,Answer,Emotion,Changes,Beats,Clues,Next,Closing\n" +
            "Ch1_ZafirKeyScene,1,Why the blade?,A blade?,teasing,trust+2,sahra_confronts_blade,,2,\n" +
            "Ch1_ZafirKeyScene,1,Little Ember?,Guessing.,teasing,A +3,,,2,\n" +
            "Ch1_ZafirKeyScene,1,Guards talk.,They do.,neutral,,sahra_confronts_blade,,2,\n" +
            "Ch1_ZafirKeyScene,2,Shall we compare?,[He smiles.] Let's.,teasing,trust+4,sahra_confronts_blade,,3,\n" +
            "Ch1_ZafirKeyScene,2,Tell me or Idris hears.,Then I'd tell him about you.,cold,T −2,sahra_confronts_blade,,3,\n" +
            "Ch1_ZafirKeyScene,2,Dance with me.,Keep up.,teasing,affection+5,sahra_confronts_blade,,3,\n" +
            "Ch1_ZafirKeyScene,3,You talk too much.,Quick hands.,teasing,trust+3|affection+3,,,4,\n" +
            "Ch1_ZafirKeyScene,3,Nura talks.,She does.,neutral,trust+2,,,4,\n" +
            "Ch1_ZafirKeyScene,3,I don't trust you.,Good.,cold,trust+1,,,4,\n" +
            "Ch1_ZafirKeyScene,4,Secret for secret.,,teasing,trust+3,uneasy_truce,,end,full\n" +
            "Ch1_ZafirKeyScene,4,Stay out of my way.,Fair.,angry,trust+1,uneasy_truce,,end,full\n" +
            "Ch1_ZafirKeyScene,4,Why should I keep quiet?,,neutral,,uneasy_truce,,end,weaker\n";

        private static List<OfflineNode> Tree()
        {
            var errors = new List<string>();
            List<OfflineNode> nodes = DataImport.OfflineTrees(TreeCsv, errors);
            CollectionAssert.IsEmpty(errors);
            return nodes;
        }

        private static SceneDirector OfflineDirector(List<OfflineNode> tree)
        {
            SceneCard scene = TestData.Ch1Scene();
            scene.Beats[1].FromTurn = 4;
            var client = new LLMClient(null, new OfflineLLMProvider(), 6f) { Mode = AIMode.Offline };
            return new SceneDirector(client, TestData.Zafir(), scene, "lore", null, null, tree);
        }

        [Test]
        public void Import_GroupsRepliesIntoNodes()
        {
            List<OfflineNode> nodes = Tree();
            Assert.AreEqual(4, nodes.Count);
            Assert.IsTrue(nodes.All(n => n.Replies.Count == 3));
            Assert.AreEqual(OfflineClosing.Weaker, nodes[3].Replies[2].Closing);
        }

        [Test]
        public void ParseChanges_ReadsLongAndShortForms()
        {
            Dictionary<string, int> changes = OfflineTreeWalker.ParseChanges("trust+3|A +2, T −1");
            Assert.AreEqual(2, changes["trust"]);
            Assert.AreEqual(2, changes["affection"]);
        }

        [Test]
        public void EveryPath_ReachesTheRequiredBeats()
        {
            CollectionAssert.IsEmpty(DataValidator.PathsMissingBeats(Tree(), TestData.Ch1Scene()));

            List<OfflineNode> broken = Tree();
            broken[0].Replies[1].NextNode = "4"; // skips the blade question
            CollectionAssert.IsNotEmpty(DataValidator.PathsMissingBeats(broken, TestData.Ch1Scene()));
        }

        [Test]
        public void Offline_TreeGivesTheChoices_AndResolvesTheScene()
        {
            SceneDirector director = OfflineDirector(Tree());
            var lines = new List<string>();
            director.LinePosted += (who, text) => lines.Add(who + ": " + text);
            director.Start();
            Assert.IsTrue(director.UsingOfflineTree);
            CollectionAssert.AreEqual(new[] { "Why the blade?", "Little Ember?", "Guards talk." }, director.Suggestions);

            director.PickSuggestionAsync(1).GetAwaiter().GetResult();
            Assert.AreEqual("Zafir: Guessing.", lines.Last());
            Assert.AreEqual(13, director.Values["affection"]);
            director.PickSuggestionAsync(0).GetAwaiter().GetResult();
            Assert.AreEqual("teasing", director.Emotion);
            director.PickSuggestionAsync(2).GetAwaiter().GetResult();
            Assert.IsFalse(director.IsEnded);
            director.PickSuggestionAsync(0).GetAwaiter().GetResult();

            Assert.AreEqual(SceneOutcome.Resolved, director.Outcome);
            Assert.AreEqual("Zafir: Then we have a bargain.", lines.Last(), "empty answer: the full closing line is the answer");
            Assert.AreEqual(4, director.TurnsUsed);
        }

        [Test]
        public void Offline_WeakerClosingChoice_StillResolves_WithTheWeakerLine()
        {
            SceneDirector director = OfflineDirector(Tree());
            var lines = new List<string>();
            director.LinePosted += (who, text) => lines.Add(text);
            director.Start();
            foreach (int pick in new[] { 0, 0, 0, 2 })
            {
                director.PickSuggestionAsync(pick).GetAwaiter().GetResult();
            }
            Assert.AreEqual(SceneOutcome.Resolved, director.Outcome);
            Assert.AreEqual("Say nothing about me.", lines.Last());
        }

        [Test]
        public void Offline_TypedLineMatchingAChoice_PicksIt()
        {
            SceneDirector director = OfflineDirector(Tree());
            director.Start();
            director.SubmitAsync("why the blade?").GetAwaiter().GetResult();
            Assert.IsTrue(director.BeatsMet.Contains("sahra_confronts_blade"));
            Assert.AreEqual("Shall we compare?", director.Suggestions[0]);
        }

        [Test]
        public void ProjectData_Chapter1Tree_HasNoDataErrors_AndEveryPathReachesTheTruce()
        {
            string folder = Path.Combine(Application.dataPath, "_Project/Data/CSV");
            string Read(string table) => File.ReadAllText(Path.Combine(folder, table + ".csv"));
            var errors = new List<string>();
            List<CharacterCard> cards = DataImport.Characters(Read("Characters"), Read("CharacterSecrets"), Read("CharacterValues"), Read("SpoilerKeywords"), errors);
            List<SceneCard> scenes = DataImport.Scenes(Read("Scenes"), Read("SceneBeats"), errors);
            List<ClueData> clues = DataImport.Clues(Read("Clues"), errors);
            List<FallbackLine> lines = DataImport.FallbackLines(Read("FallbackLines"), errors);
            List<OfflineNode> trees = DataImport.OfflineTrees(Read("OfflineTrees"), errors);
            CollectionAssert.IsEmpty(errors);

            List<DataIssue> issues = DataValidator.Check(cards, scenes, clues, lines, DataImport.LoreBibleText(Read("LoreBible")), trees);
            CollectionAssert.IsEmpty(issues.Where(i => i.Severity == DataIssueSeverity.Error).Select(i => i.ToString()));

            SceneCard ch1 = scenes.Single(s => s.Id == "Ch1_ZafirKeyScene");
            List<OfflineNode> tree = trees.Where(n => n.Scene == ch1.Id).ToList();
            Assert.AreEqual(4, tree.Count);
            CollectionAssert.IsEmpty(DataValidator.PathsMissingBeats(tree, ch1));
            Assert.IsNotEmpty(ch1.NudgeNote);
            Assert.AreEqual(4, ch1.Beats.Single(b => b.Id == "uneasy_truce").FromTurn);
            Assert.IsTrue(cards.Single(c => c.Id == "Zafir").Values.Any(v => v.Unlocks.Any(u => u.Id == "one_true_thing")));
        }
    }

    public class StreamingExtrasTests
    {
        [Test]
        public void Reader_GivesEmotionAndEachSuggestion_AsSoonAsTheyAreWritten()
        {
            var reader = new StreamingReplyReader();
            reader.Feed("{\"emotion\": \"teas");
            Assert.IsFalse(reader.ReadExtras());
            reader.Feed("ing\", \"reply\": \"Hm.\", \"suggestions\": [\"Why the \\\"blade\\\"?\", \"Who ar");
            Assert.IsTrue(reader.ReadExtras());
            Assert.AreEqual("teasing", reader.Emotion);
            CollectionAssert.AreEqual(new[] { "Why the \"blade\"?" }, reader.Suggestions);
            reader.Feed("e you?\", \"Fine.\"], \"gesture\": \"smiles\"}");
            Assert.IsTrue(reader.ReadExtras());
            CollectionAssert.AreEqual(new[] { "Why the \"blade\"?", "Who are you?", "Fine." }, reader.Suggestions);
            Assert.AreEqual("Hm.", reader.Reply);
            Assert.IsFalse(reader.ReadExtras(), "nothing new");
        }

        [Test]
        public void Director_RaisesEmotionAndChoices_BeforeTheReplyIsChecked()
        {
            var model = new SceneDirectorStateTests.Recording("{\"emotion\":\"cold\",\"reply\":\"No.\",\"suggestions\":[\"Asks about the king\",\"Why not?\"]}");
            var client = new LLMClient(model, new OfflineLLMProvider(), 6f);
            var director = new SceneDirector(client, TestData.Zafir(), TestData.Ch1Scene(), "lore", null);
            var emotions = new List<string>();
            var early = new List<IReadOnlyList<string>>();
            bool readyBeforeEmotion = false;
            director.EmotionStreaming += e => emotions.Add(e);
            director.SuggestionsStreaming += list => early.Add(list);
            director.ReplyReady += _ => readyBeforeEmotion = emotions.Count == 0;
            director.Start();
            director.SubmitAsync("Tell me.").GetAwaiter().GetResult();
            CollectionAssert.AreEqual(new[] { "cold" }, emotions);
            Assert.IsFalse(readyBeforeEmotion);
            CollectionAssert.AreEqual(new[] { "Why not?" }, early.Last(), "descriptions are dropped early too");
        }

        [Test]
        public void ReplyFormat_AsksForEmotionThenReplyThenSuggestions()
        {
            string prompt = PromptBuilder.BuildSystemPrompt(TestData.Zafir(), "lore", TestData.Ch1Scene());
            int emotion = prompt.IndexOf("\"emotion\" (one of");
            int reply = prompt.IndexOf("\"reply\" (what you say)");
            int suggestions = prompt.IndexOf("\"suggestions\" (array");
            int gesture = prompt.IndexOf("\"gesture\" (");
            Assert.That(emotion >= 0 && emotion < reply && reply < suggestions && suggestions < gesture);
        }
    }

    public class FirstWordsLogTests
    {
        [Test]
        public void CountsModelRepliesOnly_AndWarnsOverFourSeconds()
        {
            var log = new FirstWordsLog();
            Assert.IsFalse(log.Record(new TurnReply { FromFallback = true, FirstTokenSeconds = 0.1f }));
            Assert.IsTrue(log.Record(new TurnReply { FirstTokenSeconds = 1f }));
            Assert.IsTrue(log.Record(new TurnReply { FirstTokenSeconds = 3f }));
            Assert.AreEqual(2f, log.Average, 0.001f);
            Assert.IsFalse(log.TooSlow);
            log.Record(new TurnReply { FirstTokenSeconds = 14f });
            Assert.IsTrue(log.TooSlow);
            StringAssert.Contains("EARLY WARNING", log.Describe(14f));
            StringAssert.Contains("6.0 s", log.Describe(14f));
        }
    }
}
