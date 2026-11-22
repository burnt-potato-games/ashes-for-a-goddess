// AI-assisted: Claude Code, 17.11.2026, Edit Mode tests for the minimal SceneDirector and the streaming reply reader (Phase 5; stock suggestions Phase 6; outcomes instead of full/weaker Phase 7). Reviewed by: pending.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Ashes.Data;
using Ashes.Dialogue;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class SceneDirectorTests
    {
        private static readonly List<FallbackLine> Lines = new List<FallbackLine>
        {
            new FallbackLine { Id = "c1", Character = "Zafir", Type = FallbackType.Content, Line = "Content one." },
            new FallbackLine { Id = "c2", Character = "Zafir", Type = FallbackType.Content, Line = "Content two." },
            new FallbackLine { Id = "e1", Character = "Zafir", Type = FallbackType.Hesitate, Line = "Evasive." },
        };

        private static SceneDirector Director(ILLMProvider model, int turnLimit = 3)
        {
            SceneCard scene = TestData.Ch1Scene();
            scene.TurnLimit = turnLimit;
            LLMClient client = model != null
                ? new LLMClient(model, new OfflineLLMProvider(Lines), 6f)
                : new LLMClient(null, new OfflineLLMProvider(Lines), 6f) { Mode = AIMode.Offline };
            return new SceneDirector(client, TestData.Zafir(), scene, "lore", TestData.Clues());
        }

        private static TurnReply Say(SceneDirector director, string line)
        {
            return director.SubmitAsync(line).GetAwaiter().GetResult();
        }

        [Test]
        public void Start_PostsOpener_AndTurnsLeft()
        {
            SceneDirector director = Director(null);
            var lines = new List<string>();
            int turnsLeft = -1;
            director.LinePosted += (who, text) => lines.Add(who + ": " + text);
            director.TurnsChanged += left => turnsLeft = left;
            director.Start();
            Assert.AreEqual("Zafir: Following me after the dance, Little Ember?", lines[0]);
            Assert.AreEqual(3, turnsLeft);
        }

        [Test]
        public void Offline_CountsTurns_AndEndsAtTheLimit_WithWeakerClosing()
        {
            SceneDirector director = Director(null);
            SceneOutcome outcome = SceneOutcome.None;
            var lines = new List<string>();
            director.LinePosted += (who, text) => lines.Add(text);
            director.SceneEnded += o => outcome = o;
            director.Start();
            Say(director, "Why the knife?");
            Say(director, "Tell me.");
            Assert.IsFalse(director.IsEnded);
            Say(director, "Fine.");
            Assert.IsTrue(director.IsEnded);
            Assert.AreEqual(SceneOutcome.ForcedClose, outcome);
            Assert.AreEqual("Say nothing about me.", lines[lines.Count - 1]);
            Assert.IsNull(Say(director, "After the end"));
        }

        [Test]
        public void Beats_CountInOrder_AndAllRequiredGiveTheFullClosing()
        {
            var model = new Scripted(
                "{\"reply\":\"a\",\"beats\":[\"uneasy_truce\"]}",
                "{\"reply\":\"b\",\"beats\":[\"sahra_confronts_blade\"]}",
                "{\"reply\":\"c\",\"beats\":[\"uneasy_truce\"]}");
            SceneDirector director = Director(model);
            SceneOutcome outcome = SceneOutcome.None;
            director.SceneEnded += o => outcome = o;
            director.Start();
            Say(director, "1");
            Assert.IsEmpty(director.BeatsMet, "truce before the blade question does not count");
            Say(director, "2");
            Say(director, "3");
            Assert.IsTrue(director.BeatsMet.Contains("uneasy_truce"));
            Assert.AreEqual(SceneOutcome.Resolved, outcome);
        }

        [Test]
        public void Values_StartFromTheCard_AndStayInside0To100()
        {
            var model = new Scripted("{\"reply\":\"a\",\"trust_delta\":8,\"affection_delta\":-8}", "{\"reply\":\"b\",\"affection_delta\":-8}");
            SceneDirector director = Director(model);
            director.Start();
            Say(director, "x");
            Say(director, "y");
            Assert.AreEqual(28, director.Values["trust"]);
            Assert.AreEqual(0, director.Values["affection"]);
        }

        [Test]
        public void ModelFailure_GivesEvasiveLine_TurnNotCounted()
        {
            SceneDirector director = Director(new Failing());
            director.Start();
            TurnReply reply = Say(director, "x");
            Assert.AreEqual("Evasive.", reply.Response.Reply);
            Assert.AreEqual(0, director.TurnsUsed);
            Assert.AreEqual(3, director.TurnsLeft);
        }

        [Test]
        public void Suggestions_CanBePicked()
        {
            var model = new Scripted("{\"reply\":\"a\",\"suggestions\":[\"One\",\"Two\",\"Three\"]}", "{\"reply\":\"b\"}");
            SceneDirector director = Director(model);
            var said = new List<string>();
            director.LinePosted += (who, text) => { if (who == "Sahra") said.Add(text); };
            director.Start();
            Say(director, "x");
            director.PickSuggestionAsync(1).GetAwaiter().GetResult();
            Assert.AreEqual("Two", said[1]);
        }

        [Test]
        public void Suggestions_AreToppedUpTo3_FromStockLines_NotRepeatingSahra()
        {
            SceneCard scene = TestData.Ch1Scene();
            scene.StockSuggestions = new List<string> { "Stock A", "Stock B", "Stock C" };
            var client = new LLMClient(new Scripted("{\"reply\":\"a\",\"suggestions\":[\"Model one\"]}"), new OfflineLLMProvider(Lines), 6f);
            var director = new SceneDirector(client, TestData.Zafir(), scene, "lore", null);
            director.Start();
            CollectionAssert.AreEqual(new[] { "Stock A", "Stock B", "Stock C" }, director.Suggestions);
            Say(director, "Stock A");
            CollectionAssert.AreEqual(new[] { "Model one", "Stock B", "Stock C" }, director.Suggestions);
        }

        [Test]
        public void Offline_ModelOnlineIsFalse()
        {
            Assert.IsFalse(Director(null).ModelOnline);
            Assert.IsTrue(Director(new Scripted()).ModelOnline);
        }

        [Test]
        public void Leave_BeforeAnyTurn_HasNoClosingLine()
        {
            SceneDirector director = Director(null);
            var lines = new List<string>();
            director.Start();
            director.LinePosted += (who, text) => lines.Add(text);
            director.End();
            Assert.IsTrue(director.IsEnded);
            Assert.IsEmpty(lines);
        }

        [Test]
        public void StreamingReader_ShowsReplyWhileItArrives()
        {
            var reader = new StreamingReplyReader();
            Assert.IsFalse(reader.Feed("{\"rep"));
            Assert.IsTrue(reader.Feed("ly\": \"Hello, Li"));
            Assert.AreEqual("Hello, Li", reader.Reply);
            reader.Feed("ttle \\\"Ember\\");
            Assert.AreEqual("Hello, Little \"Ember", reader.Reply, "half escape waits");
            reader.Feed("u0021\", \"emotion\": \"teasing\"}");
            Assert.AreEqual("Hello, Little \"Ember!", reader.Reply);
            Assert.IsTrue(reader.IsComplete);
        }

        private sealed class Scripted : ILLMProvider
        {
            private readonly Queue<string> _answers;

            public Scripted(params string[] answers)
            {
                _answers = new Queue<string>(answers);
            }

            public string Name => "scripted";
            public bool IsReady => true;

            public Task<LLMResult> SendAsync(LLMRequest request, Action<string> onToken, CancellationToken cancellationToken)
            {
                if (request.MaxTokens == 1)
                {
                    return Task.FromResult(new LLMResult { Success = true, Text = "" }); // warm-up
                }
                string text = _answers.Dequeue();
                onToken?.Invoke(text);
                return Task.FromResult(new LLMResult { Success = true, Text = text });
            }
        }

        private sealed class Failing : ILLMProvider
        {
            public string Name => "failing";
            public bool IsReady => true;

            public Task<LLMResult> SendAsync(LLMRequest request, Action<string> onToken, CancellationToken cancellationToken)
            {
                return Task.FromResult(LLMResult.Fail(LLMFailure.Timeout, "test"));
            }
        }
    }
}
