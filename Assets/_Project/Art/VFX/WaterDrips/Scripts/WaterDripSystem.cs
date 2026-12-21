// AI-assisted: Claude, 17.12.2026 (v2 the same day: smaller drops, thinner rings, dim in shade), water dripping from Sahra after she leaves water (Genshin look, approved in the preview "Sudan çıkış damlaları önizlemesi"): drops hang at the hem, the hair tips, the sleeve ends and the hands, fall and splash in rings; ripples while she wades. Made from code when the scene loads, so the scene file does not change (Kayra's VFX task). Reviewed by: pending.
// AI-assisted: Codex, 17.12.2026, mesh droplets and broken ripple crests. Review pending.
using System.Collections;
using System.Collections.Generic;
using Ashes.Core;
using Ashes.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Ashes.VFX
{
    /// <summary>
    /// Made at runtime in the scenes listed in Resources/SO_WaterDrips (the Palace); nothing is saved in the scene.
    /// - Water: every flat object named "Water" or "Water (n)" is a water surface. Sahra is in water when her feet are
    ///   under one (at most Max Depth) with nothing solid between her feet and the surface.
    /// - Drip points: the end bones of Sahra's active outfit (VRoid J_Sec_..._end: skirt, hair, sleeves) and her middle
    ///   fingers. Every point that goes under the water gets wet; once it is out, it drips, slowing until it is dry.
    /// - Drops hang at their point for a moment, growing, then fall; where they land they make a ring (two on the ground,
    ///   one bigger on water) and two or three tiny drops bounce up. While Sahra wades she leaves ripples.
    /// Drawn with the pack's TFD_Dust_01A shader in normal blend and two pictures made by code (a teardrop, a ring),
    /// moon-tinted at night. "Soak Sahra now" in SO_WaterDrips makes her dripping wet for testing.
    /// </summary>
    [DefaultExecutionOrder(600)]
    public class WaterDripSystem : MonoBehaviour
    {
        private const int MaxDrops = 300;
        private const float NightFadeSeconds = 4f;   // DayNightManager's light fade
        private const float ScanSeconds = 1f;
        private const float NearWaterMargin = 3f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static bool _warnedNoSettings;

        /// <summary>The running system in the loaded scene, or null.</summary>
        public static WaterDripSystem Instance { get; private set; }

        public WaterDripSettings Settings => _settings;

        /// <summary>0 by day, 1 at night (fades over 4 s).</summary>
        public float Night => Mathf.Max(0f, _night);

        /// <summary>For the debug view.</summary>
        public int WaterCount => _waters.Count;
        public bool InWater { get; private set; }
        public float WaterDepth { get; private set; }
        public int DropCount => _dropCount;
        public int WetPoints { get; private set; }
        public int PointCount => _points.Count;
        public string BodyName { get; private set; } = "-";

        private struct Water
        {
            public Matrix4x4 ToLocal;
            public Vector3 MeshCenter;
            public Vector3 MeshSize;
            public Bounds World;
            public float Surface;
        }

        private sealed class DripPoint
        {
            public Transform Bone;
            public DripKind Kind;
            public Vector3 Position;
            public Vector3 Velocity;
            public bool Wet;
            public bool Under;
            public float SinceOut;
            public float Debt;
        }

        private struct Drop
        {
            public DripPoint From;
            public Vector3 Offset;
            public float Hang;
            public float Hang0;
            public Vector3 Position;
            public Vector3 Velocity;
            public float Width;
            public float Alpha;
            public float Floor;
            public bool OnWater;
            public float Age;
        }

        private WaterDripSettings _settings;
        private ParticleSystem _dropSystem;
        private ParticleSystem _splashDrops;
        private ParticleSystem _rings;
        private Material _dropMaterial;
        private Mesh _bead;
        private Material _ringMaterial;
        private Texture2D _dropTexture;
        private Texture2D _ringTexture;
        private readonly List<Water> _waters = new List<Water>();
        private readonly List<DripPoint> _points = new List<DripPoint>();
        private readonly int[] _kindCount = new int[5];
        private readonly Drop[] _drops = new Drop[MaxDrops];
        private readonly ParticleSystem.Particle[] _particles = new ParticleSystem.Particle[MaxDrops];
        private readonly RaycastHit[] _hits = new RaycastHit[8];
        private int _dropCount;
        // AI-assisted: Codex, 20.12.2026, share wading contacts with audio. Reviewer pending.
        private Transform _player;
        private Ashes.Audio.Footsteps _steps;
        private Animator _body;
        private float _night = -1f;   // below 0: take the current phase at once
        private float _nextScan;
        private Vector3 _lastFeet;
        private float _rippleClock;
        private Vector3 _cameraVelocity;
        private Vector3 _lastCamera;
        private bool _hasCamera;
        private WaterDripDebugView _debugView;
        private float _light = 1f;          // light at Sahra, eased (1 = sun)
        private float _lightTarget = 1f;
        private float _nextLight;
        private Light _sun;
        private float _nextSunScan;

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
            WaterDripSettings settings = Resources.Load<WaterDripSettings>(WaterDripSettings.ResourceName);
            if (settings == null)
            {
                if (!_warnedNoSettings) Debug.LogWarning("[Ashes VFX] No Resources/SO_WaterDrips: run Ashes > VFX > Water Drips > Settings once. No water drips.");
                _warnedNoSettings = true;
                return;
            }
            if (!settings.ForScene(scene.name)) return;
            var go = new GameObject("VFX_WaterDrips");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<WaterDripSystem>();
        }

        private void Awake()
        {
            Instance = this;
            _settings = Resources.Load<WaterDripSettings>(WaterDripSettings.ResourceName);
            // An asset from before v2 that the editor has not upgraded yet (a build made from an old file): new look in memory.
            if (_settings != null && _settings.LookVersion < WaterDripSettings.CurrentLookVersion) _settings.ApplyNewLook();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_dropMaterial != null) Destroy(_dropMaterial);
            if (_ringMaterial != null) Destroy(_ringMaterial);
            if (_dropTexture != null) Destroy(_dropTexture);
            if (_bead != null) Destroy(_bead);
            if (_ringTexture != null) Destroy(_ringTexture);
        }

        private IEnumerator Start()
        {
            if (_settings == null) yield break;
            Build();
            yield return null; // the scene's own Start calls run first
            FindWaters();
            FindBody();
        }

        private void Build()
        {
            WaterDripSettings s = _settings;
            if (s.ShaderMaterial == null)
            {
                Debug.LogWarning("[Ashes VFX] SO_WaterDrips has no Shader Material (TFD_Dust_01A from Toon Deserted Temples): no water drips.");
                return;
            }

            Shader glass = Resources.Load<Shader>("AshesWaterBead");
            if (glass != null && glass.isSupported)
            {
                _bead = MakeBead();
                _dropMaterial = new Material(glass) { name = "Moonlit water" };
            }
            else
            {
                _dropTexture = MakeDropTexture();
                _dropMaterial = AlphaCopy(s.ShaderMaterial, "water drops", _dropTexture);
            }
            _ringTexture = MakeRingTexture();
            _ringMaterial = AlphaCopy(s.ShaderMaterial, "water rings", _ringTexture);

            // Drops: placed by this script every frame (hang, fall, land), drawn as upright teardrops.
            _dropSystem = MakeSystem("Water drops", _dropMaterial, MaxDrops, out ParticleSystemRenderer dropRenderer);
            ParticleSystem.MainModule dropMain = _dropSystem.main;
            dropMain.startSize3D = true;
            dropRenderer.minParticleSize = s.MinScreenSize;
            dropRenderer.maxParticleSize = 0.25f;
            ConfigureBeads(dropRenderer);

            // Tiny drops that bounce up from a splash: thrown up and they die when they are back on the ground.
            _splashDrops = MakeSystem("Splash drops", _dropMaterial, 200, out ParticleSystemRenderer splashRenderer);
            ParticleSystem.MainModule splashMain = _splashDrops.main;
            splashMain.startSize3D = true;
            splashMain.gravityModifier = 1f;
            ParticleSystem.ColorOverLifetimeModule splashColor = _splashDrops.colorOverLifetime;
            splashColor.enabled = true;
            splashColor.color = new ParticleSystem.MinMaxGradient(AlphaGradient(new[] { 0f, 0.7f, 1f }, new[] { 1f, 1f, 0.3f }));
            splashRenderer.maxParticleSize = 0.05f;
            ConfigureBeads(splashRenderer);

            // Rings lying flat where drops land and around Sahra's legs while she wades.
            _rings = MakeSystem("Water rings", _ringMaterial, 300, out ParticleSystemRenderer ringRenderer);
            ringRenderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            ringRenderer.maxParticleSize = 4f;
            var growth = new Keyframe[11];
            for (int i = 0; i <= 10; i++) growth[i] = new Keyframe(i / 10f, WaterDripRules.RingGrowth(i / 10f));
            ParticleSystem.SizeOverLifetimeModule ringSize = _rings.sizeOverLifetime;
            ringSize.enabled = true;
            ringSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(growth));
            ParticleSystem.ColorOverLifetimeModule ringColor = _rings.colorOverLifetime;
            ringColor.enabled = true;
            var fadeTimes = new[] { 0f, 0.2f, 0.4f, 0.6f, 0.8f, 1f };
            var fade = new float[fadeTimes.Length];
            for (int i = 0; i < fade.Length; i++) fade[i] = WaterDripRules.RingFade(fadeTimes[i]);
            ringColor.color = new ParticleSystem.MinMaxGradient(AlphaGradient(fadeTimes, fade));
        }

        // The pack material switched from added light to normal blend, with a picture made by code. Only numbers and the
        // texture change, no shader keywords, so the shader variant the pack material already uses draws it in builds too.
        private static Material AlphaCopy(Material source, string label, Texture texture)
        {
            var material = new Material(source) { name = source.name + " (" + label + ")" };
            SetFloat(material, "_Blend", 0f); // URP particles: 0 = Alpha
            SetFloat(material, "_SrcBlend", (float)BlendMode.SrcAlpha);
            SetFloat(material, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            SetFloat(material, "_SrcBlendAlpha", (float)BlendMode.One);
            SetFloat(material, "_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            SetFloat(material, "_ZWrite", 0f);
            if (material.HasProperty(BaseMapId)) material.SetTexture(BaseMapId, texture);
            if (material.HasProperty(MainTexId)) material.SetTexture(MainTexId, texture);
            SetTint(material, Color.white);
            return material;
        }

        // GLSL-style smoothstep (Mathf.SmoothStep is an interpolation, not this).
        private void ConfigureBeads(ParticleSystemRenderer renderer)
        {
            if (_bead == null) return;
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = _bead;
            renderer.alignment = ParticleSystemRenderSpace.World;
        }

        // A shared, slightly top-heavy taper with smooth normals. No per-drop GameObjects.
        private static Mesh MakeBead()
        {
            const int sides = 10, bands = 8;
            var vertices = new Vector3[sides * (bands + 1)];
            var normals = new Vector3[vertices.Length];
            var indices = new int[sides * (bands - 1) * 6];
            int k = 0;
            for (int j = 0; j <= bands; j++)
            {
                float angle = Mathf.PI * j / bands;
                float y = Mathf.Cos(angle), radius = Mathf.Sin(angle);
                float taper = 1f - 0.22f * y;
                for (int i = 0; i < sides; i++)
                {
                    float phi = 2f * Mathf.PI * i / sides;
                    Vector3 radial = new Vector3(Mathf.Cos(phi), 0f, Mathf.Sin(phi));
                    int v = j * sides + i;
                    vertices[v] = 0.5f * (Vector3.up * y + radial * (radius * taper));
                    normals[v] = (radial * radius + Vector3.up * (y * taper + 0.22f * radius * radius)).normalized;
                    if (j == bands) continue;
                    int next = j * sides + (i + 1) % sides;
                    if (j > 0)
                    {
                        indices[k++] = v;
                        indices[k++] = next;
                        indices[k++] = v + sides;
                    }
                    if (j < bands - 1)
                    {
                        indices[k++] = next;
                        indices[k++] = next + sides;
                        indices[k++] = v + sides;
                    }
                }
            }
            return new Mesh { name = "Water bead", vertices = vertices, normals = normals, triangles = indices };
        }

        private static float Smooth(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        // The preview's teardrop: round end at the bottom, thin tail up, white inside turning deeper blue at the rim, a
        // glint up-left of the round end, a faint glow around it. Multiplied by Drop Color in the shader. 64 x 128.
        private static Texture2D MakeDropTexture()
        {
            const int width = 64;
            const int height = 128;
            const float headY = 40f;
            const float radius = 22f;
            const float tipY = 122f;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                name = "WaterDrip_Drop",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f - width * 0.5f;
                    float py = y + 0.5f;
                    float d;
                    if (py <= headY)
                    {
                        d = Mathf.Sqrt(px * px + (py - headY) * (py - headY)) - radius;
                    }
                    else
                    {
                        float k = Mathf.Clamp01((tipY - py) / (tipY - headY));
                        d = Mathf.Max(Mathf.Abs(px) - radius * Mathf.Pow(k, 0.75f), py - tipY);
                    }
                    float inside = Mathf.Clamp01(0.5f - d);
                    float glow = d > 0f ? 0.18f * Mathf.Clamp01(1f - d / 2.5f) : 0f;
                    float shape = Mathf.Max(inside, glow);
                    float rim = Mathf.Clamp01(1f + d / (radius * 0.9f));
                    float edge = rim * rim;
                    float gx = px + 0.32f * radius;
                    float gy = py - (headY + 0.36f * radius);
                    float glint = 1f - Smooth(0.18f * radius, 0.34f * radius + 0.6f, Mathf.Sqrt(gx * gx + gy * gy));
                    float r = Mathf.Lerp(Mathf.Lerp(1f, 0.36f, edge), 1f, glint);
                    float g = Mathf.Lerp(Mathf.Lerp(1f, 0.66f, edge), 1f, glint);
                    float b = Mathf.Lerp(Mathf.Lerp(1f, 0.92f, edge), 1f, glint);
                    float a = Mathf.Max(shape * Mathf.Lerp(0.5f, 1f, rim), glint * shape);
                    pixels[y * width + x] = new Color32((byte)(r * 255f), (byte)(g * 255f), (byte)(b * 255f), (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        // A lit crescent and a weaker returning wave, rotated independently at each impact.
        private static Texture2D MakeRingTexture()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "WaterDrip_Ring",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);
                    float wave = r + 0.012f * Mathf.Sin(5f * angle) + 0.009f * Mathf.Sin(9f * angle);
                    float sheen = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle)), 3f);
                    float crest = WaterDripRules.RingAlpha(wave) * (0.27f + 0.73f * sheen);
                    float echo = WaterDripRules.RingAlpha(wave * 1.32f) * (0.42f - 0.32f * sheen);
                    pixels[y * size + x] = new Color(0.72f + 0.28f * sheen, 0.92f, 1f, crest + echo);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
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
            main.startSize = 0.05f;
            main.gravityModifier = 0f;
            main.maxParticles = maxParticles;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false; // every particle is placed by this script
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;

            particleRenderer = go.GetComponent<ParticleSystemRenderer>();
            if (particleRenderer == null) particleRenderer = go.AddComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleRenderer.sharedMaterial = material;
            particleRenderer.sortMode = ParticleSystemSortMode.Distance;
            particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
            particleRenderer.receiveShadows = false;
            particleRenderer.lightProbeUsage = LightProbeUsage.Off;
            particleRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

            go.SetActive(true);
            ps.Play();
            return ps;
        }

        private static Gradient AlphaGradient(float[] times, float[] alphas)
        {
            var keys = new GradientAlphaKey[times.Length];
            for (int i = 0; i < times.Length; i++) keys[i] = new GradientAlphaKey(alphas[i], times[i]);
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, keys);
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

        // ---------------------------------------------------------------- the water and Sahra

        // Every flat object named "Water" / "Water (n)" in the scene, once (the water does not move).
        private void FindWaters()
        {
            _waters.Clear();
            foreach (MeshRenderer surface in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!WaterDripRules.IsWaterName(surface.name, _settings.WaterNames)) continue;
                Bounds world = surface.bounds;
                if (world.size.y > 0.3f) continue; // a flat surface, not a fountain
                MeshFilter filter = surface.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                Bounds local = filter.sharedMesh.bounds;
                _waters.Add(new Water
                {
                    ToLocal = surface.transform.worldToLocalMatrix,
                    MeshCenter = local.center,
                    MeshSize = local.size,
                    World = world,
                    Surface = world.center.y,
                });
            }
            Debug.Log("[Ashes VFX] Water drips: " + _waters.Count + " water surfaces found.");
        }

        // Sahra's active outfit (her outfits are separate bodies) and its drip points; again when she changes clothes.
        private void FindBody()
        {
            if (_player == null)
            {
                PlayerMovement player = FindAnyObjectByType<PlayerMovement>();
                if (player != null) _player = player.transform;
            }
            if (_player == null) return;
            Animator body = _player.GetComponentInChildren<Animator>();
            if (body == _body && (_points.Count > 0 || body == null)) return;
            _body = body;
            _points.Clear();
            System.Array.Clear(_kindCount, 0, _kindCount.Length);
            BodyName = body != null ? body.name : "-";
            if (body == null) return;

            WaterDripSettings s = _settings;
            foreach (Transform bone in body.GetComponentsInChildren<Transform>(true))
            {
                DripKind kind = WaterDripRules.KindOf(bone.name, s.HemWords, s.HairWords, s.SleeveWords);
                if (kind != DripKind.None) AddPoint(bone, kind);
            }
            if (body.isHuman)
            {
                // The middle finger tips, or the hands when the model has no finger bones.
                Transform left = body.GetBoneTransform(HumanBodyBones.LeftMiddleDistal);
                if (left == null) left = body.GetBoneTransform(HumanBodyBones.LeftHand);
                Transform right = body.GetBoneTransform(HumanBodyBones.RightMiddleDistal);
                if (right == null) right = body.GetBoneTransform(HumanBodyBones.RightHand);
                AddPoint(left, DripKind.Hand);
                AddPoint(right, DripKind.Hand);
                if (_kindCount[(int)DripKind.Hem] == 0)
                {
                    // An outfit without a skirt: the feet drip instead of the hem.
                    AddPoint(body.GetBoneTransform(HumanBodyBones.LeftFoot), DripKind.Hem);
                    AddPoint(body.GetBoneTransform(HumanBodyBones.RightFoot), DripKind.Hem);
                }
            }
            Debug.Log("[Ashes VFX] Water drips on " + body.name + ": " + _kindCount[(int)DripKind.Hem] + " hem, " + _kindCount[(int)DripKind.Hair] + " hair, "
                      + _kindCount[(int)DripKind.Sleeve] + " sleeve, " + _kindCount[(int)DripKind.Hand] + " hand points.");
        }

        private void AddPoint(Transform bone, DripKind kind)
        {
            if (bone == null) return;
            _points.Add(new DripPoint { Bone = bone, Kind = kind, Position = bone.position, Debt = Random.value });
            _kindCount[(int)kind]++;
        }

        /// <summary>Makes Sahra dripping wet everywhere, as if she just came out of deep water (SO_WaterDrips button, story moments).</summary>
        public void Soak()
        {
            FindBody();
            foreach (DripPoint point in _points)
            {
                point.Wet = true;
                point.Under = false;
                point.SinceOut = 0f;
                point.Debt = Random.value;
            }
        }

        private bool NearWater(Vector3 point)
        {
            foreach (Water water in _waters)
            {
                Bounds near = water.World;
                near.Expand(new Vector3(NearWaterMargin * 2f, (_settings.MaxDepth + NearWaterMargin) * 2f, NearWaterMargin * 2f));
                if (near.Contains(point)) return true;
            }
            return false;
        }

        private static bool Over(Water water, Vector3 point)
        {
            if (point.x < water.World.min.x || point.x > water.World.max.x || point.z < water.World.min.z || point.z > water.World.max.z) return false;
            return WaterDripRules.InsideFlat(water.ToLocal.MultiplyPoint3x4(point), water.MeshCenter, water.MeshSize);
        }

        // The water Sahra's feet are in: the nearest surface above them (at most Max Depth) with nothing solid in between.
        private bool FeetInWater(Vector3 feet, out float surface)
        {
            surface = 0f;
            float best = float.MaxValue;
            foreach (Water water in _waters)
            {
                float depth = water.Surface - feet.y;
                if (depth <= 0f || depth > _settings.MaxDepth || depth >= best || !Over(water, feet)) continue;
                if (Blocked(feet + Vector3.up * 0.1f, Vector3.up, depth - 0.1f)) continue; // a floor between: she is under the pool, not in it
                best = depth;
                surface = water.Surface;
            }
            return best < float.MaxValue;
        }

        // The highest water surface under a falling drop and above the ground it would hit.
        private bool WaterBelow(Vector3 from, float ground, out float surface)
        {
            surface = ground;
            bool found = false;
            foreach (Water water in _waters)
            {
                if (water.Surface > from.y + 0.02f || water.Surface <= surface || !Over(water, from)) continue;
                surface = water.Surface;
                found = true;
            }
            return found;
        }

        // A solid hit along a ray, Sahra herself left out.
        private bool Blocked(Vector3 from, Vector3 direction, float distance)
        {
            if (distance <= 0f) return false;
            int count = Physics.RaycastNonAlloc(from, direction, _hits, distance, _settings.GroundLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!IsSahra(_hits[i].collider)) return true;
            }
            return false;
        }

        private bool IsSahra(Collider collider)
        {
            return collider == null || collider is CharacterController || (_player != null && collider.transform.IsChildOf(_player));
        }

        // Where a drop falling from here lands: the ground, or a water surface over it.
        private float FloorBelow(Vector3 from, out bool onWater)
        {
            float floor = from.y - 8f;
            float nearest = float.MaxValue;
            int count = Physics.RaycastNonAlloc(from + Vector3.up * 0.05f, Vector3.down, _hits, 8.05f, _settings.GroundLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (IsSahra(_hits[i].collider) || _hits[i].distance >= nearest) continue;
                nearest = _hits[i].distance;
                floor = _hits[i].point.y;
            }
            onWater = WaterBelow(from, floor, out float surface);
            return onWater ? surface : floor;
        }

        // ---------------------------------------------------------------- every frame

        private void LateUpdate()
        {
            if (_settings == null || _dropSystem == null) return;
            float dt = Time.deltaTime;
            StepNight(dt);
            TrackCamera(dt);
            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + ScanSeconds;
                FindBody();
                UpdateDebugView();
                _dropSystem.GetComponent<ParticleSystemRenderer>().minParticleSize = _settings.MinScreenSize;
            }
            if (dt > 0f)
            {
                StepPoints(dt);
                StepDrops(dt);
            }
            WriteDrops();
        }

        private void StepNight(float dt)
        {
            bool night = false;
            GameManager game = GameManager.Instance;
            if (game != null && game.Flow != null && game.Flow.IsRunning) night = game.Flow.Phase != DayPhase.Day;
            float target = night ? 1f : 0f;
            _night = _night < 0f ? target : Mathf.MoveTowards(_night, target, dt / NightFadeSeconds);
            float n = Night;
            Color moon = Color.Lerp(Color.white, _settings.NightTint, n) * Mathf.Lerp(1f, _settings.NightBrightness, n);
            StepLight(dt);
            Color shade = WaterDripRules.LightTint(_light, _settings.ShadeTint);
            var tint = new Color(moon.r * shade.r, moon.g * shade.g, moon.b * shade.b, 1f);
            SetTint(_dropMaterial, tint);
            SetTint(_ringMaterial, tint);
        }

        // Five times a second: is Sahra in the sun, in shade or under a roof? The drops and rings follow in 0.3 s.
        private void StepLight(float dt)
        {
            WaterDripSettings s = _settings;
            if (!s.LightTest || _player == null) _lightTarget = 1f;
            else if (Time.unscaledTime >= _nextLight)
            {
                _nextLight = Time.unscaledTime + 0.2f;
                if (SunDirection(out Vector3 toSun))
                {
                    Vector3 chest = _player.position + Vector3.up * 1.2f; // starts inside her own collider, which a ray does not see
                    bool sunBlocked = Physics.Raycast(chest, toSun, 80f, s.LightBlockers, QueryTriggerInteraction.Ignore);
                    bool skyBlocked = sunBlocked && Physics.Raycast(chest, Vector3.up, 40f, s.LightBlockers, QueryTriggerInteraction.Ignore);
                    _lightTarget = WaterDripRules.LightLevel(sunBlocked, skyBlocked, s.ShadeLight, s.IndoorLight);
                }
                else _lightTarget = 1f;
            }
            _light = Mathf.MoveTowards(_light, _lightTarget, dt / 0.3f);
        }

        // Towards the sun: the scene's sun light (DayNightManager turns the same light into the moon at night).
        private bool SunDirection(out Vector3 toSun)
        {
            if ((_sun == null || !_sun.isActiveAndEnabled) && Time.unscaledTime >= _nextSunScan)
            {
                _nextSunScan = Time.unscaledTime + 2f;
                _sun = RenderSettings.sun;
                if (_sun == null || !_sun.isActiveAndEnabled)
                {
                    _sun = null;
                    foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    {
                        if (light.type != LightType.Directional || !light.isActiveAndEnabled) continue;
                        if (_sun == null || light.intensity > _sun.intensity) _sun = light;
                    }
                }
            }
            if (_sun == null || !_sun.isActiveAndEnabled)
            {
                toSun = Vector3.up;
                return false;
            }
            toSun = -_sun.transform.forward;
            return true;
        }

        // The camera's speed: a drop is stretched by how it moves on screen, and the camera follows Sahra.
        private void TrackCamera(float dt)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 position = cam.transform.position;
            if (_hasCamera && dt > 0f)
            {
                Vector3 velocity = (position - _lastCamera) / dt;
                if (velocity.sqrMagnitude > 400f) velocity = Vector3.zero; // a cut, not a move
                _cameraVelocity = Vector3.Lerp(_cameraVelocity, velocity, Mathf.Min(1f, dt * 12f));
            }
            _lastCamera = position;
            _hasCamera = true;
        }

        private void StepPoints(float dt)
        {
            WetPoints = 0;
            if (_player == null)
            {
                InWater = false;
                WaterDepth = 0f;
                return;
            }
            WaterDripSettings s = _settings;
            Vector3 feet = _player.position;
            float surface = 0f;
            InWater = _waters.Count > 0 && NearWater(feet) && FeetInWater(feet, out surface);
            WaterDepth = InWater ? surface - feet.y : 0f;
            if (InWater)
            {
                if (_steps == null || _steps.transform != _player) _player.TryGetComponent(out _steps);
                if (_steps != null) _steps.ReportWaterContact();
            }
            if (_points.Count == 0) return;

            // Ripples around her legs while she wades.
            Vector3 moved = feet - _lastFeet;
            moved.y = 0f;
            _lastFeet = feet;
            if (InWater && s.WadeRipples && moved.magnitude / dt > 0.3f)
            {
                _rippleClock -= dt;
                if (_rippleClock <= 0f)
                {
                    _rippleClock = s.RippleEvery;
                    Vector3 ahead = moved.normalized * 0.12f;
                    EmitRing(new Vector3(feet.x + ahead.x + Random.Range(-0.08f, 0.08f), surface, feet.z + ahead.z + Random.Range(-0.08f, 0.08f)),
                        Random.Range(s.RippleSize.x, s.RippleSize.y), s.RippleSeconds, s.RippleColor);
                }
            }

            foreach (DripPoint point in _points)
            {
                if (point.Bone == null) continue;
                Vector3 position = point.Bone.position;
                point.Velocity = (position - point.Position) / dt;
                point.Position = position;
                bool under = InWater && position.y < surface;
                if (under)
                {
                    point.Wet = true;
                    point.Under = true;
                    point.SinceOut = 0f;
                    continue;
                }
                point.Under = false;
                if (!point.Wet) continue;
                DripGroup group = s.GroupFor(point.Kind);
                point.SinceOut += dt;
                float rate = WaterDripRules.DripRate(group.Rate, _kindCount[(int)point.Kind], point.SinceOut, group.DrySeconds, s.DryCurve);
                if (rate <= 0f)
                {
                    if (point.SinceOut >= group.DrySeconds) point.Wet = false;
                    continue;
                }
                WetPoints++;
                point.Debt += rate * dt;
                while (point.Debt >= 1f)
                {
                    point.Debt -= 1f;
                    SpawnDrop(point);
                }
            }
        }

        private void SpawnDrop(DripPoint point)
        {
            if (_dropCount >= MaxDrops) return;
            WaterDripSettings s = _settings;
            Vector3 offset = new Vector3(Random.Range(-0.015f, 0.015f), Random.Range(-0.01f, 0.005f), Random.Range(-0.015f, 0.015f));
            float hang = Random.Range(s.HangSeconds.x, s.HangSeconds.y);
            _drops[_dropCount++] = new Drop
            {
                From = point,
                Offset = offset,
                Hang = hang,
                Hang0 = hang,
                Position = point.Position + offset,
                Width = Random.Range(s.DropWidthCm.x, s.DropWidthCm.y) * 0.01f,
                Alpha = s.DropColor.a * Random.Range(0.8f, 1f),
                Floor = float.NegativeInfinity,
            };
        }

        private void StepDrops(float dt)
        {
            for (int i = _dropCount - 1; i >= 0; i--)
            {
                ref Drop d = ref _drops[i];
                d.Age += dt;
                bool remove = d.Age > 4f;
                if (!remove && d.Hang > 0f)
                {
                    if (d.From == null || d.From.Under)
                    {
                        remove = true; // back under the water before it fell
                    }
                    else
                    {
                        d.Hang -= dt;
                        d.Position = d.From.Position + d.Offset;
                        if (d.Hang <= 0f) Release(ref d);
                    }
                }
                else if (!remove)
                {
                    d.Velocity.y -= 9.81f * dt;
                    float drag = 1f - 0.15f * dt;
                    d.Velocity.x *= drag;
                    d.Velocity.z *= drag;
                    d.Position += d.Velocity * dt;
                    if (d.Position.y <= d.Floor)
                    {
                        Splash(new Vector3(d.Position.x, d.Floor, d.Position.z), d.OnWater);
                        remove = true;
                    }
                }
                if (remove) _drops[i] = _drops[--_dropCount];
            }
        }

        // The drop lets go: it keeps most of the speed its point had (a swinging skirt throws it a little) and falls.
        private void Release(ref Drop d)
        {
            float keep = Random.Range(0.75f, 1f);
            Vector3 v = d.From.Velocity;
            if (v.sqrMagnitude > 100f) v = Vector3.zero; // over 10 m/s: a teleport or a cut, not a swing
            d.Velocity = new Vector3(v.x * keep + Random.Range(-0.05f, 0.05f), Mathf.Min(0f, v.y * keep) - Random.Range(0f, 0.1f), v.z * keep + Random.Range(-0.05f, 0.05f));
            d.Floor = FloorBelow(d.Position, out d.OnWater);
        }

        private void Splash(Vector3 at, bool onWater)
        {
            WaterDripSettings s = _settings;
            float size = Random.Range(s.RingSize.x, s.RingSize.y) * (onWater ? s.WaterRingScale : 1f);
            float life = s.RingSeconds * (onWater ? 1.5f : 1f);
            Color color = s.RingColor;
            if (onWater) color.a *= 0.8f;
            EmitRing(at, size, life, color);
            if (onWater) return;
            if (s.DoubleRing) EmitRing(at, size * 0.55f, life * 0.8f, new Color(color.r, color.g, color.b, color.a * 0.8f));

            int bounce = Random.Range(s.Bounce.x, s.Bounce.y + 1);
            for (int i = 0; i < bounce; i++)
            {
                float angle = Random.Range(0f, 2f * Mathf.PI);
                float sideways = Random.Range(0.25f, 0.6f);
                float up = Random.Range(0.6f, 1.1f);
                float width = Random.Range(0.01f, 0.016f);
                var emit = new ParticleSystem.EmitParams
                {
                    position = at + Vector3.up * 0.01f,
                    velocity = new Vector3(Mathf.Cos(angle) * sideways, up, Mathf.Sin(angle) * sideways),
                    startSize3D = new Vector3(width, width * (_bead != null ? 1.23f : 2f), width),
                    startLifetime = Mathf.Max(0.05f, WaterDripRules.FlightTime(up)),
                    startColor = new Color(s.DropColor.r, s.DropColor.g, s.DropColor.b, s.DropColor.a * 0.9f),
                };
                _splashDrops.Emit(emit, 1);
            }
        }

        private void EmitRing(Vector3 at, float size, float life, Color color)
        {
            var emit = new ParticleSystem.EmitParams
            {
                position = at + Vector3.up * 0.01f,
                startSize = size,
                rotation = Random.Range(0f, 360f),
                startLifetime = life,
                startColor = color,
            };
            _rings.Emit(emit, 1);
        }

        // Every frame the drops are written into their particle system: upright teardrops, round while they hang,
        // longer as they fall faster (as the camera sees it).
        private void WriteDrops()
        {
            Color c = _settings.DropColor;
            for (int i = 0; i < _dropCount; i++)
            {
                ref Drop d = ref _drops[i];
                bool hanging = d.Hang > 0f;
                float grow = hanging && d.Hang0 > 0f ? 0.35f + 0.65f * (1f - d.Hang / d.Hang0) : 1f;
                float width = d.Width * grow;
                float speed = hanging ? 0f : (d.Velocity - _cameraVelocity).magnitude;
                ParticleSystem.Particle p = _particles[i];
                p.position = d.Position;
                p.velocity = Vector3.zero;
                float stretch = WaterDripRules.DropStretch(speed);
                if (_bead != null) stretch = hanging ? 1f + 0.28f * grow : stretch - 0.8f;
                p.startSize3D = new Vector3(width, width * stretch, width);
                p.startColor = new Color(c.r, c.g, c.b, d.Alpha);
                if (_bead != null && !hanging && d.Velocity.sqrMagnitude > 0.001f)
                    p.rotation3D = Quaternion.FromToRotation(Vector3.down, d.Velocity).eulerAngles;
                else p.rotation3D = Vector3.zero;
                p.startLifetime = 2f;
                p.remainingLifetime = 1f;
                p.randomSeed = (uint)(i + 1);
                _particles[i] = p;
            }
            _dropSystem.SetParticles(_particles, _dropCount);
        }

        private void UpdateDebugView()
        {
            if (_settings.ShowDebug && _debugView == null) _debugView = gameObject.AddComponent<WaterDripDebugView>();
            else if (!_settings.ShowDebug && _debugView != null)
            {
                Destroy(_debugView);
                _debugView = null;
            }
        }
    }
}
