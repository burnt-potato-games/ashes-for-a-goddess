// AI-assisted: Claude Code, 17.11.2026, Edit Mode tests for ReplyPipeline: retry on broken JSON, regenerate on spoiler, then the evasive line (Phase 4). Reviewed by: pending.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Ashes.Data;
using Ashes.Dialogue;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class ReplyPipelineTests
    {
        private static readonly List<FallbackLine> Lines = new List<FallbackLine>
        {
            new FallbackLine { Id = "content", Character = "Zafir", Type = FallbackType.Content, Line = "Content line." },
            new FallbackLine { Id = "evasive", Character = "Zafir", Type = FallbackType.Hesitate, Line = "Evasive line." },
        };

        private static TurnReply Run(params string[] answers)
        {
            var model = new ScriptedProvider(answers);
            var client = new LLMClient(model, new OfflineLLMProvider(Lines), 6f);
            ValidationContext context = ValidationContext.FromCard(TestData.Zafir(), TestData.Ch1Scene());
            var request = new LLMRequest { CharacterId = "Zafir", SceneId = "Ch1_ZafirKeyScene" };
            return ReplyPipeline.GetReplyAsync(client, request, context, null, CancellationToken.None).GetAwaiter().GetResult();
        }

        [Test]
        public void GoodReply_IsUsed_AndCounted()
        {
            TurnReply reply = Run("{\"reply\":\"Hm.\"}");
            Assert.AreEqual("Hm.", reply.Response.Reply);
            Assert.AreEqual(1, reply.Attempts);
            Assert.IsFalse(reply.FromFallback);
            Assert.IsFalse(reply.TurnNotCounted);
        }

        [Test]
        public void BrokenJson_RetriesOnceSilently()
        {
            TurnReply reply = Run("{broken", "{\"reply\":\"Second try.\"}");
            Assert.AreEqual("Second try.", reply.Response.Reply);
            Assert.AreEqual(2, reply.Attempts);
        }

        [Test]
        public void SpoilerTwice_GivesEvasiveLine_TurnNotCounted()
        {
            TurnReply reply = Run("{\"reply\":\"The contract.\"}", "{\"reply\":\"Still the contract.\"}", "{\"reply\":\"never asked\"}");
            Assert.AreEqual("Evasive line.", reply.Response.Reply);
            Assert.AreEqual(2, reply.Attempts);
            Assert.IsTrue(reply.FromFallback);
            Assert.IsTrue(reply.TurnNotCounted);
        }

        [Test]
        public void Offline_GivesContentLine_TurnCounted()
        {
            var client = new LLMClient(null, new OfflineLLMProvider(Lines), 6f) { Mode = AIMode.Offline };
            ValidationContext context = ValidationContext.FromCard(TestData.Zafir(), TestData.Ch1Scene());
            TurnReply reply = ReplyPipeline.GetReplyAsync(client, new LLMRequest { CharacterId = "Zafir" }, context, null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.AreEqual("Content line.", reply.Response.Reply);
            Assert.IsTrue(reply.FromFallback);
            Assert.IsFalse(reply.TurnNotCounted);
        }

        private sealed class ScriptedProvider : ILLMProvider
        {
            private readonly Queue<string> _answers;

            public ScriptedProvider(IEnumerable<string> answers)
            {
                _answers = new Queue<string>(answers);
            }

            public string Name => "scripted";
            public bool IsReady => true;

            public Task<LLMResult> SendAsync(LLMRequest request, Action<string> onToken, CancellationToken cancellationToken)
            {
                return Task.FromResult(new LLMResult { Success = true, Text = _answers.Dequeue(), FirstTokenSeconds = 0.1f, TotalSeconds = 0.2f });
            }
        }
    }
}
