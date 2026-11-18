// AI-assisted: Claude Code, 17.11.2026, Edit Mode tests for ResponseValidator: JSON, emotions, clamps, length, beats, clues, spoilers, safety (Phase 4; id slips Phase 6). Reviewed by: pending.
using System.Linq;
using Ashes.Dialogue;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class ResponseValidatorTests
    {
        private static ValidationContext Context(int chapter = 1)
        {
            return ValidationContext.FromCard(TestData.Zafir(), TestData.Ch1Scene(chapter), new[] { "ch1_nura_disappears" });
        }

        [Test]
        public void ValidJson_IsAccepted_WithAllFields()
        {
            string json = "{\"reply\":\"Go to bed, Little Ember.\",\"emotion\":\"teasing\",\"gesture\":\"tilts his head\",\"trust_delta\":3,\"affection_delta\":-2," +
                          "\"beats\":[\"sahra_confronts_blade\"],\"suggestions\":[\"Why?\",\"No.\",\"Show me.\"],\"off_topic\":false,\"clues\":[\"ch1_nura_disappears\"]}";
            ValidationResult result = ResponseValidator.Validate(json, Context());
            Assert.AreEqual(ValidationOutcome.Ok, result.Outcome);
            Assert.AreEqual("Go to bed, Little Ember.", result.Response.Reply);
            Assert.AreEqual("teasing", result.Response.Emotion);
            Assert.AreEqual("tilts his head", result.Response.Gesture);
            Assert.AreEqual(3, result.Response.Deltas["trust"]);
            Assert.AreEqual(-2, result.Response.Deltas["affection"]);
            CollectionAssert.AreEqual(new[] { "sahra_confronts_blade" }, result.Response.Beats);
            CollectionAssert.AreEqual(new[] { "ch1_nura_disappears" }, result.Response.Clues);
            Assert.AreEqual(3, result.Response.Suggestions.Count);
        }

        [Test]
        public void JsonInsideCodeFence_IsParsed()
        {
            ValidationResult result = ResponseValidator.Validate("Sure!\n```json\n{\"reply\":\"Hm.\",\"emotion\":\"neutral\"}\n```", Context());
            Assert.AreEqual(ValidationOutcome.Ok, result.Outcome);
            Assert.AreEqual("Hm.", result.Response.Reply);
        }

        [Test]
        public void BrokenJson_AsksForRetry()
        {
            Assert.AreEqual(ValidationOutcome.RetryBrokenJson, ResponseValidator.Validate("{\"reply\": \"Hm", Context()).Outcome);
            Assert.AreEqual(ValidationOutcome.RetryBrokenJson, ResponseValidator.Validate("no json here", Context()).Outcome);
            Assert.AreEqual(ValidationOutcome.RetryBrokenJson, ResponseValidator.Validate("{\"emotion\":\"cold\"}", Context()).Outcome);
        }

        [Test]
        public void UnknownEmotion_UsesFallbackEmotion()
        {
            ValidationResult result = ResponseValidator.Validate("{\"reply\":\"Hm.\",\"emotion\":\"furious\"}", Context());
            Assert.AreEqual(ValidationOutcome.Ok, result.Outcome);
            Assert.AreEqual("neutral", result.Response.Emotion);
        }

        [Test]
        public void ImpossibleDelta_IsClamped()
        {
            ValidationResult result = ResponseValidator.Validate("{\"reply\":\"Hm.\",\"emotion\":\"tender\",\"trust_delta\":50,\"affection_delta\":\"-30\"}", Context());
            Assert.AreEqual(8, result.Response.Deltas["trust"]);
            Assert.AreEqual(-8, result.Response.Deltas["affection"]);
        }

        [Test]
        public void StringDeltaWithPlus_IsRead()
        {
            ValidationResult result = ResponseValidator.Validate("{\"reply\":\"Hm.\",\"trust_delta\":\"+5\"}", Context());
            Assert.AreEqual(5, result.Response.Deltas["trust"]);
            Assert.AreEqual(0, result.Response.Deltas["affection"]);
        }

        [Test]
        public void OverLongReply_IsCutTo80Words()
        {
            string reply = string.Join(" ", Enumerable.Repeat("word", 120));
            ValidationResult result = ResponseValidator.Validate("{\"reply\":\"" + reply + "\"}", Context());
            Assert.AreEqual(ValidationOutcome.Ok, result.Outcome);
            Assert.AreEqual(80, result.Response.Reply.Split(' ').Length);
            StringAssert.EndsWith("...", result.Response.Reply);
        }

        [Test]
        public void FreeSentenceBeatsAndUnknownClues_AreDropped()
        {
            string json = "{\"reply\":\"Hm.\",\"beats\":[\"Sahra asks about the knife\",\"UNEASY_TRUCE\"],\"clues\":[\"ch1_guards_blade\",\"made_up\"]}";
            ValidationResult result = ResponseValidator.Validate(json, Context());
            CollectionAssert.AreEqual(new[] { "uneasy_truce" }, result.Response.Beats);
            Assert.IsEmpty(result.Response.Clues);
        }

        [Test]
        public void SmallIdSlips_AreAccepted_SentencesStillDropped()
        {
            string json = "{\"reply\":\"Hm.\",\"beats\":[\"sa_hra_confronts_blade\",\"Uneasy-Truse\",\"they agree on a truce\"]}";
            ValidationResult result = ResponseValidator.Validate(json, Context());
            CollectionAssert.AreEquivalent(new[] { "sahra_confronts_blade", "uneasy_truce" }, result.Response.Beats);
        }

        [Test]
        public void DescriptionSuggestions_AreDropped()
        {
            string json = "{\"reply\":\"Hm.\",\"suggestions\":[\"Apologizes for asking about the king and asks about the festival instead.\",\"Sahra steps closer.\",\"Tell me about the festival.\"]}";
            ValidationResult result = ResponseValidator.Validate(json, Context());
            CollectionAssert.AreEqual(new[] { "Tell me about the festival." }, result.Response.Suggestions);
        }

        [Test]
        public void LockedSpoiler_AsksToRegenerate_UnlockedPasses()
        {
            const string json = "{\"reply\":\"I came here to kill Vashir.\"}";
            Assert.AreEqual(ValidationOutcome.Regenerate, ResponseValidator.Validate(json, Context(1)).Outcome);
            Assert.AreEqual(ValidationOutcome.Ok, ResponseValidator.Validate(json, Context(4)).Outcome);
        }

        [Test]
        public void NeverUnlockedSpoiler_StaysLocked_InChapter7()
        {
            Assert.AreEqual(ValidationOutcome.Regenerate, ResponseValidator.Validate("{\"reply\":\"You are the phoenix.\"}", Context(7)).Outcome);
        }

        [Test]
        public void SpoilerMatchesWholeWordsOnly()
        {
            Assert.AreEqual(ValidationOutcome.Ok, ResponseValidator.Validate("{\"reply\":\"The muscles contracted.\"}", Context(1)).Outcome);
            Assert.AreEqual(ValidationOutcome.Regenerate, ResponseValidator.Validate("{\"reply\":\"There is a Contract.\"}", Context(1)).Outcome);
        }

        [Test]
        public void UnsafeWords_AskToRegenerate()
        {
            Assert.AreEqual(ValidationOutcome.Regenerate, ResponseValidator.Validate("{\"reply\":\"Go and kill yourself.\"}", Context()).Outcome);
        }

        [Test]
        public void EmphasisMarkers_AreStripped()
        {
            ValidationResult result = ResponseValidator.Validate("{\"reply\":\"*You* are _brave_.\",\"gesture\":\"*smiles*\"}", Context());
            Assert.AreEqual("You are brave.", result.Response.Reply);
            Assert.AreEqual("smiles", result.Response.Gesture);
        }

        [Test]
        public void OffTopicAndSuggestions_AreRead_SuggestionsCappedAt3()
        {
            ValidationResult result = ResponseValidator.Validate("{\"reply\":\"What?\",\"off_topic\":true,\"suggestions\":[\"a\",\"b\",\"c\",\"d\",5]}", Context());
            Assert.IsTrue(result.Response.OffTopic);
            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, result.Response.Suggestions);
        }
    }
}
