// AI-assisted: Claude Code, 22.11.2026, day and night lighting values and their blend (Phase 8). Reviewed by: pending.
using System;
using UnityEngine;

namespace Ashes.Level
{
    /// <summary>
    /// One look of the palace sky (URP sun Directional Light, skybox, ambient colours, fog).
    /// DayNightManager blends the day preset into the night preset at nightfall.
    /// </summary>
    [Serializable]
    public struct LightingPreset
    {
        public Color SunColor;
        public float SunIntensity;

        [Tooltip("Sun rotation in degrees (x = height above the horizon).")]
        public Vector3 SunEuler;

        [Tooltip("Gradient ambient light: sky, horizon, ground.")]
        public Color AmbientSky;
        public Color AmbientEquator;
        public Color AmbientGround;

        [Tooltip("Ambient strength; used when the scene lights ambient from the skybox.")]
        public float AmbientIntensity;

        public Color FogColor;

        [Tooltip("Skybox material; empty keeps the current one.")]
        public Material Skybox;

        /// <summary>Weight of the night Volume profile (0 by day, 1 at night).</summary>
        [Range(0f, 1f)] public float NightVolumeWeight;

        /// <summary>Warm dusk-ish day, used when the scene has no values yet.</summary>
        public static LightingPreset DefaultDay => new LightingPreset
        {
            SunColor = new Color(1f, 0.93f, 0.82f),
            SunIntensity = 1.5f,
            SunEuler = new Vector3(45f, -30f, 0f),
            AmbientSky = new Color(0.62f, 0.58f, 0.55f),
            AmbientEquator = new Color(0.52f, 0.44f, 0.38f),
            AmbientGround = new Color(0.28f, 0.22f, 0.2f),
            AmbientIntensity = 1f,
            FogColor = new Color(0.78f, 0.66f, 0.55f),
            NightVolumeWeight = 0f,
        };

        /// <summary>Moonlit night in Night plum and cool blue (design.md 1.1), lanterns do the rest.</summary>
        public static LightingPreset DefaultNight => new LightingPreset
        {
            SunColor = new Color(0.55f, 0.62f, 0.9f),
            SunIntensity = 0.25f,
            SunEuler = new Vector3(35f, 150f, 0f),
            AmbientSky = new Color(0.12f, 0.1f, 0.22f),
            AmbientEquator = new Color(0.1f, 0.07f, 0.14f),
            AmbientGround = new Color(0.05f, 0.04f, 0.06f),
            AmbientIntensity = 0.35f,
            FogColor = new Color(0.1f, 0.07f, 0.14f),
            NightVolumeWeight = 1f,
        };

        /// <summary>The blend between two presets; the skybox switches at the half-way point.</summary>
        public static LightingPreset Lerp(LightingPreset from, LightingPreset to, float t)
        {
            t = Mathf.Clamp01(t);
            return new LightingPreset
            {
                SunColor = Color.Lerp(from.SunColor, to.SunColor, t),
                SunIntensity = Mathf.Lerp(from.SunIntensity, to.SunIntensity, t),
                SunEuler = Quaternion.Slerp(Quaternion.Euler(from.SunEuler), Quaternion.Euler(to.SunEuler), t).eulerAngles,
                AmbientSky = Color.Lerp(from.AmbientSky, to.AmbientSky, t),
                AmbientEquator = Color.Lerp(from.AmbientEquator, to.AmbientEquator, t),
                AmbientGround = Color.Lerp(from.AmbientGround, to.AmbientGround, t),
                AmbientIntensity = Mathf.Lerp(from.AmbientIntensity, to.AmbientIntensity, t),
                FogColor = Color.Lerp(from.FogColor, to.FogColor, t),
                Skybox = t < 0.5f ? from.Skybox : to.Skybox,
                NightVolumeWeight = Mathf.Lerp(from.NightVolumeWeight, to.NightVolumeWeight, t),
            };
        }

        /// <summary>Smooth start and end for the fade (0..1 → 0..1).</summary>
        public static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
