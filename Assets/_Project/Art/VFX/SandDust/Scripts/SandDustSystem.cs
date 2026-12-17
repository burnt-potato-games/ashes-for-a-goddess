// AI-assisted: Claude, 16.12.2026 (v3: 17.12.2026), sand and dust in the Palace scene (v3): small sparse sand grains that are bright only in the sun (each one tested with a ray to the sun and the sky), sun glints, crisp sand streaks, wind lines with a bright core and twins, cartoon footstep puffs; the desert stops at the palace gate and in the Crimson Zenith. Made from code when the scene loads, so the scene file does not change (Kayra's VFX task 1). Reviewed by: pending.
// AI-assisted: Codex, 17.12.2026, gold flecks and wind-driven dust. Review pending.
using System.Collections;
using System.Collections.Generic;
using Ashes.Core;
using Ashes.Gameplay;
using Ashes.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Ashes.VFX
{
    /// <summary>
    /// Made at runtime in the scenes listed in Resources/SO_SandDust (the Palace); nothing is saved in the scene.
    /// Five particle systems and a few trails, all drawn with the pack's TFD_Dust_01A shader (normal blend, the glints
    /// keep the pack's added light); every texture is made by code:
    /// - Sand specks: every 0.1 s new small grains appear in a box in front of the camera, as many as the zone at each
    ///   spot asks for, most of them close to the ground. They darken and turn moon-blue at night (4 s fade).
    /// - Light (v3): every frame a slice of the specks, glints and streaks is tested with a ray to the sun (the
    ///   directional light) and, when that is blocked, to the sky: full colour in the sun, dim and cool in shade,
    ///   almost gone under a roof. So no speck glows in a dark hall.
    /// - Sun glints: a few specks that flash once in the sunlight.
    /// - Sand streaks: thin stretched specks racing with the wind a hand above the sand (terrain or sand-named ground).
    /// - Wind lines: a small pool of TrailRenderers that this script flies every frame, so they snake along the wind
    ///   and some curl once in the air. Gusts every 7-12 s bring more wind, streaks and lines.
    /// - Footstep dust and sand grains: FootstepDust on Sahra (and on guards and talking characters) calls Puff when a
    ///   foot lands on sand. Chapter 7 (the spirit walk) raises no footstep dust.
    /// The specks, streaks and wind lines only come where the desert zone is, and never inside a NoDesert box
    /// (the palace from the City Gate in, the Crimson Zenith); a wind line flying into one fades away.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public class SandDustSystem : MonoBehaviour
    {
        private const float Tick = 0.1f;
        private const float NightFadeSeconds = 4f;   // DayNightManager's light fade
        private const float TeleportDistance = 15f;
        private const float ScanSeconds = 2f;
        private const int MaxStreakParticles = 400;
        private const float LineFadeIn = 0.25f;
        private const float PuffSit = 0.42f;         // a puff's centre stays this part of its drawn size above the ground

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static bool _warnedNoSettings;

        /// <summary>The running system in the loaded scene, or null.</summary>
        public static SandDustSystem Instance { get; private set; }

        public SandDustSettings Settings => _settings;

        /// <summary>0 by day, 1 at night (fades over 4 s).</summary>
        public float Night => Mathf.Max(0f, _night);

        /// <summary>0 = calm, 1 = the top of a gust.</summary>
        public float Gust { get; private set; }

        /// <summary>For the debug view: the zone at Sahra, its weight, the desert amount there and the last footstep.</summary>
        public string ZoneName { get; private set; } = "-";
        public float ZoneWeight { get; private set; }
        public float DesertHere { get; private set; }
        public string LastStep { get; private set; } = "-";
        public int MoteCount => _motes != null ? _motes.particleCount : 0;
        public int StreakCount => _streaks != null ? _streaks.particleCount : 0;
        public int GlintCount => _glints != null ? _glints.particleCount : 0;

        /// <summary>For the debug view: the part of the last light tests that found shade (0 .. 1).</summary>
        public float ShadedShare { get; private set; }
        public int LineCount { get; private set; }

        /// <summary>The camera's position at the last tick (characters far from it raise no dust).</summary>
        public Vector3 CameraPosition { get; private set; }

        /// <summary>True when footsteps may raise dust now.</summary>
        public bool PuffsAllowed => _puffs != null && _settings != null && _settings.PuffsOn && _chapter != StealthRules.GhostChapter;

        private SandDustSettings _settings;
        private ParticleSystem _motes;
        private ParticleSystem _streaks;
        private ParticleSystem _puffs;
        private ParticleSystem _grains;
        private ParticleSystem _glints;
        private ParticleSystemRenderer _glintRenderer;
        private ParticleSystemRenderer _puffRenderer;
        private ParticleSystemRenderer _moteRenderer;
        private ParticleSystemRenderer _streakRenderer;
        private Material _moteMaterial;
        private Material _streakMaterial;
        private Material _lineMaterial;
        private Material _puffMaterial;
        private Material _grainMaterial;
        private Material _glintMaterial;
        private Texture2D _lineTexture;
        private Texture2D _grainTexture;
        private Texture2D _glintTexture;
        private Texture2D _toonTexture;
        private Texture _cloudTexture;
        private bool _puffsAreToon;
        private AnimationCurve _lineWidth;
        private Gradient _lineFade;
        private MaterialPropertyBlock _lineBlock;
        private readonly List<WindLine> _windLines = new List<WindLine>();
        private Camera _camera;
        private PlayerMovement _player;
        private SandDustDebugView _debugView;
        private float _night = -1f;   // below 0: take the current phase at once
        private float _moteDebt;
        private float _streakDebt;
        private float _lineDebt;
        private float _glintDebt;
        private Light _sun;
        private float _nextSunScan;
        private ParticleSystem.Particle[] _lightBuffer;
        private int _moteCursor;
        private int _glintCursor;
        private int _streakCursor;
        private int _lightTested;
        private int _lightShaded;
        private bool _hasEmitter;
        private Vector3 _lastEmitter;
        private int _chapter;
        private float _lastTick;
        private float _nextScan;
        private float _gustClock;
        private float _nextGust = 3f;
        private readonly Dictionary<Collider, bool> _sandByCollider = new Dictionary<Collider, bool>();
        private readonly Dictionary<TerrainData, string[]> _terrainLayerNames = new Dictionary<TerrainData, string[]>();

        // ---------------------------------------------------------------- start-up

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            _warnedNoSettings = false;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            if (Instance != null && Instance.gameObject.scene == scene) return;
            SandDustSettings settings = Resources.Load<SandDustSettings>(SandDustSettings.ResourceName);
            if (settings == null)
            {
                if (!_warnedNoSettings) Debug.LogWarning("[Ashes VFX] No Resources/SO_SandDust: run Ashes > VFX > Sand Dust > Settings once. No sand and dust.");
                _warnedNoSettings = true;
                return;
            }
            if (!settings.ForScene(scene.name)) return;
            var go = new GameObject("VFX_SandDust");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<SandDustSystem>();
        }

        private void Awake()
        {
            Instance = this;
            _settings = Resources.Load<SandDustSettings>(SandDustSettings.ResourceName);
            // An asset from before v3 that the editor has not upgraded yet (a build made from an old file): new look in memory.
            if (_settings != null && _settings.LookVersion < SandDustSettings.CurrentLookVersion) _settings.ApplyNewLook();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_moteMaterial != null) Destroy(_moteMaterial);
            if (_streakMaterial != null) Destroy(_streakMaterial);
            if (_lineMaterial != null) Destroy(_lineMaterial);
            if (_puffMaterial != null) Destroy(_puffMaterial);
            if (_grainMaterial != null) Destroy(_grainMaterial);
            if (_glintMaterial != null) Destroy(_glintMaterial);
            if (_lineTexture != null) Destroy(_lineTexture);
            if (_grainTexture != null) Destroy(_grainTexture);
            if (_glintTexture != null) Destroy(_glintTexture);
            if (_toonTexture != null) Destroy(_toonTexture);
        }

        private IEnumerator Start()
        {
            if (_settings == null) yield break;
            Build();
            var wait = new WaitForSeconds(Tick);
            _lastTick = Time.time;
            while (true)
            {
                float now = Time.time;
                Step(Mathf.Max(0f, now - _lastTick));
                _lastTick = now;
                yield return wait;
            }
        }

        // Every frame: the gust clock and the wind lines' flight (the rest runs every 0.1 s in Step).
        private void Update()
        {
            if (_settings == null) return;
            StepGust(Time.deltaTime);
            FlyLines(Time.deltaTime);
            LightPass();
        }

        private void Build()
        {
            SandDustSettings s = _settings;
            if (s.MoteMaterial == null)
            {
                Debug.LogWarning("[Ashes VFX] SO_SandDust has no Mote Material (TFD_Dust_01A from Toon Deserted Temples): no sand and dust.");
                return;
            }

            _grainTexture = MakeTexture("SandDust_Grain", 64, (x, y, ppu) =>
            {
                float r = Mathf.Sqrt(x * x + y * y);
                // Uneven facets retain a distinct silhouette even when the grain tumbles.
                float edge = Mathf.Max(Mathf.Abs(x + y * 0.21f) * 1.52f, Mathf.Abs(y - 0.1f * x));
                edge = Mathf.Max(edge, (Mathf.Abs(x) + Mathf.Abs(y)) * 0.93f);
                float facet = Mathf.SmoothStep(0f, 1f, 0.5f + 6f * (y - 0.42f * x));
                float core = 1f - Mathf.SmoothStep(0f, 1f, (edge - 0.47f) / 0.17f);
                float halo = 0.18f * Mathf.Pow(Mathf.Clamp01(1f - r), 1.4f);
                return new Color(0.85f + 0.15f * facet, 0.59f + 0.41f * facet, 0.32f + 0.68f * facet,
                    Mathf.Max(core, halo));
            });
            _glintTexture = MakeTexture("SandDust_Glint", 64, (x, y, ppu) => new Color(1f, 1f, 1f, SandDustRules.GlintAlpha(x, y)));
            _toonTexture = MakeTexture("SandDust_ToonPuff", 128, (x, y, ppu) =>
            {
                // Bake the cloud once. Three scales of turbulence break up its silhouette.
                float billow = Mathf.PerlinNoise(5f + 2.6f * x, 8f + 2.6f * y);
                float wisp = Mathf.PerlinNoise(19f + 7f * x, 21f + 7f * y);
                float grit = Mathf.PerlinNoise(40f + 19f * x, 32f + 19f * y);
                float density = billow * 0.58f + wisp * 0.29f + grit * 0.13f;
                float r = Mathf.Sqrt(x * x + y * y);
                float alpha = Mathf.SmoothStep(0f, 1f, (1f - r) * 1.55f)
                    * Mathf.SmoothStep(0f, 1f, density * 2.1f - 0.39f);
                float sun = Mathf.Clamp01(0.45f + y * 0.7f - x * 0.3f + (wisp - billow) * 0.5f);
                return new Color(0.69f + 0.31f * sun, 0.56f + 0.44f * sun, 0.54f + 0.46f * sun, alpha);
            });

            _moteMaterial = AlphaCopy(s.MoteMaterial, "sand specks");
            SetTexture(_moteMaterial, _grainTexture);
            _motes = MakeSystem("Sand specks", _moteMaterial, s.MaxMotes, out _moteRenderer);
            ConfigureMotes();

            // Glints keep the pack material's own added-light blend (nothing switched), only the texture is new.
            _glintMaterial = new Material(s.MoteMaterial) { name = s.MoteMaterial.name + " (sun glints)" };
            SetTexture(_glintMaterial, _glintTexture);
            SetTint(_glintMaterial, Color.white);
            _glints = MakeSystem("Sun glints", _glintMaterial, 200, out _glintRenderer);
            ConfigureGlints();

            _streakMaterial = AlphaCopy(s.MoteMaterial, "sand streaks");
            SetTexture(_streakMaterial, _grainTexture);
            _streaks = MakeSystem("Sand streaks", _streakMaterial, MaxStreakParticles, out _streakRenderer);
            ConfigureStreaks();

            _lineTexture = MakeLineTexture();
            _lineMaterial = AlphaCopy(s.MoteMaterial, "wind lines");
            SetTexture(_lineMaterial, _lineTexture);
            _lineWidth = MakeLineWidth();
            _lineFade = MakeLineFade();
            _lineBlock = new MaterialPropertyBlock();

            _puffMaterial = AlphaCopy(s.MoteMaterial, "footstep dust");
            _cloudTexture = s.PuffMaterial != null ? GetTexture(s.PuffMaterial) : null;
            if (_cloudTexture == null && !s.ToonPuffs) Debug.LogWarning("[Ashes VFX] SO_SandDust has no Puff Material (TFD_Sand_Storm_01B): footstep dust uses the cartoon puff.");
            _puffsAreToon = !s.ToonPuffs; // forces the first SetPuffStyle to set the texture
            _puffs = MakeSystem("Footstep dust", _puffMaterial, 400, out _puffRenderer);
            ConfigurePuffs(_puffs, _puffRenderer);
            SetPuffStyle(s.ToonPuffs);
            _grainMaterial = AlphaCopy(s.MoteMaterial, "sand grains");
            SetTexture(_grainMaterial, _grainTexture);
            _grains = MakeSystem("Sand grains", _grainMaterial, 300, out ParticleSystemRenderer grainRenderer);
            ConfigureGrains(_grains, grainRenderer);
        }

        // The pack material switched from added light to normal blend. Only numbers change (blend factors), no shader
        // keywords, so the shader variant the pack material already uses is the one that draws it, in builds too.
        private static Material AlphaCopy(Material source, string label)
        {
            var material = new Material(source) { name = source.name + " (" + label + ")" };
            SetFloat(material, "_Blend", 0f); // URP particles: 0 = Alpha
            SetFloat(material, "_SrcBlend", (float)BlendMode.SrcAlpha);
            SetFloat(material, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            SetFloat(material, "_SrcBlendAlpha", (float)BlendMode.One);
            SetFloat(material, "_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            SetFloat(material, "_ZWrite", 0f);
            SetTint(material, Color.white);
            return material;
        }

        // A square texture from a pixel rule (x, y = -1 .. 1, y up; ppu = pixels per unit of x).
        private static Texture2D MakeTexture(string textureName, int size, System.Func<float, float, float, Color> pixel)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = textureName,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
            };
            var pixels = new Color[size * size];
            float ppu = size * 0.5f;
            for (int j = 0; j < size; j++)
            {
                float y = (j + 0.5f) / size * 2f - 1f;
                for (int i = 0; i < size; i++) pixels[j * size + i] = pixel((i + 0.5f) / size * 2f - 1f, y, ppu);
            }
            texture.SetPixels(pixels);
            texture.Apply(true, true);
            return texture;
        }

        // The wind trails (v3): a bright opaque core and a faint glow across the line, full along it.
        private static Texture2D MakeLineTexture()
        {
            const int width = 4;
            const int height = 32;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "SandDust_WindLine",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float across = (y + 0.5f) / height * 2f - 1f;
                byte alpha = (byte)Mathf.RoundToInt(255f * SandDustRules.LineCoreAlpha(across));
                for (int x = 0; x < width; x++) pixels[y * width + x] = new Color32(255, 255, 255, alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private ParticleSystem MakeSystem(string systemName, Material material, int maxParticles, out ParticleSystemRenderer particleRenderer)
        {
            var go = new GameObject(systemName);
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.startLifetime = 1f;
            main.startSize = 0.1f;
            main.gravityModifier = 0f;
            main.maxParticles = Mathf.Max(10, maxParticles);
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false; // every particle is placed by Emit
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;

            particleRenderer = go.GetComponent<ParticleSystemRenderer>();
            if (particleRenderer == null) particleRenderer = go.AddComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleRenderer.sharedMaterial = material;
            particleRenderer.sortMode = ParticleSystemSortMode.Distance; // half-transparent: far ones first
            particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
            particleRenderer.receiveShadows = false;
            particleRenderer.lightProbeUsage = LightProbeUsage.Off;
            particleRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

            go.SetActive(true);
            ps.Play();
            return ps;
        }

        private void ConfigureMotes()
        {
            ParticleSystem.ColorOverLifetimeModule color = _motes.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(Fade(0f, 0.15f, 1f, 0.65f, 1f));

            ParticleSystem.NoiseModule noise = _motes.noise;
            noise.enabled = true;
            noise.strength = _settings.OutdoorSand.Turbulence * 0.5f;
            noise.frequency = 0.35f;
            noise.scrollSpeed = 0.4f;
            noise.damping = false;
            noise.octaveCount = 1;
            noise.quality = ParticleSystemNoiseQuality.Medium;

            ParticleSystem.VelocityOverLifetimeModule gust = _motes.velocityOverLifetime; // the gust's extra wind
            gust.enabled = true;
            gust.space = ParticleSystemSimulationSpace.World;
            gust.x = 0f;
            gust.y = 0f;
            gust.z = 0f;

            var tumble = _motes.rotationOverLifetime;
            tumble.enabled = true;
            tumble.z = new ParticleSystem.MinMaxCurve(-2.3f, 2.3f);
            _moteRenderer.maxParticleSize = _settings.MaxScreenSize;
            _moteRenderer.minParticleSize = _settings.MinScreenSize;
        }

        // A glint flashes once: opacity sin^2 over its life, size 55% .. 100% .. 55%.
        private void ConfigureGlints()
        {
            ParticleSystem.ColorOverLifetimeModule color = _glints.colorOverLifetime;
            color.enabled = true;
            var flash = new Gradient();
            var alphaKeys = new GradientAlphaKey[7];
            for (int i = 0; i < alphaKeys.Length; i++)
            {
                float t = i / 6f;
                float sin = Mathf.Sin(Mathf.PI * t);
                alphaKeys[i] = new GradientAlphaKey(sin * sin, t);
            }
            flash.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, alphaKeys);
            color.color = new ParticleSystem.MinMaxGradient(flash);

            ParticleSystem.SizeOverLifetimeModule size = _glints.sizeOverLifetime;
            size.enabled = true;
            var pulse = new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.25f, 0.775f), new Keyframe(0.5f, 1f), new Keyframe(0.75f, 0.775f), new Keyframe(1f, 0.55f));
            for (int i = 0; i < pulse.length; i++) pulse.SmoothTangents(i, 0f);
            size.size = new ParticleSystem.MinMaxCurve(1f, pulse);

            ParticleSystem.VelocityOverLifetimeModule gust = _glints.velocityOverLifetime;
            gust.enabled = true;
            gust.space = ParticleSystemSimulationSpace.World;
            gust.x = 0f;
            gust.y = 0f;
            gust.z = 0f;

            _glintRenderer.sortMode = ParticleSystemSortMode.None; // added light: order does not matter
            _glintRenderer.maxParticleSize = _settings.GlintMaxScreenSize;
            _glintRenderer.minParticleSize = 0.004f;
        }

        private void ConfigureStreaks()
        {
            ParticleSystem.ColorOverLifetimeModule color = _streaks.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(Fade(0f, 0.17f, 1f, 0.67f, 1f));

            ParticleSystem.NoiseModule noise = _streaks.noise; // a small sideways wobble, hardly any up and down
            noise.enabled = true;
            noise.separateAxes = true;
            noise.strengthX = 0.3f;
            noise.strengthY = 0.04f;
            noise.strengthZ = 0.3f;
            noise.frequency = 0.4f;
            noise.scrollSpeed = 0.8f;
            noise.damping = false;
            noise.octaveCount = 1;
            noise.quality = ParticleSystemNoiseQuality.Medium;

            ParticleSystem.VelocityOverLifetimeModule gust = _streaks.velocityOverLifetime;
            gust.enabled = true;
            gust.space = ParticleSystemSimulationSpace.World;
            gust.x = 0f;
            gust.y = 0f;
            gust.z = 0f;

            // Stretched along their flight: length = width x Streak Stretch (speed does not stretch them).
            _streakRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            _streakRenderer.lengthScale = _settings.StreakStretch;
            _streakRenderer.velocityScale = 0f;
            _streakRenderer.cameraVelocityScale = 0f;
        }

        // Along a trail 0 = the head (where it is drawn from), 1 = the end of the tail. The preview's ribbon: thin at both
        // ends and widest a little behind the middle; opaque at the head, fading out to the tail.
        private static AnimationCurve MakeLineWidth()
        {
            var keys = new Keyframe[11];
            for (int i = 0; i <= 10; i++)
            {
                float t = i / 10f;
                keys[i] = new Keyframe(t, LineWidthAt(t), LineWidthSlope(t), LineWidthSlope(t));
            }
            return new AnimationCurve(keys);
        }

        private static Gradient MakeLineFade()
        {
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.765f, 0.2f), new GradientAlphaKey(0.542f, 0.4f),
                    new GradientAlphaKey(0.333f, 0.6f), new GradientAlphaKey(0.145f, 0.8f), new GradientAlphaKey(0f, 1f),
                });
            return fade;
        }

        // The preview's ribbon width along the trail (t = 0 head .. 1 tail), v3: sharp tips (10%) at both ends, full in the middle.
        private static float LineWidthAt(float t)
        {
            return SandDustRules.LineTaper(t);
        }

        private static float LineWidthSlope(float t)
        {
            const float h = 0.01f;
            return (LineWidthAt(Mathf.Min(1f, t + h)) - LineWidthAt(Mathf.Max(0f, t - h))) / (Mathf.Min(1f, t + h) - Mathf.Max(0f, t - h));
        }

        private void ConfigurePuffs(ParticleSystem ps, ParticleSystemRenderer particleRenderer)
        {
            ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(Fade(0f, 0.08f, 1f, 0.4f, 0.75f));

            // Drawn size: from 45% to 100% of size x growth. Puff rises with its growing lower edge (see Puff).
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(_settings.PuffGrowth, AnimationCurve.Linear(0f, 0.45f, 1f, 1f));

            ParticleSystem.RotationOverLifetimeModule rotation = ps.rotationOverLifetime;
            rotation.enabled = false; // Keep the baked light above the foot.
            rotation.z = new ParticleSystem.MinMaxCurve(-0.7f, 0.7f); // radians per second

            particleRenderer.sortMode = ParticleSystemSortMode.Distance;
        }

        // Switch between the procedural plume and the pack texture.
        private void SetPuffStyle(bool toon)
        {
            if (_puffs == null || toon == _puffsAreToon) return;
            _puffsAreToon = toon;
            SetTexture(_puffMaterial, toon || _cloudTexture == null ? _toonTexture : _cloudTexture);
            ParticleSystem.RotationOverLifetimeModule rotation = _puffs.rotationOverLifetime;
            rotation.enabled = !toon;
        }

        private static void ConfigureGrains(ParticleSystem ps, ParticleSystemRenderer particleRenderer)
        {
            ParticleSystem.MainModule main = ps.main;
            main.gravityModifier = 1f;

            ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(Fade(0f, 0.01f, 1f, 0.6f, 1f));

            particleRenderer.maxParticleSize = 0.02f;
        }

        // Alpha 0 at the start, full at fullFrom, still middleAlpha at fadeFrom, 0 at the end.
        private static Gradient Fade(float startAlpha, float fullFrom, float fullAlpha, float fadeFrom, float middleAlpha)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(startAlpha, 0f), new GradientAlphaKey(fullAlpha, fullFrom),
                    new GradientAlphaKey(middleAlpha, fadeFrom), new GradientAlphaKey(0f, 1f),
                });
            return gradient;
        }

        private static void SetTint(Material material, Color tint)
        {
            if (material == null) return;
            if (material.HasProperty(BaseColorId)) material.SetColor(BaseColorId, tint);
            if (material.HasProperty(ColorId)) material.SetColor(ColorId, tint);
        }

        private static void SetFloat(Material material, string property, float value)
        {
            if (material.HasProperty(property)) material.SetFloat(property, value);
        }

        private static Texture GetTexture(Material material)
        {
            if (material.HasProperty(BaseMapId)) return material.GetTexture(BaseMapId);
            return material.HasProperty(MainTexId) ? material.GetTexture(MainTexId) : null;
        }

        private static void SetTexture(Material material, Texture texture)
        {
            if (material.HasProperty(BaseMapId)) material.SetTexture(BaseMapId, texture);
            if (material.HasProperty(MainTexId)) material.SetTexture(MainTexId, texture);
        }

        // ---------------------------------------------------------------- every 0.1 s

        private void Step(float deltaTime)
        {
            SandDustSettings s = _settings;

            // Day or night, and the chapter (GameManager's chapter flow; without one it is day).
            bool night = false;
            _chapter = 0;
            GameManager game = GameManager.Instance;
            if (game != null && game.Flow != null && game.Flow.IsRunning)
            {
                night = game.Flow.Phase != DayPhase.Day;
                _chapter = game.Flow.Chapter;
            }
            float target = night ? 1f : 0f;
            _night = _night < 0f ? target : Mathf.MoveTowards(_night, target, deltaTime / NightFadeSeconds);

            ScanCharacters();
            UpdateDebugView();

            if (_camera == null || !_camera.isActiveAndEnabled) _camera = Camera.main;
            if (_camera == null) return;
            Transform cam = _camera.transform;
            CameraPosition = cam.position;

            Vector3 probe = _player != null ? _player.transform.position : cam.position;
            int zoneIndex = SandDustRules.BestZone(s.Zones, probe, out float weight);
            ZoneName = zoneIndex >= 0 ? s.Zones[zoneIndex].Name : "-";
            ZoneWeight = weight;
            DesertHere = SandDustRules.DesertWeight(s.Zones, probe);

            if (_motes == null) return;
            ApplyLooks(zoneIndex >= 0 ? s.LookFor(s.Zones[zoneIndex].Kind) : s.OutdoorSand);

            Vector3 flat = cam.forward;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f)
            {
                flat = cam.up; // looking straight down: the top of the screen is "ahead"
                flat.y = 0f;
            }
            if (flat.sqrMagnitude < 0.0001f) flat = Vector3.forward;
            flat.Normalize();
            Vector3 center = cam.position + flat * s.EmitterAhead + Vector3.down * s.EmitterDrop;
            Quaternion facing = Quaternion.LookRotation(flat, Vector3.up);

            bool jumped = !_hasEmitter || (center - _lastEmitter).sqrMagnitude > TeleportDistance * TeleportDistance;
            _hasEmitter = true;
            _lastEmitter = center;
            if (jumped)
            {
                // Chapter start, checkpoint or a story cut: start over around the new spot (the specks fade in).
                _motes.Clear();
                _streaks.Clear();
                if (_glints != null) _glints.Clear();
                ClearLines();
                _moteDebt = 0f;
                _streakDebt = 0f;
                _lineDebt = 0f;
                _glintDebt = 0f;
            }

            EmitMotes(deltaTime, jumped, center, facing, cam.position.y);
            EmitGlints(deltaTime, jumped, center, facing, cam.position.y);
            EmitStreaks(deltaTime, jumped, center, facing, cam.position.y);
            EmitLines(deltaTime, center, cam.position);
        }

        private void ApplyLooks(MoteLook lookHere)
        {
            SandDustSettings s = _settings;
            float n = Night;

            // Specks: darker and a little moon-blue at night, a little less opaque.
            float dim = Mathf.Lerp(1f, s.NightBrightness, n);
            Color moon = Color.Lerp(Color.white, s.NightTint, n);
            SetTint(_moteMaterial, new Color(moon.r * dim, moon.g * dim, moon.b * dim, Mathf.Lerp(1f, 0.85f, n)));

            // Streaks: moon-tinted and weaker at night (the wind lines do the same in SetLineColor).
            Color windMoon = Color.Lerp(Color.white, s.WindNightTint, n);
            SetTint(_streakMaterial, new Color(windMoon.r, windMoon.g, windMoon.b, Mathf.Lerp(1f, s.StreakNight, n)));

            // Values tuned in Play mode show at once.
            ParticleSystem.MainModule main = _motes.main;
            if (main.maxParticles != Mathf.Max(10, s.MaxMotes)) main.maxParticles = Mathf.Max(10, s.MaxMotes);
            ParticleSystem.NoiseModule noise = _motes.noise;
            noise.strength = (lookHere != null ? lookHere.Turbulence : s.OutdoorSand.Turbulence) * 0.5f;
            _moteRenderer.maxParticleSize = s.MaxScreenSize;
            _moteRenderer.minParticleSize = s.MinScreenSize;
            _streakRenderer.lengthScale = s.StreakStretch * (1f + 0.3f * Gust);
            if (_glintRenderer != null) _glintRenderer.maxParticleSize = s.GlintMaxScreenSize;
            SetTint(_glintMaterial, new Color(moon.r, moon.g, moon.b, Mathf.Lerp(1f, 0.6f, n)));
            SetPuffStyle(s.ToonPuffs);

            // A gust pushes the specks and the streaks harder along the desert wind (only where there is desert).
            Vector3 dir = WindDirection(out float windSpeed);
            float extra = Gust * (s.GustWind - 1f) * DesertHere;
            Vector3 wind = s.OutdoorSand.Wind;
            ParticleSystem.VelocityOverLifetimeModule push = _motes.velocityOverLifetime;
            push.x = wind.x * extra;
            push.y = 0f;
            push.z = wind.z * extra;
            if (_glints != null)
            {
                ParticleSystem.VelocityOverLifetimeModule glintPush = _glints.velocityOverLifetime;
                glintPush.x = wind.x * extra;
                glintPush.y = 0f;
                glintPush.z = wind.z * extra;
            }
            float streakPush = windSpeed * s.StreakSpeed * extra;
            ParticleSystem.VelocityOverLifetimeModule streakGust = _streaks.velocityOverLifetime;
            streakGust.x = dir.x * streakPush;
            streakGust.y = 0f;
            streakGust.z = dir.z * streakPush;
        }

        // ---------------------------------------------------------------- sand specks

        private void EmitMotes(float deltaTime, bool jumped, Vector3 center, Quaternion facing, float cameraHeight)
        {
            SandDustSettings s = _settings;
            if (!s.MotesOn)
            {
                _moteDebt = 0f;
                return;
            }
            float maxRate = SandDustRules.MaxRate(s);
            if (maxRate <= 0f) return;

            // Specks start between the ground (under the box's middle) and the top of the box.
            float top = center.y + s.EmitterBox.y * 0.5f;
            float bottom = center.y - s.EmitterBox.y * 0.5f;
            if (GroundAt(center.x, center.z, cameraHeight, out RaycastHit ground, false)) bottom = Mathf.Max(bottom, ground.point.y + 0.05f);
            top = Mathf.Max(top, bottom + 0.5f);

            int samples;
            if (jumped)
            {
                samples = Mathf.RoundToInt(maxRate * AverageLife(s, center));
            }
            else
            {
                _moteDebt += maxRate * deltaTime;
                samples = Mathf.FloorToInt(_moteDebt);
                _moteDebt -= samples;
            }
            samples = Mathf.Min(samples, s.MaxMotes);
            for (int i = 0; i < samples; i++) TryEmitMote(center, facing, maxRate, bottom, top);
        }

        // A random spot in the box; kept with the chance its zone asks for, so the dust follows the zones in space.
        private void TryEmitMote(Vector3 center, Quaternion facing, float maxRate, float bottom, float top)
        {
            SandDustSettings s = _settings;
            Vector3 spot = center + facing * new Vector3((Random.value - 0.5f) * s.EmitterBox.x, 0f, (Random.value - 0.5f) * s.EmitterBox.z);
            spot.y = (bottom + top) * 0.5f;
            int zoneIndex = SandDustRules.BestZone(s.Zones, spot, out float weight);
            if (zoneIndex < 0) return;
            DustZone zone = s.Zones[zoneIndex];
            MoteLook look = s.LookFor(zone.Kind);
            if (look == null) return;
            float rate = look.Rate * SandDustRules.Density(zone, Night) * weight;
            if (Random.value * maxRate >= rate) return;

            spot.y = bottom + Mathf.Pow(Random.value, 1f + 2f * look.Low) * (top - bottom); // Low: most of them near the ground
            uint seed = NewSeed();
            var emit = new ParticleSystem.EmitParams
            {
                position = spot,
                velocity = look.Wind + Vector3.up * look.Rise,
                startSize = Random.Range(look.SizeCm.x, look.SizeCm.y) * 0.01f,
                startLifetime = Random.Range(look.Life.x, look.Life.y),
                startColor = SpeckColor(look, seed, LightNow(spot)),
                rotation = seed % 360u,
                randomSeed = seed,
            };
            _motes.Emit(emit, 1);
        }

        private static uint NewSeed() => (uint)Random.Range(1, int.MaxValue);

        // A speck's colour: the look's colour x its own brightness and opacity (from its seed) x the light on it.
        private Color SpeckColor(MoteLook look, uint seed, float light)
        {
            Color tint = SandDustRules.LightTint(light, _settings.ShadeTint);
            float bright = SandDustRules.SpeckBrightness(seed);
            float gold = Mathf.Clamp01(light * (1f - Night * 0.72f));
            float flash = Mathf.InverseLerp(0.94f, 1.12f, bright);
            Color c = Color.Lerp(look.Color, new Color(1f, 0.8f + 0.16f * flash, 0.39f + 0.36f * flash, look.Color.a), 0.86f * gold);
            return new Color(Mathf.Min(1f, c.r * bright) * tint.r, Mathf.Min(1f, c.g * bright) * tint.g, Mathf.Min(1f, c.b * bright) * tint.b,
                c.a * SandDustRules.SpeckOpacity(seed) * tint.a);
        }

        private Color StreakColor(uint seed, float light)
        {
            SandDustSettings s = _settings;
            Color tint = SandDustRules.LightTint(light, s.ShadeTint);
            float alpha = Mathf.Lerp(s.StreakAlpha.x, s.StreakAlpha.y, SandDustRules.Hash01(seed, 13u));
            return new Color(s.StreakColor.r * tint.r, s.StreakColor.g * tint.g, s.StreakColor.b * tint.b, alpha * tint.a);
        }

        private Color GlintColor(float light)
        {
            Color c = _settings.GlintColor;
            return new Color(c.r, c.g, c.b, SandDustRules.GlintOpacity(light));
        }

        // ---------------------------------------------------------------- sun glints

        private void EmitGlints(float deltaTime, bool jumped, Vector3 center, Quaternion facing, float cameraHeight)
        {
            SandDustSettings s = _settings;
            if (_glints == null || !s.GlintsOn || s.GlintRate <= 0f)
            {
                _glintDebt = 0f;
                return;
            }
            float rate = s.GlintRate * Mathf.Lerp(1f, s.GlintNight, Night);
            int count;
            if (jumped) count = Mathf.RoundToInt(rate * (s.GlintLife.x + s.GlintLife.y) * 0.5f);
            else
            {
                _glintDebt += rate * deltaTime;
                count = Mathf.FloorToInt(_glintDebt);
                _glintDebt -= count;
            }
            if (count <= 0) return;
            float top = center.y + s.EmitterBox.y * 0.5f;
            float bottom = center.y - s.EmitterBox.y * 0.5f;
            if (GroundAt(center.x, center.z, cameraHeight, out RaycastHit ground, false)) bottom = Mathf.Max(bottom, ground.point.y + 0.25f);
            top = Mathf.Max(top - 1f, bottom + 0.5f);
            for (int i = 0; i < count; i++)
            {
                Vector3 spot = center + facing * new Vector3((Random.value - 0.5f) * s.EmitterBox.x, 0f, (Random.value - 0.5f) * s.EmitterBox.z);
                spot.y = (bottom + top) * 0.5f;
                int zoneIndex = SandDustRules.BestZone(s.Zones, spot, out float weight);
                if (zoneIndex < 0 || Random.value >= weight) continue;
                MoteLook look = s.LookFor(s.Zones[zoneIndex].Kind);
                if (look == null) continue;
                spot.y = Random.Range(bottom, top);
                var emit = new ParticleSystem.EmitParams
                {
                    position = spot,
                    velocity = look.Wind + Vector3.up * look.Rise,
                    rotation = Random.Range(-42f, 42f),
                    startSize = Random.Range(s.GlintSizeCm.x, s.GlintSizeCm.y) * 0.01f,
                    startLifetime = Random.Range(s.GlintLife.x, s.GlintLife.y),
                    startColor = GlintColor(LightNow(spot)),
                    randomSeed = NewSeed(),
                };
                _glints.Emit(emit, 1);
            }
        }

        // ---------------------------------------------------------------- light (v3)

        // Every frame a slice of the specks, glints and streaks gets the light at its spot again (rays to the sun and the sky).
        private void LightPass()
        {
            SandDustSettings s = _settings;
            if (_motes == null || !s.LightTest || !SunDirection(out Vector3 toSun)) return;
            int budget = Mathf.Max(4, s.LightTestsPerFrame);
            int specks = budget * 3 / 4;
            int rest = budget - specks;
            _lightTested = 0;
            _lightShaded = 0;
            Relight(_motes, ref _moteCursor, specks, toSun, 0);
            Relight(_glints, ref _glintCursor, Mathf.Max(1, rest / 2), toSun, 1);
            Relight(_streaks, ref _streakCursor, Mathf.Max(1, rest - rest / 2), toSun, 2);
            if (_lightTested > 0) ShadedShare = Mathf.Lerp(ShadedShare, (float)_lightShaded / _lightTested, 0.1f);
        }

        // kind: 0 speck, 1 glint, 2 streak. Tests count particles from the cursor on, wrapping round.
        private void Relight(ParticleSystem ps, ref int cursor, int count, Vector3 toSun, int kind)
        {
            if (ps == null) return;
            int n = ps.particleCount;
            if (n == 0 || count <= 0)
            {
                cursor = 0;
                return;
            }
            count = Mathf.Min(count, n);
            if (cursor >= n) cursor = 0;
            int first = Mathf.Min(count, n - cursor);
            RelightRange(ps, cursor, first, toSun, kind);
            if (first < count) RelightRange(ps, 0, count - first, toSun, kind);
            cursor = (cursor + count) % n;
        }

        private void RelightRange(ParticleSystem ps, int offset, int count, Vector3 toSun, int kind)
        {
            if (_lightBuffer == null || _lightBuffer.Length < count) _lightBuffer = new ParticleSystem.Particle[Mathf.Max(64, count)];
            int got = ps.GetParticles(_lightBuffer, count, offset);
            SandDustSettings s = _settings;
            for (int i = 0; i < got; i++)
            {
                ParticleSystem.Particle p = _lightBuffer[i];
                float light = LightAt(p.position, toSun);
                _lightTested++;
                if (light < 0.99f) _lightShaded++;
                if (kind == 1) p.startColor = GlintColor(light);
                else if (kind == 2) p.startColor = StreakColor(p.randomSeed, light);
                else
                {
                    int zoneIndex = SandDustRules.BestZone(s.Zones, p.position, out float _);
                    MoteLook look = zoneIndex >= 0 ? s.LookFor(s.Zones[zoneIndex].Kind) : null;
                    p.startColor = SpeckColor(look ?? s.OutdoorSand, p.randomSeed, light);
                }
                _lightBuffer[i] = p;
            }
            ps.SetParticles(_lightBuffer, got, offset);
        }

        // The light at a spot now (1 when the test is off or there is no sun).
        private float LightNow(Vector3 position)
        {
            if (!_settings.LightTest || !SunDirection(out Vector3 toSun)) return 1f;
            return LightAt(position, toSun);
        }

        private float LightAt(Vector3 position, Vector3 toSun)
        {
            SandDustSettings s = _settings;
            bool sunBlocked = Physics.Raycast(position, toSun, s.SunRayLength, s.LightBlockers, QueryTriggerInteraction.Ignore);
            if (!sunBlocked) return 1f;
            bool skyBlocked = Physics.Raycast(position, Vector3.up, s.SkyRayLength, s.LightBlockers, QueryTriggerInteraction.Ignore);
            return SandDustRules.LightLevel(true, skyBlocked, s.ShadeLight, s.IndoorLight);
        }

        // Towards the sun: the scene's sun light (DayNightManager turns the same light into the moon at night).
        private bool SunDirection(out Vector3 toSun)
        {
            if ((_sun == null || !_sun.isActiveAndEnabled) && Time.time >= _nextSunScan)
            {
                _nextSunScan = Time.time + ScanSeconds;
                _sun = FindSun();
            }
            if (_sun == null || !_sun.isActiveAndEnabled)
            {
                toSun = Vector3.up;
                return false;
            }
            toSun = -_sun.transform.forward;
            return true;
        }

        private static Light FindSun()
        {
            if (RenderSettings.sun != null && RenderSettings.sun.isActiveAndEnabled) return RenderSettings.sun;
            Light best = null;
            foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type != LightType.Directional || !light.isActiveAndEnabled) continue;
                if (best == null || light.intensity > best.intensity) best = light;
            }
            return best;
        }

        private static float AverageLife(SandDustSettings s, Vector3 point)
        {
            int zoneIndex = SandDustRules.BestZone(s.Zones, point, out float _);
            MoteLook look = zoneIndex >= 0 ? s.LookFor(s.Zones[zoneIndex].Kind) : null;
            if (look == null) look = s.OutdoorSand;
            return (look.Life.x + look.Life.y) * 0.5f;
        }

        // ---------------------------------------------------------------- sand streaks

        private void EmitStreaks(float deltaTime, bool jumped, Vector3 center, Quaternion facing, float cameraHeight)
        {
            SandDustSettings s = _settings;
            if (!s.StreaksOn || s.StreakRate <= 0f)
            {
                _streakDebt = 0f;
                return;
            }
            int count;
            if (jumped)
            {
                count = Mathf.RoundToInt(s.StreakRate * (s.StreakLife.x + s.StreakLife.y) * 0.5f);
            }
            else
            {
                _streakDebt += s.StreakRate * (1f + Gust * (s.GustStreaks - 1f)) * deltaTime;
                count = Mathf.FloorToInt(_streakDebt);
                _streakDebt -= count;
            }
            count = Mathf.Min(count, MaxStreakParticles);
            for (int i = 0; i < count; i++) TryEmitStreak(center, facing, cameraHeight);
        }

        private void TryEmitStreak(Vector3 center, Quaternion facing, float cameraHeight)
        {
            SandDustSettings s = _settings;
            Vector3 spot = center + facing * new Vector3(Random.Range(-0.7f, 0.7f) * s.EmitterBox.x, 0f, Random.Range(-0.7f, 0.7f) * s.EmitterBox.z);
            float desert = SandDustRules.DesertWeight(s.Zones, spot);
            if (desert <= 0f || Random.value >= desert) return;
            if (!GroundAt(spot.x, spot.z, cameraHeight, out RaycastHit hit, true)) return;

            Vector3 dir = WindDirection(out float windSpeed);
            if (windSpeed <= 0.01f) return;
            dir = Quaternion.Euler(0f, Random.Range(-10f, 10f), 0f) * dir;
            Vector3 position = hit.point + Vector3.up * Random.Range(s.StreakHeight.x, s.StreakHeight.y);
            uint seed = NewSeed();
            var emit = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = dir * (windSpeed * s.StreakSpeed * Random.Range(0.8f, 1.2f)),
                startSize = Random.Range(s.StreakWidthCm.x, s.StreakWidthCm.y) * 0.01f,
                startLifetime = Random.Range(s.StreakLife.x, s.StreakLife.y),
                startColor = StreakColor(seed, LightNow(position)),
                randomSeed = seed,
            };
            _streaks.Emit(emit, 1);
        }

        // ---------------------------------------------------------------- wind lines

        private void EmitLines(float deltaTime, Vector3 center, Vector3 cameraPosition)
        {
            SandDustSettings s = _settings;
            if (!s.LinesOn || s.LineRate <= 0f)
            {
                _lineDebt = 0f;
                return;
            }
            _lineDebt += s.LineRate * (1f + Gust * (s.GustLines - 1f)) * deltaTime;
            int count = Mathf.FloorToInt(_lineDebt);
            _lineDebt -= count;
            for (int i = 0; i < count; i++) TryEmitLine(center, cameraPosition);
        }

        /// <summary>One wind line: a TrailRenderer whose head this script flies; when the head stops, the tail catches up.</summary>
        private sealed class WindLine
        {
            public Transform Head;
            public TrailRenderer Trail;
            public SandDustRules.LineShape Shape;
            public float Age;
            public float Life;
            public bool InUse;
            public bool Flying;
            public float FreeAt;
            public float Cover;        // 1 = under a roof (the line fades out there)
            public float CoverTarget;
            public float NextCover;
        }

        // A free line from the pool, or a new one while there are fewer than Max Lines; null when all are busy.
        private WindLine TakeLine()
        {
            foreach (WindLine line in _windLines)
            {
                if (!line.InUse) return line;
            }
            if (_windLines.Count >= _settings.MaxLines) return null;

            var go = new GameObject("Wind line");
            go.transform.SetParent(transform, false);
            TrailRenderer trail = go.AddComponent<TrailRenderer>();
            trail.emitting = false;
            trail.autodestruct = false;
            trail.sharedMaterial = _lineMaterial;
            trail.widthCurve = _lineWidth;
            trail.colorGradient = _lineFade;
            trail.alignment = LineAlignment.View;
            trail.textureMode = LineTextureMode.Stretch;
            trail.numCapVertices = 0;
            trail.numCornerVertices = 0;
            trail.minVertexDistance = 0.08f;
            trail.generateLightingData = false;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.lightProbeUsage = LightProbeUsage.Off;
            trail.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var made = new WindLine { Head = go.transform, Trail = trail };
            _windLines.Add(made);
            return made;
        }

        private void ClearLines()
        {
            foreach (WindLine line in _windLines)
            {
                line.InUse = false;
                line.Flying = false;
                line.Trail.emitting = false;
                line.Trail.Clear();
            }
            LineCount = 0;
        }

        // A line starts 4-8 m upwind of the box in front of the camera, so it crosses the view.
        private void TryEmitLine(Vector3 center, Vector3 cameraPosition)
        {
            SandDustSettings s = _settings;
            if (_lineMaterial == null) return;
            Vector3 dir = WindDirection(out float windSpeed);
            if (windSpeed <= 0.01f) return;
            Vector3 side = new Vector3(-dir.z, 0f, dir.x);
            float back = Random.Range(4f, 8f);
            Vector3 start = center;
            for (int tries = 0; tries < 3; tries++)
            {
                start = center - dir * back + side * Random.Range(-7f, 7f);
                Vector3 toCamera = cameraPosition - start;
                float passBy = Mathf.Abs(toCamera.x * dir.z - toCamera.z * dir.x); // how close its path comes to the camera
                if (passBy >= 2f) break;
            }
            float desert = SandDustRules.DesertWeight(s.Zones, start);
            if (desert <= 0f || Random.value >= desert) return;
            if (!GroundAt(start.x, start.z, cameraPosition.y, out RaycastHit hit, false)) return;
            start = hit.point + Vector3.up * Random.Range(s.LineHeight.x, s.LineHeight.y);

            WindLine line = TakeLine();
            if (line == null) return;
            line.Life = Random.Range(s.LineLife.x, s.LineLife.y);
            line.Shape = SandDustRules.ShapeFor((uint)Random.Range(1, int.MaxValue), line.Life, s);
            line.Age = 0f;
            line.InUse = true;
            line.Flying = true;
            line.Trail.emitting = false;
            line.Head.position = start;
            line.Trail.Clear(); // no streak from where this trail was last used
            line.Trail.time = s.LineTrailSeconds;
            line.Trail.widthMultiplier = Random.Range(s.LineWidthCm.x, s.LineWidthCm.y) * 0.01f;
            line.Cover = 0f;
            line.CoverTarget = 0f;
            line.NextCover = 0f;
            SetLineColor(line, 0f);
            line.Trail.emitting = true;

            // Sometimes a thinner twin flies the same way right beside it (same shape, so the two stay side by side).
            if (Random.value >= s.PairChance) return;
            WindLine twin = TakeLine();
            if (twin == null) return;
            float offset = Random.Range(s.PairOffset.x, s.PairOffset.y) * (Random.value < 0.5f ? -1f : 1f);
            twin.Life = line.Life * 0.92f;
            twin.Shape = line.Shape;
            twin.Shape.Alpha = line.Shape.Alpha * 0.8f;
            twin.Age = 0f;
            twin.InUse = true;
            twin.Flying = true;
            twin.Cover = 0f;
            twin.CoverTarget = 0f;
            twin.NextCover = 0f;
            twin.Trail.emitting = false;
            twin.Head.position = start + SandDustRules.PairOffset(dir, offset) + Vector3.up * Random.Range(-0.06f, 0.1f);
            twin.Trail.Clear();
            twin.Trail.time = s.LineTrailSeconds;
            twin.Trail.widthMultiplier = line.Trail.widthMultiplier * 0.75f;
            SetLineColor(twin, 0f);
            twin.Trail.emitting = true;
        }

        // Every frame: each head flies by its shape; it fades in, near the camera and inside NoDesert boxes.
        // When its life ends the head stops drawing and the tail runs out; then the line goes back to the pool.
        private void FlyLines(float deltaTime)
        {
            if (_windLines.Count == 0) return;
            SandDustSettings s = _settings;
            Vector3 dir = WindDirection(out float _);
            Vector3 side = new Vector3(-dir.z, 0f, dir.x);
            Vector3 cameraPosition = _camera != null ? _camera.transform.position : CameraPosition;
            float nearSpan = Mathf.Max(0.01f, s.LineNearFade.y - s.LineNearFade.x);
            int inUse = 0;
            foreach (WindLine line in _windLines)
            {
                if (!line.InUse) continue;
                if (line.Flying)
                {
                    line.Age += deltaTime;
                    if (line.Age >= line.Life)
                    {
                        line.Flying = false;
                        line.Trail.emitting = false;
                        line.FreeAt = Time.time + line.Trail.time + 0.1f;
                    }
                    else
                    {
                        line.Head.position += SandDustRules.LineVelocity(line.Shape, line.Age, dir, side, Gust) * deltaTime;
                    }
                }
                else if (Time.time >= line.FreeAt)
                {
                    line.InUse = false;
                    line.Trail.Clear();
                    continue;
                }
                inUse++;

                Vector3 head = line.Head.position;
                float near = Mathf.Clamp01(((head - cameraPosition).magnitude - s.LineNearFade.x) / nearSpan);
                float open = 1f - SandDustRules.BlockWeight(s.Zones, head);
                if (s.LightTest && Time.time >= line.NextCover)
                {
                    line.NextCover = Time.time + 0.2f; // a line flying in under a roof fades away
                    line.CoverTarget = Physics.Raycast(head, Vector3.up, s.SkyRayLength, s.LightBlockers, QueryTriggerInteraction.Ignore) ? 1f : 0f;
                }
                else if (!s.LightTest) line.CoverTarget = 0f;
                line.Cover = Mathf.MoveTowards(line.Cover, line.CoverTarget, deltaTime * 4f);
                SetLineColor(line, line.Shape.Alpha * Mathf.Clamp01(line.Age / LineFadeIn) * near * open * (1f - line.Cover));
            }
            LineCount = inUse;
        }

        // The whole trail's colour: the line colour, moon-tinted and weaker at night, times the fades.
        private void SetLineColor(WindLine line, float alpha)
        {
            SandDustSettings s = _settings;
            float n = Night;
            Color moon = Color.Lerp(Color.white, s.WindNightTint, n);
            Color c = s.LineColor;
            _lineBlock.SetColor(BaseColorId, new Color(c.r * moon.r, c.g * moon.g, c.b * moon.b, alpha * Mathf.Lerp(1f, s.LineNight, n)));
            line.Trail.SetPropertyBlock(_lineBlock);
        }

        // ---------------------------------------------------------------- gusts

        private void StepGust(float deltaTime)
        {
            SandDustSettings s = _settings;
            if (!s.Gusts)
            {
                Gust = Mathf.Max(0f, Gust - deltaTime);
                _gustClock = 0f;
                return;
            }
            _gustClock += deltaTime;
            float t = _gustClock - _nextGust;
            if (t >= s.GustRise + s.GustHold + s.GustFall)
            {
                _gustClock = 0f;
                _nextGust = Random.Range(s.GustEvery.x, s.GustEvery.y);
                Gust = 0f;
                return;
            }
            Gust = SandDustRules.GustShape(t, s.GustRise, s.GustHold, s.GustFall);
        }

        /// <summary>Starts a gust now (SO_SandDust inspector button, for tuning).</summary>
        public void GustNow()
        {
            _gustClock = 0f;
            _nextGust = 0f;
        }

        // The desert wind on the ground plane, normalised, and its speed.
        private Vector3 WindDirection(out float speed)
        {
            Vector3 wind = _settings.OutdoorSand.Wind;
            wind.y = 0f;
            speed = wind.magnitude;
            return speed > 0.001f ? wind / speed : Vector3.right;
        }

        // The ground under a spot, from high above the camera. Streaks also need sand: the terrain, a sand-named object or a sandy zone.
        private bool GroundAt(float x, float z, float cameraHeight, out RaycastHit hit, bool sandOnly)
        {
            var from = new Vector3(x, cameraHeight + 20f, z);
            if (!Physics.Raycast(from, Vector3.down, out hit, 80f, _settings.GroundLayers, QueryTriggerInteraction.Ignore)) return false;
            if (!sandOnly) return true;
            return hit.collider is TerrainCollider || SandByName(hit.collider) || SandDustRules.InSandyZone(_settings.Zones, hit.point);
        }

        // Sahra always; guards and talking characters when NpcPuffs is on. Only adds FootstepDust, changes nothing else.
        private void ScanCharacters()
        {
            if (Time.time < _nextScan) return;
            _nextScan = Time.time + ScanSeconds;
            if (_player == null) _player = FindAnyObjectByType<PlayerMovement>();
            if (_puffs == null) return;
            if (_player != null) FootstepDust.Attach(_player.gameObject);
            if (!_settings.NpcPuffs) return;
            foreach (TalkableNPC npc in FindObjectsByType<TalkableNPC>(FindObjectsSortMode.None)) FootstepDust.Attach(npc.gameObject);
            foreach (GuardAI guard in FindObjectsByType<GuardAI>(FindObjectsSortMode.None)) FootstepDust.Attach(guard.gameObject);
        }

        private void UpdateDebugView()
        {
            if (_settings.ShowDebug && _debugView == null) _debugView = gameObject.AddComponent<SandDustDebugView>();
            else if (!_settings.ShowDebug && _debugView != null)
            {
                Destroy(_debugView);
                _debugView = null;
            }
        }

        // ---------------------------------------------------------------- footstep dust

        /// <summary>A foot landed at this point (FootstepDust). Raises dust when the ground under it is sand and outside the palace.</summary>
        public void Puff(Vector3 foot, Vector3 moveDirection, float speed)
        {
            if (!PuffsAllowed) return;
            SandDustSettings s = _settings;
            if (!Physics.Raycast(foot + Vector3.up * 0.35f, Vector3.down, out RaycastHit hit, 0.9f, s.GroundLayers, QueryTriggerInteraction.Ignore))
            {
                LastStep = "no ground under the foot";
                return;
            }
            if (!SandDustRules.PuffAllowedAt(s.Zones, hit.point))
            {
                LastStep = "inside a no-desert box: " + hit.collider.name;
                return;
            }
            if (!IsSand(hit, out string why))
            {
                LastStep = "not sand: " + hit.collider.name;
                return;
            }
            LastStep = "sand (" + why + "): " + hit.collider.name;

            bool run = speed >= s.RunSpeed;
            float spread = run ? 1.4f : 1f;
            float grow = run ? 1.25f : 1f;
            float pace = Mathf.Clamp01(speed / 5.6f);
            Color shade = SandDustRules.PuffTint(LightNow(hit.point + Vector3.up * 0.3f), s.ShadeTint); // in shade: like the shaded ground
            Color color = Color.Lerp(s.PuffDay, s.PuffNight, Night);
            color = new Color(color.r * shade.r, color.g * shade.g, color.b * shade.b, color.a);
            int puffs = run ? s.PuffsRun : s.PuffsWalk;
            for (int i = 0; i < puffs; i++)
            {
                float angle = Random.Range(0f, 2f * Mathf.PI);
                Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float size = Random.Range(s.PuffSize.x, s.PuffSize.y) * grow;
                bool plume = run && (i % 2 == 0);
                size *= plume ? 1.32f : 0.88f;
                float life = Random.Range(s.PuffLife.x, s.PuffLife.y) * (plume ? 1.15f : 0.68f);
                Vector3 drift = Vector3.ClampMagnitude(s.OutdoorSand.Wind, 1f) * (plume ? 0.28f : 0.05f);
                float drawnStart = size * s.PuffGrowth * 0.45f;
                float drawnEnd = size * s.PuffGrowth;
                // The puff spreads a little (the preview's quick burst, spread over its life) and its centre rises as fast as
                // its growing lower edge would sink, so the soft cloud sits on the sand and is never cut by the ground.
                float spreadSpeed = Random.Range(0.25f, 0.6f) * spread / (2.5f * life);
                float lift = PuffSit * (drawnEnd - drawnStart) / life + Random.Range(0.03f, 0.08f);
                var emit = new ParticleSystem.EmitParams
                {
                    position = hit.point + outward * (Mathf.Sqrt(Random.value) * 0.06f) + Vector3.up * (0.02f + PuffSit * drawnStart),
                    velocity = outward * spreadSpeed + drift - moveDirection * (pace * (plume ? 0.47f : 0.24f))
                        + Vector3.up * (lift + (plume ? 0.13f : 0f)),
                    startSize = size,
                    startLifetime = life,
                    startColor = new Color(color.r, color.g, color.b, color.a * (plume ? 0.48f : 0.72f)),
                    rotation = _puffsAreToon ? Random.Range(-38f, 38f) : Random.Range(0f, 360f),
                };
                _puffs.Emit(emit, 1);
            }

            int grains = run ? s.GrainsRun : s.GrainsWalk;
            float dim = Mathf.Lerp(1f, 0.5f, Night);
            Color grainColor = new Color(s.GrainColor.r * dim * shade.r, s.GrainColor.g * dim * shade.g, s.GrainColor.b * dim * shade.b, s.GrainColor.a);
            for (int i = 0; i < grains; i++)
            {
                float angle = Random.Range(0f, 2f * Mathf.PI);
                float kick = Random.Range(0.6f, 1.2f);
                var emit = new ParticleSystem.EmitParams
                {
                    position = hit.point + Vector3.up * 0.03f,
                    velocity = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (kick * 0.5f) - moveDirection * (kick * 0.5f) + Vector3.up * Random.Range(0.8f, 1.6f),
                    startSize = Random.Range(s.GrainSizeCm.x, s.GrainSizeCm.y) * 0.01f,
                    startLifetime = Random.Range(s.GrainLife.x, s.GrainLife.y),
                    startColor = grainColor,
                };
                _grains.Emit(emit, 1);
            }
        }

        private bool IsSand(RaycastHit hit, out string why)
        {
            SandDustSettings s = _settings;
            if (SandDustRules.InSandyZone(s.Zones, hit.point))
            {
                why = "sandy zone";
                return true;
            }
            if (hit.collider is TerrainCollider terrainCollider)
            {
                why = "terrain";
                return s.TerrainIsSand && TerrainIsSandAt(terrainCollider, hit.point);
            }
            why = "name";
            return SandByName(hit.collider);
        }

        // The object or one of its two parents is named "Sand", "Dune", "Dust" ... (cached per collider).
        private bool SandByName(Collider collider)
        {
            if (collider == null) return false;
            if (_sandByCollider.TryGetValue(collider, out bool sand)) return sand;
            if (_sandByCollider.Count > 512) _sandByCollider.Clear();
            Transform t = collider.transform;
            for (int i = 0; i < 3 && t != null && !sand; i++, t = t.parent) sand = SandDustRules.HasWord(t.name, _settings.SandWords);
            _sandByCollider[collider] = sand;
            return sand;
        }

        // The strongest painted layer under the foot; sand unless its name says rock, grass, road ...
        private bool TerrainIsSandAt(TerrainCollider terrainCollider, Vector3 point)
        {
            var terrain = terrainCollider.GetComponent<Terrain>();
            TerrainData data = terrain != null ? terrain.terrainData : terrainCollider.terrainData;
            if (data == null || data.alphamapLayers <= 0 || data.alphamapWidth <= 0 || data.alphamapHeight <= 0) return true;
            if (!_terrainLayerNames.TryGetValue(data, out string[] names))
            {
                TerrainLayer[] layers = data.terrainLayers;
                names = new string[layers != null ? layers.Length : 0];
                for (int i = 0; i < names.Length; i++) names[i] = layers[i] != null ? layers[i].name : "";
                _terrainLayerNames[data] = names;
            }
            Vector3 origin = terrain != null ? terrain.GetPosition() : terrainCollider.transform.position;
            Vector3 size = data.size;
            if (size.x <= 0f || size.z <= 0f) return true;
            int x = Mathf.Clamp(Mathf.RoundToInt((point.x - origin.x) / size.x * (data.alphamapWidth - 1)), 0, data.alphamapWidth - 1);
            int z = Mathf.Clamp(Mathf.RoundToInt((point.z - origin.z) / size.z * (data.alphamapHeight - 1)), 0, data.alphamapHeight - 1);
            float[,,] mix = data.GetAlphamaps(x, z, 1, 1);
            int best = 0;
            for (int i = 1; i < mix.GetLength(2); i++)
            {
                if (mix[0, 0, i] > mix[0, 0, best]) best = i;
            }
            return best >= names.Length || !SandDustRules.HasWord(names[best], _settings.NotSandWords);
        }
    }
}
