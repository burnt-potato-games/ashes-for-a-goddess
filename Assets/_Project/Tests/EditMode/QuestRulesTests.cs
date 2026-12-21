// AI-assisted: Codex, 20.12.2026, Chapter 1 Zafir greeting before Nura. Reviewed by pending.
// AI-assisted: Claude Code, 07.12.2026, Edit Mode checks for the story steps (QuestRules): order of the goals, the night waits, who can't be talked to yet. Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Core;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class QuestRulesTests
    {
        private readonly HashSet<string> _f = new HashSet<string>(), _c = new HashSet<string>();

        [SetUp] public void Clear() { _f.Clear(); _c.Clear(); }

        private string Goal(int chapter, DayPhase phase, int missing = 3, bool intro = false) => QuestRules.Goal(chapter, phase, _f.Contains, _c.Contains, missing, intro);

        [Test]
        public void Chapter1_OpensOnTheRoad_ThenMeetsZafirBeforeNura()
        {
            StringAssert.Contains("driver", Goal(1, DayPhase.Day, 3, true));
            _f.Add(QuestRules.Way[0]);
            StringAssert.Contains("temple", Goal(1, DayPhase.Day, 3, true));
            _f.Add(QuestRules.Way[1]);
            _f.Add(QuestRules.Way[2]);
            StringAssert.Contains("mysterious stranger", Goal(1, DayPhase.Day, 3, true));
            StringAssert.Contains("Hall of Dancers", Goal(1, DayPhase.Day, 3, true));
            _f.Clear(); // Reaching the gate without talking to the water carrier also works.
            _f.Add(QuestRules.AtPalace);
            StringAssert.Contains("gate", Goal(1, DayPhase.Day, 3, true));
            StringAssert.DoesNotContain("Zafir", Goal(1, DayPhase.Day, 3, true));
            Assert.IsNull(Goal(1, DayPhase.Day, 3, false), "older saves past Nura skip the greeting");
            _f.Add(QuestRules.MetZafir);
            Assert.IsNull(Goal(1, DayPhase.Day, 3, true), "the chapter's own goal: find Nura");
            Assert.IsNull(Goal(2, DayPhase.Day, 3, true));
        }

        // AI-assisted: Codex, 21.12.2026, no speaker label gives away the introduction. Reviewer pending.
        [Test]
        public void AtTheGateOnlyHisOwnIntroductionRevealsHisName()
        {
            bool introduced = false;
            foreach (string line in QuestRules.FirstMeeting)
            {
                Ashes.UI.SpeechRules.Split(line, out string speaker, out string words);
                if (speaker == "Sahra") continue;
                Assert.AreEqual(introduced ? "Zafir" : QuestRules.Stranger, speaker);
                Assert.AreEqual("Zafir", Ashes.UI.SpeechRules.VoiceId(speaker));
                if (words.Contains("I'm Zafir")) introduced = true;
            }
            Assert.IsTrue(introduced);
        }

        [Test]
        public void Chapter4_LettersFirst_ThenHisRoom()
        {
            Assert.IsNull(Goal(4, DayPhase.Day, 3, true), "Omar's morning visit comes first");
            StringAssert.Contains("Nura", Goal(4, DayPhase.Day));
            Assert.IsTrue(QuestRules.BlocksTalk("Omar", 4, DayPhase.Day, _f.Contains, false));
            Assert.IsFalse(QuestRules.BlocksTalk("Omar", 4, DayPhase.Day, _f.Contains, true));
            _f.Add(QuestRules.HeardLetters);
            Assert.IsNull(Goal(4, DayPhase.Day));
            Assert.IsFalse(QuestRules.BlocksTalk("Omar", 4, DayPhase.Day, _f.Contains, false));
            Assert.IsNull(Goal(4, DayPhase.KeyScene), "the tail has its own goal");
            _f.Add(QuestRules.LetterSeen);
            StringAssert.StartsWith("Hide in Zafir's room", Goal(4, DayPhase.KeyScene));
            Assert.IsTrue(QuestRules.BlocksTalk("Zafir", 4, DayPhase.KeyScene, _f.Contains, false));
            _f.Add(QuestRules.Ambush);
            Assert.IsFalse(QuestRules.BlocksTalk("Zafir", 4, DayPhase.KeyScene, _f.Contains, false));
        }

        [Test]
        public void Chapter5_TalkBeforeTheDuet()
        {
            Assert.IsNull(Goal(5, DayPhase.Day, 1));
            StringAssert.Contains("duet", Goal(5, DayPhase.Day, 0));
            Assert.IsTrue(QuestRules.HoldsNight(5, _f.Contains));
            _f.Add(QuestRules.DuetTalk);
            Assert.IsFalse(QuestRules.HoldsNight(5, _f.Contains));
        }

        [Test]
        public void Chapter6_PlanChecksReport()
        {
            StringAssert.Contains("Zafir", Goal(6, DayPhase.Day));
            _f.Add(QuestRules.Plan);
            StringAssert.Contains("passage", Goal(6, DayPhase.Day));
            _c.Add("ch6_passage_unlocked"); _c.Add("ch6_tariq_idris_called");
            StringAssert.DoesNotContain("passage", Goal(6, DayPhase.Day));
            _c.Add("ch6_guards_gate_carts");
            StringAssert.StartsWith("Tell Zafir", Goal(6, DayPhase.Day));
            Assert.IsTrue(QuestRules.HoldsNight(6, _f.Contains));
            _f.Add(QuestRules.Report);
            Assert.IsFalse(QuestRules.HoldsNight(6, _f.Contains));
        }

        [Test] public void OtherChapters_AreNotHeld() { foreach (int c in new[] { 1, 2, 3, 7 }) Assert.IsFalse(QuestRules.HoldsNight(c, _f.Contains)); }
    }
}
