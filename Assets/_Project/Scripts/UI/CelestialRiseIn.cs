// AI-assisted: Claude Code, 04.12.2026, the Celestial entrance for HUD and screen pieces: fades in and rises (or drops) into place on the kit's Celestial ease, after a delay, each time the piece is shown (Phase 15 Celestial step 8). Reviewed by: pending.
using System.Collections;
using UnityEngine;

namespace Ashes.UI
{
    /// <summary>
    /// On any UI piece. When it is enabled it fades from 0 and slides from <c>offset</c> to its place, optionally growing
    /// from <c>scaleFrom</c>, over <c>duration</c> after <c>delay</c> (unscaled time, so it also plays while paused).
    /// Stagger a group by giving each piece a slightly later delay.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class CelestialRiseIn : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _delay;
        [SerializeField, Min(0.05f)] private float _duration = 0.55f;
        [SerializeField] private Vector2 _offset = new Vector2(0f, -18f);
        [SerializeField, Min(0f)] private float _scaleFrom = 1f;
        [SerializeField] private bool _emberEase;

        private RectTransform _rect;
        private CanvasGroup _group;
        private Vector2 _rest;
        private bool _restRead;
        private Coroutine _playing;

        public float Delay { get => _delay; set => _delay = value; }

        /// <summary>True while the entrance plays.</summary>
        public bool Playing => _playing != null;

        private void OnEnable() => Play();

        private void OnDisable()
        {
            if (_playing == null) return;
            _playing = null;
            Apply(1f);
        }

        /// <summary>Plays the entrance again from the start.</summary>
        public void Play()
        {
            if (!isActiveAndEnabled) return;
            if (_rect == null) _rect = (RectTransform)transform;
            if (_group == null) _group = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
            if (!_restRead) { _rest = _rect.anchoredPosition; _restRead = true; }
            if (_playing != null) StopCoroutine(_playing);
            Apply(0f);
            _playing = StartCoroutine(Run());
        }

        /// <summary>Where the piece is at progress k (0 = start, 1 = in place).</summary>
        public static float Eased(float k, bool ember) => (ember ? CelestialEase.Ember : CelestialEase.Celestial).Evaluate(Mathf.Clamp01(k));

        private IEnumerator Run()
        {
            for (float t = 0f; t < _delay; t += Time.unscaledDeltaTime) yield return null;
            for (float t = 0f; t < _duration; t += Time.unscaledDeltaTime)
            {
                Apply(t / _duration);
                yield return null;
            }
            Apply(1f);
            _playing = null;
        }

        private void Apply(float k)
        {
            float e = Eased(k, _emberEase);
            if (_group != null) _group.alpha = Mathf.Clamp01(CelestialEase.Celestial.Evaluate(Mathf.Clamp01(k)));
            if (_rect == null) return;
            _rect.anchoredPosition = _rest + _offset * (1f - e);
            if (!Mathf.Approximately(_scaleFrom, 1f)) _rect.localScale = Vector3.one * Mathf.LerpUnclamped(_scaleFrom, 1f, e);
        }
    }
}
