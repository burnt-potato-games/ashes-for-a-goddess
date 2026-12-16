// AI-assisted: Claude Code, 07.12.2026, makes the level cheaper when it loads (Merve 07.12: "optimization feels so bad"): props' empty Animators off, detail models swap a little earlier. The light and shadows are Merve's own (08.12). Nothing in the scene file changes. Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, distance fog so far things fade instead of popping in (polish list D3). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Level
{
    public static class SceneThrift
    {
        /// <summary>1 = Unity's own; lower = far things use their simple models earlier.</summary>
        public const float DetailBias = 0.7f;

        /// <summary>
        /// Merve 14.12 (polish D3): "fog for far things that pop in". Exponential squared fog in the day's or night's fog colour
        /// (DayNightManager sets the colour): clear up close, three quarters seen at 100 m, under a third at 200 m, nearly gone at 300 m,
        /// where the far models drop away. The sky is not fogged.
        /// </summary>
        public const float FogDensity = 0.0055f;

        /// <summary>How much of something this far away is still seen through the fog (0..1).</summary>
        public static float SeenThroughFog(float metres) => Mathf.Exp(-(FogDensity * metres) * (FogDensity * metres));

        public static void Apply()
        {
            QualitySettings.lodBias = DetailBias;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = FogDensity;
            foreach (Animator a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (a.runtimeAnimatorController == null && a.GetComponentInChildren<SkinnedMeshRenderer>(true) == null) a.enabled = false; // the asset pack puts one on every candle and ceiling tile
        }
    }
}
