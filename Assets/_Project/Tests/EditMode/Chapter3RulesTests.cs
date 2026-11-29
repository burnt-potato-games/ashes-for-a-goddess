// AI-assisted: Claude Code, 25.11.2026, Edit Mode tests for Chapter 3's door scouting and dusk bell rules (Phase 13). Reviewed by: pending.
using Ashes.Gameplay;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class Chapter3RulesTests
    {
        [Test]
        public void DoorScout_OnceByDayInChapter3()
        {
            Assert.IsTrue(Chapter3Rules.ScoutDue(3, true, false));
            Assert.IsFalse(Chapter3Rules.ScoutDue(3, true, true), "once");
            Assert.IsFalse(Chapter3Rules.ScoutDue(3, false, false), "not at night");
            Assert.IsFalse(Chapter3Rules.ScoutDue(2, true, false), "only Chapter 3");
        }

        [Test]
        public void DuskBell_AtTheSecondClue_Once()
        {
            Assert.IsFalse(Chapter3Rules.DuskBellDue(3, 1, false), "catch Ilyas before it");
            Assert.IsTrue(Chapter3Rules.DuskBellDue(3, 2, false));
            Assert.IsFalse(Chapter3Rules.DuskBellDue(3, 3, true), "once");
            Assert.IsFalse(Chapter3Rules.DuskBellDue(2, 2, false));
        }
    }
}
