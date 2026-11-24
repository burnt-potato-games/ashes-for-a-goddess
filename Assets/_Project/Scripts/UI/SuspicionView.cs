// AI-assisted: Claude Code, 24.11.2026, HUD eye for the guards' Suspicion: faint while a guard sees Sahra, full once Suspicion rises, the bar fills, the alert eye from 60 (Phase 10; visibility fix after Merve's playtest 24.11). Reviewed by: pending.
using Ashes.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>On UI_HUD (Ashes &gt; UI &gt; Apply UI Kit adds it). Listens to SuspicionMeter events only.</summary>
    public class SuspicionView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Image _icon;
        [SerializeField] private Image _fill;
        [SerializeField] private Sprite _calm;
        [SerializeField] private Sprite _alert;

        private float _amount;
        private bool _watched;

        private void OnEnable()
        {
            SuspicionMeter.Changed += OnChanged;
            SuspicionMeter.WatchedChanged += OnWatched;
            SuspicionMeter meter = SuspicionMeter.Instance;
            _amount = meter != null ? meter.Value / StealthRules.Max : 0f;
            _watched = meter != null && meter.Watched;
            Refresh();
        }

        private void OnDisable()
        {
            SuspicionMeter.Changed -= OnChanged;
            SuspicionMeter.WatchedChanged -= OnWatched;
        }

        private void OnChanged(float amount) { _amount = amount; Refresh(); }

        private void OnWatched(bool watched) { _watched = watched; Refresh(); }

        private void Refresh()
        {
            if (_group != null) _group.alpha = _amount > 0.001f ? 1f : _watched ? 0.6f : 0f;
            if (_fill != null) _fill.fillAmount = _amount;
            if (_icon != null && _alert != null && _calm != null) _icon.sprite = _amount >= 0.6f ? _alert : _calm;
            if (_icon != null) _icon.color = Color.Lerp(Color.white, new Color(1f, 0.4f, 0.4f), _amount);
            if (_fill != null) _fill.color = Color.Lerp(new Color(0.79f, 0.64f, 0.36f), new Color(0.85f, 0.2f, 0.2f), _amount);
        }
    }
}
