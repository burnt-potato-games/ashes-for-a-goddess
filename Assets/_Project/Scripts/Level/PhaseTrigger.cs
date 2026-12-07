// AI-assisted: Claude Code, 22.11.2026, placeholder trigger that moves the chapter on ("Go to perform", finish the dance) until the real systems exist (Phase 8; clue count on "Go to perform": Phase 9, 23.11.2026). Reviewed by: pending.
using Ashes.Core;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;

namespace Ashes.Level
{
    /// <summary>
    /// Moves the chapter flow on when Sahra presses E on it (or walks into it). Used for "Go to perform"
    /// (nightfall by choice, the real one) and as a stand-in for systems that come later: the dance
    /// (Phase 11) ends the night, the tail (Phase 10) starts the key scene.
    /// </summary>
    public class PhaseTrigger : MonoBehaviour, IInteractable
    {
        public enum TriggerMode
        {
            PressE,
            WalkIn,
        }

        [SerializeField] private TriggerMode _mode = TriggerMode.PressE;

        [Tooltip("Text after \"E: \".")]
        [SerializeField] private string _prompt = "Go to perform";

        [Tooltip("Only works in this phase.")]
        [SerializeField] private DayPhase _phase = DayPhase.Day;

        [Tooltip("Only in this chapter (0 = every chapter).")]
        [SerializeField, Range(0, 7)] private int _chapter;

        [SerializeField] private float _promptHeight = 1.6f;

        public Vector3 PromptPosition => transform.position + Vector3.up * _promptHeight;

        public void Configure(TriggerMode mode, string prompt, DayPhase phase, int chapter = 0)
        {
            _mode = mode;
            _prompt = prompt;
            _phase = phase;
            _chapter = chapter;
        }

        private bool Ready()
        {
            DayNightManager manager = DayNightManager.Instance;
            if (manager == null || manager.Flow == null || !manager.Flow.IsRunning) return false;
            return manager.Flow.Phase == _phase && (_chapter == 0 || manager.Flow.Chapter == _chapter) && !manager.IsBusy;
        }

        private void Fire()
        {
            if (!Ready()) return;
            DayNightManager manager = DayNightManager.Instance;
            if (_phase != DayPhase.Day)
            {
                manager.Advance();
                return;
            }
            if (!manager.GoToPerform())
            {
                int missing = manager.CluesMissing;
                ToastView.Show(missing > 0
                    ? "Not yet. You need " + missing + (missing == 1 ? " more clue" : " more clues") + " before tonight."
                    : manager.NightHeld ? "Not yet. " + manager.Goal : "Not yet.");
            }
        }

        public string GetInteractPrompt()
        {
            DayNightManager manager = DayNightManager.Instance;
            if (_phase != DayPhase.Day || manager == null || manager.Flow == null || manager.Flow.Info.RequiredClues <= 0) return _prompt;
            return _prompt + " (" + manager.FoundThisChapter + "/" + manager.Flow.Info.RequiredClues + " clues)";
        }

        public bool CanInteract(GameObject interactor) => _mode == TriggerMode.PressE && isActiveAndEnabled && Ready();

        public void Interact(GameObject interactor) => Fire();

        public void SetInteractionFocus(bool focused)
        {
        }

        private void OnTriggerEnter(Collider other)
        {
            // Unity sends trigger messages to disabled scripts too; a switched-off placeholder must stay quiet (Phase 11).
            if (isActiveAndEnabled && _mode == TriggerMode.WalkIn && other.GetComponentInParent<PlayerMovement>() != null) Fire();
        }
    }
}
