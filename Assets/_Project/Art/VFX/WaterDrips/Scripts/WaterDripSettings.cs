// AI-assisted: Claude, 17.12.2026 (v2 the same day), settings for the water that drips from Sahra after she leaves water (Genshin look, approved in the preview "Sudan çıkış damlaları önizlemesi"; v2: smaller and fewer drops, thinner paler rings, dim in shade and under roofs) (Kayra's VFX task). Reviewed by: pending.
using System;
using UnityEngine;

namespace Ashes.VFX
{
    /// <summary>One kind of drip point on Sahra: how much it drips right after the water and how long it takes to dry.</summary>
    [Serializable]
    public class DripGroup
    {
        [Tooltip("Drops per second from all points of this kind together, right after leaving the water.")]
        [Min(0f)] public float Rate = 10f;

        [Tooltip("Seconds until these points stop dripping.")]
        [Min(0.1f)] public float DrySeconds = 6f;

        public DripGroup() { }

        public DripGroup(float rate, float drySeconds)
        {
            Rate = rate;
            DrySeconds = drySeconds;
        }
    }

    /// <summary>
    /// Resources/SO_WaterDrips (made by Ashes > VFX > Water Drips > Settings). Every value is read again while playing,
    /// so changes in Play mode show at once and stay after Play (it is an asset). The defaults are the approved preview.
    /// </summary>
    [CreateAssetMenu(menuName = "Ashes/VFX/Water Drip Settings", fileName = "SO_WaterDrips")]
    public class WaterDripSettings : ScriptableObject
    {
        public const string ResourceName = "SO_WaterDrips";

        [Header("Where")]
        [Tooltip("Scenes that get the water drips, by name.")]
        public string[] Scenes = { "Palace" };

        [Header("Pack material (Toon Deserted Temples)")]
        [Tooltip("TFD_Dust_01A: only its shader is used; the drop and ring pictures are made by code.")]
        public Material ShaderMaterial;

        [Header("Water")]
        [Tooltip("Flat objects with one of these names (or 'name (n)') are water surfaces.")]
        public string[] WaterNames = { "Water" };

        [Tooltip("Deeper than this under a water surface does not count (pools on upper floors), in metres.")]
        [Min(0.1f)] public float MaxDepth = 3f;

        [Header("Where Sahra drips from (only what was under the water)")]
        [Tooltip("The ends of the skirt bones (the hem).")]
        public DripGroup Hem = new DripGroup(18f, 8f);

        [Tooltip("The ends of the hair strands.")]
        public DripGroup Hair = new DripGroup(7f, 10f);

        [Tooltip("The ends of the sleeves.")]
        public DripGroup Sleeves = new DripGroup(2f, 6f);

        [Tooltip("Both hands.")]
        public DripGroup Hands = new DripGroup(3f, 4f);

        [Tooltip("How fast the dripping slows while drying (1 = evenly, higher = it slows sooner).")]
        [Range(0.5f, 3f)] public float DryCurve = 1.2f;

        [Tooltip("End bones (VRoid J_Sec_..._end) whose names hold one of these words are the hem.")]
        public string[] HemWords = { "Skirt", "Coat" };

        [Tooltip("End bones whose names hold one of these words are hair tips.")]
        public string[] HairWords = { "Hair" };

        [Tooltip("End bones whose names hold one of these words are sleeve ends.")]
        public string[] SleeveWords = { "Sleeve" };

        [Header("Drops")]
        [Tooltip("Colour the drop picture is multiplied with; alpha = how opaque.")]
        public Color DropColor = new Color(0.74f, 0.9f, 1f, 0.9f);

        [Tooltip("Drop width in centimetres (min, max). The round end is about 70% of it; a falling drop is twice as tall.")]
        public Vector2 DropWidthCm = new Vector2(2.8f, 4.2f);

        [Tooltip("Smallest drop on screen, as a part of the screen height (keeps them visible from the game camera).")]
        [Range(0f, 0.03f)] public float MinScreenSize = 0.004f;

        [Tooltip("How long a drop hangs at the hem or a hair tip before it falls, in seconds (min, max).")]
        public Vector2 HangSeconds = new Vector2(0.06f, 0.24f);

        [Header("Splashes")]
        public Color RingColor = new Color(0.86f, 0.95f, 1f, 0.6f);

        [Tooltip("Ring size on the ground in metres (min, max).")]
        public Vector2 RingSize = new Vector2(0.14f, 0.22f);

        [Tooltip("Rings on water are this much bigger and last 50% longer.")]
        [Min(1f)] public float WaterRingScale = 1.6f;

