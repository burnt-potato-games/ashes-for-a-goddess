// AI-assisted: Claude Code, 22.11.2026, chapter card: number and title, one line of verse and the chapter question for 3 seconds (Phase 8; no question when the chapter opens with an intro goal: Phase 9 playtest fix, 23.11.2026; steps aside for the Celestial Chapter Reveal: Phase 15, 04.12.2026). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
using System;
using System.Collections;
using Ashes.Core;
using TMPro;
using UnityEngine;

namespace Ashes.UI
{
    /// <summary>
    /// UI_ChapterCard (placeholder layout; Tuana styles it per design.md). Fades in over the palace at every
    /// chapter start, holds 3 seconds (GDD 9.2), fades out. Sahra can already move while it shows.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ChapterCardView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _headingText;
        [SerializeField] private TMP_Text _verseText;
        [SerializeField] private TMP_Text _questionText;
        [SerializeField, Min(0f)] private float _holdSeconds = 3f;
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.6f;

        private CanvasGroup _group;
        private Coroutine _showing;
        private DayNightManager _manager;

        /// <summary>The card faded out.</summary>
        public event Action Finished;

        public bool IsShowing => _showing != null;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;
        }

        private void Start()
        {
            // The Celestial Chapter Reveal replaces this card where it is in the scene (Phase 15).
            if (FindFirstObjectByType<ChapterRevealView>() != null)
            {
                enabled = false;
                return;
            }
            _manager = DayNightManager.Instance;
            if (_manager == null) return;
            _manager.ChapterCardRequested += Show;
            ChapterFlow flow = _manager.Flow;
            if (flow != null && flow.IsRunning && flow.Phase == flow.Info.FirstPhase) Show(flow.Info);
        }

        private void OnDestroy()
        {
            if (_manager != null) _manager.ChapterCardRequested -= Show;
        }

        public void Show(ChapterInfo info)
        {
            if (info == null) return;
            if (_headingText != null) _headingText.text = info.Heading;
            if (_verseText != null)
            {
                _verseText.text = info.Verse;
                _verseText.gameObject.SetActive(!string.IsNullOrWhiteSpace(info.Verse));
            }
            if (_questionText != null)
            {
                // A chapter with an intro (Chapter 1: meet Nura first) shows only its heading; the question comes after the intro.
                bool showQuestion = !info.HasIntro && !string.IsNullOrWhiteSpace(info.Question);
                _questionText.text = showQuestion ? info.Question : "";
                _questionText.gameObject.SetActive(showQuestion);
            }
            if (_showing != null) StopCoroutine(_showing);
            _showing = StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            Ashes.Audio.Sfx.Ui(Ashes.Audio.SoundIds.ChapterCard);
            yield return Fade(_group.alpha, 1f);
            yield return new WaitForSecondsRealtime(_holdSeconds);
            yield return Fade(1f, 0f);
            _showing = null;
            Finished?.Invoke();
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
