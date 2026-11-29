// AI-assisted: Claude Code, 25.11.2026, Edit Mode tests for keeping a shown reply (Merve 25.11): the stream ends at the complete JSON object; a timed-out stream is kept up to its last full sentence instead of being replaced. Reviewed by: pending.
using Ashes.Dialogue;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class PartialReplyTests
    {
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
