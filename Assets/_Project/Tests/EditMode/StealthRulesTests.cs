// AI-assisted: Claude Code, 24.11.2026, Edit Mode tests for guard sight and the Suspicion meter rules, and the Barks.csv import (Phase 10). Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Data;
using Ashes.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class StealthRulesTests
    {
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
        public void Rates_RunningOrTrespassing_TheHigherCounts()
        {
            Assert.AreEqual(0f, StealthRules.RateWhileSeen(false, false));
            Assert.AreEqual(12f, StealthRules.RateWhileSeen(true, false));
            Assert.AreEqual(20f, StealthRules.RateWhileSeen(false, true));
            Assert.AreEqual(20f, StealthRules.RateWhileSeen(true, true));
        }

        [Test]
        public void Meter_RisesWhileSeen_FallsOtherwise_CaughtAt100()
        {
            float v = 0f;
            for (int i = 0; i < 10; i++) v = StealthRules.Step(v, true, 12f, 0.1f);
            Assert.AreEqual(12f, v, 0.001f, "one second running in view");
            v = StealthRules.Step(v, false, 0f, 1f);
            Assert.AreEqual(7f, v, 0.001f, "−5/s out of view");
            Assert.AreEqual(7f - 0.5f, StealthRules.Step(v, true, 0f, 0.1f), 0.001f, "seen walking: no rise");
            Assert.AreEqual(0f, StealthRules.Step(1f, false, 0f, 1f), "never below 0");
            float full = StealthRules.Step(95f, true, 20f, 1f);
            Assert.AreEqual(100f, full);
            Assert.IsTrue(StealthRules.IsCaught(full));
            Assert.IsFalse(StealthRules.IsCaught(99.9f));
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
