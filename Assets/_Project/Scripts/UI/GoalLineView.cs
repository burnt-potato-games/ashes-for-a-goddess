// AI-assisted: Claude Code, 22.11.2026, HUD goal line and day / night tag (Phase 8). Reviewed by: pending.
using Ashes.Core;
using TMPro;
using UnityEngine;

namespace Ashes.UI
{
    /// <summary>
    /// Top left of UI_HUD: the goal line ("Why does the other dancer carry a blade?", at nightfall
    /// "Perform in the Throne Hall") and the time tag ("Day 1 · Morning" / "Night 1"). Updated by
    /// DayNightManager.GoalChanged, no polling.
    /// </summary>
    public class GoalLineView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _goalText;
        [SerializeField] private TMP_Text _timeTagText;

        private DayNightManager _manager;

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
    }
}
