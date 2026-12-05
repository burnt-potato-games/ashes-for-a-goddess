// AI-assisted: Claude Code, 04.12.2026, Edit Mode tests for the journal book's rules: wax colours, glyphs, id lines, tabs, moons, the status line; the notice badge glyphs (Phase 15 Celestial step 9). Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Data;
using Ashes.UI;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class JournalBookRulesTests
    {
        private static ClueData Clue(string id, ClueSource source, string holder, string text, string subject = "")
            => new ClueData { Id = id, Chapter = 1, Source = source, Holder = holder, JournalText = text, Subject = subject };

        [Test]
        public void Seals_FollowHowTheClueWasLearned()
        {
            Assert.AreEqual(JournalBookView.Seal.Violet, JournalBookView.SealFor(ClueSource.Talk));
            Assert.AreEqual(JournalBookView.Seal.Ruby, JournalBookView.SealFor(ClueSource.Eavesdrop));
            Assert.AreEqual(JournalBookView.Seal.Amber, JournalBookView.SealFor(ClueSource.DanceReward));
            Assert.AreEqual(JournalBookView.Seal.Teal, JournalBookView.SealFor(ClueSource.Object));
        }

        [Test]
        public void Glyph_IsWhatTheWordsName_ElseHowItWasLearned()
        {
            Assert.AreEqual("Dagger", JournalBookView.IconFor(Clue("a", ClueSource.Eavesdrop, "Guards", "Someone saw a blade under Zafir's silks.")));
            Assert.AreEqual("Gate", JournalBookView.IconFor(Clue("b", ClueSource.Talk, "Idris", "Captain Idris opened the City Gate himself.")));
            Assert.AreEqual("Ear", JournalBookView.IconFor(Clue("c", ClueSource.Eavesdrop, "Guards", "They speak of the king.")));
            Assert.AreEqual("Speak", JournalBookView.IconFor(Clue("d", ClueSource.Talk, "Nura", "She is quiet today.")));
            Assert.AreEqual("Scroll", JournalBookView.IconFor(null));
        }

        [Test]
        public void IdLine_ReadsLikeTheKit()
        {
            Assert.AreEqual("C1-02  Overheard · Guards at the lattice screen",
                JournalBookView.MetaLine(Clue("x", ClueSource.Eavesdrop, "Guards at the lattice screen", "…"), 2));
            Assert.AreEqual("C1-01  From Nura", JournalBookView.MetaLine(Clue("y", ClueSource.Talk, "Nura", "…"), 1));
            Assert.AreEqual("C1-06  At the dance · Nobles", JournalBookView.MetaLine(Clue("z", ClueSource.DanceReward, "Nobles", "…"), 6));
        }

        [Test]
        public void Tabs_AreAllThenEachGroupOnce_AtMostFive()
        {
            var found = new List<ClueData>
            {
                Clue("1", ClueSource.Talk, "Nura", ""), Clue("2", ClueSource.Eavesdrop, "Guards", ""), Clue("3", ClueSource.Talk, "Nura", ""),
                Clue("4", ClueSource.Talk, "Omar", ""), Clue("5", ClueSource.Talk, "Tariq", ""), Clue("6", ClueSource.DanceReward, "Nobles", ""),
            };
            CollectionAssert.AreEqual(new[] { "All", "Nura", "Overheard", "Omar", "Tariq" }, JournalBookView.FilterKeys(found));
            Assert.IsTrue(JournalBookView.Matches(found[1], "Overheard"));
            Assert.IsFalse(JournalBookView.Matches(found[0], "Overheard"));
            Assert.IsTrue(JournalBookView.Matches(found[5], "All"));
        }

        [Test]
        public void Moons_LivedChaptersTheirMoon_TonightBlood_AheadDark()
        {
            Assert.AreEqual("Full", JournalBookView.MoonKind(1, 3), "Chapter 1: full moon");
            Assert.AreEqual("Half", JournalBookView.MoonKind(2, 3), "Chapter 2: waning half");
            Assert.AreEqual("Blood", JournalBookView.MoonKind(3, 3));
            Assert.AreEqual("New", JournalBookView.MoonKind(5, 3));
            Assert.AreEqual("CHAPTER II · NIGHT IX OF XXX", JournalBookView.SubLine(2));
        }

        [Test]
        public void Status_ShowsDiamondsAndWhatIsNeeded()
        {
            StringAssert.Contains("◆ ◆ ◇ ◇ ◇ ◇", JournalBookView.Status(2, 6, 3));
            StringAssert.Contains("2 of 3 clues needed", JournalBookView.Status(2, 6, 3));
            StringAssert.Contains("You know enough", JournalBookView.Status(3, 6, 3));
        }

        [Test]
        public void NoticeBadge_GetsAKitIcon_OnlyWhenBlank()
        {
            Assert.AreEqual("Eye", CelestialNoticeView.GlyphFor(NoticeKind.Caught));
            Assert.AreEqual("Ember", CelestialNoticeView.GlyphFor(NoticeKind.Plain));
            Assert.AreEqual("", CelestialNoticeView.GlyphFor(NoticeKind.Clue), "the clue badge has its own picture");
        }
    }
}
