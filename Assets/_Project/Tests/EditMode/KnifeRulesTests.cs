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
            Assert.IsFalse(KnifeRules.SearchDue(2, false, false), "never before Nura's news");
        }

        [Test]
        public void Hiding_OnlyAfterNurasNews_BeforeTheSearch_Once()
        {
            Assert.IsFalse(KnifeRules.CanHide(2, true, false, false, false), "before talking to Nura");
            Assert.IsTrue(KnifeRules.CanHide(2, true, true, false, false));
            Assert.IsFalse(KnifeRules.CanHide(2, true, true, true, false), "after the search");
            Assert.IsFalse(KnifeRules.CanHide(2, true, true, false, true), "already hidden");
            Assert.IsFalse(KnifeRules.CanHide(1, true, true, false, false), "only Chapter 2");
            Assert.IsFalse(KnifeRules.CanHide(2, false, true, false, false), "only by day");
        }

        [Test]
        public void AfterTheSearch_SahraChecksHerOwnPlace_Once()
        {
            Assert.IsFalse(KnifeRules.CanCheck(false, true, false), "not before the search");
            Assert.IsTrue(KnifeRules.CanCheck(true, true, false));
            Assert.IsFalse(KnifeRules.CanCheck(true, false, false), "only her own hiding place");
            Assert.IsFalse(KnifeRules.CanCheck(true, true, true), "once");
            StringAssert.StartsWith("Check where", KnifeRules.CheckGoal);
            StringAssert.Contains("Zafir", KnifeRules.AfterCheckGoal);
        }

        [Test]
        public void SideCharacters_KnowSahraIsTheNewDancer()
        {
            StringAssert.Contains("Sahra, who is talking to you, is the new dancer", Ashes.Dialogue.PromptBuilder.NoInventedFactsRule);
        }

        [Test]
        public void Suggestions_AskingAboutTheNewDancer_AreDropped()
        {
            Assert.IsTrue(Ashes.Dialogue.ResponseValidator.AsksAboutHerself("Who is the new dancer really?"));
            Assert.IsTrue(Ashes.Dialogue.ResponseValidator.AsksAboutHerself("The new dancer from the Lantern House?"));
            Assert.IsTrue(Ashes.Dialogue.ResponseValidator.AsksAboutHerself("What about the Lantern House girl?"));
            Assert.IsFalse(Ashes.Dialogue.ResponseValidator.AsksAboutHerself("Has anyone been asking about me?"));
            Assert.IsFalse(Ashes.Dialogue.ResponseValidator.AsksAboutHerself("What dances does the king love?"));
        }

        [Test]
        public void Suggestions_NeverNameTheListener_InTheThirdPerson()
        {
            Assert.IsTrue(Ashes.Dialogue.ResponseValidator.TalksAboutListener("What dances does the king love?", "Vashir"));
            Assert.IsTrue(Ashes.Dialogue.ResponseValidator.TalksAboutListener("Where does Zafir go at night?", "Zafir"));
            Assert.IsFalse(Ashes.Dialogue.ResponseValidator.TalksAboutListener("Which dances please you most, my King?", "Vashir"));
            Assert.IsFalse(Ashes.Dialogue.ResponseValidator.TalksAboutListener("What dances does the king love?", "Nura"), "to others the king is fine");
            Assert.AreEqual("Which dances please you most, my King?",
                new Ashes.Data.ClueData { Topic = "What dances does the king love?", Subject = "Vashir", ToSubject = "Which dances please you most, my King?" }.TopicFor("Vashir"));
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
