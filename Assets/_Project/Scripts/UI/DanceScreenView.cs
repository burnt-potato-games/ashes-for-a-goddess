// AI-assisted: Claude Code, 04.12.2026, the Celestial dance screen (UI_Dance): an abyss veil board, star-gold lane threads, notes as crescent gems that light near the line, ring targets that flare with a sparkle and a gold burst on a hit, misses that turn Rose Dawn and sink; the board rises in and fades out (Phase 15 Celestial step 8). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>
    /// Built by Ashes &gt; UI &gt; Build Celestial Dance Screen. DanceMinigame keeps the timing and grading and asks this
    /// view to draw: <see cref="MakeNote"/>, <see cref="Approach"/>, <see cref="Judge"/>, <see cref="Press"/>,
    /// <see cref="SetScore"/>. All motion uses unscaled time.
    /// </summary>
    public class DanceScreenView : MonoBehaviour
    {
        public const float LaneWidth = 132f;
        public const float HitLineY = -300f;
        public const float TopLineY = 330f;
        public const float NoteSize = 104f;
        public const float LitWithin = 0.22f;
        private static readonly string[] Arrows = { "←", "↑", "↓", "→" };

        [SerializeField] private CanvasGroup _board;
        [SerializeField] private RectTransform _lanes;
        [SerializeField] private RectTransform[] _laneLines = new RectTransform[4];
        [SerializeField] private RectTransform[] _targets = new RectTransform[4];
        [SerializeField] private Image[] _targetGlows = new Image[4];
        [SerializeField] private RectTransform[] _targetSparkles = new RectTransform[4];
        [SerializeField] private Image _headerRule;
        [SerializeField] private TMP_Text _nightText;
        [SerializeField] private TMP_Text _scoreText;
        [SerializeField] private CelestialParticles _particles;
        [SerializeField] private Sprite _noteSprite;
        [SerializeField] private Sprite _noteLitSprite;
        [SerializeField] private TMP_FontAsset _arrowFont;

        public RectTransform Lanes => _lanes;
        public float HitY => HitLineY;
        public float TopY => TopLineY;

        /// <summary>The x of lane 1..4 on the board.</summary>
        public static float LaneX(int lane) => (lane - 2.5f) * LaneWidth;

        /// <summary>Where a note is drawn when it is this many seconds from the line (fallSeconds = time from top to line).</summary>
        public static float NoteY(float ahead, float fallSeconds) => HitLineY + Mathf.Max(-46f, ahead / fallSeconds * (TopLineY - HitLineY));

        /// <summary>The score line for this accuracy.</summary>
        public static string ScoreLine(int percent) => percent + "%";

        // ------------------------------------------------------------------ entrance and exit

        /// <summary>Shows the board for this night of the Long Count: it rises in, the lanes draw down, the targets pop.</summary>
        public void Open(int night)
        {
            if (_board != null) ((RectTransform)_board.transform).anchoredPosition += new Vector2(520f, 0f); // beside the dancer, not over her (Merve 08.12)
            if (_nightText != null) _nightText.text = "NIGHT " + CrescentLayout.Roman(night);
            if (_scoreText != null) _scoreText.text = "";
            Ashes.Audio.Sfx.Ui(Ashes.Audio.SoundIds.DanceBoardIn);
            StartCoroutine(Entrance());
        }

        private IEnumerator Entrance()
        {
            var board = (RectTransform)_board.transform;
            Vector2 rest = board.anchoredPosition;
            foreach (RectTransform line in _laneLines) if (line != null) line.localScale = new Vector3(1f, 0f, 1f);
            foreach (RectTransform target in _targets) if (target != null) target.localScale = Vector3.zero;
            if (_headerRule != null) _headerRule.fillAmount = 0f;
            const float seconds = 1.3f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = CelestialEase.Celestial.Evaluate(Mathf.Clamp01(t / 0.6f));
                _board.alpha = k;
                board.anchoredPosition = rest + new Vector2(0f, -40f * (1f - k));
                if (_headerRule != null) _headerRule.fillAmount = CelestialEase.Veil.Evaluate(Mathf.Clamp01((t - 0.25f) / 0.6f));
                for (int i = 0; i < 4; i++)
                {
                    float lane = CelestialEase.Veil.Evaluate(Mathf.Clamp01((t - 0.3f - 0.08f * i) / 0.5f));
                    if (_laneLines[i] != null) _laneLines[i].localScale = new Vector3(1f, lane, 1f);
                    float pop = Mathf.Clamp01((t - 0.55f - 0.08f * i) / 0.4f);
                    if (_targets[i] != null) _targets[i].localScale = Vector3.one * (pop <= 0f ? 0f : CelestialEase.Ember.Evaluate(pop));
                }
                yield return null;
            }
            _board.alpha = 1f;
            board.anchoredPosition = rest;
            if (_headerRule != null) _headerRule.fillAmount = 1f;
            foreach (RectTransform line in _laneLines) if (line != null) line.localScale = Vector3.one;
            foreach (RectTransform target in _targets) if (target != null) target.localScale = Vector3.one;
        }

        /// <summary>The board fades and settles before the results; then the caller destroys it.</summary>
        public IEnumerator Close()
        {
            float from = _board.alpha;
            var board = (RectTransform)_board.transform;
            Vector2 rest = board.anchoredPosition;
            const float seconds = 0.4f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                _board.alpha = Mathf.Lerp(from, 0f, k);
                board.anchoredPosition = rest + new Vector2(0f, 20f * k);
                yield return null;
            }
            _board.alpha = 0f;
        }

        // ------------------------------------------------------------------ notes

        /// <summary>A new note: a crescent gem with the lane's arrow.</summary>
        public Image MakeNote(int lane)
        {
            var go = new GameObject("Note", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_lanes, false);
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(NoteSize, NoteSize);
            Image gem = go.GetComponent<Image>();
            gem.sprite = _noteSprite;
            gem.raycastTarget = false;
            var arrowGo = new GameObject("Arrow", typeof(RectTransform));
            arrowGo.transform.SetParent(rect, false);
            var arrowRect = (RectTransform)arrowGo.transform;
            arrowRect.sizeDelta = new Vector2(NoteSize, NoteSize);
            var arrow = arrowGo.AddComponent<TextMeshProUGUI>();
            if (_arrowFont != null) arrow.font = _arrowFont;
            arrow.text = Arrows[Mathf.Clamp(lane, 1, 4) - 1];
            arrow.fontSize = 26f;
            arrow.fontStyle = FontStyles.Bold;
            arrow.alignment = TextAlignmentOptions.Center;
            arrow.color = CrescentMenuItem.GoldHi;
            arrow.raycastTarget = false;
            return gem;
        }

        /// <summary>A note this many seconds from the line: the gem lights up when it is close.</summary>
        public void Approach(Image note, float ahead)
        {
            bool lit = Mathf.Abs(ahead) <= LitWithin;
            Sprite sprite = lit && _noteLitSprite != null ? _noteLitSprite : _noteSprite;
            if (note.sprite != sprite) note.sprite = sprite;
        }

        /// <summary>A judged note: a hit flares on its target and bursts; a miss turns Rose Dawn and sinks away.</summary>
        public void Judge(Image note, int lane, bool hit)
        {
            if (note == null) return;
            StartCoroutine(hit ? Hit(note, lane) : Miss(note));
            if (hit) StartCoroutine(Flare(lane - 1, 1f));
        }

        private IEnumerator Hit(Image note, int lane)
        {
            RectTransform rect = note.rectTransform;
            if (_particles != null)
            {
                // The particles use the kit's canvas: x from the left, y from the top, on 1920×1080 centred on the board.
                Vector2 at = _lanes.anchoredPosition + new Vector2(LaneX(lane), HitLineY);
                _particles.Burst(CelestialParticleKind.Burst, 12, CelestialHue.Gold, 960f + at.x, 540f - at.y, 0f, 0f, 40f, 220f);
            }
            const float seconds = 0.2f;
            for (float t = 0f; t < seconds && note != null; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                rect.localScale = Vector3.one * Mathf.Lerp(1f, 1.5f, k);
                note.color = new Color(1f, 1f, 1f, 1f - k);
                yield return null;
            }
            if (note != null) Destroy(note.gameObject);
        }

        private IEnumerator Miss(Image note)
        {
            RectTransform rect = note.rectTransform;
            Vector2 from = rect.anchoredPosition;
            Color rose = SuspicionView.RoseDawn;
            const float seconds = 0.45f;
            for (float t = 0f; t < seconds && note != null; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                rect.anchoredPosition = from + new Vector2(0f, -40f * k);
                note.color = new Color(rose.r, rose.g, rose.b, 1f - k);
                yield return null;
            }
            if (note != null) Destroy(note.gameObject);
        }

        // ------------------------------------------------------------------ targets and score

        /// <summary>A lane key was pressed: its target glows briefly (a hit flares brighter, from Judge).</summary>
        public void Press(int lane)
        {
            if (lane >= 1 && lane <= 4) StartCoroutine(Flare(lane - 1, 0.45f));
        }

        private IEnumerator Flare(int index, float strength)
        {
            if (index < 0 || index > 3) yield break;
            Image glow = _targetGlows[index];
            RectTransform sparkle = _targetSparkles[index];
            RectTransform target = _targets[index];
            const float seconds = 0.32f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                float pulse = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);
                if (glow != null)
                {
                    glow.color = new Color(1f, 1f, 1f, strength * (1f - k));
                    glow.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.25f, CelestialEase.Celestial.Evaluate(k));
                }
                if (sparkle != null && strength >= 1f)
                {
                    sparkle.localScale = Vector3.one * pulse;
                    sparkle.localEulerAngles = new Vector3(0f, 0f, -150f * k);
                }
                if (target != null) target.localScale = Vector3.one * (1f + 0.08f * strength * pulse);
                yield return null;
            }
            if (glow != null) glow.color = new Color(1f, 1f, 1f, 0f);
            if (sparkle != null && strength >= 1f) sparkle.localScale = Vector3.zero;
            if (target != null) target.localScale = Vector3.one;
        }

        public void SetScore(int percent)
        {
            if (_scoreText != null) _scoreText.text = ScoreLine(percent);
        }
    }
}
