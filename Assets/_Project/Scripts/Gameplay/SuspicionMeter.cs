// AI-assisted: Claude Code, 24.11.2026, the guards' Suspicion meter: guards report what they see, a 10 Hz tick moves the meter, Caught at 100 restarts the chapter (Phase 10). Reviewed by: pending.
using System;
using System.Collections;
using Ashes.Core;
using Ashes.Level;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.Gameplay
{
    /// <summary>
    /// One per scene (P_Stealth). Guards call <see cref="ReportSeen"/> each tick they see Sahra; the meter
    /// rises or falls by <see cref="StealthRules"/>. At 100 she is caught: back to the chapter's morning checkpoint.
    /// </summary>
    public class SuspicionMeter : MonoBehaviour
    {
        public const float TickSeconds = 0.1f;
        public const string CaughtLine = "The guard drags you back to the Dancers' Quarters.";

        public static SuspicionMeter Instance { get; private set; }

        /// <summary>The meter changed (0..1).</summary>
        public static event Action<float> Changed;

        /// <summary>Sahra was caught (before the chapter restarts).</summary>
        public static event Action Caught;

        public float Value { get; private set; }

        /// <summary>A guard sees Sahra now (true) or nobody does (false); the HUD eye shows while she is watched.</summary>
        public static event Action<bool> WatchedChanged;

        public bool Watched { get; private set; }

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
                if (_seen != Watched)
                {
                    Watched = _seen;
                    WatchedChanged?.Invoke(Watched);
                }
                _seen = false;
                _rate = 0f;
                if (!Mathf.Approximately(before, Value)) Changed?.Invoke(Value / StealthRules.Max);
                if (StealthRules.IsCaught(Value)) yield return GetCaught();
            }
        }

        // Merve 24.11 "if we get caught nothing happens": freeze, fade to black, back to the morning, fade in.
        private IEnumerator GetCaught()
        {
            Debug.Log("[Ashes Stealth] Caught: Suspicion 100.");
            Caught?.Invoke();
            HidingSpot.ReleaseAny();
            PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
            if (player != null) player.SetGameplayInputEnabled(false);
            Image black = Blackout();
            yield return Fade(black, 0f, 1f, 0.6f);
            ResetMeter();
            if (Watched) { Watched = false; WatchedChanged?.Invoke(false); }
            if (_game != null) _game.RestartChapter();
            GuardAI.ResetAll();
            yield return new WaitForSeconds(0.5f);
            ToastView.Show(CaughtLine);
            yield return Fade(black, 1f, 0f, 0.8f);
            if (player != null) player.SetGameplayInputEnabled(true);
            _seen = false;
        }

        private Image _blackout;

        private Image Blackout()
        {
            if (_blackout != null) return _blackout;
            var go = new GameObject("CaughtFade", typeof(RectTransform), typeof(Canvas), typeof(Image));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            _blackout = go.GetComponent<Image>();
            _blackout.color = new Color(0f, 0f, 0f, 0f);
            _blackout.raycastTarget = false;
            return _blackout;
        }

        private static IEnumerator Fade(Image image, float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                image.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            image.color = new Color(0f, 0f, 0f, to);
        }
    }
}
