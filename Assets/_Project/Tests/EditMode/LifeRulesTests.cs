// AI-assisted: Claude Code, 07.12.2026, tests for the palace life rules (markers, jobs, who walks). Reviewed by: pending.
using Ashes.Core;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class LifeRulesTests
    {
        // AI-assisted: Codex, 21.12.2026, neighbour greeting limits. Reviewer pending.
        [Test]
        public void NeighboursRespectCooldownAndDuties()
        {
            Assert.IsTrue(LifeRules.CanGreetNeighbour(LifeRules.Job.Villager, 75, 75));
            Assert.IsFalse(LifeRules.CanGreetNeighbour(LifeRules.Job.Courtier, 74, 75));
            Assert.IsFalse(LifeRules.CanGreetNeighbour(LifeRules.Job.Guard, 100, 0));
            Assert.IsFalse(LifeRules.CanGreetNeighbour(LifeRules.Job.King, 100, 0));
        }

        [Test]
        public void MarkerNamesAreRead()
        {
            Assert.IsTrue(LifeRules.TryParse("Spot_Nura_Sit_1_Ch5", out LifeRules.Spot spot));
            Assert.AreEqual("Sit", spot.What);
            Assert.IsTrue(spot.For("nura", 5));
            Assert.IsFalse(spot.For("Nura", 4));
            Assert.IsTrue(LifeRules.TryParse("Spot_Guard_Patrol (2)", out spot));
            Assert.IsTrue(spot.For("Guard", 1));
            Assert.IsFalse(LifeRules.TryParse("Place_Market", out _));
            Assert.IsFalse(LifeRules.TryParse("Spot_Nura", out _));
        }

        [Test]
        public void StoryPeopleStayPut()
        {
            Assert.IsFalse(LifeRules.Walks("Zafir", 1, DayPhase.Day));
            Assert.IsFalse(LifeRules.Walks("Vashir", 1, DayPhase.Day));
            Assert.IsTrue(LifeRules.Walks("Nura", 1, DayPhase.Day));
            Assert.IsFalse(LifeRules.Walks("Nura", 1, DayPhase.KeyScene));
        }

        [Test]
        public void PlacesChangeWithTheChapter() => Assert.AreNotEqual(LifeRules.Seed("Nura", 1) % 6, LifeRules.Seed("Nura", 2) % 6);
    }
}
