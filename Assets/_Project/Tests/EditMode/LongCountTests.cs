// AI-assisted: Claude Code, 04.12.2026, Edit Mode tests for the Long Count (nights and moons per chapter from level-design.md) and the astrolabe's angles (Phase 15 Celestial step 6a). Reviewed by: pending.
using Ashes.Core;
using Ashes.UI;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class LongCountTests
    {
        [Test]
        public void EveryChapter_HasItsNight_FromLevelDesign()
        {
            int[] expected = { 1, 9, 16, 23, 28, 29, 30 }; // 30, 22, 15, 8, 3 nights to go, the night before, the festival
            for (int ch = 1; ch <= 7; ch++) Assert.AreEqual(expected[ch - 1], LongCount.NightOf(ch), "Chapter " + ch);
            Assert.AreEqual(22, LongCount.NightsToFestival(2), "level-design: 22 nights to the festival");
            Assert.AreEqual(30, LongCount.NightsToFestival(1), "Sahra arrives 30 nights before the festival");
            Assert.AreEqual(1, LongCount.NightOf(0), "clamped");
            Assert.AreEqual(30, LongCount.NightOf(9));
        }

        [Test]
        public void Moons_FollowTheChaptersMood()
        {
            Assert.AreEqual("Full moon", LongCount.MoonName(LongCount.MoonOf(1)));
            Assert.AreEqual("Waning half moon", LongCount.MoonName(LongCount.MoonOf(2)));
            Assert.AreEqual("Dark moon", LongCount.MoonName(LongCount.MoonOf(3)));
            Assert.AreEqual("Waxing half moon", LongCount.MoonName(LongCount.MoonOf(4)));
            Assert.AreEqual("Waxing gibbous", LongCount.MoonName(LongCount.MoonOf(5)), "almost full");
        }

        [Test]
        public void RemainingLine_CountsDownToTheLongFlame()
        {
            Assert.AreEqual("30 nights to the Long Flame", LongCount.Remaining(1));
            Assert.AreEqual("The night before the Long Flame", LongCount.Remaining(6));
            Assert.AreEqual("The Long Flame is lit tonight", LongCount.Remaining(7));
            Assert.AreEqual("the Dusk watch", LongCount.WatchOf(DayPhase.Night));
        }

        [Test]
        public void Astrolabe_TurnsTwelveDegreesPerNight()
        {
            Assert.AreEqual(6f, AstrolabeView.NeedleAngle(1), 1e-4f, "(night − 0.5) × 12°");
            Assert.AreEqual(102f, AstrolabeView.NeedleAngle(9), 1e-4f);
            Assert.AreEqual(0f, AstrolabeView.CellAngle(1));
            Assert.AreEqual(348f, AstrolabeView.CellAngle(30));
            Assert.AreEqual("NIGHT IX OF XXX", AstrolabeView.CountLine(9));
        }
    }
}
