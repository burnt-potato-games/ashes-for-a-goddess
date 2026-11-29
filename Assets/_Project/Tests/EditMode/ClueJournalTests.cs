// AI-assisted: Claude Code, 23.11.2026, Edit Mode tests for the Rumor Journal rules and its text (Phase 9). Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Core;
using Ashes.Data;
using Ashes.UI;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class ClueJournalTests
    {
        private static List<ClueData> Chapter1()
        {
            List<ClueData> clues = TestData.Clues();
            clues.Add(new ClueData { Id = "ch1_omar_kings_door", Chapter = 1, Holder = "Omar", Source = ClueSource.Talk, JournalText = "Omar: near the King's Chamber.", Topic = "Seen Zafir at night?" });
            clues.Add(new ClueData { Id = "ch1_tariq_soldier_walk", Chapter = 1, Holder = "Tariq", Source = ClueSource.Talk, JournalText = "Tariq: soldier walk.", Topic = "He walks like a soldier." });
            return clues;
        }

        [Test]
        public void UnknownClue_IsRejected()
        {
            var journal = new ClueJournal(Chapter1());
            Assert.AreEqual(ClueAddResult.Unknown, journal.TryAdd("ch1_made_up", 1));
            Assert.AreEqual(0, journal.FoundIds.Count);
        }

        [Test]
        public void Duplicate_IsIgnored_AndAddedOnlyOnce()
        {
            var journal = new ClueJournal(Chapter1());
            int toasts = 0;
            journal.ClueAdded += _ => toasts++;
            Assert.AreEqual(ClueAddResult.Added, journal.TryAdd("ch1_nura_disappears", 1, "Nura"));
            Assert.AreEqual(ClueAddResult.Duplicate, journal.TryAdd("CH1_NURA_DISAPPEARS", 1, "Nura"));
            Assert.AreEqual(1, toasts);
            Assert.AreEqual(1, journal.CountIn(1));
        }

        [Test]
        public void OnlyItsHolder_InItsChapter_CanGiveIt()
        {
            var journal = new ClueJournal(Chapter1());
            Assert.AreEqual(ClueAddResult.WrongHolder, journal.TryAdd("ch1_nura_disappears", 1, "Zafir"));
            Assert.AreEqual(ClueAddResult.WrongChapter, journal.TryAdd("ch2_nura_other", 1, "Nura"));
            Assert.AreEqual(ClueAddResult.Added, journal.TryAdd("ch1_guards_blade", 1), "eavesdrop clues have no holder check");
        }

        [Test]
        public void RequiredClueLink_OpensAfterAnyOtherClue()
        {
            var journal = new ClueJournal(Chapter1());
            Assert.AreEqual(ClueAddResult.Locked, journal.TryAdd("ch1_nura_lantern_house", 1, "Nura"));
            journal.TryAdd("ch1_guards_blade", 1);
            Assert.AreEqual(ClueAddResult.Added, journal.TryAdd("ch1_nura_lantern_house", 1, "Nura"));
        }

        [Test]
        public void KeySceneGate_OpensAtTheRequiredCount()
        {
            var journal = new ClueJournal(Chapter1());
            journal.TryAdd("ch1_nura_disappears", 1, "Nura");
            journal.TryAdd("ch1_guards_blade", 1);
            Assert.IsFalse(journal.KeySceneOpen(1, 3), "2 clues: Zafir refuses");
            Assert.IsFalse(ChapterFlow.CanNightfall(DayPhase.Day, journal.CountIn(1), 3, true));
            journal.TryAdd("ch1_omar_kings_door", 1, "Omar");
            Assert.IsTrue(journal.KeySceneOpen(1, 3), "3 clues: he talks");
            Assert.IsTrue(ChapterFlow.CanNightfall(DayPhase.Day, journal.CountIn(1), 3, false));
            Assert.IsTrue(journal.KeySceneOpen(6, 0), "Chapters 6-7 need no clues");
        }

        [Test]
        public void Topics_ComeFromOtherCharactersClues()
        {
            var journal = new ClueJournal(Chapter1());
            journal.TryAdd("ch1_nura_disappears", 1, "Nura");
            journal.TryAdd("ch1_tariq_soldier_walk", 1, "Tariq");
            CollectionAssert.AreEqual(new[] { "t1", "He walks like a soldier." }, journal.TopicsFor("Zafir", 1));
            CollectionAssert.AreEqual(new[] { "He walks like a soldier." }, journal.TopicsFor("Nura", 1));
        }

        [Test]
        public void Load_ReplacesTheFoundClues_ForContinueAndCaught()
        {
            var journal = new ClueJournal(Chapter1());
            journal.TryAdd("ch1_nura_disappears", 1, "Nura");
            bool reloaded = false;
            journal.Reloaded += () => reloaded = true;
            journal.Load(new[] { "ch1_guards_blade", "ch1_guards_blade", "" });
            Assert.IsTrue(reloaded);
            CollectionAssert.AreEqual(new[] { "ch1_guards_blade" }, journal.FoundIds);
        }

        [Test]
        public void JournalText_ShowsFoundCluesWithSpeaker_AndQuestionMarks()
        {
            var journal = new ClueJournal(Chapter1());
            journal.TryAdd("ch1_nura_disappears", 1, "Nura");
            string text = RumorJournalView.Describe(journal, 1);
            StringAssert.Contains("• j1  <i>(Nura)</i>", text);
            Assert.AreEqual(5, text.Split('\n').Length, "1 found + 4 missing lines");
            StringAssert.Contains("• ?", text);
            Assert.AreEqual("1 of 3 clues needed · Tab: close", RumorJournalView.Footer(journal, 1, 3));
            Assert.AreEqual("Tab: close", RumorJournalView.Footer(journal, 6, 0));
        }
    }
}
