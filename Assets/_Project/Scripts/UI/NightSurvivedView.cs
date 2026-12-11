// AI-assisted: Claude Code, 04.12.2026, the Celestial kit's Night Survived results (11_Motion/07_NightSurvived) rebuilt from its layers and timeline with the night's numeral, the dance's line and accuracy, shown after the nightly dance (Phase 15 Celestial step 5). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
using System;
using System.Collections;
using Ashes.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>
    /// UI_NightSurvived. After the dance: the game dims (0.9 s), the plate settles (0.2 s), the watching-sun crest unfurls
    /// (0.5 s, Ember) and its rays turn (40 s per turn), the title, the line and the bar rise in (0.9 / 1.12 / 1.34 s), the
    /// bar fills to the dance's accuracy with sparks at its head (1.7 s + 1.3 s), the gold brush stroke is painted (3.0 s),
    /// the seal stamps down with a shake and a gold burst (3.5 s), then glows and waits for a key (from 4.3 s; on its own
    /// after 12 s), and everything fades. The kit's sample text is live: "NIGHT III SURVIVED", the dance's line, "THE DANCE"
    /// with the accuracy, and the night's numeral on the seal.
    /// </summary>
    public class NightSurvivedView : MonoBehaviour
    {
        public const float WaitFrom = 4.3f;
        public const float AutoContinue = 12f;

        [SerializeField] private CanvasGroup _root;
        [SerializeField] private Image _dim;
        [SerializeField] private RectTransform _group;     // kit L10 (the shake)
        [SerializeField] private RectTransform _plate;     // L1
        [SerializeField] private CanvasGroup _plateGroup;
        [SerializeField] private RectTransform _crest;     // L2
        [SerializeField] private CanvasGroup _crestGroup;
        [SerializeField] private RectTransform _rays;      // L9
        [SerializeField] private TMP_Text _title;          // L3
        [SerializeField] private TMP_Text _quote;          // L4
        [SerializeField] private CanvasGroup _bar;         // L5
        [SerializeField] private Image _barFill;           // L6
        [SerializeField] private TMP_Text _barValue;
        [SerializeField] private float _trackPad = 80f / 1066f;
        [SerializeField] private Vector2 _trackFromTo = new Vector2(675f, 1342f); // the fill's head runs between these x (kit px)
        [SerializeField] private Image _brush;             // L7
        [SerializeField] private RectTransform _seal;      // L8
        [SerializeField] private CanvasGroup _sealGroup;
        [SerializeField] private TMP_Text _sealText;
        [SerializeField] private Image _sealGlow;
        [SerializeField] private CelestialParticles _particles;

        private Vector2 _groupRest;
        private bool _restRead;
        private static int _showing;
        private bool _counted;

        public static NightSurvivedView Instance { get; private set; }

        /// <summary>True while a Night Survived screen is up (notices wait under it).</summary>
        public static bool AnyShowing => _showing > 0;

        /// <summary>Seconds into the screen (−1 when not showing), for tests.</summary>
        public float Time01 { get; private set; } = -1f;

        /// <summary>Tests: same as a key press once the seal waits.</summary>
        public void Continue() => _continue = true;

        private bool _continue;

        private void Awake()
        {
            Instance = this;
            if (_root != null) { _root.alpha = 0f; _root.blocksRaycasts = false; }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            SetShowing(false);
        }

        private void SetShowing(bool on)
        {
            if (on == _counted) return;
            _counted = on;
            _showing += on ? 1 : -1;
        }

        /// <summary>"NIGHT III SURVIVED".</summary>
        public static string TitleFor(int night) => "NIGHT " + CrescentLayout.Roman(night) + " SURVIVED";

        /// <summary>The bar's fill 0..1 at time t for this accuracy (kit: scaleX 0 → 1, Celestial, 1.7 s + 1.3 s).</summary>
        public static float FillAt(float t, float accuracy) => Mathf.Clamp01(accuracy) * ChapterRevealView.Track(t, 1.7f, 1.3f, CelestialEase.Celestial);

        /// <summary>Plays the screen until the player continues (run as a coroutine).</summary>
        public IEnumerator Play(int night, string line, float accuracy)
        {
            if (!_restRead) { _restRead = true; if (_group != null) _groupRest = _group.anchoredPosition; }
            if (_title != null) _title.text = TitleFor(night);
            if (_quote != null) _quote.text = string.IsNullOrWhiteSpace(line) ? "" : "“" + line.Trim() + "”";
            if (_barValue != null) _barValue.text = Mathf.RoundToInt(Mathf.Clamp01(accuracy) * 100f) + "%";
            if (_sealText != null) _sealText.text = CrescentLayout.Roman(night);
            SetShowing(true);
            _root.alpha = 1f;
            _root.blocksRaycasts = true;
            _continue = false;
            IDisposable listener = InputSystem.onAnyButtonPress.Call(_ => { if (Time01 >= WaitFrom) _continue = true; });
            if (_particles != null) _particles.Clear(true);
            Ashes.Audio.Sfx.Ui(Ashes.Audio.SoundIds.NightDim);

            float t = 0f, nextSpark = 1.7f;
            bool stamped = false, rising = false;
            while (true)
            {
                Apply(t, accuracy);
                Time01 = t;
                while (t >= nextSpark && nextSpark <= 3.0f + 1e-3f)
                {
                    float head = Mathf.Lerp(_trackFromTo.x, _trackFromTo.y, FillAt(nextSpark, accuracy));
                    if (_particles != null) _particles.Burst(CelestialParticleKind.Sweep, 5, CelestialHue.Star, head, 625f, 0f, 4f);
                    nextSpark += 0.1f;
                }
                if (!stamped && t >= 3.95f)
                {
                    stamped = true;
                    Ashes.Audio.Sfx.Ui(Ashes.Audio.SoundIds.NightSeal);
                    Ashes.Audio.Sfx.Ui(Ashes.Audio.SoundIds.NightGlow, 0.8f);
                    if (_particles != null)
                    {
                        _particles.Burst(CelestialParticleKind.Burst, 120, CelestialHue.Gold, 960f, 763.2f, 0f, 0f, 60f, 360f);
                        _particles.Burst(CelestialParticleKind.Burst, 30, CelestialHue.Ember, 960f, 763.2f, 0f, 0f, 30f, 160f);
                    }
                }
                if (!rising && t >= 4.2f)
                {
                    rising = true;
                    if (_particles != null) _particles.Emit(CelestialParticleKind.Rise, 6f, CelestialHue.Gold);
                }
                if (t >= WaitFrom && (_continue || t >= AutoContinue)) break;
                yield return null;
                t += Time.unscaledDeltaTime;
            }
            listener.Dispose();

            // Fade back to the game.
            if (_particles != null) _particles.Clear(false);
            for (float f = 0f; f < 0.6f; f += Time.unscaledDeltaTime)
            {
                _root.alpha = 1f - f / 0.6f;
                yield return null;
            }
            _root.alpha = 0f;
            _root.blocksRaycasts = false;
            if (_particles != null) _particles.Clear(true);
            Time01 = -1f;
            SetShowing(false);
        }

        private static readonly CelestialEase BrushWipe = new CelestialEase(0.3f, 0.7f, 0.3f, 1f);
        private static readonly CelestialEase SealStamp = new CelestialEase(0.6f, 0f, 0.9f, 0.6f);
        private static readonly CelestialEase InOut = new CelestialEase(0.42f, 0f, 0.58f, 1f);

        /// <summary>Puts every layer where the kit's timeline has it at time t.</summary>
        public void Apply(float t, float accuracy)
        {
            CelestialEase cel = CelestialEase.Celestial, ember = CelestialEase.Ember;

            // Scene B dims (brightness .4) over 0.9 s.
            if (_dim != null) _dim.color = new Color(0f, 0f, 0f, 0.6f * ChapterRevealView.Track(t, 0f, 0.9f, cel));

            // L1 plate: opacity 0 → 1, scale 1.08 → 1 (out of a blur), Celestial, 0.2 s + 0.9 s.
            float k = ChapterRevealView.Track(t, 0.2f, 0.9f, cel);
            if (_plate != null) _plate.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, k);
            if (_plateGroup != null) _plateGroup.alpha = k;

            // L2 crest: opacity 0 → 1, scale .4 → 1, rotate −60° → 0°, Ember, 0.5 s + 1.0 s; L9 rays turn from 1.5 s (40 s per turn).
            k = ChapterRevealView.Track(t, 0.5f, 1.0f, ember);
            if (_crest != null)
            {
                _crest.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, k);
                _crest.localEulerAngles = new Vector3(0f, 0f, 60f * (1f - k));
            }
            if (_crestGroup != null) _crestGroup.alpha = Mathf.Clamp01(k);
            if (_rays != null) _rays.localEulerAngles = new Vector3(0f, 0f, -360f * Mathf.Max(0f, t - 1.5f) / 40f);

            // L3 title, L4 line, L5 bar: y +1cqw → 0, opacity 0 → 1, Celestial, 0.7 s at 0.9 / 1.12 / 1.34 s.
            Rise(_title, ChapterRevealView.Track(t, 0.9f, 0.7f, cel));
            Rise(_quote, ChapterRevealView.Track(t, 1.12f, 0.7f, cel));
            if (_bar != null)
            {
                k = ChapterRevealView.Track(t, 1.34f, 0.7f, cel);
                _bar.alpha = k;
                ((RectTransform)_bar.transform).localPosition = new Vector3(((RectTransform)_bar.transform).localPosition.x, BarRestY - 19.2f * (1f - k), 0f);
            }

            // L6 fill: to the dance's accuracy, Celestial, 1.7 s + 1.3 s.
            if (_barFill != null) _barFill.fillAmount = _trackPad + FillAt(t, accuracy) * (1f - 2f * _trackPad);

            // L7 brush stroke: painted left to right (clip inset 100% → 0%), BrushWipe, 3.0 s + 0.7 s.
            if (_brush != null) _brush.fillAmount = ChapterRevealView.Track(t, 3.0f, 0.7f, BrushWipe);

            // L8 seal: opacity 0 → 1, scale 2.6 → 1, rotate −25° → 0°, SealStamp, 3.5 s + 0.45 s; glows from 4.3 s (1.1 s, alternate).
            k = ChapterRevealView.Track(t, 3.5f, 0.45f, SealStamp);
            if (_seal != null)
            {
                _seal.localScale = Vector3.one * Mathf.Lerp(2.6f, 1f, k);
                _seal.localEulerAngles = new Vector3(0f, 0f, 25f * (1f - k));
            }
            if (_sealGroup != null) _sealGroup.alpha = k;
            if (_sealGlow != null)
            {
                float glow = 0f;
                if (t >= WaitFrom)
                {
                    float cycle = (t - WaitFrom) / 1.1f;
                    float phase = cycle - Mathf.Floor(cycle);
                    bool back = ((int)Mathf.Floor(cycle)) % 2 == 1;
                    glow = InOut.Evaluate(back ? 1f - phase : phase) * 0.95f;
                }
                _sealGlow.color = new Color(1f, 0.71f, 0.35f, glow);
            }

            // L10 shake when the seal lands: 3.95 s, 320 ms (−5, +4) → (4, −3) → (−2, 1) → 0 px.
            if (_group != null) _group.anchoredPosition = _groupRest + Shake(t - 3.95f);
        }

        private float _barRestY = float.NaN;

        private float BarRestY
        {
            get
            {
                if (float.IsNaN(_barRestY) && _bar != null) _barRestY = ((RectTransform)_bar.transform).localPosition.y;
                return _barRestY;
            }
        }

        private readonly System.Collections.Generic.Dictionary<TMP_Text, float> _textRest = new System.Collections.Generic.Dictionary<TMP_Text, float>();

        private void Rise(TMP_Text text, float k)
        {
            if (text == null) return;
            if (!_textRest.TryGetValue(text, out float rest)) { rest = text.rectTransform.anchoredPosition.y; _textRest[text] = rest; }
            text.rectTransform.anchoredPosition = new Vector2(text.rectTransform.anchoredPosition.x, rest - 19.2f * (1f - k));
            text.alpha = Mathf.Clamp01(k);
        }

        /// <summary>The kit's stamp shake (CSS px, y down) as a Unity offset (y up).</summary>
        public static Vector2 Shake(float since)
        {
            if (since < 0f || since >= 0.32f) return Vector2.zero;
            float k = CelestialEase.Celestial.Evaluate(since / 0.32f) * 4f; // 5 keyframes, 4 spans
            Vector2[] keys = { Vector2.zero, new Vector2(-5f, 4f), new Vector2(4f, -3f), new Vector2(-2f, 1f), Vector2.zero };
            int i = Mathf.Min(3, (int)k);
            Vector2 css = Vector2.Lerp(keys[i], keys[i + 1], k - i);
            return new Vector2(css.x, -css.y);
        }
    }
}
