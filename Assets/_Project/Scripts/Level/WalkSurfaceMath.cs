// AI-assisted: Claude Code, 19.11.2026, height-field math for the smooth invisible walk surfaces over (curved) stairs. Reviewed by: pending.
using System.Collections.Generic;
using UnityEngine;

namespace Ashes.Level
{
    /// <summary>
    /// Turns a grid of sampled stair heights into a smooth walkable surface that rests on the step noses
    /// (never below a tread) and follows any curve. Heights are float[x, z]; float.NaN means "no stairs here".
    /// Used by the editor tool Ashes > Level > Add Smooth Walk Surface To Selected Stairs. No scene state.
    /// </summary>
    public static class WalkSurfaceMath
    {
        /// <summary>Highest believable step; taller jumps between neighbours are railings or walls, not treads.</summary>
        public const float MaxStepHeight = 0.45f;

        public static bool Valid(float h) => !float.IsNaN(h);

        /// <summary>Drops samples that stick up more than maxStep above all their neighbours' lowest point (railings, wall tops).</summary>
        public static float[,] RejectSpikes(float[,] h, float maxStep = MaxStepHeight, int passes = 2)
        {
            float[,] cur = (float[,])h.Clone();
            int nx = h.GetLength(0), nz = h.GetLength(1);
            for (int pass = 0; pass < passes; pass++)
            {
                var next = (float[,])cur.Clone();
                for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                {
                    if (!Valid(cur[x, z])) continue;
                    float lowest = float.PositiveInfinity;
                    for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int i = x + dx, j = z + dz;
                        if (i < 0 || j < 0 || i >= nx || j >= nz || !Valid(cur[i, j])) continue;
                        lowest = Mathf.Min(lowest, cur[i, j]);
                    }
                    if (!float.IsPositiveInfinity(lowest) && cur[x, z] - lowest > maxStep) next[x, z] = float.NaN;
                }
                cur = next;
            }
            return cur;
        }

        /// <summary>Each valid cell becomes the highest valid height within 'radius' cells (lifts the surface onto the step noses).</summary>
        public static float[,] Envelope(float[,] h, int radius) => Filter(h, radius, true);

        /// <summary>Each valid cell becomes the mean of the valid heights within 'radius' cells.</summary>
        public static float[,] Smooth(float[,] h, int radius) => Filter(h, radius, false);

        private static float[,] Filter(float[,] h, int radius, bool max)
        {
            int nx = h.GetLength(0), nz = h.GetLength(1);
            var result = new float[nx, nz];
            for (int x = 0; x < nx; x++)
            for (int z = 0; z < nz; z++)
            {
                if (!Valid(h[x, z])) { result[x, z] = float.NaN; continue; }
                float acc = max ? float.NegativeInfinity : 0f;
                int count = 0;
                for (int dx = -radius; dx <= radius; dx++)
                for (int dz = -radius; dz <= radius; dz++)
                {
                    int i = x + dx, j = z + dz;
                    if (i < 0 || j < 0 || i >= nx || j >= nz || !Valid(h[i, j])) continue;
                    if (max) acc = Mathf.Max(acc, h[i, j]); else acc += h[i, j];
                    count++;
                }
                result[x, z] = max ? acc : acc / count;
            }
            return result;
        }

        /// <summary>
        /// The whole pipeline: drop railings, lift the stair cells onto the step noses, smooth.
        /// 'ground' (optional, same size) holds the floor around the stairs (NaN elsewhere); it is not lifted, so the
        /// surface runs smoothly down onto the floor at the bottom and onto the landing at the top instead of ending
        /// in a ledge. Stair cells never end up below their own tread.
        /// </summary>
        public static float[,] Build(float[,] stairs, float[,] ground = null, int envelopeRadius = 1, int smoothRadius = 1)
        {
            float[,] clean = RejectSpikes(stairs);
            float[,] lifted = Envelope(clean, envelopeRadius);
            int nx = stairs.GetLength(0), nz = stairs.GetLength(1);
            var combined = (float[,])lifted.Clone();
            if (ground != null)
            {
                float[,] cleanGround = RejectSpikes(Merge(clean, ground));
                for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                    if (!Valid(combined[x, z]) && Valid(ground[x, z]) && Valid(cleanGround[x, z]) && !BelowAStep(clean, x, z, ground[x, z]))
                        combined[x, z] = ground[x, z];
            }
            float[,] smooth = Smooth(combined, smoothRadius);
            for (int x = 0; x < nx; x++)
            for (int z = 0; z < nz; z++)
                if (Valid(clean[x, z]) && smooth[x, z] < clean[x, z]) smooth[x, z] = clean[x, z];
            return smooth;
        }

