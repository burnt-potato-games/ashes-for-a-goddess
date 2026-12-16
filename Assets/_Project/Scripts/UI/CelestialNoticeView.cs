// AI-assisted: Claude Code, 04.12.2026, the Celestial kit's notice (11_Motion/08_CelestialNotice) rebuilt from its layers and timeline with a live tag, badge and line, for every toast (Phase 15 Celestial step 4; a kit icon on the blank badge: step 9). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>What a notice is about: its tag and badge.</summary>
    public enum NoticeKind
    {
        /// <summary>Narration and hints: no tag, the blank diamond.</summary>
        Plain,
        /// <summary>"NEW CLUE", the journal badge.</summary>
        Clue,
        /// <summary>"NEW QUESTION", the journal badge.</summary>
        Question,
        /// <summary>"SECRET OVERHEARD", the ear badge (eavesdropping).</summary>
        Secret,
        /// <summary>"NIGHT FALLS", the moon badge.</summary>
        Night,
        /// <summary>"FAVOR OF THE KING", the sun badge.</summary>
        Favor,
        /// <summary>"CAUGHT", the blank diamond.</summary>
        Caught,
    }

    /// <summary>
    /// Plays one Celestial notice (kit 08_CelestialNotice, top right): the plate glides in from the right (0.3 s, 0.8 s,
    /// Celestial), the gold rule draws (0.5 s), the crescent rises and the sunburst fans out (0.7 s, Ember), the tag drops
    /// in (0.9 s), the diamond badge pops with a sparkle (1.1 s, Ember; 30 star sparks at 1.3 s), the line clears in
    /// (1.2 s), and at 3.8 s it dissolves into gold and rose dust (0.8 s, 160 + 40 sparks over the plate). The kit's sample
    /// tag and line are live text. Time stands still while the game is paused.
    /// </summary>
    public class CelestialNoticeView : MonoBehaviour
    {
        public const float ExitAt = 3.8f;
        public const float HurriedExitAt = 3.0f;
        public const float ExitSeconds = 0.8f;

        [SerializeField] private RectTransform _plate;
        [SerializeField] private CanvasGroup _plateGroup;
        [SerializeField] private RectTransform _rule;
        [SerializeField] private RectTransform _sun;
        [SerializeField] private CanvasGroup _sunGroup;
        [SerializeField] private RectTransform _tag;
        [SerializeField] private CanvasGroup _tagGroup;
        [SerializeField] private TMP_Text _tagText;
        [SerializeField] private RectTransform _badge;
        [SerializeField] private Image _badgeImage;
        [SerializeField] private TMP_Text _line;
        [SerializeField] private CelestialParticles _particles;

        [Header("Badges")]
        [SerializeField] private Sprite _badgeJournal;
        [SerializeField] private Sprite _badgeSun;
        [SerializeField] private Sprite _badgeMoon;
        [SerializeField] private Sprite _badgeEar;
        [SerializeField] private Sprite _badgeBlank;
        [Tooltip("A kit icon on the blank badge (Phase 15 step 9): the eye when caught, an ember for a plain notice.")]
        [SerializeField] private Image _badgeGlyph;
        [SerializeField] private Sprite _glyphEye;
        [SerializeField] private Sprite _glyphEmber;

        /// <summary>A kit picture of the notice by name part (the plate, the gold rule), for the speech box.</summary>
        public Image Art(string part)
        {
            foreach (Image image in GetComponentsInChildren<Image>(true))
                if (image.sprite != null && image.sprite.name.Contains(part)) return image;
            return null;
        }

        public TMP_FontAsset LineFont => _line != null ? _line.font : null;
        public TMP_FontAsset TagFont => _tagText != null ? _tagText.font : LineFont;

        private Vector2 _plateRest;
        private Vector2 _tagRest;
        private bool _restRead;

        /// <summary>Seconds into the notice on screen (−1 when none), for tests.</summary>
        public float Time01 { get; private set; } = -1f;

        /// <summary>The tag text for a kind ("" = no tag).</summary>
        public static string TagFor(NoticeKind kind)
        {
            switch (kind)
            {
                case NoticeKind.Clue: return "NEW CLUE";
                case NoticeKind.Question: return "NEW QUESTION";
                case NoticeKind.Secret: return "SECRET OVERHEARD";
                case NoticeKind.Night: return "NIGHT FALLS";
                case NoticeKind.Favor: return "FAVOR OF THE KING";
                case NoticeKind.Caught: return "CAUGHT";
                default: return "";
            }
        }

        /// <summary>How long the notice stays before it dissolves: the kit's 3.8 s, sooner when more are waiting, longer for long lines.</summary>
        public static float ExitTime(string text, bool hurry)
        {
            float exit = hurry ? HurriedExitAt : ExitAt;
            int length = string.IsNullOrEmpty(text) ? 0 : text.Length;
            if (length > 90) exit += Mathf.Min(2f, (length - 90) / 45f); // time to read a long line
            return exit;
        }

        /// <summary>The kit icon drawn on the blank badge for this kind ("" when the badge has its own picture).</summary>
        public static string GlyphFor(NoticeKind kind)
        {
            switch (kind)
            {
                case NoticeKind.Caught: return "Eye";
                case NoticeKind.Plain: return "Ember";
                default: return "";
            }
        }

        private Sprite BadgeFor(NoticeKind kind)
        {
            switch (kind)
            {
                case NoticeKind.Clue:
                case NoticeKind.Question: return _badgeJournal;
                case NoticeKind.Secret: return _badgeEar;
                case NoticeKind.Night: return _badgeMoon;
                case NoticeKind.Favor: return _badgeSun;
                default: return _badgeBlank;
            }
        }

        private void ReadRest()
        {
            if (_restRead) return;
            _restRead = true;
            if (_plate != null) _plateRest = _plate.anchoredPosition;
            if (_tag != null) _tagRest = _tag.anchoredPosition;
        }

        /// <summary>Plays one notice to the end (run it as a coroutine).</summary>
        public IEnumerator Play(string text, NoticeKind kind, bool hurry)
        {
            ReadRest();
            string tag = TagFor(kind);
            if (_tagText != null) _tagText.text = tag;
            if (_tag != null)
            {
                _tag.gameObject.SetActive(tag.Length > 0);
                if (_tagText != null && tag.Length > 0)
                {
                    float width = _tagText.GetPreferredValues(tag).x;
                    _tag.sizeDelta = new Vector2(width + 230f, _tag.sizeDelta.y); // the blank tag's padding and end diamonds, with room like the kit
                }
            }
            if (_badgeImage != null) _badgeImage.sprite = BadgeFor(kind);
            if (_badgeGlyph != null)
            {
                string glyph = GlyphFor(kind);
                _badgeGlyph.sprite = glyph == "Eye" ? _glyphEye : glyph == "Ember" ? _glyphEmber : null;
                _badgeGlyph.enabled = _badgeGlyph.sprite != null;
            }
            // The ear is the kit's tightly cropped L5 layer (110 px); the other badges are padded components at 1.5×.
            if (_badge != null) _badge.sizeDelta = Vector2.one * (kind == NoticeKind.Secret ? 110f : 195f);
            if (_line != null) _line.text = text ?? "";
            float exit = ExitTime(text, hurry);
            float end = exit + ExitSeconds;
            gameObject.SetActive(true);
            Ashes.Audio.Sfx.Ui(Ashes.Audio.SoundIds.NoticeIn, 0.8f);

            bool sparkle = false, dissolve = false;
            float t = 0f;
            while (t < end)
            {
                Apply(t, exit);
                Time01 = t;
                if (!sparkle && t >= 1.3f)
                {
                    sparkle = true;
                    Ashes.Audio.Sfx.Ui(Ashes.Audio.SoundIds.NoticeBadge, 0.6f);
                    if (_particles != null) _particles.Burst(CelestialParticleKind.Burst, 30, CelestialHue.Star, 1516.8f, 256.5f, 0f, 0f, 30f, 160f);
                }
                if (!dissolve && t >= exit + 0.05f)
                {
                    dissolve = true;
                    Ashes.Audio.Sfx.Ui(Ashes.Audio.SoundIds.NoticeDissolve, 0.6f);
                    if (_particles != null)
                    {
                        _particles.Burst(CelestialParticleKind.Burst, 160, CelestialHue.Gold, 1516.8f, 183.9f, 345.6f, 107.1f, 10f, 90f);
                        _particles.Burst(CelestialParticleKind.Burst, 40, CelestialHue.Rose, 1516.8f, 183.9f, 345.6f, 107.1f, 10f, 60f);
                    }
                }
                yield return null;
                if (!PauseMenu.GamePaused) t += Time.unscaledDeltaTime;
            }
            Apply(end, exit);
            Time01 = -1f;
            // Let the dust finish before the next notice glides in.
            float until = Time.realtimeSinceStartup + 0.4f;
            while (_particles != null && _particles.LiveCount > 0 && Time.realtimeSinceStartup < until) yield return null;
        }

        private static readonly CelestialEase EaseIn = new CelestialEase(0.42f, 0f, 1f, 1f);

        /// <summary>Puts every layer where the kit's timeline has it at time t, with the dissolve at exit.</summary>
        public void Apply(float t, float exit = ExitAt)
        {
            ReadRest();
            CelestialEase cel = CelestialEase.Celestial, ember = CelestialEase.Ember, veil = CelestialEase.Veil;

            // L1 plate: x +30cqw (576 px) → 0, opacity 0 → 1, Celestial, 0.3 s + 0.8 s; out: opacity → 0, ease-in, exit + 0.8 s.
            float k = ChapterRevealView.Track(t, 0.3f, 0.8f, cel);
            if (_plate != null) _plate.anchoredPosition = _plateRest + new Vector2(576f * (1f - k), 0f);
            float leave = 1f - ChapterRevealView.Track(t, exit, ExitSeconds, EaseIn);
            if (_plateGroup != null) _plateGroup.alpha = Mathf.Clamp01(k) * leave;

            // L2 rule: scaleX 0 → 1, Veil, 0.5 s + 0.7 s.
            if (_rule != null) _rule.localScale = new Vector3(ChapterRevealView.Track(t, 0.5f, 0.7f, veil), 1f, 1f);

            // L3 crescent and sunburst: rotate −90° → 0°, scale .4 → 1, opacity 0 → 1, Ember, 0.7 s + 1.0 s.
            k = ChapterRevealView.Track(t, 0.7f, 1.0f, ember);
            if (_sun != null)
            {
                _sun.localEulerAngles = new Vector3(0f, 0f, 90f * (1f - k));
                _sun.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, k);
            }
            if (_sunGroup != null) _sunGroup.alpha = Mathf.Clamp01(k);

            // L4 tag: y −1cqw → 0, opacity 0 → 1, Celestial, 0.9 s + 0.6 s.
            k = ChapterRevealView.Track(t, 0.9f, 0.6f, cel);
            if (_tag != null) _tag.anchoredPosition = _tagRest + new Vector2(0f, 19.2f * (1f - k));
            if (_tagGroup != null) _tagGroup.alpha = Mathf.Clamp01(k);

            // L5 badge: scale 0 → 1, Ember, 1.1 s + 0.5 s (the diamond's 45° is in the art).
            if (_badge != null) _badge.localScale = Vector3.one * Mathf.Max(0f, ChapterRevealView.Track(t, 1.1f, 0.5f, ember));

            // L6 line: opacity 0 → 1 (out of a blur), Celestial, 1.2 s + 0.7 s.
            if (_line != null) _line.alpha = Mathf.Clamp01(ChapterRevealView.Track(t, 1.2f, 0.7f, cel));
        }
    }
}
