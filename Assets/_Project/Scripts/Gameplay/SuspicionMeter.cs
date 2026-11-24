// AI-assisted: Claude Code, 24.11.2026, the guards' Suspicion meter: guards report what they see, a 10 Hz tick moves the meter, Caught at 100 restarts the chapter (Phase 10). Reviewed by: pending.
using System;
using System.Collections;
using Ashes.Core;
using Ashes.Level;
using Ashes.UI;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>
    /// One per scene (P_Stealth). Guards call <see cref="ReportSeen"/> each tick they see Sahra; the meter
    /// rises or falls by <see cref="StealthRules"/>. At 100 she is caught: back to the chapter's morning checkpoint.
    /// </summary>
    public class SuspicionMeter : MonoBehaviour
    {
        public const float TickSeconds = 0.1f;
        public const string CaughtLine = "\"You! Back to the Dancers' Quarters, now.\" The guards march you back to the morning.";

        public static SuspicionMeter Instance { get; private set; }

        /// <summary>The meter changed (0..1).</summary>
        public static event Action<float> Changed;

        /// <summary>Sahra was caught (before the chapter restarts).</summary>
        public static event Action Caught;

        public float Value { get; private set; }

        /// <summary>True while Sahra is in a closed restricted room (RestrictedZone).</summary>
        public bool Trespassing { get; private set; }

        private bool _seen;
        private float _rate;
        private GameManager _game;

        public void ReportSeen(float rate)
        {
            _seen = true;
            _rate = Mathf.Max(_rate, rate);
        }

        public void ResetMeter()
        {
            if (Value <= 0f) return;
            Value = 0f;
            Changed?.Invoke(0f);
        }

        private void OnEnable()
        {
            Instance = this;
            RestrictedZone.TrespassChanged += OnTrespass;
            StartCoroutine(Tick());
        }

        private void OnDisable()
        {
            RestrictedZone.TrespassChanged -= OnTrespass;
            if (_game != null) _game.Flow.ChapterStarted -= OnChapterStarted;
            _game = null;
            if (Instance == this) Instance = null;
        }

        private void OnTrespass(RestrictedZone zone, bool inside) => Trespassing = inside;

        private void OnChapterStarted(ChapterInfo info) => ResetMeter();

        private IEnumerator Tick()
        {
            var wait = new WaitForSeconds(TickSeconds);
            while (true)
            {
                yield return wait;
                if (_game == null && GameManager.Instance != null)
                {
                    _game = GameManager.Instance;
                    _game.Flow.ChapterStarted += OnChapterStarted;
                }
                float before = Value;
                Value = StealthRules.Step(Value, _seen, _rate, TickSeconds);
                _seen = false;
                _rate = 0f;
                if (!Mathf.Approximately(before, Value)) Changed?.Invoke(Value / StealthRules.Max);
                if (StealthRules.IsCaught(Value)) GetCaught();
            }
        }

        private void GetCaught()
        {
            Debug.Log("[Ashes Stealth] Caught: Suspicion 100.");
            Caught?.Invoke();
            HidingSpot.ReleaseAny();
            ToastView.Show(CaughtLine);
            ResetMeter();
            if (_game != null) _game.RestartChapter();
        }
    }
}
