// AI-assisted: Claude Code, 04.12.2026, the Celestial kit's UI glow particles (dust, burst, sweep, rise) with the rules from 11_Motion/_Particles/Particles.md (Phase 15 Celestial). Reviewed by: pending.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>Particle kinds from the kit's Particles.md.</summary>
    public enum CelestialParticleKind
    {
        Dust,
        Burst,
        Sweep,
        Rise,
    }

    /// <summary>Glow sprite colours from the kit (gold, star, ember, rose).</summary>
    public enum CelestialHue
    {
        Gold,
        Star,
        Ember,
        Rose,
    }

    /// <summary>
    /// Soft glow sprites drawn additively on a 1920×1080 canvas (x right, y down from the top), following the kit:
    /// radius r 0.8–2.2, drawn size r × 8 px; alpha = min(1, k / 0.15) × min(1, (1 − k) / 0.45) with k = age / life.
    /// Dust: anywhere, drift (−5..5, −9..−2) px/s, life 3–7 s, twinkle. Burst: at (x, y) ± (w, h), random direction at
    /// sp px/s, drag ×0.955 per 60 fps tick, gravity 10 px/s², life 0.8–1.9 s. Sweep: at x ± 6, y ± h/2,
    /// v (−30..30, −50..6), life 0.6–1.5 s. Rise: at x ± w from y, v (−12..12, −70..−25), life 2–4.5 s.
    /// Runs in unscaled time; a pool of Images is reused.
    /// </summary>
    public class CelestialParticles : MonoBehaviour
    {
        [SerializeField] private Sprite _gold;
        [SerializeField] private Sprite _star;
        [SerializeField] private Sprite _ember;
        [SerializeField] private Sprite _rose;
        [SerializeField] private Material _additive;
        [SerializeField] private int _maxParticles = 500;

        private class Particle
        {
            public Image Image;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Age;
            public float Life;
            public float Size;
            public float Phase;
            public CelestialParticleKind Kind;
        }

        private struct Emitter
        {
            public CelestialParticleKind Kind;
            public CelestialHue Hue;
            public float Rate;
            public float Carry;
        }

        private readonly List<Particle> _live = new List<Particle>();
        private readonly Stack<Image> _pool = new Stack<Image>();
        private readonly List<Emitter> _emitters = new List<Emitter>();
        private Coroutine _loop;

        public int LiveCount => _live.Count;

        /// <summary>A one-shot spawn (the kit's "burst" events).</summary>
        public void Burst(CelestialParticleKind kind, int count, CelestialHue hue, float x = 960f, float y = 540f,
            float w = 0f, float h = 0f, float speedMin = 60f, float speedMax = 420f)
        {
            for (int i = 0; i < count && _live.Count < _maxParticles; i++) Spawn(kind, hue, x, y, w, h, speedMin, speedMax);
            EnsureLoop();
        }

        /// <summary>A continuous spawn at rate per second until Clear (the kit's "emitter" events).</summary>
        public void Emit(CelestialParticleKind kind, float rate, CelestialHue hue)
        {
            _emitters.Add(new Emitter { Kind = kind, Hue = hue, Rate = rate });
            EnsureLoop();
        }

        /// <summary>Stops the emitters; with now = true also removes every particle at once.</summary>
        public void Clear(bool now)
        {
            _emitters.Clear();
            if (!now) return;
            foreach (Particle p in _live) Recycle(p.Image);
            _live.Clear();
        }

        /// <summary>The kit's fade: in over the first 15 % of the life, out over the last 45 %.</summary>
        public static float FadeAlpha(float age, float life)
        {
            if (life <= 0f) return 0f;
            float k = Mathf.Clamp01(age / life);
            return Mathf.Min(1f, k / 0.15f) * Mathf.Min(1f, (1f - k) / 0.45f);
        }

        private void OnDisable()
        {
            _loop = null;
            Clear(true);
        }

        private void EnsureLoop()
        {
            if (_loop == null && isActiveAndEnabled) _loop = StartCoroutine(Run());
        }

        private void Spawn(CelestialParticleKind kind, CelestialHue hue, float x, float y, float w, float h, float speedMin, float speedMax)
        {
            var p = new Particle { Kind = kind, Size = Random.Range(0.8f, 2.2f) * 8f, Phase = Random.Range(0f, 6.283f) };
            switch (kind)
            {
                case CelestialParticleKind.Dust:
                    p.Position = new Vector2(Random.Range(0f, 1920f), Random.Range(0f, 1080f));
                    p.Velocity = new Vector2(Random.Range(-5f, 5f), Random.Range(-9f, -2f));
                    p.Life = Random.Range(3f, 7f);
                    break;
                case CelestialParticleKind.Burst:
                    p.Position = new Vector2(x + Random.Range(-w, w), y + Random.Range(-h, h));
                    float angle = Random.Range(0f, Mathf.PI * 2f);
                    p.Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(speedMin, speedMax);
                    p.Life = Random.Range(0.8f, 1.9f);
                    break;
                case CelestialParticleKind.Sweep:
                    p.Position = new Vector2(x + Random.Range(-6f, 6f), y + Random.Range(-h * 0.5f, h * 0.5f));
                    p.Velocity = new Vector2(Random.Range(-30f, 30f), Random.Range(-50f, 6f));
                    p.Life = Random.Range(0.6f, 1.5f);
                    break;
                default: // Rise
                    p.Position = new Vector2(x + Random.Range(-w, w), y);
                    p.Velocity = new Vector2(Random.Range(-12f, 12f), Random.Range(-70f, -25f));
                    p.Life = Random.Range(2f, 4.5f);
                    break;
            }
            p.Image = Take(hue);
            p.Image.rectTransform.sizeDelta = new Vector2(p.Size, p.Size);
            Place(p);
            _live.Add(p);
        }

        private IEnumerator Run()
        {
            while (_live.Count > 0 || _emitters.Count > 0)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                for (int e = 0; e < _emitters.Count; e++)
                {
                    Emitter em = _emitters[e];
                    em.Carry += em.Rate * dt;
                    while (em.Carry >= 1f && _live.Count < _maxParticles)
                    {
                        em.Carry -= 1f;
                        Spawn(em.Kind, em.Hue, 960f, 1080f, 960f, 0f, 60f, 420f);
                    }
                    _emitters[e] = em;
                }
                float drag = Mathf.Pow(0.955f, dt * 60f);
                for (int i = _live.Count - 1; i >= 0; i--)
                {
                    Particle p = _live[i];
                    p.Age += dt;
                    if (p.Age >= p.Life)
                    {
                        Recycle(p.Image);
                        _live.RemoveAt(i);
                        continue;
                    }
                    if (p.Kind == CelestialParticleKind.Burst)
                    {
                        p.Velocity *= drag;
                        p.Velocity.y += 10f * dt;
                    }
                    p.Position += p.Velocity * dt;
                    Place(p);
                }
                yield return null;
            }
            _loop = null;
        }

        private void Place(Particle p)
        {
            p.Image.rectTransform.anchoredPosition = new Vector2(p.Position.x - 960f, 540f - p.Position.y);
            float a = FadeAlpha(p.Age, p.Life);
            if (p.Kind == CelestialParticleKind.Dust) a *= (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(p.Age * 2.4f + p.Phase))) * 0.6f;
            Color c = p.Image.color;
            p.Image.color = new Color(c.r, c.g, c.b, a);
        }

        private Image Take(CelestialHue hue)
        {
            Image image;
            if (_pool.Count > 0)
            {
                image = _pool.Pop();
                image.gameObject.SetActive(true);
            }
            else
            {
                var go = new GameObject("p", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);
                image = go.GetComponent<Image>();
                image.raycastTarget = false;
                image.material = _additive;
                var rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            }
            image.sprite = hue == CelestialHue.Star ? _star : hue == CelestialHue.Ember ? _ember : hue == CelestialHue.Rose && _rose != null ? _rose : _gold;
            image.color = new Color(1f, 1f, 1f, 0f);
            return image;
        }

        private void Recycle(Image image)
        {
            if (image == null) return;
            image.gameObject.SetActive(false);
            _pool.Push(image);
        }
    }
}
