// AI-assisted: Claude Code, 25.11.2026, Edit Mode tests for keeping a shown reply (Merve 25.11): the stream ends at the complete JSON object; a timed-out stream is kept up to its last full sentence instead of being replaced. Reviewed by: pending.
using Ashes.Dialogue;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class PartialReplyTests
    {
        [Test]
        public void ReplyDone_OnlyOnceItIsClosed()
        {
            Assert.IsFalse(PartialReply.ReplyDone("{\"emotion\":\"calm\""));
            Assert.IsFalse(PartialReply.ReplyDone("{\"emotion\":\"calm\",\"reply\":\"Sit down, Sahra."));
            Assert.IsTrue(PartialReply.ReplyDone("{\"emotion\":\"calm\",\"reply\":\"Sit down, Sahra.\","));
        }

        [Test]
        public void Salvage_KeepsEveryFinishedField()
        {
            string saved = PartialReply.Salvage("{\"emotion\":\"calm\",\"reply\":\"Sit down beside me, Sahra.\",\"suggestions\":[\"Why, though?\",\"No.\",\"Yes.\"],\"deltas\":{\"trust\":4},\"beats\":[\"a");
            var obj = Newtonsoft.Json.Linq.JObject.Parse(saved);
            Assert.AreEqual("Sit down beside me, Sahra.", (string)obj["reply"]);
            Assert.AreEqual(3, ((Newtonsoft.Json.Linq.JArray)obj["suggestions"]).Count);
            Assert.AreEqual(4, (int)obj["deltas"]["trust"]);
            obj = Newtonsoft.Json.Linq.JObject.Parse(PartialReply.Salvage("{\"reply\":\"Sit down beside me, Sahra.\",\"trust_delta\":4,\"suggestions\":[\"Why, though?\",\"No"));
            Assert.AreEqual(4, (int)obj["trust_delta"]);
            Assert.AreEqual(1, ((Newtonsoft.Json.Linq.JArray)obj["suggestions"]).Count, "only the whole ones");
        }

        [Test]
        public void CompleteObject_IsSeen_EvenWithTextAfterIt_AndBracesInStrings()
        {
            Assert.IsFalse(PartialReply.IsCompleteObject("{\"reply\": \"Come {closer"));
            Assert.IsTrue(PartialReply.IsCompleteObject("{\"reply\": \"Come {closer}.\", \"emotion\": \"serene\"}"));
            Assert.IsTrue(PartialReply.IsCompleteObject("{\"reply\": \"Yes.\"}\n<extra words>"));
        }

        [Test]
        public void TimedOutStream_KeepsWhatWasShown_UpToTheLastSentence()
        {
            string kept = PartialReply.Salvage("{\"emotion\": \"curious\", \"reply\": \"Faith is a dancer's only veil. Tell me, child, what do you");
            StringAssert.Contains("\"reply\":\"Faith is a dancer's only veil.\"", kept);
            StringAssert.Contains("\"emotion\":\"curious\"", kept);
            Assert.IsTrue(ResponseValidatorIsJson(kept));
        }

        [Test]
        public void TooLittle_IsNotKept()
        {
            Assert.IsNull(PartialReply.Salvage("{\"reply\": \"So"));
            Assert.IsNull(PartialReply.Salvage("{\"emotion\": \"serene\""));
        }

        private static bool ResponseValidatorIsJson(string text)
        {
            try { Newtonsoft.Json.Linq.JObject.Parse(text); return true; }
            catch { return false; }
        }
    }
}
