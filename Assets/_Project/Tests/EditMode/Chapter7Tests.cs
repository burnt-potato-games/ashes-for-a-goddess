// AI-assisted: Claude Code, 01.12.2026, Edit Mode checks for Chapter 7 The Pyre (level-design §10): six embers, the ember goal line, memories from Sahra's own lines, one confession piece per ember, no guards in the ghost palace, the chapter starts at night. Reviewed by: pending.
using System.Linq;
using Ashes.Core;
using Ashes.Gameplay;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class Chapter7Tests
    {
        [Test] public void Embers_SixAndAConfessionEach() { Assert.AreEqual(6, EmberRules.Count); Assert.AreEqual(EmberRules.Count, EmberRules.Confession.Length); }
        [Test] public void Embers_GoalCounts() { StringAssert.Contains("(2 / 6)", EmberRules.Goal(2)); Assert.IsFalse(EmberRules.AllGathered(5)); Assert.IsTrue(EmberRules.AllGathered(6)); }
        [Test] public void Embers_ReplaySahrasOwnLine() { StringAssert.Contains("dawn dances", EmberRules.Memory("I dance the old dawn dances.", "fallback")); Assert.AreEqual("fallback", EmberRules.Memory("", "fallback")); }
        [Test] public void GhostPalace_HasNoGuards() { Assert.IsFalse(StealthRules.OnDuty(0, 7, false)); Assert.IsTrue(StealthRules.OnDuty(0, 6, false)); }

        [Test]
        public void Chapter7_StartsAtNight_NoKeyScene_HasEpilogue()
        {
            ChapterInfo ch7 = ChapterDefaults.All().First(c => c.Number == 7);
            Assert.AreEqual(DayPhase.Night, ch7.FirstPhase);
            Assert.IsFalse(ch7.HasKeyScene);
            StringAssert.Contains("The End", ChapterDefaults.EpilogueLines);
        }
    }
}
