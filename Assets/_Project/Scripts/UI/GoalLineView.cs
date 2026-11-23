// AI-assisted: Claude Code, 22.11.2026, HUD goal line and day / night tag (Phase 8; hidden while a conversation is open: Phase 9 playtest fix, 23.11.2026; moon phase icon from the UI kit, 23.11.2026). Reviewed by: pending.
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

        private DayNightManager _manager;
        private Canvas _canvas;

        /// <summary>True while the HUD is hidden for a conversation.</summary>
        public bool HiddenForConversation => _canvas != null && !_canvas.enabled;

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
        }

        private void OnEnable()
        {
            ConversationController.AnyOpenChanged += OnConversationOpenChanged;
            OnConversationOpenChanged(ConversationController.AnyOpen);
        }

        private void OnDisable()
        {
            ConversationController.AnyOpenChanged -= OnConversationOpenChanged;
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
                string moon = _manager != null && _manager.Flow != null && _manager.Flow.IsRunning ? _manager.Flow.Info.Moon : "";
                Sprite sprite = MoonSprite(moon);
                _moonImage.sprite = sprite;
                _moonImage.enabled = sprite != null;
            }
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
