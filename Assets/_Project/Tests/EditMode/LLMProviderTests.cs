// AI-assisted: Claude Code, 17.11.2026, Edit Mode tests for the Phase 3 stream parser, request body, server arguments and offline fallback (offline lines from data, Phase 4). Reviewed by: pending.
using System;
using System.Threading;
using System.Threading.Tasks;
using Ashes.Dialogue;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class LLMProviderTests
    {
        [Test]
        public void StreamParser_JoinsPieces_AcrossSplitChunks()
        {
            var parser = new ServerSentEventsParser();
            parser.Feed("data: {\"choices\":[{\"delta\":{\"content\":\"{\\\"reply\\\": \\\"Hel\"}}]}\n\ndata: {\"choi");
            parser.Feed("ces\":[{\"delta\":{\"content\":\"lo\\\"}\"}}]}\n\ndata: [DONE]\n\n");
            Assert.AreEqual("{\"reply\": \"Hello\"}", parser.Text);
            Assert.IsTrue(parser.Done);
        }

        [Test]
        public void StreamParser_SkipsBrokenChunk()
        {
            var parser = new ServerSentEventsParser();
            parser.Feed("data: {not json\n\ndata: {\"choices\":[{\"delta\":{\"content\":\"ok\"}}]}\n\n");
            Assert.AreEqual("ok", parser.Text);
        }

        [Test]
        public void RequestBody_IsStreamed_JsonMode_ThinkingOff()
        {
            var request = new LLMRequest { Temperature = 0.6f, MaxTokens = 200 };
            request.Messages.Add(new LLMMessage("system", "You are Zafir."));
            request.Messages.Add(new LLMMessage("user", "Hello"));
            JObject body = JObject.Parse(ChatRequestBody.Build(request, "ashes-local"));
            Assert.AreEqual("ashes-local", (string)body["model"]);
            Assert.IsTrue((bool)body["stream"]);
            Assert.IsTrue((bool)body["cache_prompt"]);
            Assert.AreEqual("json_object", (string)body["response_format"]["type"]);
            Assert.IsFalse((bool)body["chat_template_kwargs"]["enable_thinking"]);
            Assert.AreEqual(2, ((JArray)body["messages"]).Count);
            Assert.AreEqual("system", (string)body["messages"][0]["role"]);
        }

        [Test]
        public void ServerArguments_AddDeviceOnlyWhenSet()
        {
            string gpu = LocalModelPaths.BuildServerArguments("C:/m.gguf", 8731, 4096, "ashes-local", "", -1);
            string cpu = LocalModelPaths.BuildServerArguments("C:/m.gguf", 8731, 4096, "ashes-local", "none", -1);
            StringAssert.Contains("--port 8731", gpu);
            StringAssert.Contains("--reasoning off", gpu);
            StringAssert.DoesNotContain("--device", gpu);
            StringAssert.Contains("--device none", cpu);
        }

        [Test]
        public void BestGpu_SkipsIntegratedAndCpu_PicksMostMemory()
        {
            const string laptop = "Available devices:\n  Vulkan0: Intel(R) UHD Graphics (8079 MiB, 7000 MiB free)\n  Vulkan1: NVIDIA GeForce RTX 3050 Ti Laptop GPU (4096 MiB, 3910 MiB free)\n";
            Assert.AreEqual("Vulkan1", LocalModelPaths.PickBestGpu(laptop));
            Assert.AreEqual("Vulkan0", LocalModelPaths.PickBestGpu("  Vulkan0: Intel(R) Iris(R) Xe Graphics (8000 MiB, 7000 MiB free)"), "only an integrated GPU: still use it");
            Assert.AreEqual("", LocalModelPaths.PickBestGpu("Available devices:\n"));
            Assert.AreEqual("CUDA1", LocalModelPaths.PickBestGpu("  CUDA0: GPU A (4096 MiB, 1 MiB free)\n  CUDA1: GPU B (8192 MiB, 1 MiB free)"));
        }

        [Test]
        public void Layers_LeaveRoomForTheGame()
        {
            Assert.AreEqual(22, LocalModelPaths.LayersFor(2489), "4 GB card with Unreal open");
            Assert.AreEqual(14, LocalModelPaths.LayersFor(130), "a full card still reads the prompt");
            Assert.AreEqual(-1, LocalModelPaths.LayersFor(7500), "all of it fits");
            Assert.AreEqual(2489, LocalModelPaths.FreeFromNvidiaSmi("2489\r\n"));
            Assert.AreEqual(2489, LocalModelPaths.FreeFromNvidiaSmi("2489\n512\n"));
            Assert.AreEqual(-1, LocalModelPaths.FreeFromNvidiaSmi("NVIDIA-SMI has failed"));
        }

        [Test]
        public void ModelDirectory_EnvironmentWins()
        {
            Assert.AreEqual("D:/AshesLLM", LocalModelPaths.ResolveDirectory("D:/AshesLLM", "C:/Game/StreamingAssets", "LLM"));
            StringAssert.EndsWith("LLM", LocalModelPaths.ResolveDirectory("", "C:/Game/StreamingAssets", "LLM"));
        }

        [Test]
        public void ModelNotReady_FallsBackToOffline_WithValidJson()
        {
            var client = new LLMClient(new NeverReadyProvider(), new OfflineLLMProvider(), 6f);
            var request = new LLMRequest { CharacterId = "Zafir" };
            LLMResult result = client.RequestReplyAsync(request, null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.IsTrue(result.Success);
            Assert.IsTrue(result.FromOffline);
            JObject json = JObject.Parse(result.Text);
            Assert.IsFalse(string.IsNullOrEmpty((string)json["reply"]));
        }

        [Test]
        public void ModelFailure_FallsBackToOffline()
        {
            var client = new LLMClient(new FailingProvider(), new OfflineLLMProvider(), 6f);
            LLMResult result = client.RequestReplyAsync(new LLMRequest { CharacterId = "Zafir" }, null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.IsTrue(result.Success);
            Assert.IsTrue(result.FromOffline);
            Assert.AreEqual(LLMFailure.Timeout, result.Failure);
        }

        [Test]
        public void Offline_NeverRepeatsTheSameLineTwiceInARow()
        {
            var lines = new[]
            {
                new Ashes.Data.FallbackLine { Id = "a", Character = "Zafir", Line = "One." },
                new Ashes.Data.FallbackLine { Id = "b", Character = "Zafir", Line = "Two." },
            };
            var offline = new OfflineLLMProvider(lines);
            var request = new LLMRequest { CharacterId = "Zafir" };
            string first = offline.SendAsync(request, null, CancellationToken.None).Result.Text;
            string second = offline.SendAsync(request, null, CancellationToken.None).Result.Text;
            Assert.AreNotEqual(first, second);
        }

        private sealed class NeverReadyProvider : ILLMProvider
        {
            public string Name => "never";
            public bool IsReady => false;

            public Task<LLMResult> SendAsync(LLMRequest request, Action<string> onToken, CancellationToken cancellationToken)
            {
                throw new InvalidOperationException("must not be called when not ready");
            }
        }

        private sealed class FailingProvider : ILLMProvider
        {
            public string Name => "failing";
            public bool IsReady => true;

            public Task<LLMResult> SendAsync(LLMRequest request, Action<string> onToken, CancellationToken cancellationToken)
            {
                return Task.FromResult(LLMResult.Fail(LLMFailure.Timeout, "test timeout"));
            }
        }
    }
}
