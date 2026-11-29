// AI-assisted: Claude Code, 24.11.2026, Edit Mode tests for the nightly dance grading: note times, hit window, misses, outcome bands, fixed outcome, placeholder chart (Phase 11). Reviewed by: pending.
using Ashes.Data;
using Ashes.Gameplay;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class DanceGraderTests
    {
        private static DanceChart Chart(params (float beat, int lane)[] notes)
        {
            var chart = new DanceChart { Id = "T", Bpm = 120f };
            foreach (var n in notes) chart.Notes.Add(new DanceNote { Beat = n.beat, Lane = n.lane });
            return chart;
        }

        [Test]
        public void NoteTimes_FollowTheBpm_AfterTheLeadIn()
        {
            var g = new DanceGrader(Chart((4, 2), (0, 1)));
            Assert.AreEqual(DanceGrader.LeadIn, g.Times[0], 0.0001f, "sorted: beat 0 first");
            Assert.AreEqual(DanceGrader.LeadIn + 2f, g.Times[1], 0.0001f, "beat 4 at 120 bpm = 2 s");
            Assert.AreEqual(2, g.Lanes[1]);
        }

        [Test]
        public void Press_HitsOnlyTheRightLane_WithinTheWindow()
        {
            var g = new DanceGrader(Chart((0, 1), (2, 3)));
            float t0 = g.Times[0];
            Assert.IsFalse(g.Press(2, t0), "wrong lane");
            Assert.IsFalse(g.Press(1, t0 - 0.3f), "too early");
            Assert.IsTrue(g.Press(1, t0 + 0.2f));
            Assert.IsFalse(g.Press(1, t0 + 0.2f), "already hit");
            Assert.AreEqual(1, g.Hits);
        }

        [Test]
        public void Expire_CountsMisses_AndFinishes()
        {
            var g = new DanceGrader(Chart((0, 1), (2, 3)));
            g.Expire(g.Times[1] + 0.3f);
            Assert.AreEqual(2, g.Misses);
            Assert.IsTrue(g.Finished);
            Assert.AreEqual(0f, g.Accuracy);
        }

        [Test]
        public void Outcome_Bands_AndFixedOutcome()
        {
            Assert.AreEqual(DanceOutcome.Great, DanceGrader.OutcomeFor(0.81f));
            Assert.AreEqual(DanceOutcome.Fine, DanceGrader.OutcomeFor(0.8f));
            Assert.AreEqual(DanceOutcome.Fine, DanceGrader.OutcomeFor(0.4f));
            Assert.AreEqual(DanceOutcome.Poor, DanceGrader.OutcomeFor(0.39f));
            Assert.AreEqual(DanceOutcome.Great, DanceGrader.Outcome(new DanceChart { FixedOutcome = "great" }, 0f), "story nights");
        }

        [Test]
        public void PlaceholderChart_FillsThirtySeconds_InAllLanes()
        {
            DanceChart chart = DanceGrader.PlaceholderChart("Night1", 100f, 30f, "ch1_nobles_doors");
            Assert.Greater(chart.Notes.Count, 35);
            for (int lane = 1; lane <= 4; lane++) Assert.IsTrue(chart.Notes.Exists(n => n.Lane == lane));
            Assert.AreEqual("ch1_nobles_doors", chart.RewardClue);
        }
    }
}
