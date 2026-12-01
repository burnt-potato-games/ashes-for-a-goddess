// AI-assisted: Claude Code, 01.12.2026, Edit Mode checks for Chapter 6 (level-design §9): no Suspicion from Chapter 6 on, plan-check triggers fire once by day in their chapter, no clue gate, the cord flag and the trap ending lines. Reviewed by: pending.
using System.Linq;
using Ashes.Core;
using Ashes.Gameplay;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class Chapter6Tests
    {
        [Test] public void Suspicion_OffFromChapterSix() { Assert.IsTrue(StealthRules.SuspicionOn(5)); Assert.IsFalse(StealthRules.SuspicionOn(6)); Assert.IsFalse(StealthRules.SuspicionOn(7)); }
        [Test] public void PlanCheck_FiresOnceByDayInItsChapter()
        {
            Assert.IsTrue(ClueTriggerRules.Due(6, DayPhase.Day, 6, true, false));
            Assert.IsFalse(ClueTriggerRules.Due(6, DayPhase.Night, 6, true, false));
            Assert.IsFalse(ClueTriggerRules.Due(5, DayPhase.Day, 6, true, false));
            Assert.IsFalse(ClueTriggerRules.Due(6, DayPhase.Day, 6, true, true));
        }

        [Test]
        public void Chapter6_NoClueGate_CordOn_TrapEnding()
        {
            ChapterInfo ch6 = ChapterDefaults.All().First(c => c.Number == 6);
            Assert.AreEqual(0, ch6.RequiredClues);
            Assert.AreEqual("cord_mended", ch6.StartFlag);
            Assert.AreEqual("Ch6_VashirTrap", ch6.KeySceneId);
            Assert.GreaterOrEqual(ch6.EndingLine.Split('|').Length, 3);
        }
    }
}
