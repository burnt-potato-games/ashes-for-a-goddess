// AI-assisted: Claude Code, 19.11.2026, tests for the stair walking math (ground snap, visual smoothing, foot IK, walk surfaces). Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Level;
using Ashes.Player;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class StairWalkTests
    {
        [Test]
        public void Snap_OnlyAfterWalkingOffAnEdge()
        {
            Assert.IsTrue(GroundingRules.ShouldSnap(true, false, -2f, 0.2f, 30f, 45f));
            Assert.IsFalse(GroundingRules.ShouldSnap(false, false, -2f, 0.2f, 30f, 45f), "already in the air");
            Assert.IsFalse(GroundingRules.ShouldSnap(true, true, -2f, 0.2f, 30f, 45f), "still grounded");
            Assert.IsFalse(GroundingRules.ShouldSnap(true, false, 1f, 0.2f, 30f, 45f), "moving up");
            Assert.IsFalse(GroundingRules.ShouldSnap(true, false, -2f, 0.9f, 30f, 45f), "drop too deep: a real fall");
            Assert.IsFalse(GroundingRules.ShouldSnap(true, false, -2f, 0.2f, 70f, 45f), "too steep");
        }

        [Test]
        public void VisualOffset_ClampsAndIgnoresTeleports()
        {
            Assert.AreEqual(0.1f, GroundingRules.VisualOffset(1.1f, 1.0f), 1e-5f);
            Assert.AreEqual(GroundingRules.MaxVisualOffset, GroundingRules.VisualOffset(1.9f, 1.0f), 1e-5f);
            Assert.AreEqual(0f, GroundingRules.VisualOffset(10f, 1.0f), "teleport is not smoothed");
        }

        [Test]
        public void FootTarget_SitsOnTheGroundAndFollowsItsTilt()
        {
            Vector3 normal = Quaternion.Euler(20f, 0f, 0f) * Vector3.up;
            GroundingRules.FootTarget(new Vector3(1f, 2f, 3f), normal, Vector3.forward, 0.1f, out Vector3 pos, out Quaternion rot);
            Assert.AreEqual(0f, Vector3.Distance(pos, new Vector3(1f, 2f, 3f) + normal * 0.1f), 1e-4f);
            Assert.Less(Vector3.Angle(rot * Vector3.up, normal), 0.1f);
            Assert.Greater(Vector3.Dot(rot * Vector3.forward, Vector3.forward), 0.9f);
        }

        [Test]
        public void PelvisDrop_FollowsTheLowerFootButNeverRises()
        {
            Assert.AreEqual(-0.2f, GroundingRules.PelvisDrop(-0.2f, 0.1f, 0.35f), 1e-5f);
            Assert.AreEqual(0f, GroundingRules.PelvisDrop(0.1f, 0.2f, 0.35f), 1e-5f);
            Assert.AreEqual(-0.35f, GroundingRules.PelvisDrop(-0.8f, 0f, 0.35f), 1e-5f);
        }

        /// <summary>A straight flight: 6 steps of 0.2 m rise, 0.3 m deep, sampled every 0.1 m, with a railing along one side.</summary>
        private static float[,] Stairs()
        {
            var h = new float[18, 5];
            for (int x = 0; x < 18; x++)
            for (int z = 0; z < 5; z++)
                h[x, z] = z == 4 ? 1.5f + (x / 3) * 0.2f : (x / 3) * 0.2f; // z == 4: railing
            return h;
        }

        [Test]
        public void WalkSurface_DropsTheRailing()
        {
            float[,] clean = WalkSurfaceMath.RejectSpikes(Stairs());
            for (int x = 0; x < 18; x++) Assert.IsTrue(float.IsNaN(clean[x, 4]), "railing cell " + x);
            Assert.IsFalse(float.IsNaN(clean[5, 2]));
        }

        [Test]
        public void WalkSurface_NeverBelowATreadAndSmootherThanTheSteps()
        {
            float[,] raw = Stairs();
            float[,] surface = WalkSurfaceMath.Build(raw, null, 3, 3);
            float worstJump = 0f;
            for (int x = 0; x < 18; x++)
            for (int z = 0; z < 4; z++)
            {
                Assert.GreaterOrEqual(surface[x, z] + 1e-4f, raw[x, z], "below the tread at " + x + "," + z);
                if (x > 0) worstJump = Mathf.Max(worstJump, Mathf.Abs(surface[x, 2] - surface[x - 1, 2]));
            }
            Assert.Less(worstJump, 0.2f, "the surface still has step-sized jumps");
        }

        [Test]
        public void WalkSurface_RunsSmoothlyOntoTheFloorAtTheBottom()
        {
            // Floor cells (x < 3) at 0, then the stairs.
            float[,] stairs = Stairs();
            var withFloor = new float[21, 5];
            var ground = new float[21, 5];
            for (int x = 0; x < 21; x++)
            for (int z = 0; z < 5; z++)
            {
                withFloor[x, z] = x < 3 ? float.NaN : stairs[x - 3, z];
                ground[x, z] = x < 3 ? 0f : float.NaN;
            }
            float[,] surface = WalkSurfaceMath.Build(withFloor, ground, 3, 3);
            Assert.Less(surface[0, 2], 0.05f, "the surface starts on the floor");
            for (int x = 1; x < 21; x++)
                Assert.Less(Mathf.Abs(surface[x, 2] - surface[x - 1, 2]), 0.15f, "no ledge at " + x);
        }

        [Test]
        public void WalkSurface_TriangulatesOnlyWhereThereAreStairs()
        {
            var h = new float[3, 3];
            for (int x = 0; x < 3; x++) for (int z = 0; z < 3; z++) h[x, z] = 0f;
            h[2, 2] = float.NaN; // a missing corner
            var verts = new List<Vector3>();
            var tris = new List<int>();
            WalkSurfaceMath.Triangulate(h, Vector3.zero, 0.25f, 0.02f, 0.4f, verts, tris);
            int top = 0;
            for (int t = 0; t < tris.Count; t += 3)
            {
                Vector3 n = Vector3.Cross(verts[tris[t + 1]] - verts[tris[t]], verts[tris[t + 2]] - verts[tris[t]]);
                if (Mathf.Abs(n.y) > 1e-6f)
                {
                    top++;
                    Assert.Greater(n.y, 0f, "top faces point up in Unity's clockwise winding");
                }
            }
            Assert.AreEqual(7, top, "3 full cells (2 triangles each) + 1 cell with a missing corner");
            Assert.Greater(tris.Count / 3, top, "open edges get a skirt");
        }
    }
}
