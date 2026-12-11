// AI-assisted: Claude Code, 07.12.2026, makes the level cheaper when it loads (Merve 07.12: "optimization feels so bad"): props' empty Animators off, detail models swap a little earlier. The light and shadows are Merve's own (08.12). Nothing in the scene file changes. Reviewed by: pending.
using UnityEngine;

namespace Ashes.Level
{
    public static class SceneThrift
    {
        /// <summary>1 = Unity's own; lower = far things use their simple models earlier.</summary>
        public const float DetailBias = 0.7f;

        public static void Apply()
        {
            QualitySettings.lodBias = DetailBias;
            foreach (Animator a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (a.runtimeAnimatorController == null && a.GetComponentInChildren<SkinnedMeshRenderer>(true) == null) a.enabled = false; // the asset pack puts one on every candle and ceiling tile
        }
    }
}
