// AI-assisted: Claude Code, 04.12.2026, Edit Mode tests for the pause menu and Settings rules: crescent layout, Celestial easing, volume and AI mode values (Phase 15). Reviewed by: pending.
using Ashes.Core;
using Ashes.Dialogue;
using Ashes.UI;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class PauseMenuRulesTests
    {
        private static readonly Vector2 Centre = new Vector2(846.1f, 540f);
        private static readonly Vector2 Radii = new Vector2(620.9f, 747.6f);

        [Test]
        public void FiveItems_SitWhereTheKitPutsThem()
        {
            float[] expected = { 0.26f, 0.38f, 0.5f, 0.62f, 0.74f }; // ashes-ui-kit-v0.3: H * (.26 + i * .12)
            for (int i = 0; i < 5; i++) Assert.AreEqual(expected[i], CrescentLayout.ItemY(i, 5), 1e-5f, "item " + i);
            Assert.AreEqual(0.32f, CrescentLayout.ItemY(0, 4), 1e-5f, "four items are centred");
            Assert.AreEqual(0.5f, CrescentLayout.ItemY(0, 1), 1e-5f);
        }

        [Test]
        public void Gems_FollowTheRim_FurthestRightInTheMiddle()
        {
            Assert.AreEqual(Centre.x + Radii.x, CrescentLayout.RimX(540f, Centre, Radii), 1e-3f);
            float upper = CrescentLayout.GemPosition(0, 5, 1080f, Centre, Radii).x;
            float lower = CrescentLayout.GemPosition(4, 5, 1080f, Centre, Radii).x;
            float middle = CrescentLayout.GemPosition(2, 5, 1080f, Centre, Radii).x;
            Assert.AreEqual(upper, lower, 1e-3f, "symmetric above and below the middle");
            Assert.Less(upper, middle);
            // Measured on the rim texture (Docs/Production/PROGRESS.md 04.12): the top item's gem is about 40 px left of the middle one.
            Assert.AreEqual(40f, middle - upper, 5f);
            Assert.AreEqual(Centre.x, CrescentLayout.RimX(5000f, Centre, Radii), 1e-3f, "outside the ellipse: no NaN");
        }

        [Test]
        public void Subtitle_ShowsChapterInRomanNumeralsAndTheTime()
        {
            Assert.AreEqual("CHAPTER III · DAY", CrescentLayout.Subtitle(true, 3, DayPhase.Day));
            Assert.AreEqual("CHAPTER VII · NIGHT", CrescentLayout.Subtitle(true, 7, DayPhase.Night));
            Assert.AreEqual("CHAPTER I · NIGHT", CrescentLayout.Subtitle(true, 1, DayPhase.KeyScene), "after the dance it is still night");
            Assert.AreEqual("", CrescentLayout.Subtitle(false, 0, DayPhase.Day));
            Assert.AreEqual("XII", CrescentLayout.Roman(12));
            Assert.AreEqual("IV", CrescentLayout.Roman(4));
            Assert.AreEqual("0", CrescentLayout.Roman(0));
        }

        [Test]
        public void CelestialEases_StartAndEndRight_EmberOvershoots()
        {
            foreach (CelestialEase ease in new[] { CelestialEase.Celestial, CelestialEase.Ember, CelestialEase.Veil })
            {
                Assert.AreEqual(0f, ease.Evaluate(0f), 1e-4f);
                Assert.AreEqual(1f, ease.Evaluate(1f), 1e-4f);
            }
            float peak = 0f;
            for (float t = 0f; t <= 1f; t += 0.01f) peak = Mathf.Max(peak, CelestialEase.Ember.Evaluate(t));
            Assert.Greater(peak, 1.02f, "Ember overshoots (cubic-bezier(.5,0,.2,1.35))");
            Assert.Greater(CelestialEase.Celestial.Evaluate(0.3f), 0.6f, "Celestial is a fast ease-out");
            Assert.AreEqual(0.5f, CelestialEase.Veil.Evaluate(0.5f), 0.01f, "Veil is symmetric");
            float previous = 0f;
            for (float t = 0f; t <= 1f; t += 0.02f)
            {
                float v = CelestialEase.Celestial.Evaluate(t);
                Assert.GreaterOrEqual(v + 1e-4f, previous, "Celestial never goes back");
                previous = v;
            }
        }

        [Test]
        public void Volume_IsClampedAndSnappedTo5Percent()
        {
            Assert.AreEqual(0f, GameSettings.SnapVolume(-0.3f), 1e-5f);
            Assert.AreEqual(1f, GameSettings.SnapVolume(1.7f), 1e-5f);
            Assert.AreEqual(0.45f, GameSettings.SnapVolume(0.437f), 1e-5f);
            Assert.AreEqual(GameSettings.DefaultVolume, GameSettings.SnapVolume(float.NaN), 1e-5f);
            Assert.AreEqual("80%", GameSettings.VolumeLabel(0.8f));
            Assert.AreEqual("0%", GameSettings.VolumeLabel(0f));
        }

        [Test]
        public void AIMode_UnknownStoredValue_FallsBackToOnline()
        {
            Assert.AreEqual(AIMode.Offline, GameSettings.ParseAIMode((int)AIMode.Offline));
            Assert.AreEqual(AIMode.Online, GameSettings.ParseAIMode(42));
            Assert.AreEqual(AIMode.Online, GameSettings.ParseAIMode(-1));
        }

        [Test]
        public void AIStatusLine_MatchesTheGddWording()
        {
            Assert.AreEqual("AI: ready", GameSettings.AIStatusLine(AIMode.Online, LocalModelState.Ready));
            Assert.AreEqual("AI: starting", GameSettings.AIStatusLine(AIMode.Online, LocalModelState.Starting));
            Assert.AreEqual("AI: offline, pre-written dialogue", GameSettings.AIStatusLine(AIMode.Offline, LocalModelState.Ready));
            Assert.AreEqual("AI: not running, pre-written dialogue", GameSettings.AIStatusLine(AIMode.Online, LocalModelState.Failed));
            Assert.AreEqual("AI: starts with the game", GameSettings.AIStatusLine(AIMode.Online, null));
        }
    }
}
