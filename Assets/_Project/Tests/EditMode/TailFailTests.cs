// AI-assisted: Claude Code, 25.11.2026, Edit Mode checks for Merve's tail notes: being seen by Zafir ends the tail unless she is hidden; he walks faster on a tail; look-backs are short. Reviewed by: pending.
using Ashes.Gameplay;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class TailFailTests
    {
        [Test] public void Seen_EndsTheTail() => Assert.IsTrue(TailRules.FailsTail(true, false));
        [Test] public void Hidden_DoesNotEndTheTail() => Assert.IsFalse(TailRules.FailsTail(true, true));
        [Test] public void NotSeen_DoesNotEndTheTail() => Assert.IsFalse(TailRules.FailsTail(false, false));
        [Test] public void Tail_IsFasterThanHisWalk() => Assert.Greater(TailRules.TailSpeedScale, 1.2f);
        [Test] public void LookBack_IsShort() => Assert.LessOrEqual(TailRules.GlanceSeconds, 1f);
        [Test] public void SeenLine_SaysHeSawHer() => StringAssert.Contains("Following me", TailRules.SeenFailLine);
    }
}
