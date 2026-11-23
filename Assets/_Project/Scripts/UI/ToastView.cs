// AI-assisted: Claude Code, 23.11.2026, short messages at the top of the screen: "New clue", refusals, "not yet" (Phase 9; hidden while the journal is open: Phase 9 fix). Reviewed by: pending.
using System.Collections;
using System.Collections.Generic;
using Ashes.Core;
using Ashes.Data;
using TMPro;
using UnityEngine;

namespace Ashes.UI
{
    /// <summary>
    /// UI_Toast: one line at a time, queued, each for a few seconds (GDD 9.2: "New clue" toast).
    /// Anything can call ToastView.Show; it shows the "New clue" toast itself when the journal gets a clue.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ToastView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _text;
        [SerializeField, Min(0.5f)] private float _seconds = 3f;
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.25f;

        private readonly Queue<string> _queue = new Queue<string>();
        private CanvasGroup _group;
        private Coroutine _running;
        private ClueJournal _journal;

        public static ToastView Instance { get; private set; }

        /// <summary>The line on screen now (empty when nothing shows); for tests.</summary>
        public string Current { get; private set; } = "";

        /// <summary>Shows a line (queued behind the ones already waiting). Logs it when there is no toast in the scene.</summary>
        public static void Show(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            if (Instance == null)
            {
                Debug.Log("[Ashes Toast] " + message);
                return;
            }
            Instance.Enqueue(message);
        }

        private void Awake()
        {
            Instance = this;
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
        }

        private void Start()
        {
            if (GameManager.Instance == null) return;
            _journal = GameManager.Instance.Journal;
            _journal.ClueAdded += OnClueAdded;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_journal != null) _journal.ClueAdded -= OnClueAdded;
        }

        private void OnClueAdded(ClueData clue)
        {
            Enqueue("New clue · Tab: journal\n<i>" + clue.JournalText + "</i>");
        }

        /// <summary>Hides the toast while a full-screen panel (the Rumor Journal) is open; the queue waits.</summary>
        public void Suspend(bool suspended)
        {
            var canvas = GetComponent<Canvas>();
            if (canvas != null) canvas.enabled = !suspended;
        }

        public void Enqueue(string message)
        {
            _queue.Enqueue(message);
            if (_running == null && isActiveAndEnabled) _running = StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            while (_queue.Count > 0)
            {
                Current = _queue.Dequeue();
                if (_text != null) _text.text = Current;
                yield return Fade(0f, 1f);
                yield return new WaitForSecondsRealtime(_seconds);
                yield return Fade(1f, 0f);
            }
            Current = "";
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
}
