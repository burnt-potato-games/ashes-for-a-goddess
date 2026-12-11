// AI-assisted: Claude Code, 06.12.2026, Edit Mode checks for Merve's Chapter 1 playtest (06.12): Zafir gives Sahra a head start before he watches for her on the tail, and a used-up talk reopens only for a clue that became available since. Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Data;
using Ashes.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class Chapter1PlaytestTests
    {
        [Test] public void Tail_HeadStart_NoWatching() { Assert.IsTrue(TailRules.InHeadStart(5f)); Assert.IsFalse(TailRules.InHeadStart(TailRules.HeadStartSeconds)); }

        private static ClueData Clue(string id, string requires = "")
        {
            var c = new ClueData();
            c.Id = id; c.Chapter = 1; c.Holder = "Nura"; c.Source = ClueSource.Talk; c.Topic = "topic " + id; c.PromptHint = "hint"; c.RequiresClue = requires;
            return c;
        }

        [Test]
        public void UsedUpTalk_ReopensOnlyForANewClue()
        {
            var clues = new List<ClueData> { Clue("ch1_nura_disappears"), Clue("ch1_nura_lantern_house", "ch1_omar_kings_door") };
            var whenSpent = new HashSet<string> { "ch1_nura_disappears" };
            Assert.IsFalse(ConversationController.HasCluesBeyond("Nura", 1, clues, new List<string>(), whenSpent), "same clue as before: no spam");
            Assert.IsTrue(ConversationController.HasCluesBeyond("Nura", 1, clues, new List<string> { "ch1_omar_kings_door" }, whenSpent), "a newly unlocked clue opens it");
        }
    }
}
