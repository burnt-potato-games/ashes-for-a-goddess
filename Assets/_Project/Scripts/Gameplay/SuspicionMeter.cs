// AI-assisted: Claude Code, 24.11.2026, the guards' Suspicion meter: guards report what they see, a 10 Hz tick moves the meter, Caught at 100 restarts the chapter (Phase 10) (Celestial notice kind: Phase 15, 04.12.2026). Reviewed by: pending.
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
        public const string CaughtAtNightLine = "The guard marches you back to the Throne Hall. Try again, quieter.";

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
            if (_game != null && _game.Flow.IsRunning && !StealthRules.SuspicionOn(_game.Flow.Chapter)) return;
            if (_game != null && _game.IntroPending) return;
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
            DanceMinigame.Finished += OnDanceFinished;
            StartCoroutine(Tick());
        }

        private void OnDisable()
        {
            RestrictedZone.TrespassChanged -= OnTrespass;
            DanceMinigame.Finished -= OnDanceFinished;
            if (_game != null)
            {
                _game.Flow.ChapterStarted -= OnChapterStarted;
                _game.Flow.PhaseChanged -= OnPhaseChanged;
            }
            _game = null;
            if (Instance == this) Instance = null;
        }

        private void OnTrespass(RestrictedZone zone, bool inside) => Trespassing = inside;

        private void OnChapterStarted(ChapterInfo info) => ResetMeter();

        private void OnDanceFinished(DanceOutcome outcome) => ResetMeter();

        private Vector3 _nightSpot;
        private Quaternion _nightRotation;

        // Nightfall pauses the guards (meter to 0); when the dance is over, the night checkpoint is taken where Sahra stands.
        private void OnPhaseChanged(DayPhase old, DayPhase phase)
        {
            if (!StealthRules.GuardsActive(phase)) ResetMeter();
            if (phase != DayPhase.KeyScene || _game == null) return;
            TakeNightSpot();
        }

        /// <summary>Caught from now on this night: Sahra is back where she stands now.</summary>
        public void TakeNightSpot()
        {
            if (_game == null) return;
            _game.TakeNightCheckpoint();
            PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
            if (player != null) { _nightSpot = player.transform.position; _nightRotation = player.transform.rotation; }
        }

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
                    _game.Flow.PhaseChanged += OnPhaseChanged;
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

        private bool _catching;

        /// <summary>Caught right now by something other than a guard (Merve 25.11: Zafir turns and sees Sahra on the tail): same fade and checkpoint, own line.</summary>
        public void CatchNow(string line)
        {
            if (!_catching) StartCoroutine(GetCaught(line));
        }

        // Merve 24.11 "if we get caught nothing happens": freeze, fade to black, back to the morning, fade in.
        private IEnumerator GetCaught(string line = null)
        {
            _catching = true;
            Debug.Log("[Ashes Stealth] Caught: Suspicion 100.");
            Caught?.Invoke();
            HidingSpot.ReleaseAny();
            PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
            if (player != null) player.SetGameplayInputEnabled(false);
            Image black = Blackout();
            yield return Fade(black, 0f, 1f, 0.6f);
            ResetMeter();
            if (Watched) { Watched = false; WatchedChanged?.Invoke(false); }
            // Checkpoints: by day back to the morning; after the dance back to where Sahra stood when it ended.
            bool night = _game != null && _game.Flow.IsRunning && !StealthRules.CaughtRestartsTheDay(_game.Flow.Phase) && _game.RestoreNightCheckpoint();
            if (night && player != null)
            {
                var body = player.GetComponent<CharacterController>();
                if (body != null) body.enabled = false;
                player.transform.SetPositionAndRotation(_nightSpot, _nightRotation);
                if (body != null) body.enabled = true;
            }
            else if (_game != null && _game.Flow.IsRunning && StealthRules.CaughtByDayKeepsProgress(_game.Flow.Phase))
            {
                // Merve 25.11: caught by day = back to the Dancers' Quarters; Nura met, clues, talks and Zafir's place stay.
                PlayerSpawnPoint room = PlayerSpawnPoint.For(_game.Flow.Chapter);
                if (room != null && player != null) room.Place(player.transform);
                Debug.Log("[Ashes Stealth] Caught by day: back to the room, progress kept.");
            }
            else if (_game != null) _game.RestartChapter();
            GuardAI.ResetAll();
            yield return new WaitForSeconds(0.5f);
            if (line != null) SpeechView.Say(line); // Zafir's own words
            else ToastView.Show(night ? CaughtAtNightLine : CaughtLine, NoticeKind.Caught); // Celestial "Caught" notice (Phase 15)
            yield return Fade(black, 1f, 0f, 0.8f);
            if (player != null) player.SetGameplayInputEnabled(true);
            _seen = false;
            _catching = false;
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
