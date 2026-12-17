// AI-assisted: Claude, 16.12.2026 (v3: 17.12.2026), sand and dust settings for Kayra's VFX task 1 (v3: small sparse sand grains lit by the sun and dark in shade, sun glints, crisp streaks, wind lines with a bright core that sometimes come in pairs, toon footstep puffs; all of it stops inside the palace walls and the Crimson Zenith). Reviewed by: pending.
// AI-assisted: Codex, 17.12.2026, update dust style tooltip. Review pending.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ashes.VFX
{
    /// <summary>What a zone does. The three dust kinds have their own look below; NoDesert switches the desert off.</summary>
    public enum DustKind
    {
        OutdoorSand,
        Garden,
        SunlitHall,

        /// <summary>Inside this box there is no desert: no drifting sand, streaks, wind lines or footstep dust (the palace, the Crimson Zenith).</summary>
        NoDesert,
    }

    /// <summary>A box in the scene. Select SO_SandDust to see and move the boxes in the Scene view.</summary>
    [Serializable]
    public class DustZone
    {
        public string Name = "Zone";

        [Tooltip("Off = the box does nothing (kept for later).")]
        public bool Enabled = true;

        public DustKind Kind = DustKind.Garden;
        public Vector3 Center;
        public Vector3 Size = new Vector3(20f, 10f, 20f);

        [Tooltip("Turn of the box around the vertical axis, in degrees.")]
        [Range(-180f, 180f)] public float Yaw;

        [Tooltip("How much dust by day (1 = the kind's normal amount). Not used by NoDesert boxes.")]
        [Range(0f, 2f)] public float Density = 1f;

        [Tooltip("How much dust at night (1 = the kind's normal amount). Not used by NoDesert boxes.")]
        [Range(0f, 2f)] public float NightDensity = 0.6f;

        [Tooltip("Footsteps in this box always raise dust, even on stone and even inside a NoDesert box.")]
        public bool SandyGround;

        [Tooltip("The box fades out over this many metres outside it.")]
        [Min(0f)] public float Feather = 4f;

        public DustZone() { }

        public DustZone(string name, DustKind kind, Vector3 center, Vector3 size, float nightDensity)
        {
            Name = name;
            Kind = kind;
            Center = center;
            Size = size;
            NightDensity = nightDensity;
        }
    }

    /// <summary>The look of one dust kind. The specks are drawn half-transparent (normal blend) with the pack's TFD_Dust_01A shader and texture.</summary>
    [Serializable]
    public class MoteLook
    {
        [Tooltip("Colour of the specks; alpha = how opaque they are.")]
        public Color Color = new Color(0.70f, 0.52f, 0.32f, 0.95f);

        [Tooltip("Speck size in centimetres (min, max).")]
        public Vector2 SizeCm = new Vector2(3f, 6f);

        [Tooltip("How long one speck lives, in seconds (min, max).")]
        public Vector2 Life = new Vector2(3f, 6f);

        [Tooltip("New specks per second in the box in front of the camera, at density 1.")]
        [Min(0f)] public float Rate = 55f;

        [Tooltip("Wind in metres per second (world axes). The desert's wind also steers the streaks and the wind lines.")]
        public Vector3 Wind = new Vector3(1.2f, 0f, 0.5f);

        [Tooltip("Upward drift in metres per second.")]
        public float Rise;

        [Tooltip("0 = specks spread evenly in height, 1 = most of them close to the ground.")]
        [Range(0f, 1f)] public float Low;

        [Tooltip("How much the specks wander (metres per second).")]
        [Min(0f)] public float Turbulence = 0.2f;

        public MoteLook() { }

        public MoteLook(Color color, Vector2 sizeCm, Vector2 life, float rate, Vector3 wind, float rise, float low, float turbulence)
        {
            Color = color;
            SizeCm = sizeCm;
            Life = life;
            Rate = rate;
            Wind = wind;
            Rise = rise;
            Low = low;
            Turbulence = turbulence;
        }
    }

    /// <summary>
    /// Resources/SO_SandDust (made by Ashes > VFX > Sand Dust > Settings). Every value is read again while playing,
    /// so changes in Play mode show at once and stay after Play (it is an asset). The defaults are the "Yeni" look of
    /// the preview ("Kum ve toz önizlemesi", 17.12.2026) at density 1.
    /// </summary>
    [CreateAssetMenu(menuName = "Ashes/VFX/Sand Dust Settings", fileName = "SO_SandDust")]
    public class SandDustSettings : ScriptableObject
    {
        public const string ResourceName = "SO_SandDust";

        [Header("Where")]
        [Tooltip("Scenes that get the dust, by name.")]
        public string[] Scenes = { "Palace" };

        [Header("Pack materials (Toon Deserted Temples)")]
        [Tooltip("TFD_Dust_01A: its shader draws everything (specks, glints, streaks, wind lines, footstep dust); the textures are made by code.")]
        public Material MoteMaterial;

        [Tooltip("TFD_Sand_Storm_01B: only its cloud texture is used, for the footstep dust when Toon Puffs is off.")]
        public Material PuffMaterial;

        [Header("Zones (select this asset to see and move them in the Scene view)")]
        public List<DustZone> Zones = DefaultZones();

        [Header("Drifting sand")]
        public bool MotesOn = true;
        public MoteLook OutdoorSand = new MoteLook(new Color(0.70f, 0.52f, 0.32f, 0.95f), new Vector2(3f, 6f), new Vector2(3f, 6f), 55f, new Vector3(1.2f, 0f, 0.5f), 0.02f, 0.45f, 0.25f);
        public MoteLook Garden = new MoteLook(new Color(0.74f, 0.56f, 0.34f, 0.9f), new Vector2(1.8f, 3.4f), new Vector2(6f, 10f), 18f, new Vector3(0.2f, 0f, 0.1f), 0.03f, 0.2f, 0.15f);
        public MoteLook SunlitHall = new MoteLook(new Color(1f, 0.9f, 0.66f, 0.9f), new Vector2(2f, 3.6f), new Vector2(8f, 14f), 22f, new Vector3(0.03f, 0f, 0.02f), 0.01f, 0f, 0.12f);

        [Tooltip("Box in front of the camera where new specks appear, in metres (width, height, depth).")]
        public Vector3 EmitterBox = new Vector3(10f, 5f, 8f);

        [Tooltip("How far in front of the camera the middle of the box is, in metres.")]
        public float EmitterAhead = 3.5f;

        [Tooltip("How far below the camera the middle of the box is, in metres (specks never start under the ground).")]
        public float EmitterDrop = 0.5f;

        [Min(10)] public int MaxMotes = 800;

        [Tooltip("Brightness of the specks at night (1 = as by day).")]
        [Range(0f, 1f)] public float NightBrightness = 0.5f;

        [Tooltip("Colour the specks take at night (moonlight).")]
        public Color NightTint = new Color(0.72f, 0.8f, 1f, 1f);

        [Tooltip("Largest speck on screen, as a part of the screen height (keeps specks right next to the camera small).")]
        [Range(0.001f, 0.1f)] public float MaxScreenSize = 0.016f;

        [Tooltip("Smallest speck on screen, as a part of the screen height (keeps far specks visible).")]
        [Range(0f, 0.01f)] public float MinScreenSize = 0.003f;

        [Header("Sand streaks (thin lines racing low over the sand, desert only)")]
        public bool StreaksOn = true;

        [Tooltip("Colour; alpha is not used (see Streak Alpha).")]
        public Color StreakColor = new Color(0.78f, 0.56f, 0.32f, 1f);

        [Tooltip("How opaque a streak is (min, max).")]
        public Vector2 StreakAlpha = new Vector2(0.5f, 0.75f);

        [Tooltip("Streak width in centimetres (min, max). The crisp grain texture shows about 70% of it.")]
        public Vector2 StreakWidthCm = new Vector2(2f, 3f);

        [Tooltip("Streak length as a multiple of its width.")]
        [Min(1f)] public float StreakStretch = 30f;

        [Tooltip("Streak life in seconds (min, max).")]
        public Vector2 StreakLife = new Vector2(0.5f, 1f);

        [Tooltip("New streaks per second around the camera.")]
        [Min(0f)] public float StreakRate = 28f;

        [Tooltip("Height above the ground in metres (min, max).")]
        public Vector2 StreakHeight = new Vector2(0.03f, 0.2f);

        [Tooltip("Streak speed as a multiple of the desert wind speed.")]
        [Min(0f)] public float StreakSpeed = 3.2f;

        [Tooltip("Streak strength at night (1 = as by day).")]
        [Range(0f, 1f)] public float StreakNight = 0.5f;

        [Header("Wind lines (desert only)")]
        public bool LinesOn = true;

        [Tooltip("New wind lines per second (more during gusts).")]
        [Min(0f)] public float LineRate = 2f;

        [Range(1, 64)] public int MaxLines = 24;

        [Tooltip("Life of a line's head in seconds (min, max).")]
        public Vector2 LineLife = new Vector2(1.8f, 3f);

        [Tooltip("Speed in metres per second (min, max).")]
        public Vector2 LineSpeed = new Vector2(5f, 8f);

        [Tooltip("Width in centimetres (min, max).")]
        public Vector2 LineWidthCm = new Vector2(4f, 6f);

        [Tooltip("Height above the ground in metres (min, max).")]
        public Vector2 LineHeight = new Vector2(0.5f, 3.5f);

        [Tooltip("How much a line snakes sideways and up and down (min, max).")]
        public Vector2 LineWiggle = new Vector2(0.3f, 0.7f);

        [Tooltip("Colour; alpha is not used (see Line Alpha).")]
        public Color LineColor = new Color(1f, 0.99f, 0.95f, 1f);

        [Tooltip("How opaque a line is at its head (min, max); it fades towards the tail.")]
        public Vector2 LineAlpha = new Vector2(0.6f, 0.85f);

        [Tooltip("How long the tail is, in seconds of flight.")]
        [Min(0.05f)] public float LineTrailSeconds = 0.45f;

        [Tooltip("Part of the lines that make one curl in the air.")]
        [Range(0f, 1f)] public float LoopChance = 0.35f;

        [Tooltip("Curl radius in metres (min, max).")]
        public Vector2 LoopRadius = new Vector2(0.35f, 0.6f);

        [Tooltip("How long one curl takes, in seconds.")]
        [Min(0.1f)] public float LoopSeconds = 0.55f;

        [Tooltip("Lines fade out when their head comes closer to the camera than this, in metres (gone, full).")]
        public Vector2 LineNearFade = new Vector2(1.2f, 3.5f);

        [Tooltip("Part of the lines that come with a thinner twin flying beside them.")]
        [Range(0f, 1f)] public float PairChance = 0.4f;

        [Tooltip("How far the twin flies beside its line, in metres (min, max).")]
        public Vector2 PairOffset = new Vector2(0.12f, 0.2f);

        [Tooltip("Line strength at night (1 = as by day).")]
        [Range(0f, 1f)] public float LineNight = 0.5f;

        [Tooltip("Colour the streaks and wind lines take at night.")]
        public Color WindNightTint = new Color(0.45f, 0.5f, 0.65f, 1f);

        [Header("Sun glints (specks that flash once in the sunlight)")]
        public bool GlintsOn = true;

        [Tooltip("New glints per second in the box in front of the camera.")]
        [Min(0f)] public float GlintRate = 8f;

        [Tooltip("Glint size in centimetres (min, max); it is biggest in the middle of its flash.")]
        public Vector2 GlintSizeCm = new Vector2(3.5f, 6f);

        [Tooltip("How long one flash takes, in seconds (min, max).")]
        public Vector2 GlintLife = new Vector2(1.6f, 3f);

        public Color GlintColor = new Color(1f, 0.97f, 0.86f, 1f);

        [Tooltip("How many glints at night (1 = as by day).")]
        [Range(0f, 1f)] public float GlintNight = 0.15f;

        [Tooltip("Largest glint on screen, as a part of the screen height.")]
        [Range(0.001f, 0.1f)] public float GlintMaxScreenSize = 0.02f;

        [Header("Light (specks, glints and streaks are bright only in the sun)")]
        [Tooltip("Each speck is tested with a ray to the sun (and to the sky when the sun is blocked). Off = everything as in the sun.")]
        public bool LightTest = true;

        [Tooltip("Brightness in shade under the open sky (1 = in the sun).")]
        [Range(0f, 1f)] public float ShadeLight = 0.42f;

        [Tooltip("Brightness under a roof (the sky is blocked too).")]
        [Range(0f, 1f)] public float IndoorLight = 0.12f;

        [Tooltip("Colour in shade (a little cool, like the shadows).")]
        public Color ShadeTint = new Color(0.82f, 0.88f, 1f, 1f);

        [Tooltip("What blocks the sun and the sky. Default = the real level geometry (like Ground Layers); the invisible WalkSurface ramps are left out.")]
        public LayerMask LightBlockers = 1;

        [Tooltip("Specks, glints and streaks tested per frame (each speck is tested again every few frames).")]
        [Range(4, 256)] public int LightTestsPerFrame = 48;

        [Tooltip("How far the ray to the sun goes, in metres.")]
        [Min(1f)] public float SunRayLength = 80f;

        [Tooltip("How far the ray to the sky goes, in metres.")]
        [Min(1f)] public float SkyRayLength = 40f;

        [Header("Gusts")]
        public bool Gusts = true;

        [Tooltip("Seconds between the end of one gust and the start of the next (min, max).")]
        public Vector2 GustEvery = new Vector2(7f, 12f);

        [Min(0f)] public float GustRise = 1f;
        [Min(0f)] public float GustHold = 1.5f;
        [Min(0f)] public float GustFall = 1.8f;

        [Tooltip("Wind on the specks and the streak speed at the top of a gust (x normal).")]
        [Min(1f)] public float GustWind = 1.8f;

        [Tooltip("Streaks per second at the top of a gust (x normal).")]
        [Min(1f)] public float GustStreaks = 2.2f;

        [Tooltip("Wind lines per second at the top of a gust (x normal).")]
        [Min(1f)] public float GustLines = 3f;

        [Header("Footstep dust")]
        public bool PuffsOn = true;

        [Tooltip("Guards and talking characters raise dust too.")]
        public bool NpcPuffs = true;

        [Tooltip("Layered, shaded dust with wispy edges. Off uses the pack sand-storm texture.")]
        public bool ToonPuffs = true;

        public Color PuffDay = new Color(1f, 0.88f, 0.68f, 0.95f);
        public Color PuffNight = new Color(0.34f, 0.33f, 0.38f, 0.45f);

        [Tooltip("Puff size in metres (min, max); running makes them 25% bigger.")]
        public Vector2 PuffSize = new Vector2(0.16f, 0.28f);

        [Tooltip("How much a puff grows over its life.")]
        [Min(1f)] public float PuffGrowth = 2.2f;

        [Tooltip("Puff life in seconds (min, max).")]
        public Vector2 PuffLife = new Vector2(0.8f, 1.3f);

        [Min(0)] public int PuffsWalk = 3;
        [Min(0)] public int PuffsRun = 5;
        [Min(0)] public int GrainsWalk = 2;
        [Min(0)] public int GrainsRun = 4;

        public Color GrainColor = new Color(0.70f, 0.50f, 0.28f, 0.95f);

        [Tooltip("Sand grain size in centimetres (min, max).")]
        public Vector2 GrainSizeCm = new Vector2(1.2f, 2.2f);

        [Tooltip("Sand grain life in seconds (min, max).")]
        public Vector2 GrainLife = new Vector2(0.3f, 0.5f);

        [Tooltip("No puffs below this speed, in m/s.")]
        public float MinStepSpeed = 0.6f;

        [Tooltip("At this speed or faster a step counts as running, in m/s (walk 2.75, run 5.6).")]
        public float RunSpeed = 4.2f;

        [Tooltip("What a footstep, a streak or a wind line can stand on. Default = the real level geometry; the invisible WalkSurface ramps are left out.")]
        public LayerMask GroundLayers = 1;

        [Tooltip("The desert terrain counts as sand.")]
        public bool TerrainIsSand = true;

        [Tooltip("Ground whose object name holds one of these words is sand (any case).")]
        public string[] SandWords = { "sand", "dune", "desert", "dust", "dirt" };

        [Tooltip("Terrain layers whose name holds one of these words are not sand (footstep dust only).")]
        public string[] NotSandWords = { "rock", "stone", "cliff", "grass", "pave", "tile", "brick", "road" };

        [Tooltip("Characters farther than this from the camera raise no dust, in metres.")]
        public float CharacterRange = 40f;

        [Header("Debug")]
        [Tooltip("Shows the zone, the desert amount, the gust, the counts and the last footstep on screen while playing.")]
        public bool ShowDebug;

        /// <summary>The look the values above were made for. Assets from before v3 get the v3 values once (zones and materials stay).</summary>
        public const int CurrentLookVersion = 3;

        [HideInInspector] public int LookVersion;

        /// <summary>
        /// Puts this file's default look on the asset: specks, glints, light, streaks, wind lines and footstep dust.
        /// Scenes, materials, zones, the on/off switches, the gust timing, the ground layers and the sand words stay.
        /// </summary>
        public void ApplyNewLook()
        {
            SandDustSettings d = CreateInstance<SandDustSettings>();
            OutdoorSand = d.OutdoorSand; Garden = d.Garden; SunlitHall = d.SunlitHall;
            MaxMotes = d.MaxMotes; NightBrightness = d.NightBrightness; NightTint = d.NightTint;
            MaxScreenSize = d.MaxScreenSize; MinScreenSize = d.MinScreenSize;
            StreakColor = d.StreakColor; StreakAlpha = d.StreakAlpha; StreakWidthCm = d.StreakWidthCm; StreakStretch = d.StreakStretch;
            StreakLife = d.StreakLife; StreakRate = d.StreakRate; StreakHeight = d.StreakHeight; StreakSpeed = d.StreakSpeed; StreakNight = d.StreakNight;
            LineRate = d.LineRate; MaxLines = d.MaxLines; LineLife = d.LineLife; LineSpeed = d.LineSpeed; LineWidthCm = d.LineWidthCm;
            LineHeight = d.LineHeight; LineWiggle = d.LineWiggle; LineColor = d.LineColor; LineAlpha = d.LineAlpha; LineTrailSeconds = d.LineTrailSeconds;
            LoopChance = d.LoopChance; LoopRadius = d.LoopRadius; LoopSeconds = d.LoopSeconds; LineNearFade = d.LineNearFade;
            PairChance = d.PairChance; PairOffset = d.PairOffset; LineNight = d.LineNight; WindNightTint = d.WindNightTint;
            GlintRate = d.GlintRate; GlintSizeCm = d.GlintSizeCm; GlintLife = d.GlintLife; GlintColor = d.GlintColor; GlintNight = d.GlintNight; GlintMaxScreenSize = d.GlintMaxScreenSize;
            ShadeLight = d.ShadeLight; IndoorLight = d.IndoorLight; ShadeTint = d.ShadeTint; LightBlockers = d.LightBlockers;
            LightTestsPerFrame = d.LightTestsPerFrame; SunRayLength = d.SunRayLength; SkyRayLength = d.SkyRayLength;
            ToonPuffs = d.ToonPuffs; PuffDay = d.PuffDay; PuffNight = d.PuffNight; PuffSize = d.PuffSize; PuffGrowth = d.PuffGrowth; PuffLife = d.PuffLife;
            PuffsWalk = d.PuffsWalk; PuffsRun = d.PuffsRun; GrainsWalk = d.GrainsWalk; GrainsRun = d.GrainsRun;
            GrainColor = d.GrainColor; GrainSizeCm = d.GrainSizeCm; GrainLife = d.GrainLife;
            LookVersion = CurrentLookVersion;
            if (Application.isPlaying) Destroy(d); else DestroyImmediate(d);
        }

        /// <summary>The look for a dust kind (NoDesert has none: null).</summary>
        public MoteLook LookFor(DustKind kind)
        {
            switch (kind)
            {
                case DustKind.OutdoorSand: return OutdoorSand;
                case DustKind.Garden: return Garden;
                case DustKind.SunlitHall: return SunlitHall;
                default: return null;
            }
        }

        /// <summary>True when the scene with this name gets the dust.</summary>
        public bool ForScene(string sceneName)
        {
            if (Scenes == null || string.IsNullOrEmpty(sceneName)) return false;
            foreach (string scene in Scenes)
            {
                if (string.Equals(scene, sceneName, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        // Crimson Zenith (OutsideNobles): door at (145.7, -54.6, 39.8), the aisle runs 30 m from the door to the fire, turned 45 degrees.
        private static readonly Vector3 ZenithDoor = new Vector3(145.7f, -54.6f, 39.8f);
        private const float ZenithYaw = 45f;
        private const float ZenithAisle = 30f;

        /// <summary>
        /// The first zones, measured from the Palace scene on 16.12.2026. The desert covers the whole terrain; the
        /// palace box starts at the City Gate (z -232) and holds every hall, garden and the dancers' quarters, so the
        /// desert stops at the gate. The old palace dust zones are kept switched off (tick Enabled to bring their
        /// gentle specks back). Check them in the Scene view and move them where they look right.
        /// </summary>
        public static List<DustZone> DefaultZones()
        {
            Vector3 zenithMiddle = ZenithDoor + Quaternion.Euler(0f, ZenithYaw, 0f) * new Vector3(0f, 0f, ZenithAisle * 0.5f);
            return new List<DustZone>
            {
                new DustZone("Desert", DustKind.OutdoorSand, new Vector3(0f, -60f, -153f), new Vector3(800f, 140f, 800f), 0.6f) { Feather = 10f },
                new DustZone("Palace (no desert from the gate in)", DustKind.NoDesert, new Vector3(6f, -55f, -332f), new Vector3(108f, 70f, 200f), 0f),
                new DustZone("Crimson Zenith (no desert inside)", DustKind.NoDesert, zenithMiddle, new Vector3(24f, 20f, ZenithAisle), 0f) { Yaw = ZenithYaw, Feather = 3f },
                new DustZone("Entrance hall", DustKind.SunlitHall, new Vector3(-1f, -54f, -262f), new Vector3(22f, 16f, 54f), 0.3f) { Enabled = false },
                new DustZone("Garden of Dusk", DustKind.Garden, new Vector3(0.5f, -56f, -318.5f), new Vector3(71f, 20f, 61f), 0.6f) { Enabled = false },
                new DustZone("Throne court", DustKind.Garden, new Vector3(1f, -55f, -359f), new Vector3(40f, 18f, 28f), 0.6f) { Enabled = false },
                new DustZone("Hall of Dancers", DustKind.SunlitHall, new Vector3(39.5f, -56f, -344f), new Vector3(25f, 12f, 32f), 0.3f) { Enabled = false },
            };
        }
    }
}