        [Min(0.05f)] public float RingSeconds = 0.45f;

        [Tooltip("A second, smaller ring inside the first (the Genshin look).")]
        public bool DoubleRing = true;

        [Tooltip("Tiny drops that bounce up from a splash on the ground (min, max).")]
        public Vector2Int Bounce = new Vector2Int(2, 3);

        [Header("Ripples while wading")]
        public bool WadeRipples = true;

        [Min(0.05f)] public float RippleEvery = 0.24f;

        [Tooltip("Ripple size in metres (min, max).")]
        public Vector2 RippleSize = new Vector2(0.7f, 1.2f);

        [Min(0.05f)] public float RippleSeconds = 0.9f;

        public Color RippleColor = new Color(0.92f, 0.98f, 1f, 0.4f);

        [Header("Light (drops and rings are dimmer in shade and under a roof)")]
        [Tooltip("Tests the light at Sahra 5 times a second: a ray to the sun, and to the sky when the sun is blocked. Off = always as in the sun.")]
        public bool LightTest = true;

        [Tooltip("Brightness in shade under the open sky (1 = in the sun). Water keeps some light from the sky.")]
        [Range(0f, 1f)] public float ShadeLight = 0.55f;

        [Tooltip("Brightness under a roof.")]
        [Range(0f, 1f)] public float IndoorLight = 0.3f;

        [Tooltip("Colour in shade (a little cool).")]
        public Color ShadeTint = new Color(0.82f, 0.88f, 1f, 1f);

        [Tooltip("What blocks the sun and the sky. Default = the real level geometry.")]
        public LayerMask LightBlockers = 1;

        [Header("Night")]
        [Tooltip("Colour the drops and rings take at night (moonlight).")]
        public Color NightTint = new Color(0.62f, 0.72f, 0.95f, 1f);

        [Range(0f, 1f)] public float NightBrightness = 0.62f;

        [Header("Ground")]
        [Tooltip("What drops land on. Default = the real level geometry.")]
        public LayerMask GroundLayers = 1;

        [Header("Debug")]
        [Tooltip("Shows the water found, whether Sahra is in water, her drip points and the drops on screen while playing.")]
        public bool ShowDebug;

        /// <summary>The look the values above were made for. Assets from before v2 get the v2 values once.</summary>
        public const int CurrentLookVersion = 2;

        [HideInInspector] public int LookVersion;

        /// <summary>
        /// Puts this file's default look on the asset: drip amounts, drops, splashes, ripples, light and night.
        /// Scenes, the material, the water names, the bone words and the ground layers stay.
        /// </summary>
        public void ApplyNewLook()
        {
            WaterDripSettings d = CreateInstance<WaterDripSettings>();
            Hem = d.Hem; Hair = d.Hair; Sleeves = d.Sleeves; Hands = d.Hands; DryCurve = d.DryCurve;
            DropColor = d.DropColor; DropWidthCm = d.DropWidthCm; MinScreenSize = d.MinScreenSize; HangSeconds = d.HangSeconds;
            RingColor = d.RingColor; RingSize = d.RingSize; WaterRingScale = d.WaterRingScale; RingSeconds = d.RingSeconds; DoubleRing = d.DoubleRing; Bounce = d.Bounce;
            RippleEvery = d.RippleEvery; RippleSize = d.RippleSize; RippleSeconds = d.RippleSeconds; RippleColor = d.RippleColor;
            LightTest = d.LightTest; ShadeLight = d.ShadeLight; IndoorLight = d.IndoorLight; ShadeTint = d.ShadeTint; LightBlockers = d.LightBlockers;
            NightTint = d.NightTint; NightBrightness = d.NightBrightness;
            LookVersion = CurrentLookVersion;
            if (Application.isPlaying) Destroy(d); else DestroyImmediate(d);
        }

        /// <summary>True when the scene with this name gets the water drips.</summary>
        public bool ForScene(string sceneName)
        {
            if (Scenes == null || string.IsNullOrEmpty(sceneName)) return false;
            foreach (string scene in Scenes)
            {
                if (string.Equals(scene, sceneName, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        /// <summary>The settings of a drip kind (None: null).</summary>
        public DripGroup GroupFor(DripKind kind)
        {
            switch (kind)
            {
                case DripKind.Hem: return Hem;
                case DripKind.Hair: return Hair;
                case DripKind.Sleeve: return Sleeves;
                case DripKind.Hand: return Hands;
                default: return null;
            }
        }
    }
}
