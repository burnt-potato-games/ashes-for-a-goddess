// AI-assisted: Claude Code, 07.12.2026, makes the level cheaper when it loads (Merve 07.12: "optimization feels so bad"): props' empty Animators off, small things cast no shadow, detail models swap a little earlier. Nothing in the scene file changes. Reviewed by: pending.
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashes.Level
{
    public static class SceneThrift
    {
        /// <summary>Things smaller than this (metres, corner to corner) cast no shadow.</summary>
        public const float SmallShadow = 1.5f;
        /// <summary>1 = Unity's own; lower = far things use their simple models earlier.</summary>
        public const float DetailBias = 0.7f;

        public static void Apply()
        {
            QualitySettings.lodBias = DetailBias;
            foreach (Animator a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (a.runtimeAnimatorController == null && a.GetComponentInChildren<SkinnedMeshRenderer>(true) == null) a.enabled = false; // the asset pack puts one on every candle and ceiling tile
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (r.shadowCastingMode == ShadowCastingMode.On && r.bounds.size.sqrMagnitude < SmallShadow * SmallShadow) r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
