// AI-assisted: Claude Code, 01.12.2026, VRoid characters react to the level's light (Merve 01.12: "they look too bright all the time"): MToon keeps the sun's full strength even in shadow (it only swaps to the shade colour), so the shade colour is darkened, the flat ambient is reduced, and authored glow (emission) and matcap shine are turned down. Reviewed by: pending.
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashes.Characters
{
    /// <summary>
    /// On each VRoid model. At start it makes this character's own copies of its MToon materials and tunes them so
    /// shadowed halls read dark and sunlit places stay bright. Numbers live here so they can be tuned in the Inspector.
    /// </summary>
    public class VRoidLighting : MonoBehaviour
    {
        [Tooltip("Shade colour = authored shade × this. Lower = darker in shadow and indoors.")]
        [Range(0f, 1f)] public float ShadeDarkness = 0.2f;
        [Tooltip("Warmth added to the shade colour so faces in deep shade don't turn blue from the sky light.")]
        public Color ShadeWarmth = new Color(1.3f, 1.05f, 0.75f, 1f);
        [Tooltip("0 = ambient light follows the surface direction like the level, 1 = flat (VRoid default 0.9).")]
        [Range(0f, 1f)] public float GiEqualization = 0.3f;
        [Tooltip("Shading toony factor (VRoid ~0.9 = hard cel edge, most of the body fully lit). Lower = light falls off like the level's.")]
        [Range(0f, 1f)] public float Toony = 0.5f;
        [Tooltip("Shading shift (VRoid ~0.7 = almost everything lit). Lower = more of the body in shade when the light is from the side or behind.")]
        [Range(-1f, 1f)] public float ShadingShift = -0.2f;
        [Tooltip("Authored glow (hair emission) × this. 0 = no glow.")]
        [Range(0f, 1f)] public float EmissionScale = 0f;
        [Tooltip("Matcap shine (not affected by light) × this.")]
        [Range(0f, 1f)] public float MatcapScale = 0.25f;

        private static readonly int ShadeColor = Shader.PropertyToID("_ShadeColor");
        private static readonly int GiEq = Shader.PropertyToID("_GiEqualization");
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly int Matcap = Shader.PropertyToID("_MatcapColor");
        private static readonly int ToonyId = Shader.PropertyToID("_ShadingToonyFactor");
        private static readonly int ShiftId = Shader.PropertyToID("_ShadingShiftFactor");

        private void Awake() => Apply();

        public void Apply()
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                r.receiveShadows = true;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.lightProbeUsage = LightProbeUsage.BlendProbes;
                foreach (Material m in r.materials) // this character's own copies
                {
                    if (m == null || m.shader == null || !m.shader.name.Contains("MToon")) continue;
                    if (m.HasProperty(ShadeColor)) m.SetColor(ShadeColor, MToonRules.Tint(MToonRules.Shade(m.GetColor(ShadeColor), ShadeDarkness), ShadeWarmth));
                    if (m.HasProperty(GiEq)) m.SetFloat(GiEq, Mathf.Min(m.GetFloat(GiEq), GiEqualization));
                    if (m.HasProperty(Emission)) m.SetColor(Emission, MToonRules.Scale(m.GetColor(Emission), EmissionScale));
                    if (m.HasProperty(ToonyId)) m.SetFloat(ToonyId, Mathf.Min(m.GetFloat(ToonyId), Toony));
                    if (m.HasProperty(ShiftId)) m.SetFloat(ShiftId, Mathf.Min(m.GetFloat(ShiftId), ShadingShift));
                    if (m.HasProperty(Matcap)) m.SetColor(Matcap, MToonRules.Scale(m.GetColor(Matcap), MatcapScale));
                }
            }
        }
    }

    public static class MToonRules
    {
        /// <summary>The shade colour darkened toward black (alpha kept).</summary>
        public static Color Shade(Color authored, float darkness) => new Color(authored.r * darkness, authored.g * darkness, authored.b * darkness, authored.a);

        /// <summary>A colour multiplied channel by channel (alpha kept).</summary>
        public static Color Tint(Color c, Color by) => new Color(c.r * by.r, c.g * by.g, c.b * by.b, c.a);

        /// <summary>A colour scaled (alpha kept).</summary>
        public static Color Scale(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
    }
}
