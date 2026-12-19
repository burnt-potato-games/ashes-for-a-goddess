// AI-assisted: Codex, 18.12.2026, exploration jump and crouch controls. Reviewer: pending.
// AI-assisted: Claude Code, 17.11.2026, Input System router: enables one action map per mode and exposes the player's input (Phase 1; Tab for the Rumor Journal: Phase 9, 23.11.2026; Esc in conversations too: Phase 15 Pause, 04.12.2026). Reviewed by: pending.
using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashes.Player
{
    /// <summary>Which action map of IA_Ashes is active.</summary>
    public enum InputMode
    {
        Exploration,
        Conversation,
        Cutscene,
        Dance,
        None,
    }

    /// <summary>
    /// Owns IA_Ashes and the exploration-only Space and Left Ctrl bindings.
    /// </summary>
    public class PlayerInputRouter : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _actions;
        [SerializeField] private bool _lockCursorInExploration = true;

        private InputActionMap _exploration;
        private InputAction _move;
        private InputAction _look;
        private InputAction _run;
        private bool Exploring => Mode == InputMode.Exploration && _exploration.enabled && Keyboard.current != null;
        private bool _spaceHeld;
        public bool ConsumeJumpPress()
        {
            bool down = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
            bool pressed = Exploring && down && !_spaceHeld;
            _spaceHeld = down;
            return pressed;
        }
        public bool CrouchHeld => Exploring && Keyboard.current.leftCtrlKey.isPressed;
        private InputAction _interact;
        private InputAction _pause;
        private InputAction _conversationPause;
        private InputAction _journal;

        /// <summary>The active mode.</summary>
        public InputMode Mode { get; private set; } = InputMode.None;

        /// <summary>W A S D as a vector (x = right, y = forward).</summary>
        public Vector2 Move => _move != null && _exploration.enabled ? _move.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>Mouse movement since the last frame.</summary>
        public Vector2 Look => _look != null && _exploration.enabled ? _look.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>True while Left Shift is held.</summary>
        public bool RunHeld => _run != null && _exploration.enabled && _run.IsPressed();

        /// <summary>E was pressed (talk, interact, hide, pick up an ember).</summary>
        public event Action InteractPressed;

        /// <summary>Esc was pressed in exploration or in a conversation (opens the pause menu).</summary>
        public event Action PausePressed;

        /// <summary>Tab in exploration: open or close the Rumor Journal (Phase 9).</summary>
        public event Action JournalPressed;

        /// <summary>Dance mode: lane 1-4 pressed (left, up, down, right arrow), Phase 11.</summary>
        public event Action<int> DanceLanePressed;

        private readonly InputAction[] _lanes = new InputAction[4];
        private readonly Action<InputAction.CallbackContext>[] _laneHandlers = new Action<InputAction.CallbackContext>[4];

        /// <summary>The mode changed.</summary>
        public event Action<InputMode> ModeChanged;

        private void Awake()
        {
            if (_actions == null)
            {
                Debug.LogError("[Ashes] PlayerInputRouter has no Input Actions asset (IA_Ashes).", this);
                enabled = false;
                return;
            }
            _exploration = _actions.FindActionMap("Exploration", true);
            _move = _exploration.FindAction("Move", true);
            _look = _exploration.FindAction("Look", true);
            _run = _exploration.FindAction("Run", true);
            _interact = _exploration.FindAction("Interact", true);
            _pause = _exploration.FindAction("Pause", true);
            _journal = _exploration.FindAction("OpenJournal", false);
            InputActionMap conversation = _actions.FindActionMap("Conversation", false);
            if (conversation != null) _conversationPause = conversation.FindAction("Pause", false);
            InputActionMap dance = _actions.FindActionMap("Dance", false);
            if (dance != null) for (int i = 0; i < 4; i++) _lanes[i] = dance.FindAction("DanceLane" + (i + 1), false);
        }

        private void OnEnable()
        {
            if (_interact == null)
            {
                return;
            }
            _interact.performed += OnInteract;
            _pause.performed += OnPause;
            if (_conversationPause != null) _conversationPause.performed += OnPause;
            if (_journal != null) _journal.performed += OnJournal;
            for (int i = 0; i < 4; i++)
            {
                if (_lanes[i] == null) continue;
                if (_laneHandlers[i] == null) { int lane = i + 1; _laneHandlers[i] = _ => DanceLanePressed?.Invoke(lane); }
                _lanes[i].performed += _laneHandlers[i];
            }
            SetMode(InputMode.Exploration);
        }

        private void OnDisable()
        {
            if (_interact == null)
            {
                return;
            }
            _interact.performed -= OnInteract;
            _pause.performed -= OnPause;
            if (_conversationPause != null) _conversationPause.performed -= OnPause;
            if (_journal != null) _journal.performed -= OnJournal;
            for (int i = 0; i < 4; i++) if (_lanes[i] != null && _laneHandlers[i] != null) _lanes[i].performed -= _laneHandlers[i];
            SetMode(InputMode.None);
        }

        /// <summary>Turns on the action map for this mode and turns the others off.</summary>
        public void SetMode(InputMode mode)
        {
            if (_actions == null)
            {
                return;
            }
            foreach (InputActionMap map in _actions.actionMaps)
            {
                map.Disable();
            }
            if (mode != InputMode.None)
            {
                _actions.FindActionMap(mode.ToString(), true).Enable();
            }
            _spaceHeld = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
            Mode = mode;
            bool lockCursor = _lockCursorInExploration && mode == InputMode.Exploration;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
            ModeChanged?.Invoke(mode);
        }

        private void OnInteract(InputAction.CallbackContext context)
        {
            InteractPressed?.Invoke();
        }

        private void OnPause(InputAction.CallbackContext context)
        {
            PausePressed?.Invoke();
        }

        private void OnJournal(InputAction.CallbackContext context)
        {
            JournalPressed?.Invoke();
        }
    }
}
