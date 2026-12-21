// AI-assisted: Codex, 20.12.2026, HUD marker for the current quest. Reviewed by pending.
// AI-assisted: Claude Code, 01.12.2026, Chapter 7 The Pyre (level-design §10): six soul embers in the ghost palace; each replays a line Sahra really said in its chapter and one piece of Zafir's confession from the fire; with the last one the night ends (no guards, no fail state, any order). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, the embers float, breathe and shed rising sparks (polish list C5 "update ember souls"). Reviewed by: pending.
using System.Collections;
using System.Linq;
using Ashes.Core;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>Plain rules for the soul embers (Edit Mode testable).</summary>
    public static class EmberRules
    {
        public const int Count = 6;
        public const int Chapter = 7;

        public static string Flag(int ember) => "ember_" + ember;

        /// <summary>The goal line while gathering: "Gather the six embers of her soul (2 / 6)".</summary>
        public static string Goal(int gathered) => "Gather the six embers of her soul (" + gathered + " / " + Count + ")";

        public static bool AllGathered(int gathered) => gathered >= Count;

        /// <summary>How far its light reaches (it lights the floor and walls around it).</summary>
        public const float LightRange = 6f;

        /// <summary>The core's colour, brighter than white so it blooms: a hot orange.</summary>
        public static readonly Color Hot = new Color(5f, 1.9f, 0.45f, 1f);
        public static readonly Color Warm = new Color(1f, 0.55f, 0.2f);

        /// <summary>The core's size as a share of its set size: it swells a little with each breath, 0.9..1.1.</summary>
        public static float Pulse(float time) => 1f + 0.1f * Mathf.Sin(time * 2.2f);

        /// <summary>Height above its place: a slow float of 12 cm up and down.</summary>
        public static float Bob(float time) => Mathf.Sin(time * 1.6f) * 0.12f;

        /// <summary>Its light as a share of the set intensity: a slow breath with a little flicker (noise 0..1), 0.65..1.3.</summary>
        public static float Breath(float time, float noise) => Mathf.Clamp(0.95f + 0.25f * Mathf.Sin(time * 2.2f) + 0.2f * (noise - 0.5f), 0.65f, 1.3f);

        /// <summary>The memory line: what Sahra said in that chapter, or the ember's own words when nothing was saved.</summary>
        public static string Memory(string said, string fallback) => string.IsNullOrWhiteSpace(said) ? fallback : "You: \"" + said.Trim() + "\"";

        /// <summary>Zafir's confession from the fire, one piece per ember (pre-written; check against the Master Lore; the generated version comes later).</summary>
        public static readonly string[] Confession =
        {
            "Zafir, from the fire: \"I took your knife back so you'd keep coming after me. That was the plan. Then it wasn't.\"",
            "Zafir, from the fire: \"Every rehearsal I told myself I was watching a mark. I was watching you.\"",
            "Zafir, from the fire: \"I recommended you to the king. I thought it would get me closer to him. It got him closer to you.\"",
            "Zafir, from the fire: \"The letters went to the ones who sent me. I never wrote your name in them. Not once.\"",
            "Zafir, from the fire: \"I mended your cord with my own hands. You should have run the moment you saw it.\"",
            "Zafir, from the fire: \"Come back out, Little Ember. You promised. Burn the whole sky down if you have to.\"",
        };
    }

    /// <summary>P_SoulEmber (Chapter 7 only; ChapterDressing hides it otherwise). Walk into it to gather it.</summary>
    [RequireComponent(typeof(Collider))]
    public class SoulEmber : MonoBehaviour
    {
        [SerializeField, Range(1, 6)] private int _ember = 1;
        internal int EmberNumber => _ember;
        [Tooltip("Whose memory: the chapter whose line Sahra said (1 the knife, 2 the rehearsal, 3 the dances, 4 the letters, 5 the cord, 6 the fall).")]
        [SerializeField, Range(1, 6)] private int _chapter = 1;
        [SerializeField] private string _title = "The knife";
        [SerializeField, TextArea] private string _fallbackMemory = "";

        private static bool _playing;

        public void Configure(int ember, int chapter, string title, string fallback)
        {
            _ember = ember; _chapter = chapter; _title = title; _fallbackMemory = fallback;
        }

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        // Merve 14.12 "we need to update ember souls": a living ember instead of a still ball. It floats and breathes (its light
        // swells and flickers) and sheds small sparks that rise and fade, so it can be found from across a dark room.
        private Light _light;
        private ParticleSystem _sparks;
        private Vector3 _home;
        private float _glow;

        private void Awake()
        {
            _home = transform.position;
            _light = GetComponentInChildren<Light>(true);
            _glow = _light != null ? _light.intensity : 0f;
            if (_light != null) _light.range = Mathf.Max(_light.range, EmberRules.LightRange);
            if (_light != null) _light.color = EmberRules.Warm;
            // A glowing core: the material's colour pushed past white (HDR), so the bloom gives it a halo even in the grey
            // ghost palace. Its own copy, so the shared material asset stays as it is.
            MeshRenderer body = GetComponentInChildren<MeshRenderer>(true);
            if (body != null && body.sharedMaterial != null)
            {
                _hot = new Material(body.sharedMaterial) { name = "M_SoulEmber_Hot" };
                foreach (string colour in new[] { "_BaseColor", "_Color", "_EmissionColor" })
                    if (_hot.HasProperty(colour)) _hot.SetColor(colour, EmberRules.Hot);
                body.sharedMaterial = _hot;
            }
            _size = transform.localScale;
        }

        private Material _hot;
        private Vector3 _size;

        private void OnDestroy()
        {
            if (_hot != null) Destroy(_hot);
        }

        // OnEnable, not Start: ChapterDressing hides and shows the embers, which stops this loop.
        private void OnEnable() => StartCoroutine(Live());

        private IEnumerator Live()
        {
            if (_sparks == null) _sparks = Sparks();
            // Lit again (a chapter restart clears the flags).
            MeshRenderer shown = GetComponentInChildren<MeshRenderer>(true);
            if (shown != null) shown.enabled = true;
            if (_light != null) _light.enabled = true;
            if (_sparks != null && !_sparks.isPlaying) _sparks.Play();
            Vector3 home = _home;
            float glow = _glow;
            float seed = _ember * 1.37f;
            GameManager game = GameManager.Instance;
            while (true)
            {
                if (game == null) game = GameManager.Instance;
                if (game != null && game.HasFlag(EmberRules.Flag(_ember)) && !_playing)
                {
                    // Gathered: the ember goes out (also when a save is loaded).
                    if (_sparks != null) _sparks.Stop();
                    if (_light != null) _light.enabled = false;
                    MeshRenderer body = GetComponentInChildren<MeshRenderer>(true);
                    if (body != null) body.enabled = false;
                    yield break;
                }
                float t = Time.time + seed;
                transform.position = home + Vector3.up * EmberRules.Bob(t);
                transform.localScale = _size * EmberRules.Pulse(t);
                if (_light != null) _light.intensity = glow * EmberRules.Breath(t, Mathf.PerlinNoise(t * 3f, seed));
                yield return null;
            }
        }

        // Small copies of the ember (its own mesh and glowing material) drifting up and shrinking away.
        private ParticleSystem Sparks()
        {
            MeshFilter filter = GetComponentInChildren<MeshFilter>(true);
            MeshRenderer body = GetComponentInChildren<MeshRenderer>(true);
            if (filter == null || body == null || filter.sharedMesh == null) return null;
            var go = new GameObject("Sparks");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.gravityModifier = -0.05f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;
            var emission = ps.emission;
            emission.rateOverTime = 22f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.8f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = filter.sharedMesh;
            renderer.sharedMaterial = body.sharedMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_playing || other.GetComponentInParent<PlayerMovement>() == null) return;
            GameManager game = GameManager.Instance;
            if (game == null || !game.Flow.IsRunning || game.Flow.Chapter != EmberRules.Chapter || game.HasFlag(EmberRules.Flag(_ember))) return;
            StartCoroutine(Replay(game));
        }

        private IEnumerator Replay(GameManager game)
        {
            _playing = true;
            game.SetFlag(EmberRules.Flag(_ember));
            game.State.PlayerLines.TryGetValue(_chapter, out string said);
            Ashes.Audio.Sfx.At(Ashes.Audio.SoundIds.EmberPickup, transform.position);
            ToastView.Show("Ember: " + _title);
            yield return new WaitForSeconds(2.5f);
            SpeechView.Say(EmberRules.Memory(said, _fallbackMemory));
            yield return new WaitForSeconds(4f);
            SpeechView.Say(EmberRules.Confession[Mathf.Clamp(_ember - 1, 0, EmberRules.Confession.Length - 1)]);
            yield return new WaitForSeconds(4.5f);
            foreach (Transform child in transform) child.gameObject.SetActive(false);
            int gathered = Enumerable.Range(1, EmberRules.Count).Count(i => game.HasFlag(EmberRules.Flag(i)));
            _playing = false;
            if (EmberRules.AllGathered(gathered))
            {
                if (DayNightManager.Instance != null) { if (StoryQuests.Instance != null) StoryQuests.Instance.BeginPyre(); else { DayNightManager.Instance.SetGoalOverride(null); DayNightManager.Instance.Advance(); } }
            }
            else if (DayNightManager.Instance != null) DayNightManager.Instance.SetGoalOverride(EmberRules.Goal(gathered));
        }
    }
}