        /// <summary>True when a stair cell next to (x, z) is more than a step above this floor height: the floor there is a drop
        /// beside the stairs (or below their top end), not a continuation of them, so the surface must not slope down to it.</summary>
        private static bool BelowAStep(float[,] stairs, int x, int z, float floor)
        {
            for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
            {
                int i = x + dx, j = z + dz;
                if (i < 0 || j < 0 || i >= stairs.GetLength(0) || j >= stairs.GetLength(1) || !Valid(stairs[i, j])) continue;
                if (stairs[i, j] - floor > MaxStepHeight) return true;
            }
            return false;
        }

        private static float[,] Merge(float[,] a, float[,] b)
        {
            var m = (float[,])a.Clone();
            for (int x = 0; x < a.GetLength(0); x++)
            for (int z = 0; z < a.GetLength(1); z++)
                if (!Valid(m[x, z])) m[x, z] = b[x, z];
            return m;
        }
        /// <summary>
        /// Triangles over the valid cells (Unity winding: clockwise seen from above) plus a skirt hanging
        /// 'skirtDepth' below every open edge (both sides), so the surface has closed edges. Vertices are
        /// origin + (x * cell, height + lift, z * cell).
        /// </summary>
        public static void Triangulate(float[,] h, Vector3 origin, float cell, float lift, float skirtDepth,
                                       List<Vector3> vertices, List<int> triangles)
        {
            int nx = h.GetLength(0), nz = h.GetLength(1);
            var index = new int[nx, nz];
            for (int x = 0; x < nx; x++)
            for (int z = 0; z < nz; z++)
            {
                index[x, z] = -1;
                if (!Valid(h[x, z])) continue;
                index[x, z] = vertices.Count;
                vertices.Add(origin + new Vector3(x * cell, h[x, z] + lift, z * cell));
            }

            var edgeUse = new Dictionary<long, int>();
            var edgeDir = new Dictionary<long, (int a, int b)>();
            void Tri(int a, int b, int c)
            {
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
                CountEdge(a, b); CountEdge(b, c); CountEdge(c, a);
            }
            void CountEdge(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                edgeUse[key] = edgeUse.TryGetValue(key, out int n) ? n + 1 : 1;
                edgeDir[key] = (a, b);
            }

            var corners = new int[4];
            for (int x = 0; x < nx - 1; x++)
            for (int z = 0; z < nz - 1; z++)
            {
                // Clockwise from above: (x,z) -> (x,z+1) -> (x+1,z+1) -> (x+1,z).
                corners[0] = index[x, z]; corners[1] = index[x, z + 1];
                corners[2] = index[x + 1, z + 1]; corners[3] = index[x + 1, z];
                int valid = 0;
                foreach (int c in corners) if (c >= 0) valid++;
                if (valid == 4)
                {
                    Tri(corners[0], corners[1], corners[2]);
                    Tri(corners[0], corners[2], corners[3]);
                }
                else if (valid == 3)
                {
                    var keep = new List<int>(3);
                    foreach (int c in corners) if (c >= 0) keep.Add(c);
                    Tri(keep[0], keep[1], keep[2]);
                }
            }

            // Skirt: open edges (used by one triangle) get a vertical strip, double-sided.
            foreach (var kv in edgeUse)
            {
                if (kv.Value != 1) continue;
                (int a, int b) = edgeDir[kv.Key];
                int a2 = vertices.Count; vertices.Add(vertices[a] + Vector3.down * skirtDepth);
                int b2 = vertices.Count; vertices.Add(vertices[b] + Vector3.down * skirtDepth);
                triangles.Add(a); triangles.Add(b); triangles.Add(b2);
                triangles.Add(a); triangles.Add(b2); triangles.Add(a2);
                triangles.Add(a); triangles.Add(b2); triangles.Add(b);
                triangles.Add(a); triangles.Add(a2); triangles.Add(b2);
            }
        }
    }
}
