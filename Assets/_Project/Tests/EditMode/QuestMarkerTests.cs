// AI-assisted: Codex, 20.12.2026, quest marker projections. Reviewed by pending.
using Ashes.UI;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class QuestMarkerTests
    {
        // AI-assisted: Codex, 21.12.2026, distance, opacity and cursor checks. Reviewer pending.
        [Test]
        public void DistantGoalsShowMetresAndOnlyPeopleFadeUpClose()
        {
            Assert.AreEqual(0, QuestMarkerView.DistanceLabel(19.9f));
            Assert.AreEqual(20, QuestMarkerView.DistanceLabel(20f));
            Assert.AreEqual(34, QuestMarkerView.DistanceLabel(33.8f));
            Assert.AreEqual(1f, QuestMarkerView.Opacity(0, false));
            Assert.AreEqual(0f, QuestMarkerView.Opacity(1.6f, true));
            Assert.AreEqual(.5f, QuestMarkerView.Opacity(3.8f, true), .001f);
            Assert.AreEqual(1f, QuestMarkerView.Opacity(6, true));
        }

        [Test]
        public void CursorHasAnOpaqueTipAndTransparentCorners()
        {
            var icon = CelestialCursor.Draw();
            try
            {
                Assert.AreEqual(32, icon.width);
                Assert.Greater(icon.GetPixel(1, 30).a, .8f);
                Assert.AreEqual(0, icon.GetPixel(31, 31).a);
                Assert.AreEqual(0, icon.GetPixel(0, 0).a);
            }
            finally { Object.DestroyImmediate(icon); }
        }

        [Test]
        public void OnScreenMarkFollowsTargetWithoutArrow()
        {
            Vector2 position = QuestMarkerView.Project(new Vector3(.75f, .25f, 2), new Vector2(800, 600), out var arrow);
            Assert.AreEqual(new Vector2(200, -150), position);
            Assert.AreEqual(Vector2.zero, arrow);
        }

        [TestCase(-1f, 1f, -1f)]
        [TestCase(-1f, -1f, 1f)]
        [TestCase(.5f, -1f, 1f)]
        [TestCase(2f, -1f, -1f)]
        public void OffScreenTargetsPointTowardsTurn(float x, float depth, float side)
        {
            var position = QuestMarkerView.Project(new Vector3(x, .5f, depth), new Vector2(800, 600), out var arrow);
            Assert.AreEqual(side, arrow.x, .001f);
            Assert.AreEqual(side * 342, position.x, .001f);
        }
    }
}
