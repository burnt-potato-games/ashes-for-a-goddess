// AI-assisted: Claude Code, 04.12.2026, Edit Mode tests for the Celestial palace map rules: sealed places and why, the King's Chamber rule, rooms to places, "you are here" (Phase 15 Celestial step 6c). Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Core;
using Ashes.UI;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class PalaceMapRulesTests
    {
        [Test]
        public void SealedPlaces_SayWhy_OpenPlacesSayNothing()
        {
            StringAssert.Contains("King's Chamber is sealed", PalaceMapView.SealedReason(MapPlace.KingsChamber, 1, false, false));
            Assert.IsNull(PalaceMapView.SealedReason(MapPlace.KingsChamber, 3, true, false), "open when its zone is");
            StringAssert.Contains("barred", PalaceMapView.SealedReason(MapPlace.CityGate, 1, false, true));
            Assert.IsNull(PalaceMapView.SealedReason(MapPlace.CityGate, 1, false, false));
            Assert.IsNotNull(PalaceMapView.SealedReason(MapPlace.CrimsonZenith, 6, false, false));
            Assert.IsNull(PalaceMapView.SealedReason(MapPlace.CrimsonZenith, 7, false, false), "the festival opens the temple");
            Assert.IsNotNull(PalaceMapView.SealedReason(MapPlace.LanternHouse, 7, true, false), "always beyond the walls");
            Assert.IsNull(PalaceMapView.SealedReason(MapPlace.GardenOfDusk, 1, false, true));
        }

        [Test]
        public void KingsChamber_OpensInChapters3And6_AtNight()
        {
            Assert.IsTrue(PalaceMapView.KingsChamberOpenByRule(3, DayPhase.Night));
            Assert.IsTrue(PalaceMapView.KingsChamberOpenByRule(6, DayPhase.KeyScene));
            Assert.IsFalse(PalaceMapView.KingsChamberOpenByRule(3, DayPhase.Day));
            Assert.IsFalse(PalaceMapView.KingsChamberOpenByRule(2, DayPhase.Night));
        }

        [Test]
        public void Rooms_MapToTheirPlaces()
        {
            Assert.AreEqual(MapPlace.DancersQuarters, PalaceMapView.PlaceOf(RoomId.DancersQuarters));
            Assert.AreEqual(MapPlace.CityGate, PalaceMapView.PlaceOf(RoomId.GuardPost));
            Assert.AreEqual(MapPlace.CityGate, PalaceMapView.PlaceOf(RoomId.CityGate));
            Assert.AreEqual(MapPlace.CrimsonZenith, PalaceMapView.PlaceOf(RoomId.Temple));
            Assert.AreEqual("GUARD POST · CITY GATE", PalaceMapView.LabelOf(MapPlace.CityGate));
        }

        [Test]
        public void SealedNotice_SitsBesideThePin_ClearOfItsLabel()
        {
            Vector2 kings = new Vector2(268.8f, 81.6f); // the King's Chamber pin on the canvas
            Vector2 at = PalaceMapView.NoticeAt(kings);
            Assert.Greater(at.x - 280f, kings.x + 120f, "right of the pin and its label");
            Vector2 gate = new Vector2(650.9f, -179.5f);
            Assert.Less(PalaceMapView.NoticeAt(gate).x + 280f, gate.x - 120f, "no room on the right: to the left");
            Assert.LessOrEqual(PalaceMapView.NoticeAt(new Vector2(-650f, 400f)).y, 360f, "kept on the chart");
        }

        [Test]
        public void YouAreHere_IsTheNearestKnownSpot_WithinRange()
        {
            var anchors = new List<(Vector3, MapPlace)>
            {
                (new Vector3(0, 0, 0), MapPlace.GardenOfDusk),
                (new Vector3(0, 3, 112), MapPlace.ThroneHall),
            };
            Assert.AreEqual(MapPlace.GardenOfDusk, PalaceMapView.NearestPlace(new Vector3(5, 0, 10), anchors, 45f));
            Assert.AreEqual(MapPlace.ThroneHall, PalaceMapView.NearestPlace(new Vector3(0, 2, 100), anchors, 45f));
            Assert.IsNull(PalaceMapView.NearestPlace(new Vector3(300, 0, 0), anchors, 45f), "too far from any known spot");
        }
    }
}
