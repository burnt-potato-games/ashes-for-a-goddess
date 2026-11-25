// AI-assisted: Claude Code, 24.11.2026, Edit Mode tests for guard sight and the Suspicion meter rules (distance and movement, close catch), and the Barks.csv import (Phase 10). Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Data;
using Ashes.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class StealthRulesTests
    {
        private static float SecondsToCatch(float rate)
        {
            float v = 0f, t = 0f;
            while (!StealthRules.IsCaught(v) && t < 60f) { v = StealthRules.Step(v, true, rate, 0.1f); t += 0.1f; }
            return t;
        }

        [Test]
        public void ViewCone_70Degrees_9Metres()
        {
            Vector3 eye = Vector3.zero, fwd = Vector3.forward;
            Assert.IsTrue(StealthRules.InViewCone(eye, fwd, new Vector3(0, 0, 8.9f)));
            Assert.IsFalse(StealthRules.InViewCone(eye, fwd, new Vector3(0, 0, 9.2f)), "out of range");
            Assert.IsTrue(StealthRules.InViewCone(eye, fwd, Quaternion.Euler(0, 34, 0) * Vector3.forward * 5f));
            Assert.IsFalse(StealthRules.InViewCone(eye, fwd, Quaternion.Euler(0, 36, 0) * Vector3.forward * 5f), "outside the 35° half-angle");
            Assert.IsFalse(StealthRules.InViewCone(eye, fwd, new Vector3(0, 0, -3f)), "behind him");
        }

        [Test]
        public void Motion_FromSpeedAndRunButton()
        {
            Assert.AreEqual(SahraMotion.Standing, StealthRules.MotionFrom(0.05f, false));
            Assert.AreEqual(SahraMotion.Walking, StealthRules.MotionFrom(2.2f, false));
            Assert.AreEqual(SahraMotion.Running, StealthRules.MotionFrom(2.2f, true));
            Assert.AreEqual(SahraMotion.Running, StealthRules.MotionFrom(4.5f, false));
        }

        [Test]
        public void MidRange_WalkingTakesAFewSeconds_RunningFaster_StandingSlower()
        {
            float walk = SecondsToCatch(StealthRules.RateWhileSeen(5f, SahraMotion.Walking, false));
            float run = SecondsToCatch(StealthRules.RateWhileSeen(5f, SahraMotion.Running, false));
            float stand = SecondsToCatch(StealthRules.RateWhileSeen(5f, SahraMotion.Standing, false));
            Assert.That(walk, Is.InRange(2.5f, 4.1f), "walking in full view at mid range");
            Assert.Less(run, walk);
            Assert.Greater(stand, walk);
            Assert.Greater(StealthRules.RateWhileSeen(2f, SahraMotion.Walking, false), StealthRules.RateWhileSeen(8f, SahraMotion.Walking, false), "closer is faster");
            Assert.Greater(StealthRules.RateWhileSeen(5f, SahraMotion.Walking, true), StealthRules.RateWhileSeen(5f, SahraMotion.Walking, false), "restricted room is faster");
        }

        [Test]
        public void Close_CaughtInAboutThreeQuartersOfASecond()
        {
            float t = SecondsToCatch(StealthRules.RateWhileSeen(1f, SahraMotion.Standing, false));
            Assert.That(t, Is.InRange(0.7f, 0.85f));
        }

        [Test]
        public void Meter_FallsOutOfSight_StaysIn0To100()
        {
            Assert.AreEqual(42f, StealthRules.Step(50f, false, 0f, 1f), 0.001f, "−8/s out of view");
            Assert.AreEqual(0f, StealthRules.Step(1f, false, 0f, 1f), "never below 0");
            Assert.AreEqual(100f, StealthRules.Step(95f, true, 80f, 1f));
            Assert.IsFalse(StealthRules.IsCaught(99.9f));
        }

        [Test]
        public void Guards_PauseFromNightfallUntilTheDanceEnds_CheckpointsByPhase()
        {
            Assert.IsTrue(StealthRules.GuardsActive(Ashes.Core.DayPhase.Day));
            Assert.IsFalse(StealthRules.GuardsActive(Ashes.Core.DayPhase.Night), "on the way to the Throne Hall and the dance");
            Assert.IsTrue(StealthRules.GuardsActive(Ashes.Core.DayPhase.KeyScene), "after the dance");
            Assert.IsFalse(StealthRules.GuardsActive(Ashes.Core.DayPhase.Ending));
            Assert.IsTrue(StealthRules.CaughtRestartsTheDay(Ashes.Core.DayPhase.Day));
            Assert.IsFalse(StealthRules.CaughtRestartsTheDay(Ashes.Core.DayPhase.KeyScene), "caught at night: back to just after the dance");
            Assert.IsTrue(StealthRules.CaughtByDayKeepsProgress(Ashes.Core.DayPhase.Day), "by day: back to the room, the quest goes on");
            Assert.IsFalse(StealthRules.CaughtByDayKeepsProgress(Ashes.Core.DayPhase.KeyScene), "after the dance the night checkpoint is used");
        }

        [Test]
        public void ChapterGuards_OnDutyOnlyInTheirChapter_UntilTheirFlag()
        {
            Assert.IsTrue(StealthRules.OnDuty(0, 4, false), "every chapter");
            Assert.IsTrue(StealthRules.OnDuty(2, 2, false));
            Assert.IsFalse(StealthRules.OnDuty(2, 1, false));
            Assert.IsFalse(StealthRules.OnDuty(2, 2, true), "the search is over");
        }

        [Test]
        public void WithinRadius_IgnoresHeight()
        {
            Assert.IsTrue(StealthRules.WithinRadius(Vector3.zero, new Vector3(10f, 5f, 0f), 14f));
            Assert.IsFalse(StealthRules.WithinRadius(Vector3.zero, new Vector3(10f, 0f, 10f), 14f));
        }

        [Test]
        public void SideCharacterPrompt_KnowsVashirIsTheKing()
        {
            StringAssert.Contains("Vashir is the King", Ashes.Dialogue.PromptBuilder.NoInventedFactsRule);
            StringAssert.Contains("Zafir is a dancer", Ashes.Dialogue.PromptBuilder.NoInventedFactsRule);
        }

        [Test]
        public void BarksCsv_LinesAndClue_AreImported()
        {
            string csv = "Id,Speaker,Chapter,Lines,ClueId\n" +
                         "CH1_Guards_Lattice,Guards,1,\"Guard: One.|Second guard: Two, three.\",CH1_GUARDS_BLADE\n";
            List<BarkData> barks = DataImport.Barks(csv, new List<string>());
            Assert.AreEqual("ch1_guards_lattice", barks[0].Id);
            CollectionAssert.AreEqual(new[] { "Guard: One.", "Second guard: Two, three." }, barks[0].Lines);
            Assert.AreEqual("ch1_guards_blade", barks[0].ClueId);
        }
    }
}
