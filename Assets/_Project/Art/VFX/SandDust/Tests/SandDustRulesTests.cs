// AI-assisted: Claude, 16.12.2026 (v3: 17.12.2026), Edit Mode tests for the sand and dust rules, with the v3 light and texture rules (Kayra's VFX task 1). Reviewed by: pending.
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.VFX.Tests
{
    public class SandDustRulesTests
    {
        private static DustZone Box(float feather = 4f, float yaw = 0f)
        {
            return new DustZone("Test", DustKind.Garden, Vector3.zero, new Vector3(10f, 4f, 20f), 0.5f) { Feather = feather, Yaw = yaw };
        }

        private static List<DustZone> DesertWithPalace()
        {
            return new List<DustZone>
            {
                new DustZone("Desert", DustKind.OutdoorSand, Vector3.zero, new Vector3(200f, 50f, 200f), 0.6f),
                new DustZone("Palace", DustKind.NoDesert, new Vector3(0f, 0f, -50f), new Vector3(40f, 30f, 40f), 0f) { Feather = 4f },
            };
        }

        [Test]
        public void InsideIsFullAndOutsideFades()
        {
            DustZone zone = Box();
            Assert.AreEqual(1f, SandDustRules.ZoneWeight(zone, new Vector3(4f, 1f, 9f)), 1e-4f);
            Assert.AreEqual(0.5f, SandDustRules.ZoneWeight(zone, new Vector3(7f, 0f, 0f)), 1e-4f); // 2 m out of a 4 m feather
            Assert.AreEqual(0f, SandDustRules.ZoneWeight(zone, new Vector3(10f, 0f, 0f)), 1e-4f);
        }

        [Test]
        public void YawTurnsTheBox()
        {
            DustZone zone = Box(0f, 90f); // the 20 m side now lies along world x
            Assert.AreEqual(1f, SandDustRules.ZoneWeight(zone, new Vector3(9f, 0f, 0f)), 1e-4f);
            Assert.AreEqual(0f, SandDustRules.ZoneWeight(zone, new Vector3(0f, 0f, 9f)), 1e-4f);
        }

        [Test]
        public void SwitchedOffZonesDoNothing()
        {
            DustZone zone = Box();
            zone.Enabled = false;
            zone.SandyGround = true;
            var zones = new List<DustZone> { zone };
            Assert.AreEqual(0f, SandDustRules.ZoneWeight(zone, Vector3.zero), 1e-4f);
            Assert.AreEqual(-1, SandDustRules.BestZone(zones, Vector3.zero, out float _));
            Assert.IsFalse(SandDustRules.InSandyZone(zones, Vector3.zero));
        }

        [Test]
        public void TheStrongestZoneWins()
        {
            var zones = new List<DustZone> { Box(), new DustZone("Far", DustKind.SunlitHall, new Vector3(100f, 0f, 0f), Vector3.one * 10f, 0.3f) };
            Assert.AreEqual(1, SandDustRules.BestZone(zones, new Vector3(101f, 0f, 0f), out float weight));
            Assert.AreEqual(1f, weight, 1e-4f);
            Assert.AreEqual(-1, SandDustRules.BestZone(zones, new Vector3(50f, 0f, 0f), out weight));
        }

        [Test]
        public void NoDesertBoxesStopTheDesert()
        {
            List<DustZone> zones = DesertWithPalace(); // the palace box ends at z = -30
            Assert.AreEqual(1f, SandDustRules.DesertWeight(zones, new Vector3(0f, 0f, 20f)), 1e-4f);
            Assert.AreEqual(0f, SandDustRules.DesertWeight(zones, new Vector3(0f, 0f, -50f)), 1e-4f);
            Assert.AreEqual(0.5f, SandDustRules.DesertWeight(zones, new Vector3(0f, 0f, -28f)), 1e-4f); // 2 m in front of the box
            Assert.AreEqual(0f, SandDustRules.DesertWeight(zones, new Vector3(0f, 0f, -31f)), 1e-4f);
            Assert.AreEqual(-1, SandDustRules.BestZone(zones, new Vector3(0f, 0f, -50f), out float _));
            Assert.AreEqual(0, SandDustRules.BestZone(zones, new Vector3(0f, 0f, 20f), out float weight));
            Assert.AreEqual(1f, weight, 1e-4f);
        }

        [Test]
        public void NoDesertBoxesKeepGardenDust()
        {
            List<DustZone> zones = DesertWithPalace();
            zones.Add(new DustZone("Garden", DustKind.Garden, new Vector3(0f, 0f, -50f), new Vector3(10f, 10f, 10f), 0.6f));
            Assert.AreEqual(2, SandDustRules.BestZone(zones, new Vector3(0f, 0f, -50f), out float weight));
            Assert.AreEqual(1f, weight, 1e-4f);
        }

        [Test]
        public void NoFootstepDustInsideUnlessSandy()
        {
            List<DustZone> zones = DesertWithPalace();
            Assert.IsTrue(SandDustRules.PuffAllowedAt(zones, new Vector3(0f, 0f, 20f)));
            Assert.IsFalse(SandDustRules.PuffAllowedAt(zones, new Vector3(0f, 0f, -50f)));
            zones.Add(new DustZone("Sand pit", DustKind.Garden, new Vector3(0f, 0f, -50f), new Vector3(4f, 4f, 4f), 0.6f) { SandyGround = true });
            Assert.IsTrue(SandDustRules.PuffAllowedAt(zones, new Vector3(0f, 0f, -50f)));
        }

        [Test]
        public void TheDefaultZonesStopTheDesertAtThePalaceGate()
        {
            List<DustZone> zones = SandDustSettings.DefaultZones();
            Assert.AreEqual(1f, SandDustRules.DesertWeight(zones, new Vector3(-113.5f, -65.7f, -89.1f)), 1e-4f); // carriage start
            Assert.AreEqual(1f, SandDustRules.DesertWeight(zones, new Vector3(0.4f, -58f, -226f)), 1e-4f);    // in front of the City Gate
            Assert.AreEqual(0f, SandDustRules.DesertWeight(zones, new Vector3(0.4f, -58f, -233f)), 1e-4f);    // through the gate
            Assert.AreEqual(0f, SandDustRules.DesertWeight(zones, new Vector3(-1f, -56f, -262f)), 1e-4f);     // entrance hall
            Assert.AreEqual(0f, SandDustRules.DesertWeight(zones, new Vector3(0.5f, -56f, -318f)), 1e-4f);    // Garden of Dusk
            Assert.AreEqual(0f, SandDustRules.DesertWeight(zones, new Vector3(39.5f, -56f, -344f)), 1e-4f);   // Hall of Dancers
            Assert.AreEqual(0f, SandDustRules.DesertWeight(zones, new Vector3(23f, -56f, -420f)), 1e-4f);     // dancers' quarters
            Assert.AreEqual(-1, SandDustRules.BestZone(zones, new Vector3(0.5f, -56f, -318f), out float _));  // palace dust zones are off

            Vector3 door = new Vector3(145.7f, -54.6f, 39.8f);
            Quaternion aisle = Quaternion.Euler(0f, 45f, 0f);
            Assert.AreEqual(0f, SandDustRules.DesertWeight(zones, door + aisle * new Vector3(0f, 0f, 15f)), 1e-4f); // Crimson Zenith inside
            Assert.AreEqual(0f, SandDustRules.DesertWeight(zones, door + aisle * new Vector3(10f, 0f, 28f)), 1e-4f);
            Assert.AreEqual(1f, SandDustRules.DesertWeight(zones, door + aisle * new Vector3(0f, 0f, -6f)), 1e-4f);  // before its door
        }

        [Test]
        public void NightUsesTheNightDensity()
        {
            DustZone zone = Box(); // density 1, night density 0.5
            Assert.AreEqual(1f, SandDustRules.Density(zone, 0f), 1e-4f);
            Assert.AreEqual(0.75f, SandDustRules.Density(zone, 0.5f), 1e-4f);
            Assert.AreEqual(0.5f, SandDustRules.Density(zone, 1f), 1e-4f);
        }

        [Test]
        public void OnlySandyZonesMakeStoneSandy()
        {
            var zones = new List<DustZone> { Box() };
            Assert.IsFalse(SandDustRules.InSandyZone(zones, Vector3.zero));
            zones[0].SandyGround = true;
            Assert.IsTrue(SandDustRules.InSandyZone(zones, Vector3.zero));
            Assert.IsFalse(SandDustRules.InSandyZone(zones, new Vector3(6f, 0f, 0f))); // in the feather, not inside
        }

        [Test]
        public void SandWordsMatchAnyCase()
        {
            string[] words = { "sand", "dust" };
            Assert.IsTrue(SandDustRules.HasWord("TFD_Pavement_Dust_01A", words));
            Assert.IsTrue(SandDustRules.HasWord("SAND dune", words));
            Assert.IsFalse(SandDustRules.HasWord("TFD_Pavement_01A", words));
            Assert.IsFalse(SandDustRules.HasWord(null, words));
        }

        [Test]
        public void AGustRisesHoldsAndFalls()
        {
            Assert.AreEqual(0f, SandDustRules.GustShape(0f, 1f, 1.5f, 1.8f), 1e-4f);
            Assert.AreEqual(0.5f, SandDustRules.GustShape(0.5f, 1f, 1.5f, 1.8f), 1e-4f);
            Assert.AreEqual(1f, SandDustRules.GustShape(1.8f, 1f, 1.5f, 1.8f), 1e-4f);
            Assert.AreEqual(0.5f, SandDustRules.GustShape(3.4f, 1f, 1.5f, 1.8f), 1e-4f);
            Assert.AreEqual(0f, SandDustRules.GustShape(4.4f, 1f, 1.5f, 1.8f), 1e-4f);
            Assert.AreEqual(1f, SandDustRules.GustShape(0.5f, 0f, 1f, 0f), 1e-4f); // no rise or fall: no division by zero
        }

        [Test]
        public void SeedsGiveSteadyNumbers()
        {
            for (uint seed = 1; seed < 2000; seed += 7)
            {
                float a = SandDustRules.Hash01(seed, 3);
                Assert.IsTrue(a >= 0f && a < 1f);
                Assert.AreEqual(a, SandDustRules.Hash01(seed, 3), 0f);
            }
            Assert.IsTrue(SandDustRules.Hash01(5, 0) != SandDustRules.Hash01(5, 1));
        }

        [Test]
        public void ACurlIsAClosedCircle()
        {
            var shape = new SandDustRules.LineShape { Speed = 6f, Freq = 1f, Phase = 0f, Wiggle = 0f, Loop = true, LoopStart = 0.5f, LoopSeconds = 0.55f, LoopRadius = 0.5f };
            Vector3 forward = new Vector3(1f, 0f, 0f), side = new Vector3(0f, 0f, 1f), moved = Vector3.zero;
            const int steps = 5500;
            float dt = shape.LoopSeconds / steps;
            for (int i = 0; i < steps; i++) moved += SandDustRules.LineVelocity(shape, shape.LoopStart + (i + 0.5f) * dt, forward, side, 0f) * dt;
            Assert.AreEqual(6f * 0.3f * 0.55f, moved.x, 1e-3f); // only the slow drift along the wind is left
            Assert.AreEqual(0f, moved.y, 1e-3f);                 // back at the height it started
            Assert.AreEqual(6f, SandDustRules.LineVelocity(shape, 0.1f, forward, side, 0f).x, 1e-4f);
            Assert.AreEqual(9f, SandDustRules.LineVelocity(shape, 0.1f, forward, side, 1f).x, 1e-4f); // a full gust: 50% faster
        }

        [Test]
        public void OneLandingPerStep()
        {
            var foot = new SandDustRules.FootPlant();
            int landings = 0;
            const float dt = 1f / 60f;
            for (int frame = 0; frame < 240; frame++)
            {
                // A 0.8 s step: the foot is down at 0.08 m for half of it and lifted up to 0.2 m for the other half.
                float t = frame * dt;
                float phase = (t % 0.8f) / 0.8f;
                float height = phase < 0.5f ? 0.08f : 0.08f + 0.12f * Mathf.Sin((phase - 0.5f) * 2f * Mathf.PI);
                if (foot.Step(height, dt)) landings++;
            }
            Assert.That(landings, Is.InRange(4, 5)); // 4 s = 5 steps; the first lift starts at 0.4 s
        }

        [Test]
        public void StandingStillNeverLands()
        {
            var foot = new SandDustRules.FootPlant();
            int landings = 0;
            for (int frame = 0; frame < 600; frame++)
            {
                if (foot.Step(0.08f + 0.002f * Mathf.Sin(frame * 0.3f), 1f / 60f)) landings++;
            }
            Assert.AreEqual(0, landings);
        }

        [Test]
        public void KeepChanceNeverAboveOne()
        {
            var settings = ScriptableObject.CreateInstance<SandDustSettings>();
            float max = SandDustRules.MaxRate(settings);
            Assert.Greater(max, 0f);
            foreach (DustZone zone in settings.Zones)
            {
                MoteLook look = settings.LookFor(zone.Kind);
                if (look == null || !zone.Enabled) continue;
                Assert.LessOrEqual(look.Rate * Mathf.Max(zone.Density, zone.NightDensity), max + 1e-3f);
            }
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void ThePalaceGetsTheDust()
        {
            var settings = ScriptableObject.CreateInstance<SandDustSettings>();
            Assert.IsTrue(settings.ForScene("Palace"));
            Assert.IsFalse(settings.ForScene("Title"));
            Object.DestroyImmediate(settings);
        }

        // ---------------------------------------------------------------- v3: light

        [Test]
        public void LightIsFullInSunDimInShadeAlmostGoneIndoors()
        {
            Assert.AreEqual(1f, SandDustRules.LightLevel(false, true, 0.42f, 0.12f), 1e-5f);
            Assert.AreEqual(0.42f, SandDustRules.LightLevel(true, false, 0.42f, 0.12f), 1e-5f);
            Assert.AreEqual(0.12f, SandDustRules.LightLevel(true, true, 0.42f, 0.12f), 1e-5f);
        }

        [Test]
        public void ShadeTintIsDarkCoolAndSeeThroughButNeverBlack()
        {
            var cool = new Color(0.82f, 0.88f, 1f, 1f);
            Color sun = SandDustRules.LightTint(1f, cool);
            Assert.AreEqual(1f, sun.r, 1e-5f);
            Assert.AreEqual(1f, sun.b, 1e-5f);
            Assert.AreEqual(1f, sun.a, 1e-5f);
            Color shade = SandDustRules.LightTint(0.42f, cool);
            Assert.IsTrue(shade.r < 0.42f && shade.b <= 0.42f + 1e-5f && shade.b > shade.r); // dimmer, a little blue
            Assert.AreEqual(Mathf.Pow(0.42f, 0.75f), shade.a, 1e-4f);                        // fades less than it darkens
            Color puff = SandDustRules.PuffTint(0f, cool);
            Assert.AreEqual(0.55f * 0.82f, puff.r, 1e-4f);                                     // dust in shade: like the shaded ground
            Assert.AreEqual(1f, puff.a, 1e-5f);
        }

        [Test]
        public void SpeckLooksComeFromItsSeed()
        {
            for (uint seed = 1; seed < 400; seed += 7)
            {
                float b = SandDustRules.SpeckBrightness(seed), o = SandDustRules.SpeckOpacity(seed);
                Assert.IsTrue(b >= 0.82f && b <= 1.12f);
                Assert.IsTrue(o >= 0.7f && o <= 1f);
                Assert.AreEqual(b, SandDustRules.SpeckBrightness(seed), 0f); // the same every time it is relit
            }
            Assert.AreEqual(1f, SandDustRules.GlintOpacity(1f), 1e-5f);
            Assert.IsTrue(SandDustRules.GlintOpacity(0.42f) < 0.08f); // a glint in shade does not show
        }

        [Test]
        public void TwinLineFliesAcrossTheWind()
        {
            Vector3 wind = new Vector3(1.2f, 0f, 0.5f).normalized;
            Vector3 offset = SandDustRules.PairOffset(wind, 0.15f);
            Assert.AreEqual(0f, Vector3.Dot(offset, wind), 1e-5f);
            Assert.AreEqual(0.15f, offset.magnitude, 1e-4f);
            Assert.AreEqual(0f, offset.y, 0f);
        }

        // ---------------------------------------------------------------- v3: textures made by code

        [Test]
        public void GrainIsACrispDiscWithoutGlow()
        {
            Assert.AreEqual(1f, SandDustRules.GrainAlpha(0f), 1e-5f);
            Assert.AreEqual(1f, SandDustRules.GrainAlpha(0.62f), 1e-5f);
            Assert.AreEqual(0f, SandDustRules.GrainAlpha(0.78f), 1e-5f);
            Assert.AreEqual(0f, SandDustRules.GrainAlpha(0.95f), 1e-5f); // the pack's dust still had 0.05 here
        }

        [Test]
        public void GlintHasACoreAndThinRays()
        {
            Assert.AreEqual(1f, SandDustRules.GlintAlpha(0f, 0f), 1e-5f);
            Assert.IsTrue(SandDustRules.GlintAlpha(0.6f, 0f) > SandDustRules.GlintAlpha(0.42f, 0.42f) * 2f); // on a ray vs between rays
            Assert.IsTrue(SandDustRules.GlintAlpha(0.95f, 0.95f) < 0.01f);
        }

        [Test]
        public void WindLineHasABrightCoreAndSharpTips()
        {
            Assert.AreEqual(1f, SandDustRules.LineCoreAlpha(0f), 1e-5f);
            Assert.AreEqual(1f, SandDustRules.LineCoreAlpha(0.2f), 1e-5f);
            float glow = SandDustRules.LineCoreAlpha(0.6f);
            Assert.IsTrue(glow > 0.1f && glow < 0.3f);
            Assert.AreEqual(0f, SandDustRules.LineCoreAlpha(1f), 1e-5f);
            Assert.AreEqual(0.1f, SandDustRules.LineTaper(0f), 1e-5f);
            Assert.AreEqual(1f, SandDustRules.LineTaper(0.5f), 1e-5f);
            Assert.AreEqual(SandDustRules.LineTaper(0.2f), SandDustRules.LineTaper(0.8f), 1e-4f);
        }

        [Test]
        public void ToonPuffIsLitFromTheUpperLeft()
        {
            SandDustRules.ToonPuffPixel(-0.25f, 0.12f, 64f, out float litShade, out float litAlpha);   // upper left of the big lump
            SandDustRules.ToonPuffPixel(0.2f, -0.4f, 64f, out float darkShade, out float darkAlpha);   // lower right of it
            Assert.AreEqual(1f, litAlpha, 1e-5f);
            Assert.AreEqual(1f, darkAlpha, 1e-5f);
            Assert.AreEqual(1f, litShade, 1e-5f);
            Assert.AreEqual(0.7f, darkShade, 1e-5f);
            SandDustRules.ToonPuffPixel(0.97f, 0.97f, 64f, out float _, out float cornerAlpha);
            Assert.AreEqual(0f, cornerAlpha, 1e-5f);
        }

        [Test]
        public void NewLookKeepsZonesAndMaterials()
        {
            SandDustSettings settings = ScriptableObject.CreateInstance<SandDustSettings>();
            settings.OutdoorSand.Rate = 120f;
            settings.OutdoorSand.SizeCm = new Vector2(7f, 14f);
            settings.MaxScreenSize = 0.03f;
            settings.Zones.RemoveAt(settings.Zones.Count - 1);
            int zones = settings.Zones.Count;
            settings.LookVersion = 0;
            settings.ApplyNewLook();
            Assert.AreEqual(55f, settings.OutdoorSand.Rate, 1e-5f);
            Assert.AreEqual(6f, settings.OutdoorSand.SizeCm.y, 1e-5f);
            Assert.AreEqual(0.016f, settings.MaxScreenSize, 1e-6f);
            Assert.AreEqual(zones, settings.Zones.Count);
            Assert.AreEqual(SandDustSettings.CurrentLookVersion, settings.LookVersion);
            Object.DestroyImmediate(settings);
        }
    }
}
