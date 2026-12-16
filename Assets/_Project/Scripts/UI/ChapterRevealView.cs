// AI-assisted: Claude Code, 04.12.2026, the Celestial kit's Chapter Reveal rebuilt from its layers and timeline with live text (chapter numeral, neighbours, name, line) and its particles; replaces the chapter card (Phase 15 Celestial step 3). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
using System;
using System.Collections;
using System.Collections.Generic;
using Ashes.Audio;
using Ashes.Core;
using Ashes.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>
    /// UI_ChapterReveal (Celestial kit 11_Motion/05_ChapterReveal, 7.0 s). Every track of the kit's timeline.json is played
    /// with its start, length and easing: the horizon line draws out (0.2 s), the orbit rings turn in (0.5 s), the
    /// neighbouring chapters' stars pop (0.9 s), the chapter medallion swells and bursts (1.3 s), the great C is inked in
    /// (2.0 s), "hapter" writes letter by letter with a gold sweep (2.3 s), the chapter name rises (3.3 s), the line under it
    /// (3.8 s), and everything fades (6.0 s). The kit's sample text ("III", "THE GARDEN OF DUSK", the night line) is live
    /// text here: this chapter's numeral, its neighbours (previous, next, and the one before at half opacity), its
    /// title and its verse or question. The medallion shows one of the kit's five chapter skies (chosen per chapter).
    /// It waits while a Celestial transition is on screen (the Ember Burn or the loading ritual reveals it). Gameplay
    /// input is paused while it plays; any key after 1.5 s skips to the fade.
    /// </summary>
    public class ChapterRevealView : MonoBehaviour
    {
        public const float Length = 7.0f;
        public const float FadeStart = 6.0f;
        public const float SkipAfter = 1.5f;

        [Header("Layers (set by the builder)")]
        [SerializeField] private CanvasGroup _root;
        [SerializeField] private Image _background;
        [SerializeField] private RectTransform _line;
        [SerializeField] private RectTransform _orbits;
        [SerializeField] private CanvasGroup _orbitsGroup;
        [SerializeField] private RectTransform _nodeBefore;   // kit L5 "I": two chapters back, half opacity
        [SerializeField] private RectTransform _nodePrevious; // kit L3 "II"
        [SerializeField] private RectTransform _nodeNext;     // kit L4 "IV"
        [SerializeField] private TMP_Text _nodeBeforeText;
        [SerializeField] private TMP_Text _nodePreviousText;
        [SerializeField] private TMP_Text _nodeNextText;
        [SerializeField] private RectTransform _medallion;
        [SerializeField] private Image _medallionArt;
        [SerializeField] private TMP_Text _medallionText;
        [SerializeField] private Image _greatC;
        [SerializeField] private RectTransform[] _letters = new RectTransform[6]; // h a p t e r
        [SerializeField] private RectTransform _numeralGroup;                    // kit L14 / L15
        [SerializeField] private TMP_Text _numeralText;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _subText;
        [SerializeField] private CelestialParticles _particles;

        [Header("Chapter skies")]
        [SerializeField] private Sprite[] _skies = new Sprite[5];
        [Tooltip("Sky (1-5, the kit's ChapterNodeNArtOnly) for chapters 1-7. Proposed by mood; change freely.")]
        [SerializeField] private int[] _skyForChapter = { 3, 1, 2, 4, 5, 4, 5 };

        private Coroutine _playing;
        private DayNightManager _manager;
        private readonly Dictionary<Transform, Vector2> _rest = new Dictionary<Transform, Vector2>();
        private PlayerInputRouter _router;
        private bool _lockedInput;
        private bool _skip;
        private IDisposable _keyListener;

        public bool IsShowing => _playing != null;

        private static int _showingCount;

        /// <summary>True while any chapter reveal is on screen (notices wait for it).</summary>
        public static bool AnyShowing => _showingCount > 0;

        private bool _counted;

        private void SetShowing(bool showing)
        {
            if (showing == _counted) return;
            _counted = showing;
            _showingCount += showing ? 1 : -1;
        }

        /// <summary>The seconds into the reveal (−1 when not playing), for tests.</summary>
        public float Time01 { get; private set; } = -1f;

        public event Action Finished;

        private void Awake()
        {
            foreach (RectTransform r in AllMoving()) if (r != null && !_rest.ContainsKey(r)) _rest[r] = r.anchoredPosition;
            if (_root != null) { _root.alpha = 0f; _root.blocksRaycasts = false; }
        }

        private void Start()
        {
            _manager = DayNightManager.Instance;
            if (_manager == null) return;
            _manager.ChapterCardRequested += Show;
            ChapterFlow flow = _manager.Flow;
            if (flow != null && flow.IsRunning && flow.Phase == flow.Info.FirstPhase) Show(flow.Info);
        }

        private void OnDestroy()
        {
            if (_manager != null) _manager.ChapterCardRequested -= Show;
            SetShowing(false);
            ReleaseInput();
            _keyListener?.Dispose();
        }

        private IEnumerable<RectTransform> AllMoving()
        {
            foreach (RectTransform r in _letters) yield return r;
            yield return _numeralGroup;
            yield return _nameText != null ? _nameText.rectTransform : null;
            yield return _subText != null ? _subText.rectTransform : null;
        }

        // ------------------------------------------------------------------ text rules

        /// <summary>The line under the name: the verse if the chapter has one, else its question (not before an intro).</summary>
        public static string SubLine(ChapterInfo info)
        {
            if (info == null) return "";
            if (!string.IsNullOrWhiteSpace(info.Verse)) return info.Verse.Trim();
            if (!info.HasIntro && !string.IsNullOrWhiteSpace(info.Question)) return info.Question.Trim();
            return "";
        }

        /// <summary>Numeral for a neighbouring chapter, or null when there is none (before 1 or after 7).</summary>
        public static string Neighbour(int chapter, int offset, int lastChapter = 7)
        {
            int n = chapter + offset;
            return n >= 1 && n <= lastChapter ? CrescentLayout.Roman(n) : null;
        }

        /// <summary>Which of the five kit skies a chapter uses (1-based; the last entry repeats).</summary>
        public int SkyFor(int chapter) => SkyFor(_skyForChapter, chapter);

        public static int SkyFor(int[] map, int chapter)
        {
            if (map == null || map.Length == 0) return 1;
            int i = Mathf.Clamp(chapter - 1, 0, map.Length - 1);
            return Mathf.Clamp(map[i], 1, 5);
        }

        // ------------------------------------------------------------------ play

        public void Show(ChapterInfo info)
        {
            if (info == null) return;
            int n = info.Number;
            SetNode(_nodeBefore, _nodeBeforeText, Neighbour(n, -2));
            SetNode(_nodePrevious, _nodePreviousText, Neighbour(n, -1));
            SetNode(_nodeNext, _nodeNextText, Neighbour(n, 1));
            if (_medallionText != null) _medallionText.text = CrescentLayout.Roman(n);
            if (_numeralText != null) _numeralText.text = CrescentLayout.Roman(n);
            if (_nameText != null) _nameText.text = (info.Title ?? "").ToUpperInvariant();
            if (_subText != null) _subText.text = SubLine(info);
            int sky = SkyFor(n);
            if (_medallionArt != null && _skies != null && _skies.Length >= sky) _medallionArt.sprite = _skies[sky - 1];
            if (_playing != null) StopCoroutine(_playing);
            _playing = StartCoroutine(Play());
        }

        private static void SetNode(RectTransform node, TMP_Text text, string numeral)
        {
            if (node == null) return;
            node.gameObject.SetActive(numeral != null);
            if (text != null && numeral != null) text.text = numeral;
        }

        private IEnumerator Play()
        {
            // The dark stage covers the scene at once (a burn or the loading ritual may be revealing it).
            SetShowing(true);
            Apply(0f);
            _root.alpha = 1f;
            _root.blocksRaycasts = true;
            LockInput();
            CelestialMotion motion = CelestialMotion.Instance;
            while (motion != null && motion.Busy) yield return null;

            _skip = false;
            _keyListener?.Dispose();
            _keyListener = InputSystem.onAnyButtonPress.Call(_ => _skip = true);
            StartParticles();
            Sfx.Ui(SoundIds.StingerChapterReveal);
            Sfx.Ui(SoundIds.RevealHorizon, 0.8f);
            float t = 0f;
            int nextSweep = 0;
            bool burst = false, titleSound = false;
            while (t < Length)
            {
                if (_skip && t >= SkipAfter && t < FadeStart) t = FadeStart;
                else _skip = false;
                Apply(t);
                Time01 = t;
                if (!burst && t >= 1.75f)
                {
                    burst = true;
                    Sfx.Ui(SoundIds.RevealStars, 0.8f);
                    if (_particles != null) _particles.Burst(CelestialParticleKind.Burst, 110, CelestialHue.Gold, 1190.4f, 604.8f, 0f, 0f, 50f, 340f);
                }
                if (!titleSound && t >= 2.1f && t < FadeStart)
                {
                    titleSound = true;
                    Sfx.Ui(SoundIds.RevealTitle);
                }
                // The gold dust trail under the title: 15 sweeps, 80 ms apart, from x 134 to 941 (kit fx).
                while (nextSweep < 15 && t >= 2.1f + nextSweep * 0.08f)
                {
                    if (_particles != null)
                        _particles.Burst(CelestialParticleKind.Sweep, 6, nextSweep % 3 == 0 ? CelestialHue.Star : CelestialHue.Gold,
                            134.4f + nextSweep * 57.6f, 324f, 0f, 151.2f);
                    nextSweep++;
                }
                yield return null;
                t += UnityEngine.Time.unscaledDeltaTime;
            }
            Apply(Length);
            _keyListener?.Dispose();
            _keyListener = null;
            if (_particles != null) _particles.Clear(true);
            _root.alpha = 0f;
            _root.blocksRaycasts = false;
            ReleaseInput();
            SetShowing(false);
            Time01 = -1f;
            _playing = null;
            Finished?.Invoke();
        }

        private void StartParticles()
        {
            if (_particles == null) return;
            _particles.Clear(true);
            _particles.Emit(CelestialParticleKind.Dust, 14f, CelestialHue.Gold);
            _particles.Burst(CelestialParticleKind.Dust, 40, CelestialHue.Gold);
        }

        // ------------------------------------------------------------------ the kit's tracks

        /// <summary>Progress 0..1 of a track that starts at delay seconds and lasts duration seconds.</summary>
        public static float Track(float t, float delay, float duration, CelestialEase ease)
        {
            if (duration <= 0f) return t >= delay ? 1f : 0f;
            return ease.Evaluate(Mathf.Clamp01((t - delay) / duration));
        }

        private static readonly CelestialEase EaseIn = new CelestialEase(0.42f, 0f, 1f, 1f);

        /// <summary>Puts every layer where the kit's timeline has it at time t (seconds).</summary>
        public void Apply(float t)
        {
            CelestialEase cel = CelestialEase.Celestial, ember = CelestialEase.Ember, veil = CelestialEase.Veil;

            // L1 horizon line: scaleX 0 → 1 from the centre, Veil, 0.2 s + 1.4 s.
            if (_line != null) _line.localScale = new Vector3(Track(t, 0.2f, 1.4f, veil), 1f, 1f);

            // L2 orbit rings: opacity 0 → 1, rotate −25° → 0°, scale .85 → 1, Celestial, 0.5 s + 2.6 s.
            float k = Track(t, 0.5f, 2.6f, cel);
            if (_orbits != null)
            {
                _orbits.localEulerAngles = new Vector3(0f, 0f, 25f * (1f - k)); // CSS −25° (clockwise) = Unity +25°
                _orbits.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, k);
            }
            if (_orbitsGroup != null) _orbitsGroup.alpha = k;

            // L3 II / L4 IV / L5 I: opacity 0 → 1 (I to .5), scale .3 → 1, Ember, 0.6 s at 0.9 / 1.05 / 1.2 s.
            Pop(_nodePrevious, Track(t, 0.9f, 0.6f, ember), 1f);
            Pop(_nodeNext, Track(t, 1.05f, 0.6f, ember), 1f);
            Pop(_nodeBefore, Track(t, 1.2f, 0.6f, ember), 0.5f);

            // L6 medallion: opacity 0 → 1, scale .2 → 1, rotate −30° → 0°, Ember, 1.3 s + 1.1 s.
            k = Track(t, 1.3f, 1.1f, ember);
            if (_medallion != null)
            {
                _medallion.localScale = Vector3.one * Mathf.LerpUnclamped(0.2f, 1f, k);
                _medallion.localEulerAngles = new Vector3(0f, 0f, 30f * (1f - k));
                SetAlpha(_medallion, Mathf.Clamp01(k));
            }

            // L7 great C: inked in left to right (clip inset 100% → 0%), Celestial, 2.0 s + 1.0 s.
            k = Track(t, 2.0f, 1.0f, cel);
            if (_greatC != null)
            {
                _greatC.fillAmount = k;
                _greatC.color = new Color(1f, 1f, 1f, Mathf.Clamp01(k * 1.4f));
            }

            // L8–L13 "hapter", then L14/15 the numeral: opacity 0 → 1, x −.15em → 0, Celestial, 0.7 s, 90 ms apart from 2.3 s.
            const float em = 122.9f; // the title's font size (6.4cqw)
            for (int i = 0; i < _letters.Length; i++) Rise(_letters[i], Track(t, 2.3f + i * 0.09f, 0.7f, cel), new Vector2(-0.15f * em, 0f));
            Rise(_numeralGroup, Track(t, 2.84f, 0.7f, cel), new Vector2(-0.15f * em, 0f));

            // L16 name: opacity 0 → 1, y +1.2cqw → 0, letter spacing .6em → .3em, Celestial, 3.3 s + 1.1 s.
            k = Track(t, 3.3f, 1.1f, cel);
            if (_nameText != null)
            {
                Rise(_nameText.rectTransform, k, new Vector2(0f, -1.2f * 19.2f));
                _nameText.characterSpacing = Mathf.Lerp(60f, 30f, k);
            }

            // L17 line: opacity 0 → 1, y +1cqw → 0, Celestial, 3.8 s + 0.9 s.
            if (_subText != null) Rise(_subText.rectTransform, Track(t, 3.8f, 0.9f, cel), new Vector2(0f, -19.2f));

            // Everything fades out (ease-in) from 6.0 s over 0.9 s; the stage goes with it, so the game shows again.
            float fade = 1f - Track(t, FadeStart, 0.9f, EaseIn);
            if (_root != null) _root.alpha = t <= 0f ? 1f : fade;
        }

        private static void Pop(RectTransform node, float k, float targetAlpha)
        {
            if (node == null) return;
            node.localScale = Vector3.one * Mathf.LerpUnclamped(0.3f, 1f, k);
            SetAlpha(node, Mathf.Clamp01(k) * targetAlpha);
        }

        private void Rise(RectTransform rect, float k, Vector2 from)
        {
            if (rect == null) return;
            if (!_rest.TryGetValue(rect, out Vector2 rest)) { rest = rect.anchoredPosition; _rest[rect] = rest; }
            rect.anchoredPosition = rest + from * (1f - k);
            SetAlpha(rect, Mathf.Clamp01(k));
        }

        private static void SetAlpha(Component target, float alpha)
        {
            var group = target.GetComponent<CanvasGroup>();
            if (group != null) { group.alpha = alpha; return; }
            var graphic = target.GetComponent<Graphic>();
            if (graphic != null)
            {
                Color c = graphic.color;
                graphic.color = new Color(c.r, c.g, c.b, alpha);
            }
        }

        // ------------------------------------------------------------------ input

        private void LockInput()
        {
            if (_router == null) _router = FindFirstObjectByType<PlayerInputRouter>();
            if (_router != null && _router.Mode == InputMode.Exploration && !_lockedInput)
            {
                _router.SetMode(InputMode.None);
                _lockedInput = true;
            }
        }

        private void ReleaseInput()
        {
            if (!_lockedInput) return;
            _lockedInput = false;
            if (_router != null && _router.Mode == InputMode.None && !PauseMenu.GamePaused) _router.SetMode(InputMode.Exploration);
        }
    }
}
