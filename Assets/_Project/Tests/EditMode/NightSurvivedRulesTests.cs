// AI-assisted: Claude Code, 04.12.2026, Edit Mode tests for the Celestial Night Survived rules: title, the bar's fill, the stamp shake, the dance lines (Phase 15 Celestial step 5). Reviewed by: pending.
using Ashes.Data;
using Ashes.Gameplay;
using Ashes.UI;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class NightSurvivedRulesTests
    {
        [Test]
        public void Title_NamesTheNightInRomanNumerals()
        {
            Assert.AreEqual("NIGHT III SURVIVED", NightSurvivedView.TitleFor(3));
            Assert.AreEqual("NIGHT VI SURVIVED", NightSurvivedView.TitleFor(6));
        }

        [Test]
        public void Bar_FillsToTheAccuracy_FromThe1_7sMark()
        {
            Assert.AreEqual(0f, NightSurvivedView.FillAt(1.7f, 0.8f), 1e-4f);
            Assert.AreEqual(0.8f, NightSurvivedView.FillAt(3.0f, 0.8f), 1e-4f);
            Assert.AreEqual(1f, NightSurvivedView.FillAt(5f, 1.4f), 1e-4f, "clamped");
            Assert.Greater(NightSurvivedView.FillAt(2.0f, 1f), 0.3f, "Celestial: a fast start");
        }

        [Test]
        public void Stamp_ShakesFor320ms_AndSettles()
        {
            Assert.AreEqual(Vector2.zero, NightSurvivedView.Shake(-0.1f));
            Assert.AreEqual(Vector2.zero, NightSurvivedView.Shake(0.4f));
            Vector2 mid = NightSurvivedView.Shake(0.02f);
            Assert.Less(mid.x, 0f, "first to the left");
            Assert.Less(mid.y, 0f, "and down (CSS +y)");
        }

        [Test]
        public void EveryOutcome_HasItsLine()
        {
            StringAssert.Contains("roars", DanceMinigame.OutcomeLine(DanceOutcome.Great));
            StringAssert.Contains("polite murmur", DanceMinigame.OutcomeLine(DanceOutcome.Fine));
            StringAssert.Contains("stumble", DanceMinigame.OutcomeLine(DanceOutcome.Poor));
        }
    }
}
