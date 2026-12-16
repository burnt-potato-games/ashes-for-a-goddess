// AI-assisted: Claude Code, 23.11.2026, short messages at the top of the screen: "New clue", refusals, "not yet" (Phase 9; hidden while the journal is open: Phase 9 fix; Celestial notices with a kind (tag and badge), the "Night falls" notice, waiting for full-screen Celestial moments: Phase 15, 04.12.2026). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ashes.Core;
using Ashes.Data;
using TMPro;
using UnityEngine;

namespace Ashes.UI
{
    /// <summary>
    /// UI_Toast: one notice at a time, queued (GDD 9.2: "New clue" toast). Anything can call ToastView.Show; it shows the
    /// "New clue" notice itself when the journal gets a clue, and "Night falls" with the night goal at nightfall.
    /// With a CelestialNoticeView (Phase 15) each line plays as the Celestial kit's notice with the kind's tag and badge;
    /// without one it fades a plain line in and out. Notices wait while a full-screen Celestial moment is on screen.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ToastView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _text;
        [SerializeField, Min(0.5f)] private float _seconds = 3f;
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.25f;
        [Tooltip("The Celestial notice (optional); when set, lines play as kit notices.")]
        [SerializeField] private CelestialNoticeView _notice;

        private readonly Queue<KeyValuePair<string, NoticeKind>> _queue = new Queue<KeyValuePair<string, NoticeKind>>();
        private CanvasGroup _group;
        private Coroutine _running;
        private ClueJournal _journal;
        private ChapterFlow _flow;
        private string _lastShown = "";
        private float _lastShownAt = -100f;

        public static ToastView Instance { get; private set; }

        /// <summary>The line on screen now (empty when nothing shows); for tests.</summary>
        public string Current { get; private set; } = "";

        /// <summary>The kind of the line on screen now.</summary>
        public NoticeKind CurrentKind { get; private set; }

        /// <summary>The kit fonts of the notice, for the speech box.</summary>
        public TMP_FontAsset LineFont => _notice != null ? _notice.LineFont : _text != null ? _text.font : null;
        public TMP_FontAsset TagFont => _notice != null ? _notice.TagFont : LineFont;

        /// <summary>A kit picture of the notice (plate, rule), for the speech box; null without the kit notice.</summary>
        public UnityEngine.UI.Image Art(string part) => _notice != null ? _notice.Art(part) : null;

        /// <summary>Lines waiting behind the current one.</summary>
        public int Waiting => _queue.Count;

        /// <summary>Shows a line (queued behind the ones already waiting). Logs it when there is no toast in the scene.</summary>
        public static void Show(string message) => Show(message, NoticeKind.Plain);

        /// <summary>Shows a line as a notice of this kind (tag and badge).</summary>
        public static void Show(string message, NoticeKind kind)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            if (Instance == null)
            {
                Debug.Log("[Ashes Toast] " + message);
                return;
            }
            Instance.Enqueue(message, kind);
        }

        private void Awake()
        {
            Instance = this;
            _group = GetComponent<CanvasGroup>();
            _group.alpha = _notice != null ? 1f : 0f;
            _group.blocksRaycasts = false;
            if (_notice != null) _notice.gameObject.SetActive(false);
        }

        private void Start()
        {
            if (GameManager.Instance == null) return;
            _journal = GameManager.Instance.Journal;
            _journal.ClueAdded += OnClueAdded;
            _flow = GameManager.Instance.Flow;
            if (_flow != null) _flow.PhaseChanged += OnPhaseChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_journal != null) _journal.ClueAdded -= OnClueAdded;
            if (_flow != null) _flow.PhaseChanged -= OnPhaseChanged;
        }

        /// <summary>The "New clue" line: the clue, then where to read it.</summary>
        public static string ClueLine(ClueData clue, bool celestial)
        {
            return celestial
                ? clue.JournalText + "\n<size=72%><color=#BFAE8E>Tab · Rumor Journal</color></size>"
                : "New clue · Tab: journal\n<i>" + clue.JournalText + "</i>";
        }

        private void OnClueAdded(ClueData clue)
        {
            Enqueue(ClueLine(clue, _notice != null), NoticeKind.Clue);
        }

        // Nightfall (after the Eclipse): the night's goal, e.g. "Perform in the Throne Hall".
        private void OnPhaseChanged(DayPhase old, DayPhase phase)
        {
            if (old == DayPhase.Day && phase == DayPhase.Night && _flow != null && !string.IsNullOrWhiteSpace(_flow.Info.NightGoal))
                Enqueue(_flow.Info.NightGoal, NoticeKind.Night);
        }

        /// <summary>Hides the toast while a full-screen panel (the Rumor Journal) is open; the queue waits.</summary>
        public void Suspend(bool suspended)
        {
            var canvas = GetComponent<Canvas>();
            if (canvas != null) canvas.enabled = !suspended;
            SpeechView.Suspend(suspended);
        }

        public void Enqueue(string message) => Enqueue(message, NoticeKind.Plain);

        public void Enqueue(string message, NoticeKind kind)
        {
            // Merve 05.12 "when I spam E at night I see the prompt a million times": the same line again while it is
            // showing, waiting, or shown in the last few seconds is dropped.
            if (ToastRules.IsRepeat(message, Current, _queue.Select(q => q.Key), _lastShown, _lastShownAt, Time.unscaledTime)) return;
            _lastShown = message;
            _lastShownAt = Time.unscaledTime;
            _queue.Enqueue(new KeyValuePair<string, NoticeKind>(message, kind));
            if (_running == null && isActiveAndEnabled) _running = StartCoroutine(Run());
        }

        /// <summary>True while a full-screen Celestial moment covers the game (notices wait under it).</summary>
        public static bool FullScreenMomentShowing()
        {
            CelestialMotion motion = CelestialMotion.Instance;
            return (motion != null && motion.Busy) || ChapterRevealView.AnyShowing || NightSurvivedView.AnyShowing;
        }

        private IEnumerator Run()
        {
            while (_queue.Count > 0)
            {
                if (_notice != null) while (FullScreenMomentShowing() || Ashes.Gameplay.DanceMinigame.Dancing) yield return null;
                KeyValuePair<string, NoticeKind> next = _queue.Dequeue();
                Current = next.Key;
                CurrentKind = next.Value;
                if (_notice != null)
                {
                    yield return _notice.Play(next.Key, next.Value, _queue.Count > 0);
                    continue;
                }
                if (_text != null) _text.text = Current;
                Ashes.Audio.Sfx.Ui(Ashes.Audio.SoundIds.NoticeIn, 0.7f);
                yield return Fade(0f, 1f);
                yield return new WaitForSecondsRealtime(_seconds);
                yield return Fade(1f, 0f);
            }
            Current = "";
            if (_notice != null) _notice.gameObject.SetActive(false);
            _running = null;
        }

        private IEnumerator Fade(float from, float to)
        {
            for (float time = 0f; time < _fadeSeconds; time += Time.unscaledDeltaTime)
            {
                _group.alpha = Mathf.Lerp(from, to, time / _fadeSeconds);
                yield return null;
            }
            _group.alpha = to;
        }
    }

    /// <summary>Plain rule for repeated lines (Edit Mode testable).</summary>
    public static class ToastRules
    {
        public const float RepeatSeconds = 4f;

        public static bool IsRepeat(string message, string current, IEnumerable<string> waiting, string last, float lastAt, float now) =>
            message == current || waiting.Contains(message) || (message == last && now - lastAt < RepeatSeconds);
    }
}
