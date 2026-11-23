// AI-assisted: Claude Code, 22.11.2026, HUD goal line and day / night tag (Phase 8; hidden while a conversation is open: Phase 9 playtest fix, 23.11.2026). Reviewed by: pending.
using Ashes.Core;
using Ashes.Gameplay;
using TMPro;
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
        }

        private void OnConversationOpenChanged(bool open)
        {
            if (_canvas != null) _canvas.enabled = !open;
        }
    }
}
