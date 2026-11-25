// AI-assisted: Claude Code, 25.11.2026, Edit Mode tests for Chapter 2 Do 1: search timing, search line and Zafir's closing line by hiding place (Phase 13). Reviewed by: pending.
using Ashes.Gameplay;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class KnifeRulesTests
    {
        [Test]
        public void Search_AtTheSecondClue_Once()
        {
            Assert.IsFalse(KnifeRules.SearchDue(1, false));
            Assert.IsTrue(KnifeRules.SearchDue(2, false));
            Assert.IsFalse(KnifeRules.SearchDue(3, true), "only once");
        }

        [Test]
        public void HidingPlace_ParsesFromTheSave()
        {
            Assert.AreEqual(HidingRank.Best, KnifeRules.Parse("Best"));
            Assert.AreEqual(HidingRank.None, KnifeRules.Parse(""));
            Assert.AreEqual(HidingRank.None, KnifeRules.Parse(null));
        }

        [Test]
        public void TheKnifeIsGoneEitherWay_ZafirsLineFollowsTheSpot()
        {
            StringAssert.Contains("already gone", KnifeRules.SearchLine(HidingRank.None, ""));
            StringAssert.Contains("loose tile", KnifeRules.SearchLine(HidingRank.Fair, "loose tile"));
            StringAssert.Contains("Hide it better", KnifeRules.ClosingLine(HidingRank.None));
            StringAssert.Contains("Hide it better", KnifeRules.ClosingLine(HidingRank.Obvious));
            StringAssert.Contains("whole minute", KnifeRules.ClosingLine(HidingRank.Best));
        }
    }
}
