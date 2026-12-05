// AI-assisted: Claude Code, 24.11.2026, HUD eye for the guards' Suspicion: faint while a guard sees Sahra, full once Suspicion rises, the bar fills, the alert eye from 60 (Phase 10; visibility fix after Merve's playtest 24.11; Celestial look: the bar glides on the Celestial ease, Star Gold to Ember to Rose Dawn, the eye's glow breathes while watched, Phase 15 step 8, 04.12.2026). Reviewed by: pending.
using System.Collections;
using Ashes.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>On UI_HUD (Ashes &gt; UI &gt; Build Celestial HUD). Listens to SuspicionMeter events only.</summary>
    public class SuspicionView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Image _icon;
        [SerializeField] private Image _fill;
        [SerializeField] private Sprite _calm;
        [SerializeField] private Sprite _alert;
        [Tooltip("Celestial: a soft glow behind the eye that breathes while a guard watches (optional).")]
        [SerializeField] private Image _glow;

        // Celestial tokens: Star Gold, Ember, Rose Dawn.
        public static readonly Color StarGold = new Color32(0xF2, 0xCF, 0x86, 0xFF);
        public static readonly Color Ember = new Color32(0xFF, 0x8A, 0x3D, 0xFF);
        public static readonly Color RoseDawn = new Color32(0xE5, 0x8A, 0xA3, 0xFF);
        public const float GlideSeconds = 0.45f;
        public const float BreatheSeconds = 1.6f;

        private float _amount;
        private float _shown;
        private bool _watched;
        private Coroutine _glide;
        private Coroutine _breathe;

        /// <summary>The bar's colour at this much Suspicion (0..1): Star Gold, Ember at half, Rose Dawn when full.</summary>
        public static Color ColorAt(float amount)
        {
            amount = Mathf.Clamp01(amount);
            return amount < 0.5f ? Color.Lerp(StarGold, Ember, amount * 2f) : Color.Lerp(Ember, RoseDawn, (amount - 0.5f) * 2f);
        }

        /// <summary>The fill shown so far (it glides toward the meter's value).</summary>
        public float Shown => _shown;

        private void OnEnable()
        {
            SuspicionMeter.Changed += OnChanged;
            SuspicionMeter.WatchedChanged += OnWatched;
            SuspicionMeter meter = SuspicionMeter.Instance;
            _amount = meter != null ? meter.Value / StealthRules.Max : 0f;
            _shown = _amount;
            _watched = meter != null && meter.Watched;
            Refresh();
        }

        private void OnDisable()
        {
            SuspicionMeter.Changed -= OnChanged;
            SuspicionMeter.WatchedChanged -= OnWatched;
            _glide = null;
            _breathe = null;
        }

        private void OnChanged(float amount) { _amount = amount; Refresh(); }
        private void OnWatched(bool watched) { _watched = watched; Refresh(); }

        private void Refresh()
        {
            if (_group != null) _group.alpha = _amount > 0.001f ? 1f : _watched ? 0.6f : 0f;
            if (_icon != null && _alert != null && _calm != null) _icon.sprite = _amount >= 0.6f ? _alert : _calm;
            if (_icon != null) _icon.color = Color.Lerp(Color.white, ColorAt(_amount), 0.75f);
            if (_glow == null && _fill == null) return;
            if (!isActiveAndEnabled) { Draw(_amount); return; }
            if (_glide == null) _glide = StartCoroutine(Glide());
            if (_glow != null && _breathe == null) _breathe = StartCoroutine(Breathe());
        }

        private void Draw(float shown)
        {
            _shown = shown;
            if (_fill != null)
            {
                _fill.fillAmount = shown;
                _fill.color = ColorAt(shown);
            }
        }

        // The bar glides toward the meter's value (it keeps up with any number of changes on the way).
        private IEnumerator Glide()
        {
            while (!Mathf.Approximately(_shown, _amount))
            {
                float from = _shown, to = _amount;
                for (float t = 0f; t < GlideSeconds && Mathf.Approximately(to, _amount); t += Time.unscaledDeltaTime)
                {
                    Draw(Mathf.Lerp(from, to, CelestialEase.Celestial.Evaluate(t / GlideSeconds)));
                    yield return null;
                }
                if (Mathf.Approximately(to, _amount)) Draw(to);
            }
            _glide = null;
        }

        // While watched or suspicious, the glow behind the eye breathes (faster and redder as Suspicion grows).
        private IEnumerator Breathe()
        {
            float phase = 0f;
            while (_watched || _amount > 0.001f)
            {
                phase += Time.unscaledDeltaTime / Mathf.Lerp(BreatheSeconds, BreatheSeconds * 0.5f, _amount);
                float k = 0.5f - 0.5f * Mathf.Cos(phase * Mathf.PI * 2f);
                Color c = ColorAt(_amount);
                c.a = Mathf.Lerp(0.25f, 0.85f, k) * (_watched ? 1f : 0.7f);
                _glow.color = c;
                _glow.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1.12f, k);
                yield return null;
            }
            _glow.color = new Color(1f, 1f, 1f, 0f);
            _breathe = null;
        }
    }
}
