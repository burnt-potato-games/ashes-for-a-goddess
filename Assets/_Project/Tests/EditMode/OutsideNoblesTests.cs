// AI-assisted: Claude Code, 14.12.2026, tests for the nobles outside and in the temples (places, looks, lines per chapter). Reviewed by: pending.
using System.Linq;
using Ashes.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class OutsideNoblesTests
    {
        [Test]
        public void EveryPlaceHasALook()
        {
            foreach (OutsideNobles.Place p in OutsideNobles.Places)
                Assert.IsNotNull(Resources.Load<GameObject>((p.Noble ? "Nobles/P_" : "Outside/P_") + p.Look), p.Look);
        }

        [Test]
        public void EveryAreaHasNobles()
        {
            foreach (OutsideNobles.Area area in System.Enum.GetValues(typeof(OutsideNobles.Area)))
                Assert.GreaterOrEqual(OutsideNobles.Places.Count(p => p.Where == area && p.Noble), 3, area.ToString());
        }

        [Test]
        public void LinesNameTheRightSpeaker()
        {
            for (int chapter = 1; chapter <= 6; chapter++)
                for (int i = 0; i < OutsideNobles.Places.Length; i++)
                {
                    string[] lines = OutsideNobles.For(chapter, i);
                    Assert.IsNotEmpty(lines);
                    if (!OutsideNobles.Places[i].Noble) continue;
                    string who = OutsideNobles.Places[i].Female ? "Noblewoman:" : "Nobleman:";
                    Assert.IsTrue(lines.All(l => l.StartsWith("Sahra:") || l.StartsWith(who)), string.Join(" | ", lines));
                }
        }
    }
}
