// AI-assisted: Claude Code, 24.11.2026, Edit Mode tests for tailing Zafir (Chapter 1 Do 2) and the after-dance goal and ending line (Phase 12). Reviewed by: pending.
using Ashes.Core;
using Ashes.Gameplay;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class TailRulesTests
    {
        [Test]
        public void Zafir_WaitsWhenFarBehind_TooCloseCountsAsSeen()
        {
            Assert.IsTrue(TailRules.ShouldWait(30f));
            Assert.IsFalse(TailRules.ShouldWait(10f));
            Assert.IsTrue(TailRules.IsTooClose(1.5f));
            Assert.IsFalse(TailRules.IsTooClose(6f));
            Assert.IsTrue(TailRules.GlanceDue(7.1f));
            Assert.IsFalse(TailRules.GlanceDue(3f));
        }

        [Test]
        public void Schedule_Practice_Fountain_DanceFloor_KnifeSpot()
        {
            Assert.AreEqual(ZafirSpot.Practice, TailRules.SpotFor(DayPhase.Day, false), "before Sahra meets Nura");
            Assert.AreEqual(ZafirSpot.Fountain, TailRules.SpotFor(DayPhase.Day, true));
            Assert.AreEqual(ZafirSpot.DanceFloor, TailRules.SpotFor(DayPhase.Night, true));
            Assert.AreEqual(ZafirSpot.TailEnd, TailRules.SpotFor(DayPhase.KeyScene, true));
            Assert.AreEqual(ZafirSpot.TailEnd, TailRules.SpotFor(DayPhase.Ending, true));
        }

        [Test]
        public void KnifeLine_CleanOrSeen()
        {
            StringAssert.Contains("Careful, Little Ember", TailRules.KnifeLine(false));
            StringAssert.Contains("Sloppy, Little Ember", TailRules.KnifeLine(true));
        }

        [Test]
        public void Chapter1_AfterTheDance_GoalIsTheTail_AndItHasAnEndingLine()
        {
            var flow = new ChapterFlow();
            flow.StartChapter(1);
            flow.ForceNightfall();
            flow.CompleteNight();
            Assert.AreEqual(DayPhase.KeyScene, flow.Phase);
            StringAssert.StartsWith("Follow Zafir", flow.GoalLine());
            StringAssert.Contains("knife", flow.Info.EndingLine);
            var ch2 = new ChapterFlow();
            ch2.StartChapter(4); // Chapters 2 and 3 have their own after-dance goals now
            ch2.ForceNightfall();
            ch2.CompleteNight();
            Assert.AreEqual(ch2.Info.Question, ch2.GoalLine(), "chapters without a tail keep the question");
        }
    }
}
