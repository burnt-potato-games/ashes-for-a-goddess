// AI-assisted: Claude Code, 15.12.2026, Edit Mode tests for polish list part C: the Chapter 4 tail to the Temple of the Last Spring, the Crimson Zenith's doors, the Chapter 7 pyre and the living soul embers. Reviewed by: pending.
// AI-assisted: Codex, 20.12.2026, check running hem motion. Reviewer pending.
using Ashes.Core;
using Ashes.Gameplay;
using Ashes.UI;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class PolishContentTests
    {
        [Test]
        public void Gown_HemAlternatesWithStrideAndStopsAtRest()
        {
            const float run = Ashes.Player.MovementRules.RunSpeed;
            Vector3 hem = SahraGown.HemOffset(run, 0.4f);
            Assert.Greater(hem.x, 0f);
            Assert.Less(hem.z, 0f);
            Assert.AreEqual(-hem.x, SahraGown.HemOffset(run, -0.4f).x);
            Assert.AreEqual(hem, SahraGown.HemOffset(run * 2f, 2f));
            Assert.AreEqual(Vector3.zero, SahraGown.HemOffset(0f, 0.4f));
        }

        [Test]
        public void Tail_Chapter4_EndsAtTheSpringWithTheRider()
        {
            Assert.AreEqual("TEMPLE OF THE LAST SPRING", TailRules.SpringMarker, "Merve's MAP marker");
            Assert.AreEqual(TailRules.SpringMarker, PalaceMapView.MarkerLabel("TEMPLE OF LAST THE SPRING"), "the marker's label and the tail look for the same name");
            Assert.Less(TailRules.SpringSpot.z, -140f, "outside the palace walls, beyond the City Gate");
            StringAssert.Contains("Temple of the Last Spring", TailRules.SpringArriveLine);
            Assert.AreEqual(2, TailRules.RiderTalk.Length);
            StringAssert.StartsWith("Rider:", TailRules.RiderTalk[0]);
            StringAssert.StartsWith("Zafir:", TailRules.RiderTalk[1]);
            Assert.That(TailRules.RiderGap, Is.InRange(1f, 2f), "close enough to hand a letter over");
        }

        [Test]
        public void Zenith_OpenByDay_ShutAtNight_OpenForTheFestival()
        {
            Assert.IsTrue(PalaceMapView.ZenithOpenByRule(2, DayPhase.Day), "the court prays there by day");
            Assert.IsFalse(PalaceMapView.ZenithOpenByRule(2, DayPhase.Night));
            Assert.IsFalse(PalaceMapView.ZenithOpenByRule(6, DayPhase.KeyScene));
            Assert.IsTrue(PalaceMapView.ZenithOpenByRule(7, DayPhase.Night), "the festival, and Sahra's body in its fire");
            Assert.AreEqual(PalaceMapView.ZenithShutLine, PalaceMapView.SealedReason(MapPlace.CrimsonZenith, 3, false, false, false));
            Assert.IsNull(PalaceMapView.SealedReason(MapPlace.CrimsonZenith, 3, false, false, true));
            Assert.IsNull(PalaceMapView.SealedReason(MapPlace.CrimsonZenith, 7, false, false, false));
            Assert.AreEqual(PalaceMapView.ZenithOpenByRule(4, DayPhase.Night), ZenithDoors.OpenNow(4, DayPhase.Night), "the doors and the map agree");
        }

        [Test]
        public void ZenithDoors_NeverShutSahraIn()
        {
            Assert.IsTrue(ZenithDoors.MayShut(ZenithDoors.Along - 5f), "on the stairs outside");
            Assert.IsTrue(ZenithDoors.MayShut(ZenithDoors.Along - 0.4f), "pressed against the shut leaves counts as outside");
            Assert.IsFalse(ZenithDoors.MayShut(ZenithDoors.Along + 2f), "inside the temple: the doors wait for her");
            Assert.Greater(ZenithDoors.Height, ZenithDoors.Width, "tall temple doors");
        }

        [Test]
        public void Pyre_GoalAndPromptAreMervesWords()
        {
            Assert.AreEqual("Go to the Crimson Zenith. Your body lies in the temple's fire.", QuestRules.PyreGoal);
            Assert.AreEqual("Rise Again", QuestRules.RiseAgain);
            Assert.IsTrue(InteractPromptView.IsAccent(QuestRules.RiseAgain), "the special prompt stands out like the dance");
            Assert.That(QuestRules.DawnSeconds, Is.InRange(3f, 10f));
        }

        [Test]
        public void Embers_FloatAndBreatheWithinLimits()
        {
            for (float t = 0f; t < 20f; t += 0.37f)
            {
                Assert.That(EmberRules.Bob(t), Is.InRange(-0.13f, 0.13f));
                Assert.That(EmberRules.Pulse(t), Is.InRange(0.89f, 1.11f));
                Assert.That(EmberRules.Breath(t, 0f), Is.InRange(0.65f, 1.3f));
                Assert.That(EmberRules.Breath(t, 1f), Is.InRange(0.65f, 1.3f));
            }
            Assert.Greater(EmberRules.Hot.r, 1f, "brighter than white, so the bloom gives it a halo");
            Assert.Greater(EmberRules.Hot.r, EmberRules.Hot.b, "a warm orange, not white");
        }
    }
}
