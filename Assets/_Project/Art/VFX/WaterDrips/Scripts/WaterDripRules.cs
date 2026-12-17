// AI-assisted: Claude, 17.12.2026 (v2 the same day: light rule), plain rules for the water drips: which bones drip, whether a point is over a water surface, how the dripping slows while drying, ring growth and drop shape (Kayra's VFX task). Reviewed by: pending.
using System;
using UnityEngine;

namespace Ashes.VFX
{
    /// <summary>Where on Sahra a drop comes from.</summary>
    public enum DripKind
    {
        None,
        Hem,
        Hair,
        Sleeve,
        Hand,
    }

    /// <summary>Plain rules for the water drips. No scene state, Edit Mode testable.</summary>
    public static class WaterDripRules
    {
        /// <summary>
        /// The drip kind of a bone by its name: the VRoid end bones "J_Sec_..._end" of the skirt, the hair and the sleeves
        /// (sleeve words first: "LowerSleeve" ends are sleeves). Other bones (the bust, the body) do not drip.
        /// </summary>
        public static DripKind KindOf(string boneName, string[] hemWords, string[] hairWords, string[] sleeveWords)
        {
            if (string.IsNullOrEmpty(boneName)) return DripKind.None;
            if (!boneName.StartsWith("J_Sec", StringComparison.Ordinal) || !boneName.EndsWith("_end", StringComparison.Ordinal)) return DripKind.None;
            if (HasWord(boneName, sleeveWords)) return DripKind.Sleeve;
            if (HasWord(boneName, hemWords)) return DripKind.Hem;
            if (HasWord(boneName, hairWords)) return DripKind.Hair;
            return DripKind.None;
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

        /// <summary>True for "Water" and "Water (3)" when the word is "Water".</summary>
        public static bool IsWaterName(string objectName, string[] words)
        {
            if (string.IsNullOrEmpty(objectName) || words == null) return false;
            foreach (string word in words)
            {
                if (string.IsNullOrEmpty(word)) continue;
                if (objectName == word || objectName.StartsWith(word + " (", StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// <summary>
        /// Is a point (in a flat water object's local space) over the water? The thinnest axis of the mesh bounds is the
        /// surface's normal, the other two span the surface (works for Unity planes and for quads turned to lie flat).
        /// </summary>
        public static bool InsideFlat(Vector3 local, Vector3 meshCenter, Vector3 meshSize)
        {
            int thin = meshSize.x <= meshSize.y && meshSize.x <= meshSize.z ? 0 : (meshSize.y <= meshSize.z ? 1 : 2);
            for (int axis = 0; axis < 3; axis++)
            {
                if (axis == thin) continue;
                if (Mathf.Abs(local[axis] - meshCenter[axis]) > Mathf.Abs(meshSize[axis]) * 0.5f) return false;
            }
            return true;
        }

        /// <summary>Drops per second from one point: its kind's rate shared by all points of the kind, slowing as it dries.</summary>
        public static float DripRate(float kindRate, int points, float sinceOut, float drySeconds, float dryCurve)
        {
            if (points <= 0 || drySeconds <= 0f || kindRate <= 0f) return 0f;
            float wet = 1f - sinceOut / drySeconds;
            return wet <= 0f ? 0f : kindRate / points * Mathf.Pow(wet, dryCurve);
        }

        /// <summary>A splash ring's size over its life (0..1): from 7% it grows fast, then slows (the preview's 1 - (1 - k)^2.2).</summary>
        public static float RingGrowth(float life01)
        {
            float k = Mathf.Clamp01(life01);
            return Mathf.Lerp(0.07f, 1f, 1f - Mathf.Pow(1f - k, 2.2f));
        }

        /// <summary>A splash ring's opacity over its life (0..1).</summary>
        public static float RingFade(float life01)
        {
            float k = 1f - Mathf.Clamp01(life01);
            return k * k;
        }

        /// <summary>
        /// A drop's height as a multiple of its width, from its speed as the camera sees it (m/s): the picture's own
        /// teardrop (twice as tall as wide) while it hangs, longer as it falls faster, at most 3.2.
        /// </summary>
        public static float DropStretch(float speed)
        {
            return Mathf.Min(3.2f, 2f + 0.2f * Mathf.Max(0f, speed));
        }

        /// <summary>Seconds a drop thrown straight up at this speed takes to come back to where it started.</summary>
        public static float FlightTime(float upSpeed, float gravity = 9.81f)
        {
            return gravity <= 0f ? 0f : 2f * Mathf.Max(0f, upSpeed) / gravity;
        }

        /// <summary>Light at Sahra: 1 in the sun, shadeLight in shade under the open sky, indoorLight under a roof.</summary>
        public static float LightLevel(bool sunBlocked, bool skyBlocked, float shadeLight, float indoorLight)
        {
            if (!sunBlocked) return 1f;
            return skyBlocked ? indoorLight : shadeLight;
        }

        /// <summary>Colour multiplier for the drops and rings at a light level: darker and a little cool in shade (alpha 1).</summary>
        public static Color LightTint(float light, Color shadeTint)
        {
            float l = Mathf.Clamp01(light);
            return new Color(l * Mathf.Lerp(shadeTint.r, 1f, l), l * Mathf.Lerp(shadeTint.g, 1f, l), l * Mathf.Lerp(shadeTint.b, 1f, l), 1f);
        }

        /// <summary>The splash ring picture across its radius (0 centre .. 1 edge), v2: a thinner band near the edge.</summary>
        public static float RingAlpha(float r)
        {
            return Smooth01(0.70f, 0.86f, r) * (1f - Smooth01(0.88f, 0.98f, r));
        }

        private static float Smooth01(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }
    }
}
