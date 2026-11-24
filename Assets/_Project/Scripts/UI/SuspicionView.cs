// AI-assisted: Claude Code, 24.11.2026, HUD eye for the guards' Suspicion: hidden at 0, the eye and its bar fill as it rises, the alert eye from 60 (Phase 10). Reviewed by: pending.
using Ashes.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>On UI_HUD (Ashes &gt; UI &gt; Apply UI Kit adds it). Listens to SuspicionMeter.Changed only.</summary>
    public class SuspicionView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Image _icon;
        [SerializeField] private Image _fill;
        [SerializeField] private Sprite _calm;
        [SerializeField] private Sprite _alert;

        private void OnEnable()
        {
            SuspicionMeter.Changed += Show;
            Show(SuspicionMeter.Instance != null ? SuspicionMeter.Instance.Value / StealthRules.Max : 0f);
        }

        private void OnDisable() => SuspicionMeter.Changed -= Show;

        private void Show(float amount)
        {
            if (_group != null) _group.alpha = amount > 0.001f ? 1f : 0f;
            if (_fill != null) _fill.fillAmount = amount;
            if (_icon != null && _alert != null && _calm != null) _icon.sprite = amount >= 0.6f ? _alert : _calm;
        }
    }
}
