// AI-assisted: Claude, 16.12.2026 (v3: 17.12.2026), plain rules for the sand and dust: zone weights, where the desert stops, day/night amount, sand names, foot landing, gusts, the wind-line flight, and (v3) the light on a speck and the shapes of the textures made by code (Kayra's VFX task 1). Reviewed by: pending.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ashes.VFX
{
    /// <summary>Plain rules for the sand and dust. No scene state, Edit Mode testable.</summary>
    public static class SandDustRules
    {
        /// <summary>1 inside the zone, falling to 0 over Feather metres outside it; 0 for a switched-off zone.</summary>
        public static float ZoneWeight(DustZone zone, Vector3 point)
        {
            if (zone == null || !zone.Enabled) return 0f;
            Vector3 local = Quaternion.Euler(0f, -zone.Yaw, 0f) * (point - zone.Center);
            Vector3 half = new Vector3(Mathf.Abs(zone.Size.x), Mathf.Abs(zone.Size.y), Mathf.Abs(zone.Size.z)) * 0.5f;
            float dx = Mathf.Max(0f, Mathf.Abs(local.x) - half.x);
            float dy = Mathf.Max(0f, Mathf.Abs(local.y) - half.y);
            float dz = Mathf.Max(0f, Mathf.Abs(local.z) - half.z);
            float outside = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
            if (outside <= 0f) return 1f;
            return zone.Feather <= 0f ? 0f : Mathf.Clamp01(1f - outside / zone.Feather);
        }

        /// <summary>How much a NoDesert box covers the point (0 = open desert, 1 = inside the palace).</summary>
        public static float BlockWeight(IList<DustZone> zones, Vector3 point)
        {
            float block = 0f;
            if (zones == null) return block;
            for (int i = 0; i < zones.Count; i++)
            {
                DustZone zone = zones[i];
                if (zone == null || zone.Kind != DustKind.NoDesert) continue;
                block = Mathf.Max(block, ZoneWeight(zone, point));
                if (block >= 1f) break;
            }
            return block;
        }

        /// <summary>How much desert the point has: the strongest OutdoorSand zone, less any NoDesert box over it.</summary>
        public static float DesertWeight(IList<DustZone> zones, Vector3 point)
        {
            float desert = 0f;
            if (zones == null) return desert;
            for (int i = 0; i < zones.Count; i++)
            {
                DustZone zone = zones[i];
                if (zone != null && zone.Kind == DustKind.OutdoorSand) desert = Mathf.Max(desert, ZoneWeight(zone, point));
            }
            return desert <= 0f ? 0f : desert * (1f - BlockWeight(zones, point));
        }

        /// <summary>
        /// The dust zone that counts most at a point (-1 = none) and its weight. NoDesert boxes are not dust zones;
        /// they only take the desert (OutdoorSand) away, so a garden zone inside the palace still counts.
        /// </summary>
        public static int BestZone(IList<DustZone> zones, Vector3 point, out float weight)
        {
            weight = 0f;
            int best = -1;
            if (zones == null) return best;
            float block = -1f;
            for (int i = 0; i < zones.Count; i++)
            {
                DustZone zone = zones[i];
                if (zone == null || zone.Kind == DustKind.NoDesert) continue;
                float w = ZoneWeight(zone, point);
                if (w <= 0f) continue;
                if (zone.Kind == DustKind.OutdoorSand)
                {
                    if (block < 0f) block = BlockWeight(zones, point);
                    w *= 1f - block;
                }
                if (w > weight)
                {
                    weight = w;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>True when the point is inside a switched-on zone marked as sandy ground.</summary>
        public static bool InSandyZone(IList<DustZone> zones, Vector3 point)
        {
            if (zones == null) return false;
            foreach (DustZone zone in zones)
            {
                if (zone != null && zone.SandyGround && ZoneWeight(zone, point) >= 1f) return true;
            }
            return false;
        }

        /// <summary>Footstep dust may rise here: outside the NoDesert boxes, or on a sandy zone.</summary>
        public static bool PuffAllowedAt(IList<DustZone> zones, Vector3 point)
        {
            return BlockWeight(zones, point) < 0.5f || InSandyZone(zones, point);
        }

        /// <summary>The zone's dust amount now: its day density blended to its night density (night 0..1).</summary>
        public static float Density(DustZone zone, float night)
        {
            return zone == null ? 0f : Mathf.Lerp(zone.Density, zone.NightDensity, Mathf.Clamp01(night));
        }

        /// <summary>The most specks per second any switched-on zone can ask for; a sample is kept with rate / MaxRate (never above 1).</summary>
        public static float MaxRate(SandDustSettings settings)
        {
            float max = 0f;
            if (settings == null || settings.Zones == null) return max;
            foreach (DustZone zone in settings.Zones)
            {
                if (zone == null || !zone.Enabled) continue;
                MoteLook look = settings.LookFor(zone.Kind);
                if (look == null) continue;
                max = Mathf.Max(max, look.Rate * Mathf.Max(zone.Density, zone.NightDensity));
            }
            return max;
        }

        /// <summary>True when the name holds one of the words (any case).</summary>
        public static bool HasWord(string name, string[] words)
        {
            if (string.IsNullOrEmpty(name) || words == null) return false;
            foreach (string word in words)
            {
                if (!string.IsNullOrEmpty(word) && name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        /// <summary>A gust's strength (0..1) this many seconds after it began: smooth rise, hold, smooth fall, then 0.</summary>
        public static float GustShape(float t, float rise, float hold, float fall)
        {
            if (t <= 0f) return 0f;
            float g;
            if (t < rise) g = t / rise;
            else if (t < rise + hold) g = 1f;
            else if (t < rise + hold + fall) g = 1f - (t - rise - hold) / fall;
            else return 0f;
            return g * g * (3f - 2f * g);
        }

        /// <summary>A steady random number in [0, 1) from a particle's seed (salt picks which number).</summary>
        public static float Hash01(uint seed, uint salt)
        {
            unchecked
            {
                uint h = seed * 0x9E3779B1u ^ (salt + 0x7F4A7C15u) * 0x85EBCA77u;
                h ^= h >> 15;
                h *= 0x2C1B3C6Du;
                h ^= h >> 12;
                h *= 0x297A2D39u;
                h ^= h >> 15;
                return (h & 0xFFFFFFu) / 16777216f;
            }
        }

        /// <summary>How one wind line flies; the same seed always gives the same line.</summary>
        public struct LineShape
        {
            public float Speed;
            public float Freq;
            public float Phase;
            public float Wiggle;
            public float Alpha;
            public bool Loop;
            public float LoopStart;
            public float LoopSeconds;
            public float LoopRadius;
        }

        /// <summary>The flight of the wind line with this seed and life (the preview's numbers).</summary>
        public static LineShape ShapeFor(uint seed, float life, SandDustSettings s)
        {
            var shape = new LineShape
            {
                Speed = Mathf.Lerp(s.LineSpeed.x, s.LineSpeed.y, Hash01(seed, 0)),
                Freq = Mathf.Lerp(0.6f, 1.2f, Hash01(seed, 1)),
                Phase = Hash01(seed, 2) * 2f * Mathf.PI,
                Wiggle = Mathf.Lerp(s.LineWiggle.x, s.LineWiggle.y, Hash01(seed, 3)),
                Alpha = Mathf.Lerp(s.LineAlpha.x, s.LineAlpha.y, Hash01(seed, 4)),
                Loop = Hash01(seed, 5) < s.LoopChance,
            };
            shape.LoopStart = Mathf.Lerp(0.35f, Mathf.Max(0.4f, life - 0.9f), Hash01(seed, 6));
            shape.LoopSeconds = Mathf.Max(0.1f, s.LoopSeconds) * Mathf.Lerp(0.85f, 1.2f, Hash01(seed, 7));
            shape.LoopRadius = Mathf.Lerp(s.LoopRadius.x, s.LoopRadius.y, Hash01(seed, 8));
            return shape;
        }

        /// <summary>
        /// A wind line's velocity at an age: along the wind, snaking sideways and up and down; a curling line turns
        /// one vertical circle in the wind's plane. Gust 0..1 makes it up to 50% faster.
        /// </summary>
        public static Vector3 LineVelocity(LineShape shape, float age, Vector3 forward, Vector3 side, float gust)
        {
            float speed = shape.Speed * (1f + 0.5f * gust);
            float sideways = Mathf.Sin(age * shape.Freq * 2f * Mathf.PI + shape.Phase) * shape.Wiggle * 6f;
            float along = speed;
            float up = Mathf.Cos(age * shape.Freq * 4.4f + shape.Phase) * shape.Wiggle * 2.5f;
            if (shape.Loop && age >= shape.LoopStart && age < shape.LoopStart + shape.LoopSeconds)
            {
                float turn = (age - shape.LoopStart) / shape.LoopSeconds * 2f * Mathf.PI;
                float spin = 2f * Mathf.PI / shape.LoopSeconds;
                along = speed * 0.3f + shape.LoopRadius * spin * Mathf.Cos(turn);
                up = shape.LoopRadius * spin * Mathf.Sin(turn);
            }
            return forward * along + side * sideways + Vector3.up * up;
        }

        /// <summary>
        /// Finds the moment a foot lands, from its height above the soles, frame by frame. The lowest height seen creeps
        /// up slowly, so it fits any model and any walk; a foot must lift RearmAbove over it before it can land again.
        /// </summary>
        public struct FootPlant
        {
            /// <summary>A lifted foot that comes this close to its lowest height has landed (m).</summary>
            public const float PlantAbove = 0.035f;

            /// <summary>A foot this far over its lowest height is lifted (m).</summary>
            public const float RearmAbove = 0.07f;

            /// <summary>How fast the lowest height creeps up, so a new floor or a new pose is learned (m/s).</summary>
            public const float Drift = 0.03f;

            private float _lowest;
            private bool _armed;
            private bool _started;

            /// <summary>Feeds this frame's height; true on the frame the foot lands.</summary>
            public bool Step(float height, float deltaTime)
            {
                if (!_started)
                {
                    _started = true;
                    _lowest = height;
                    _armed = false;
                    return false;
                }
                _lowest = Mathf.Min(_lowest + Drift * Mathf.Max(0f, deltaTime), height);
                if (_armed && height <= _lowest + PlantAbove)
                {
                    _armed = false;
                    return true;
                }
                if (!_armed && height >= _lowest + RearmAbove) _armed = true;
                return false;
            }

            /// <summary>Forgets the foot (a new body or a teleport).</summary>
            public void Reset()
            {
                _started = false;
                _armed = false;
                _lowest = 0f;
            }
        }

        // ---------------------------------------------------------------- light (v3)

        /// <summary>Light on a speck: 1 in the sun, shadeLight in shade under the open sky, indoorLight under a roof.</summary>
        public static float LightLevel(bool sunBlocked, bool skyBlocked, float shadeLight, float indoorLight)
        {
            if (!sunBlocked) return 1f;
            return skyBlocked ? indoorLight : shadeLight;
        }

        /// <summary>
        /// Colour multiplier for a light level (the preview's lightMul): rgb = light x a cool tint that fades out
        /// towards full light; alpha = light^0.75, so a speck in shade turns dim and see-through, never a black dot.
        /// </summary>
        public static Color LightTint(float light, Color shadeTint)
        {
            float l = Mathf.Clamp01(light);
            return new Color(l * Mathf.Lerp(shadeTint.r, 1f, l), l * Mathf.Lerp(shadeTint.g, 1f, l), l * Mathf.Lerp(shadeTint.b, 1f, l), Mathf.Pow(l, 0.75f));
        }

        /// <summary>Footstep dust in shade only gets as dark as the shaded ground (55%), it keeps its opacity.</summary>
        public static Color PuffTint(float light, Color shadeTint)
        {
            float l = Mathf.Clamp01(light);
            return new Color(Mathf.Lerp(0.55f * shadeTint.r, 1f, l), Mathf.Lerp(0.55f * shadeTint.g, 1f, l), Mathf.Lerp(0.55f * shadeTint.b, 1f, l), 1f);
        }

        /// <summary>A speck's own brightness (0.82 .. 1.12), the same every time for the same seed.</summary>
        public static float SpeckBrightness(uint seed) => 0.82f + 0.30f * Hash01(seed, 11u);

        /// <summary>A speck's own opacity (0.7 .. 1), the same every time for the same seed.</summary>
        public static float SpeckOpacity(uint seed) => 0.7f + 0.3f * Hash01(seed, 12u);

        /// <summary>Glint opacity for a light level: only sunlit glints flash (light^3).</summary>
        public static float GlintOpacity(float light)
        {
            float l = Mathf.Clamp01(light);
            return l * l * l;
        }

        /// <summary>A wind line's twin flies this far beside it: across the wind, on the ground plane.</summary>
        public static Vector3 PairOffset(Vector3 windDirection, float offset)
        {
            return new Vector3(-windDirection.z, 0f, windDirection.x) * offset;
        }

        // ---------------------------------------------------------------- texture shapes (v3, made by code)

        /// <summary>Sand grain: a full disc with a thin soft edge, no glow (r = 0 centre .. 1 edge of the quad).</summary>
        public static float GrainAlpha(float r) => Mathf.Clamp01((0.78f - r) / 0.16f);

        /// <summary>Sun glint: a bright core, a faint glow and a thin cross of rays (x, y = -1 .. 1).</summary>
        public static float GlintAlpha(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float core = Mathf.Clamp01((0.24f - r) / 0.12f);
            float glow = 0.4f * Mathf.Exp(-r * r / 0.06f);
            float rayH = Mathf.Exp(-Mathf.Abs(y) * 26f) * Mathf.Clamp01(1f - Mathf.Abs(x));
            float rayV = Mathf.Exp(-Mathf.Abs(x) * 26f) * Mathf.Clamp01(1f - Mathf.Abs(y));
            return Mathf.Clamp01(Mathf.Max(core, Mathf.Max(glow, 0.65f * Mathf.Max(rayH, rayV))));
        }

        /// <summary>Wind line across its width (-1 .. 1): a bright opaque core and a faint glow around it.</summary>
        public static float LineCoreAlpha(float across)
        {
            float d = Mathf.Abs(across);
            float soft = 1f - d * d;
            float core = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.42f, d));
            return Mathf.Clamp01(Mathf.Max(core, 0.4f * soft * soft));
        }

        /// <summary>Wind line width along the trail (0 head .. 1 tail): 10% at both ends, sharp tips, full in the middle.</summary>
        public static float LineTaper(float t)
        {
            float s = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
            return 0.1f + 0.9f * Mathf.Pow(Mathf.Max(0f, s), 0.6f);
        }

        // Cartoon puff: round lumps (x, y, radius; y up), each one lit from the upper left front.
        private static readonly Vector3[] PuffLumps =
        {
            new Vector3(0f, -0.1f, 0.46f), new Vector3(-0.44f, -0.2f, 0.34f), new Vector3(0.45f, -0.18f, 0.36f),
            new Vector3(0.04f, 0.36f, 0.36f), new Vector3(-0.3f, 0.2f, 0.3f), new Vector3(0.32f, 0.22f, 0.3f),
        };

        /// <summary>
        /// One pixel of the cartoon puff (x, y = -1 .. 1, y up). shade = 1 on the lit side of the front lump, 0.7 on its
        /// shadow side; alpha = the lumps' outline, antialiased over 1.5 pixels.
        /// </summary>
        public static void ToonPuffPixel(float x, float y, float pixelsPerUnit, out float shade, out float alpha)
        {
            const float lightX = -0.5f, lightY = 0.7f, lightZ = 0.52f;
            float signedDistance = 9f, bestHeight = -1f;
            int best = -1;
            for (int i = 0; i < PuffLumps.Length; i++)
            {
                Vector3 lump = PuffLumps[i];
                float dx = x - lump.x, dy = y - lump.y, d = Mathf.Sqrt(dx * dx + dy * dy);
                signedDistance = Mathf.Min(signedDistance, d - lump.z);
                if (d < lump.z)
                {
                    float height = Mathf.Sqrt(lump.z * lump.z - d * d);
                    if (height > bestHeight) { bestHeight = height; best = i; }
                }
            }
            shade = 1f;
            if (best >= 0)
            {
                Vector3 lump = PuffLumps[best];
                float nx = (x - lump.x) / lump.z, ny = (y - lump.y) / lump.z, nz = bestHeight / lump.z;
                float lambert = nx * lightX + ny * lightY + nz * lightZ;
                shade = 0.7f + 0.3f * Mathf.Clamp01((lambert - 0.12f) / 0.1f);
            }
            alpha = Mathf.Clamp01(-signedDistance * pixelsPerUnit / 1.5f);
        }
    }
}
