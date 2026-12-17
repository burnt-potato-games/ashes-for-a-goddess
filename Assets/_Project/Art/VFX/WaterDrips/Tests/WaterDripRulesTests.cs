// AI-assisted: Claude, 17.12.2026 (v2 the same day: light and ring tests), Edit Mode tests for the water drip rules (Kayra's VFX task). Reviewed by: pending.
// AI-assisted: Codex, 17.12.2026, check bead shader and mesh winding. Review pending.
using NUnit.Framework;
using UnityEngine;

namespace Ashes.VFX.Tests
{
    public class WaterDripRulesTests
    {
        private static readonly string[] Hem = { "Skirt", "Coat" };
        private static readonly string[] Hair = { "Hair" };
        private static readonly string[] Sleeve = { "Sleeve" };

        [Test]
        public void WaterBeadShaderLoadsAndCompiles()
        {
            Shader shader = Resources.Load<Shader>("AshesWaterBead");
            Assert.IsNotNull(shader);
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(shader));
        }

        [Test]
        public void WaterBeadFacesPointOutward()
        {
            var factory = typeof(WaterDripSystem).GetMethod("MakeBead",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(factory);
            Mesh mesh = (Mesh)factory.Invoke(null, null);
            try
            {
                var vertices = mesh.vertices;
                var indices = mesh.triangles;
                Assert.IsNotEmpty(indices);
                for (int i = 0; i < indices.Length; i += 3)
                {
                    Vector3 a = vertices[indices[i]];
                    Vector3 b = vertices[indices[i + 1]];
                    Vector3 c = vertices[indices[i + 2]];
                    Assert.Greater(Vector3.Dot(Vector3.Cross(b - a, c - a), a), 0f);
                }
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void SahrasEndBonesDrip()
        {
            // Names from Sahra_Dress1, Sahra_Dress2 and Sahra_GiftDress.
            Assert.AreEqual(DripKind.Hem, WaterDripRules.KindOf("J_Sec_L_CoatSkirtBack_end_01_end", Hem, Hair, Sleeve));
            Assert.AreEqual(DripKind.Hair, WaterDripRules.KindOf("J_Sec_Hair5_25_end", Hem, Hair, Sleeve));
            Assert.AreEqual(DripKind.Sleeve, WaterDripRules.KindOf("J_Sec_L_LowerSleeve_end_01_end", Hem, Hair, Sleeve));
            Assert.AreEqual(DripKind.Sleeve, WaterDripRules.KindOf("J_Sec_R_TipSleeve_end_01_end", Hem, Hair, Sleeve));
        }

        [Test]
        public void OtherBonesDoNotDrip()
        {
            Assert.AreEqual(DripKind.None, WaterDripRules.KindOf("J_Sec_L_CoatSkirtBack_end_01", Hem, Hair, Sleeve)); // not the very end
            Assert.AreEqual(DripKind.None, WaterDripRules.KindOf("J_Sec_L_Bust2_end", Hem, Hair, Sleeve));
            Assert.AreEqual(DripKind.None, WaterDripRules.KindOf("J_Bip_C_Hips", Hem, Hair, Sleeve));
            Assert.AreEqual(DripKind.None, WaterDripRules.KindOf(null, Hem, Hair, Sleeve));
        }

        [Test]
        public void WaterNamesMatch()
        {
            string[] words = { "Water" };
            Assert.IsTrue(WaterDripRules.IsWaterName("Water", words));
            Assert.IsTrue(WaterDripRules.IsWaterName("Water (14)", words));
            Assert.IsFalse(WaterDripRules.IsWaterName("Waterfall_Stairs", words));
            Assert.IsFalse(WaterDripRules.IsWaterName("WaterTemple_Entrance", words));
        }

        [Test]
        public void PlanesAndFlatQuadsSpanTheirSurface()
        {
            // A Unity plane: 10 x 10 in local x and z, flat in y.
            Vector3 planeCenter = Vector3.zero, planeSize = new Vector3(10f, 0f, 10f);
            Assert.IsTrue(WaterDripRules.InsideFlat(new Vector3(4.9f, -2f, -4.9f), planeCenter, planeSize));
            Assert.IsFalse(WaterDripRules.InsideFlat(new Vector3(5.1f, 0f, 0f), planeCenter, planeSize));
            // A quad turned to lie flat: 1 x 1 in local x and y, flat in z.
            Vector3 quadSize = new Vector3(1f, 1f, 0f);
            Assert.IsTrue(WaterDripRules.InsideFlat(new Vector3(0.4f, -0.4f, 3f), planeCenter, quadSize));
            Assert.IsFalse(WaterDripRules.InsideFlat(new Vector3(0f, 0.6f, 0f), planeCenter, quadSize));
        }

        [Test]
        public void DrippingSlowsAndStops()
        {
            Assert.AreEqual(34f / 26f, WaterDripRules.DripRate(34f, 26, 0f, 8f, 1.2f), 1e-4f); // shared by the 26 hem points
            Assert.Greater(WaterDripRules.DripRate(34f, 26, 2f, 8f, 1.2f), WaterDripRules.DripRate(34f, 26, 6f, 8f, 1.2f));
            Assert.AreEqual(0f, WaterDripRules.DripRate(34f, 26, 8f, 8f, 1.2f), 1e-6f);
            Assert.AreEqual(0f, WaterDripRules.DripRate(34f, 0, 1f, 8f, 1.2f), 1e-6f);
        }

        [Test]
        public void TheSameWaterWhateverTheBoneCount()
        {
            // Dress2 has 42 hem ends, the gift dress 18: all of them together drip the same.
            float dress2 = WaterDripRules.DripRate(34f, 42, 3f, 8f, 1.2f) * 42f;
            float gift = WaterDripRules.DripRate(34f, 18, 3f, 8f, 1.2f) * 18f;
            Assert.AreEqual(dress2, gift, 1e-3f);
        }

        [Test]
        public void RingsGrowFastThenSlowAndFade()
        {
            Assert.AreEqual(0.07f, WaterDripRules.RingGrowth(0f), 1e-4f);
            Assert.AreEqual(1f, WaterDripRules.RingGrowth(1f), 1e-4f);
            Assert.Greater(WaterDripRules.RingGrowth(0.25f), 0.5f);
            Assert.AreEqual(1f, WaterDripRules.RingFade(0f), 1e-4f);
            Assert.AreEqual(0.25f, WaterDripRules.RingFade(0.5f), 1e-4f);
            Assert.AreEqual(0f, WaterDripRules.RingFade(1f), 1e-4f);
        }

        [Test]
        public void DropsGetLongerAsTheyFallFaster()
        {
            Assert.AreEqual(2f, WaterDripRules.DropStretch(0f), 1e-4f);
            Assert.AreEqual(2.4f, WaterDripRules.DropStretch(2f), 1e-4f);
            Assert.AreEqual(3.2f, WaterDripRules.DropStretch(20f), 1e-4f); // capped
        }

        [Test]
        public void ABounceLandsWhereItStarted()
        {
            Assert.AreEqual(2f * 0.981f / 9.81f, WaterDripRules.FlightTime(0.981f), 1e-5f);
            Assert.AreEqual(0f, WaterDripRules.FlightTime(-1f), 1e-6f);
        }

        [Test]
        public void ThePalaceGetsTheDrips()
        {
            var settings = ScriptableObject.CreateInstance<WaterDripSettings>();
            Assert.IsTrue(settings.ForScene("Palace"));
            Assert.IsFalse(settings.ForScene("Title"));
            Assert.AreEqual(settings.Hem, settings.GroupFor(DripKind.Hem));
            Assert.IsNull(settings.GroupFor(DripKind.None));
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void WaterIsDimInShadeAndUnderARoof()
        {
            Assert.AreEqual(1f, WaterDripRules.LightLevel(false, false, 0.55f, 0.3f), 1e-5f);
            Assert.AreEqual(0.55f, WaterDripRules.LightLevel(true, false, 0.55f, 0.3f), 1e-5f);
            Assert.AreEqual(0.3f, WaterDripRules.LightLevel(true, true, 0.55f, 0.3f), 1e-5f);
            var cool = new Color(0.82f, 0.88f, 1f, 1f);
            Color sun = WaterDripRules.LightTint(1f, cool);
            Assert.AreEqual(1f, sun.r, 1e-5f);
            Color shade = WaterDripRules.LightTint(0.55f, cool);
            Assert.IsTrue(shade.r < 0.55f && shade.b > shade.r);
            Assert.AreEqual(1f, shade.a, 1e-5f);
        }

        [Test]
        public void RingIsAThinBandAtTheEdge()
        {
            Assert.AreEqual(0f, WaterDripRules.RingAlpha(0f), 1e-5f);
            Assert.AreEqual(0f, WaterDripRules.RingAlpha(0.65f), 1e-5f);
            Assert.IsTrue(WaterDripRules.RingAlpha(0.87f) > 0.9f);
            Assert.AreEqual(0f, WaterDripRules.RingAlpha(0.99f), 1e-5f);
        }

        [Test]
        public void NewWaterLookKeepsTheWaterNames()
        {
            WaterDripSettings settings = ScriptableObject.CreateInstance<WaterDripSettings>();
            settings.Hem.Rate = 34f;
            settings.DropWidthCm = new Vector2(4.6f, 7f);
            settings.WaterNames = new[] { "Water", "Pool" };
            settings.LookVersion = 0;
            settings.ApplyNewLook();
            Assert.AreEqual(18f, settings.Hem.Rate, 1e-5f);
            Assert.AreEqual(4.2f, settings.DropWidthCm.y, 1e-5f);
            Assert.AreEqual(2, settings.WaterNames.Length);
            Assert.AreEqual(WaterDripSettings.CurrentLookVersion, settings.LookVersion);
            Object.DestroyImmediate(settings);
        }
    }
}
