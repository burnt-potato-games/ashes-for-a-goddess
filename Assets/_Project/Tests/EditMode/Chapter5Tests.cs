// AI-assisted: Claude Code, 01.12.2026, Edit Mode checks for the king's servant in Chapter 5 (level-design §8): he loses Sahra after 3 s out of sight, he only walks when she is further than his following distance, and the chapter data are in place. Reviewed by: pending.
using System.Linq;
using Ashes.Core;
using Ashes.Gameplay;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class Chapter5Tests
    {
        [Test] public void Servant_LosesHerAfterThreeSeconds() { Assert.IsFalse(ServantRules.Lost(2.9f)); Assert.IsTrue(ServantRules.Lost(3f)); }
        [Test] public void Servant_WaitsWhenClose() { Assert.IsFalse(ServantRules.ShouldWalk(5f)); Assert.IsTrue(ServantRules.ShouldWalk(12f)); }
        [Test] public void Servant_CornerHasThreeLines() => Assert.AreEqual(3, ServantRules.CornerLines.Split('|').Length);

        [Test]
        public void Chapter5_HasItsKeySceneDuetAndEnding()
        {
            ChapterInfo ch5 = ChapterDefaults.All().First(c => c.Number == 5);
            Assert.AreEqual("Ch5_ZafirRooftop", ch5.KeySceneId);
            StringAssert.Contains("duet", ch5.NightGoal);
            Assert.IsNotEmpty(ch5.MorningLines);
            Assert.IsNotEmpty(ch5.EndingLine);
            Assert.AreEqual(3, ch5.RequiredClues);
        }
    }
}
