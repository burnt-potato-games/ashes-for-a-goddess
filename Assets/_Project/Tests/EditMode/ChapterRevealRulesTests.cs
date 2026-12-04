// AI-assisted: Claude Code, 04.12.2026, Edit Mode tests for the Celestial Chapter Reveal rules: neighbours, the line under the name, skies, the kit's track timings and particle fade (Phase 15 Celestial step 3). Reviewed by: pending.
using Ashes.Core;
using Ashes.UI;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class ChapterRevealRulesTests
    {
        [Test]
        public void Neighbours_ArePreviousNextAndTheOneBefore_WithinChapters1To7()
        {
            Assert.AreEqual("II", ChapterRevealView.Neighbour(3, -1));
            Assert.AreEqual("IV", ChapterRevealView.Neighbour(3, 1));
            Assert.AreEqual("I", ChapterRevealView.Neighbour(3, -2));
            Assert.IsNull(ChapterRevealView.Neighbour(1, -1), "Chapter 1 has no previous star");
            Assert.IsNull(ChapterRevealView.Neighbour(2, -2));
            Assert.IsNull(ChapterRevealView.Neighbour(7, 1), "Chapter 7 has no next star");
            Assert.AreEqual("VI", ChapterRevealView.Neighbour(7, -1));
        }

        [Test]
        public void LineUnderTheName_IsTheVerse_ElseTheQuestion_NotBeforeAnIntro()
        {
            var withVerse = new ChapterInfo { Number = 2, Verse = "Ash remembers.", Question = "Q?" };
            Assert.AreEqual("Ash remembers.", ChapterRevealView.SubLine(withVerse));
            var withQuestion = new ChapterInfo { Number = 2, Question = "Who searched the dancers' rooms?" };
            Assert.AreEqual("Who searched the dancers' rooms?", ChapterRevealView.SubLine(withQuestion));
            var intro = new ChapterInfo { Number = 1, Question = "Why does the other dancer carry a blade?", IntroSceneId = "Ch1_NuraDay" };
            Assert.AreEqual("", ChapterRevealView.SubLine(intro), "the question comes after the intro (like the old card)");
            Assert.AreEqual("", ChapterRevealView.SubLine(null));
        }

        [Test]
        public void Skies_MapEveryChapterToOneOfTheKitsFive()
        {
            int[] map = { 3, 1, 2, 4, 5, 4, 5 };
            Assert.AreEqual(3, ChapterRevealView.SkyFor(map, 1), "Garden of Dusk: the kit's dusk sky");
            Assert.AreEqual(5, ChapterRevealView.SkyFor(map, 7));
            Assert.AreEqual(5, ChapterRevealView.SkyFor(map, 9), "past the end: the last entry");
            Assert.AreEqual(1, ChapterRevealView.SkyFor(new[] { 0 }, 1), "clamped to 1..5");
            foreach (ChapterInfo info in ChapterDefaults.All()) Assert.That(ChapterRevealView.SkyFor(map, info.Number), Is.InRange(1, 5));
        }

        [Test]
        public void Tracks_FollowTheKitsTimeline()
        {
            // L1 line: 0.2 s + 1.4 s (Veil).
            Assert.AreEqual(0f, ChapterRevealView.Track(0.2f, 0.2f, 1.4f, CelestialEase.Veil), 1e-4f);
            Assert.AreEqual(1f, ChapterRevealView.Track(1.6f, 0.2f, 1.4f, CelestialEase.Veil), 1e-4f);
            Assert.AreEqual(0.5f, ChapterRevealView.Track(0.9f, 0.2f, 1.4f, CelestialEase.Veil), 0.01f);
            // L6 medallion overshoots (Ember) before it settles.
            float peak = 0f;
            for (float t = 1.3f; t <= 2.4f; t += 0.01f) peak = System.Math.Max(peak, ChapterRevealView.Track(t, 1.3f, 1.1f, CelestialEase.Ember));
            Assert.Greater(peak, 1.02f);
            Assert.AreEqual(7f, ChapterRevealView.Length);
            Assert.AreEqual(6f, ChapterRevealView.FadeStart);
        }

        [Test]
        public void Particles_FadeLikeTheKit()
        {
            Assert.AreEqual(0f, CelestialParticles.FadeAlpha(0f, 2f), 1e-5f);
            Assert.AreEqual(1f, CelestialParticles.FadeAlpha(0.3f, 2f), 1e-5f, "in over the first 15 %");
            Assert.AreEqual(1f, CelestialParticles.FadeAlpha(1.1f, 2f), 1e-5f);
            Assert.AreEqual(0.5f, CelestialParticles.FadeAlpha(1.55f, 2f), 1e-4f, "out over the last 45 %");
            Assert.AreEqual(0f, CelestialParticles.FadeAlpha(2f, 2f), 1e-5f);
        }
    }
}
