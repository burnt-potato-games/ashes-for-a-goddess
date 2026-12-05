// AI-assisted: Claude Code, 04.12.2026, Edit Mode tests for the Celestial notice rules: tags per kind, how long a notice stays, the "New clue" line (Phase 15 Celestial step 4). Reviewed by: pending.
using Ashes.Data;
using Ashes.UI;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class CelestialNoticeRulesTests
    {
        [Test]
        public void EveryKind_HasTheKitsTag_PlainHasNone()
        {
            Assert.AreEqual("NEW CLUE", CelestialNoticeView.TagFor(NoticeKind.Clue));
            Assert.AreEqual("SECRET OVERHEARD", CelestialNoticeView.TagFor(NoticeKind.Secret));
            Assert.AreEqual("NIGHT FALLS", CelestialNoticeView.TagFor(NoticeKind.Night));
            Assert.AreEqual("FAVOR OF THE KING", CelestialNoticeView.TagFor(NoticeKind.Favor));
            Assert.AreEqual("NEW QUESTION", CelestialNoticeView.TagFor(NoticeKind.Question));
            Assert.AreEqual("CAUGHT", CelestialNoticeView.TagFor(NoticeKind.Caught));
            Assert.AreEqual("", CelestialNoticeView.TagFor(NoticeKind.Plain));
        }

        [Test]
        public void ANotice_StaysTheKits3_8s_SoonerInAQueue_LongerForLongLines()
        {
            Assert.AreEqual(3.8f, CelestialNoticeView.ExitTime("Short line.", false), 1e-4f);
            Assert.AreEqual(3.0f, CelestialNoticeView.ExitTime("Short line.", true), 1e-4f);
            string longLine = new string('a', 180);
            Assert.AreEqual(5.8f, CelestialNoticeView.ExitTime(longLine, false), 1e-4f, "at most 2 s more");
            Assert.Greater(CelestialNoticeView.ExitTime(new string('a', 120), false), 3.8f);
        }

        [Test]
        public void NewClueLine_ShowsTheClue_ThenWhereToReadIt()
        {
            var clue = new ClueData { Id = "c1", JournalText = "Nura: Zafir leaves after every dance." };
            string celestial = ToastView.ClueLine(clue, true);
            StringAssert.StartsWith("Nura: Zafir leaves after every dance.", celestial);
            StringAssert.Contains("Tab · Rumor Journal", celestial);
            StringAssert.StartsWith("New clue · Tab: journal", ToastView.ClueLine(clue, false), "the old toast keeps its wording");
        }
    }
}
