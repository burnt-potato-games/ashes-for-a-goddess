// AI-assisted: Claude Code, 17.11.2026, Edit Mode tests for the CSV reader, importer, data check and fallback pick order (Phase 4). Reviewed by: pending.
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Ashes.Data;
using Ashes.Dialogue;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class DataImportTests
    {
        [Test]
        public void Csv_ReadsQuotesCommasAndLineBreaks()
        {
            List<CsvRow> rows = CsvReader.Read("﻿Id,Text\r\na,\"Hello, \"\"Ember\"\"\nsecond line\"\r\n\r\nb,plain\n");
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual("Hello, \"Ember\"\nsecond line", rows[0]["Text"]);
            Assert.AreEqual("b", rows[1]["Id"]);
            Assert.AreEqual("", rows[1]["Missing"]);
        }

        [Test]
        public void Characters_ImportWithSecretsValuesAndSpoilers()
        {
            var errors = new List<string>();
            List<CharacterCard> cards = DataImport.Characters(
                "Id,DisplayName,Pronouns,Emotions,FallbackEmotion,TurnLimit,UsesLLM\nZafir,Zafir,he/him,Neutral|teasing,neutral,11,yes\n",
                "Character,Chapter,Text\nZafir,4,later\nZafir,1,first\nNobody,1,x\n",
                "Character,Name,Start,MaxIncrease,MaxDecrease\nZafir,Trust,20,8,8\n",
                "Character,Keyword,UnlockChapter\nZafir,contract,7\n",
                errors);
            CharacterCard zafir = cards.Single();
            CollectionAssert.AreEqual(new[] { "neutral", "teasing" }, zafir.Emotions);
            Assert.AreEqual(11, zafir.TurnLimit);
            Assert.AreEqual(1, zafir.Secrets[0].Chapter);
            Assert.AreEqual("trust", zafir.Values[0].Name);
            Assert.AreEqual(7, zafir.SpoilerKeywords[0].UnlockChapter);
            Assert.AreEqual(1, errors.Count, "unknown character in secrets is reported");
        }

        [Test]
        public void ClueSource_ReadsLoreDocWording()
        {
            Assert.IsTrue(DataImport.TryClueSource("talk (after any other clue)", out ClueSource talk));
            Assert.AreEqual(ClueSource.Talk, talk);
            Assert.IsTrue(DataImport.TryClueSource("dance reward", out ClueSource dance));
            Assert.AreEqual(ClueSource.DanceReward, dance);
            Assert.IsFalse(DataImport.TryClueSource("telepathy", out _));
        }

        [Test]
        public void Validator_FindsDuplicatesMissingReferencesAndEmptyFields()
        {
            CharacterCard zafir = TestData.Zafir();
            SceneCard scene = TestData.Ch1Scene();
            scene.Characters.Add("Ghost");
            List<ClueData> clues = TestData.Clues();
            clues.Add(new ClueData { Id = "ch1_nura_disappears", Chapter = 1, Holder = "Nura", Source = ClueSource.Talk, JournalText = "dup", Topic = "t", PromptHint = "h" });
            clues.Add(new ClueData { Id = "ch1_bad_ref", Chapter = 1, Holder = "Guards", Source = ClueSource.Eavesdrop, JournalText = "x", Topic = "t", RequiresClue = "ch1_missing" });
            var lines = new List<FallbackLine>
            {
                new FallbackLine { Id = "L1", Character = "Zafir", Scene = "Ch1_ZafirKeyScene", Beat = "no_such_beat", Emotion = "neutral", Line = "x" },
                new FallbackLine { Id = "L2", Character = "Zafir", Emotion = "sleepy", Line = "" },
            };

            List<DataIssue> issues = DataValidator.Check(new[] { zafir }, new[] { scene }, clues, lines, "lore");
            List<string> errors = issues.Where(i => i.Severity == DataIssueSeverity.Error).Select(i => i.ToString()).ToList();
            Assert.That(errors.Any(e => e.Contains("ch1_nura_disappears") && e.Contains("used 2 times")));
            Assert.That(errors.Any(e => e.Contains("'Ghost'")));
            Assert.That(errors.Any(e => e.Contains("ch1_missing")));
            Assert.That(errors.Any(e => e.Contains("no_such_beat")));
            Assert.That(errors.Any(e => e.Contains("'sleepy'")));
            Assert.That(errors.Any(e => e.Contains("L2") && e.Contains("Line is empty")));
            Assert.That(issues.Any(i => i.Severity == DataIssueSeverity.Warning && i.Message.Contains("Nura")), "missing card is a warning");
        }

        [Test]
        public void Validator_CleanData_HasNoErrors()
        {
            var lines = new List<FallbackLine> { new FallbackLine { Id = "L1", Character = "Zafir", Scene = "Ch1_ZafirKeyScene", Beat = "uneasy_truce", Emotion = "cold", Line = "x" } };
            List<DataIssue> issues = DataValidator.Check(new[] { TestData.Zafir() }, new[] { TestData.Ch1Scene() }, TestData.Clues(), lines, "lore");
            Assert.IsEmpty(issues.Where(i => i.Severity == DataIssueSeverity.Error));
        }

        [Test]
        public void FallbackPicker_PrefersSceneBeatEmotion_ThenWidens_NoRepeat()
        {
            var lines = new List<FallbackLine>
            {
                new FallbackLine { Id = "beat_cold", Character = "Zafir", Scene = "S", Beat = "truce", Emotion = "cold", Line = "a" },
                new FallbackLine { Id = "beat_any", Character = "Zafir", Scene = "S", Beat = "truce", Emotion = "teasing", Line = "b" },
                new FallbackLine { Id = "scene", Character = "Zafir", Scene = "S", Beat = "any", Emotion = "neutral", Line = "c" },
                new FallbackLine { Id = "evasive", Character = "Zafir", Type = FallbackType.Hesitate, Line = "d" },
            };
            var picker = new FallbackPicker(lines, seed: 1);
            Assert.AreEqual("beat_cold", picker.Pick("Zafir", FallbackType.Content, "S", "truce", "cold").Id);
            Assert.AreEqual("beat_any", picker.Pick("Zafir", FallbackType.Content, "S", "truce", "cold").Id, "no repeat → next tier");
            Assert.AreEqual("scene", picker.Pick("Zafir", FallbackType.Content, "S", "", "neutral").Id);
            Assert.AreEqual("evasive", picker.Pick("Zafir", FallbackType.Hesitate, "S", "", "").Id);
            Assert.IsNull(picker.Pick("Nura", FallbackType.Content, "S", "", ""));
        }

        [Test]
        public void Offline_SplitsGesture_AndPassesTheValidator()
        {
            var lines = new List<FallbackLine> { new FallbackLine { Id = "g", Character = "Zafir", Emotion = "teasing", Line = "[He tilts his head.] Not tonight." } };
            var offline = new OfflineLLMProvider(lines);
            string text = offline.SendAsync(new LLMRequest { CharacterId = "Zafir" }, null, CancellationToken.None).Result.Text;
            JObject json = JObject.Parse(text);
            Assert.AreEqual("Not tonight.", (string)json["reply"]);
            Assert.AreEqual("He tilts his head.", (string)json["gesture"]);
            ValidationContext context = ValidationContext.FromCard(TestData.Zafir(), TestData.Ch1Scene());
            Assert.AreEqual(ValidationOutcome.Ok, ResponseValidator.Validate(text, context).Outcome);
        }
    }
}
