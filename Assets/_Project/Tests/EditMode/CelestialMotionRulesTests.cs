// AI-assisted: Claude Code, 04.12.2026, Edit Mode tests for the Celestial motion rules: the kit's frame marks, loading percent curve and live text fades (Phase 15 Celestial motion). Reviewed by: pending.
using Ashes.UI;
using NUnit.Framework;

namespace Ashes.Tests
{
    public class CelestialMotionRulesTests
    {
        [Test]
        public void FrameCounts_MatchTheKitsBeatSheets()
        {
            Assert.AreEqual(286, CelestialMotion.ClipFrames(CelestialClip.Opening));       // 9.5 s
            Assert.AreEqual(139, CelestialMotion.ClipFrames(CelestialClip.Eclipse));       // 4.6 s
            Assert.AreEqual(109, CelestialMotion.ClipFrames(CelestialClip.EmberBurn));     // 3.6 s
            Assert.AreEqual(97, CelestialMotion.ClipFrames(CelestialClip.AstrolabeIris));  // 3.2 s
            Assert.AreEqual(217, CelestialMotion.ClipFrames(CelestialClip.LoadingRitual)); // 7.2 s
            Assert.AreEqual(36, CelestialMotion.IrisClosedFrame, "closed at 1.2 s");
            Assert.AreEqual(234, CelestialMotion.OpeningPressAnyKeyFrame, "press any key at 7.8 s");
            Assert.IsFalse(CelestialMotion.HasMatte(CelestialClip.Opening));
            Assert.IsTrue(CelestialMotion.HasMatte(CelestialClip.Eclipse));
        }

        [Test]
        public void LoadingPercent_FollowsTheKitCurve()
        {
            Assert.AreEqual(0f, CelestialMotion.KitPercent(0f));
            Assert.AreEqual(42f, CelestialMotion.KitPercent(2.1f), "k = .35 → 42 %");
            Assert.AreEqual(50f, CelestialMotion.KitPercent(3.3f), "k = .55 → 50 %");
            Assert.AreEqual(92f, CelestialMotion.KitPercent(5.1f), "k = .85 → 92 %");
            Assert.AreEqual(100f, CelestialMotion.KitPercent(6.1f), "snaps to 100 % at 6.1 s");
            float previous = 0f;
            for (float t = 0f; t < 7f; t += 0.05f)
            {
                float p = CelestialMotion.KitPercent(t);
                Assert.GreaterOrEqual(p, previous);
                previous = p;
            }
        }

        [Test]
        public void LoadingText_FadesInAt0_8s_AndOutWithTheReveal()
        {
            Assert.AreEqual(0f, CelestialMotion.LoadingTextAlpha(0.5f));
            Assert.AreEqual(0.5f, CelestialMotion.LoadingTextAlpha(1.1f), 1e-4f);
            Assert.AreEqual(1f, CelestialMotion.LoadingTextAlpha(4f));
            Assert.AreEqual(0.5f, CelestialMotion.LoadingTextAlpha(6.6f), 1e-4f);
            Assert.AreEqual(0f, CelestialMotion.LoadingTextAlpha(7.2f));
        }
    }
}
