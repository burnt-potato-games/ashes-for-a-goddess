// AI-assisted: Claude Code, 04.12.2026, the Celestial UI kit's cubic-bezier easing curves (00_Foundations/tokens) for UI motion. Reviewed by: pending.
using UnityEngine;

namespace Ashes.UI
{
    /// <summary>
    /// Cubic-bezier easing like CSS cubic-bezier(x1, y1, x2, y2), with the named curves from the Celestial kit
    /// (DT_CelestialEasing.csv): Celestial for panels and titles, Ember (overshoot) for gems and seals, Veil for wipes.
    /// </summary>
    public readonly struct CelestialEase
    {
        public static readonly CelestialEase Celestial = new CelestialEase(0.22f, 0.8f, 0.2f, 1f);
        public static readonly CelestialEase Ember = new CelestialEase(0.5f, 0f, 0.2f, 1.35f);
        public static readonly CelestialEase Veil = new CelestialEase(0.65f, 0f, 0.35f, 1f);

        private readonly float _x1, _y1, _x2, _y2;

        public CelestialEase(float x1, float y1, float x2, float y2)
        {
            _x1 = Mathf.Clamp01(x1);
            _y1 = y1;
            _x2 = Mathf.Clamp01(x2);
            _y2 = y2;
        }

        /// <summary>Eased progress for linear time t (0..1). Ember overshoots above 1 before it settles.</summary>
        public float Evaluate(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            float s = SolveX(t);
            return Bezier(s, _y1, _y2);
        }

        private float SolveX(float x)
        {
            // Newton steps, then bisection if the slope is too flat.
            float s = x;
            for (int i = 0; i < 8; i++)
            {
                float error = Bezier(s, _x1, _x2) - x;
                if (Mathf.Abs(error) < 1e-5f) return s;
                float slope = Slope(s, _x1, _x2);
                if (Mathf.Abs(slope) < 1e-6f) break;
                s -= error / slope;
            }
            float lo = 0f, hi = 1f;
            s = x;
            for (int i = 0; i < 30; i++)
            {
                float value = Bezier(s, _x1, _x2);
                if (Mathf.Abs(value - x) < 1e-5f) break;
                if (value < x) lo = s; else hi = s;
                s = (lo + hi) * 0.5f;
            }
            return s;
        }

        private static float Bezier(float s, float p1, float p2)
        {
            float u = 1f - s;
            return 3f * u * u * s * p1 + 3f * u * s * s * p2 + s * s * s;
        }

        private static float Slope(float s, float p1, float p2)
        {
            float u = 1f - s;
            return 3f * u * u * p1 + 6f * u * s * (p2 - p1) + 3f * s * s * (1f - p2);
        }
    }
}
