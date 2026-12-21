// AI-assisted: Codex, 20.12.2026, HUD marker for the current quest. Reviewed by pending.
// AI-assisted: Claude Code, 22.11.2026, HUD goal line and day / night tag (Phase 8; hidden while a conversation is open: Phase 9 playtest fix, 23.11.2026; moon phase icon from the UI kit, 23.11.2026; Celestial look: the moon medallion with its turning glyph ring, the gold rule that draws in with a glint and the rising text, Phase 15 step 8, 04.12.2026). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
using Ashes.Core;
using Ashes.Gameplay;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace Ashes.UI
{
    /// <summary>
    /// Top left of UI_HUD: the goal line ("Why does the other dancer carry a blade?", at nightfall
    /// "Perform in the Throne Hall") and the time tag ("Day 1 · Morning" / "Night 1"). Updated by
    /// DayNightManager.GoalChanged, no polling. Hidden while a conversation screen is open (it has its own
    /// chapter heading; the HUD line showed through under it), by ConversationController.AnyOpenChanged.
    /// </summary>
    public class GoalLineView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _goalText;
        [SerializeField] private TMP_Text _timeTagText;

        [Tooltip("Moon phase icon next to the time tag (design.md: full, waning half, dark, waxing half, almost full).")]
        [SerializeField] private Image _moonImage;
        [Tooltip("UI_Moon_Full, UI_Moon_WaningHalf, UI_Moon_Dark, UI_Moon_WaxingHalf, UI_Moon_AlmostFull.")]
        [SerializeField] private Sprite[] _moonSprites = new Sprite[5];

        [Header("Celestial (Phase 15 step 8, optional)")]
        [Tooltip("The astrolabe's eight lit moons (0 dark … 4 full … 7 waning crescent); the chapter's moon comes from the Long Count.")]
        [SerializeField] private Sprite[] _celestialMoons = new Sprite[0];
        [Tooltip("The gold rule under the time tag (Image, Filled horizontal): it draws in from the left when the goal changes.")]
        [SerializeField] private Image _rule;
        [Tooltip("A glint that rides the rule's tip while it draws.")]
        [SerializeField] private RectTransform _glint;
        [Tooltip("The time tag and goal text: they rise in when the goal changes.")]
        [SerializeField] private CanvasGroup _textGroup;
        [Tooltip("The glyph ring around the moon medallion: turns slowly (one turn per HaloTurnSeconds).")]
        [SerializeField] private RectTransform _halo;

        public const float HaloTurnSeconds = 120f;
        public const float AnnounceSeconds = 0.9f;

        private DayNightManager _manager;
        private Canvas _canvas;
        private string _shownGoal;
        private Coroutine _announce;
        private Coroutine _haloTurn;
        private Vector2 _textRest;
        private bool _textRestRead;

        /// <summary>True while the HUD is hidden for a conversation.</summary>
        public bool HiddenForConversation => _canvas != null && !_canvas.enabled;

        /// <summary>True while a new goal is being announced (rule drawing, text rising).</summary>
        public bool Announcing => _announce != null;

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            if (_canvas != null) gameObject.AddComponent<QuestMarkerView>();
        }

        private void OnEnable()
        {
            ConversationController.AnyOpenChanged += OnConversationOpenChanged;
            OnConversationOpenChanged(ConversationController.AnyOpen);
            if (_halo != null) _haloTurn = StartCoroutine(TurnHalo());
        }

        private void OnDisable()
        {
            ConversationController.AnyOpenChanged -= OnConversationOpenChanged;
            _haloTurn = null;
            if (_announce != null)
            {
                // Cut short: leave the goal fully shown.
                _announce = null;
                if (_rule != null) _rule.fillAmount = 1f;
                if (_glint != null) _glint.localScale = Vector3.zero;
                if (_textGroup != null) _textGroup.alpha = 1f;
                if (_textGroup != null && _textRestRead) ((RectTransform)_textGroup.transform).anchoredPosition = _textRest;
            }
        }

        // The HUD is also away in the small films and while Sahra dances (Merve 08.12).
        private void LateUpdate()
        {
            if (_canvas != null) _canvas.enabled = !ConversationController.AnyOpen && !ConversationView.AnyShown && !StoryCinema.Playing && !DanceMinigame.Dancing && !WardrobeView.IsOpen;
        }

        private System.Collections.IEnumerator TurnHalo()
        {
            while (true)
            {
                _halo.Rotate(0f, 0f, -360f / HaloTurnSeconds * Time.unscaledDeltaTime);
                yield return null;
            }
        }

        /// <summary>How much of the rule is drawn t seconds into an announcement (0..1).</summary>
        public static float RuleAt(float t) => CelestialEase.Veil.Evaluate(Mathf.Clamp01((t - 0.1f) / 0.7f));

        // A new goal: the rule draws in from the left with a glint on its tip, then the text rises in.
        private System.Collections.IEnumerator Announce()
        {
            RectTransform text = _textGroup != null ? (RectTransform)_textGroup.transform : null;
            if (text != null && !_textRestRead) { _textRest = text.anchoredPosition; _textRestRead = true; }
            Vector2 rest = _textRest;
            RectTransform rule = _rule != null ? _rule.rectTransform : null;
            for (float t = 0f; t < AnnounceSeconds; t += Time.unscaledDeltaTime)
            {
                float drawn = RuleAt(t);
                if (_rule != null) _rule.fillAmount = drawn;
                if (_glint != null && rule != null)
                {
                    _glint.anchoredPosition = rule.anchoredPosition + new Vector2((drawn - rule.pivot.x) * rule.rect.width, 0f);
                    _glint.localScale = Vector3.one * Mathf.Sin(Mathf.Clamp01(t / AnnounceSeconds) * Mathf.PI);
                    _glint.localEulerAngles = new Vector3(0f, 0f, -180f * t);
                }
                float k = CelestialEase.Celestial.Evaluate(Mathf.Clamp01((t - 0.2f) / 0.6f));
                if (_textGroup != null) _textGroup.alpha = k;
                if (text != null) text.anchoredPosition = rest + new Vector2(0f, -10f * (1f - k));
                yield return null;
            }
            if (_rule != null) _rule.fillAmount = 1f;
            if (_glint != null) _glint.localScale = Vector3.zero;
            if (_textGroup != null) _textGroup.alpha = 1f;
            if (text != null) text.anchoredPosition = rest;
            _announce = null;
        }

        private void Start()
        {
            _manager = DayNightManager.Instance;
            if (_manager == null) return;
            _manager.GoalChanged += Show;
            Show(_manager.Goal, _manager.TimeTag);
        }

        private void OnDestroy()
        {
            if (_manager != null) _manager.GoalChanged -= Show;
        }

        public void Show(string goal, string timeTag)
        {
            if (_goalText != null) _goalText.text = goal ?? "";
            if (_timeTagText != null) _timeTagText.text = timeTag ?? "";
            if (_moonImage != null)
            {
                bool running = _manager != null && _manager.Flow != null && _manager.Flow.IsRunning;
                string moon = running ? _manager.Flow.Info.Moon : "";
                Sprite sprite = _celestialMoons != null && _celestialMoons.Length == 8
                    ? _celestialMoons[LongCount.MoonOf(running ? _manager.Flow.Chapter : 1)]
                    : MoonSprite(moon);
                _moonImage.sprite = sprite;
                _moonImage.enabled = sprite != null;
            }
            // Celestial: a new goal is announced (the same goal shown again, e.g. after a load, is not).
            if (goal != _shownGoal && isActiveAndEnabled && (_rule != null || _textGroup != null))
            {
                if (_announce != null) StopCoroutine(_announce);
                _announce = StartCoroutine(Announce());
                if (!string.IsNullOrEmpty(_shownGoal)) Ashes.Audio.Sfx.Ui(Ashes.Audio.SoundIds.ObjectiveDone, 0.7f);
                Ashes.Audio.Sfx.Ui(Ashes.Audio.SoundIds.GoalAnnounce, 0.8f);
            }
            _shownGoal = goal;
        }

        /// <summary>The sprite for a chapter's moon ("full", "waning half", "dark", "waxing half", "almost full").</summary>
        public Sprite MoonSprite(string moon)
        {
            int index;
            switch ((moon ?? "").Trim().ToLowerInvariant())
            {
                case "full": index = 0; break;
                case "waning half": index = 1; break;
                case "dark": index = 2; break;
                case "waxing half": index = 3; break;
                case "almost full": index = 4; break;
                default: return null;
            }
            return _moonSprites != null && index < _moonSprites.Length ? _moonSprites[index] : null;
        }

        private void OnConversationOpenChanged(bool open)
        {
            if (_canvas != null) _canvas.enabled = !open;
        }
    }
}
