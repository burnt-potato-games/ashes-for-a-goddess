// AI-assisted: Claude Code, 17.11.2026, CharacterController movement for Sahra: walk 2.2 m/s, run 4.5 m/s, no jump, camera-relative (Phase 1). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Player
{
    /// <summary>
    /// Moves Sahra with a CharacterController relative to the camera's yaw.
    /// Movement must run every frame, so this is one of the few scripts with Update().
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private PlayerInputRouter _input;
        [SerializeField] private CameraRig _cameraRig;
        [SerializeField] private Animator _animator;

        private CharacterController _controller;
        private float _verticalSpeed;
        private bool _gameplayInputEnabled = true;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        /// <summary>True while Sahra runs; guards read this (Phase 10).</summary>
        public bool IsRunning { get; private set; }

        /// <summary>True while Sahra is in a hiding spot (Phase 10).</summary>
        public bool IsHidden { get; set; }

        /// <summary>Current horizontal speed in m/s.</summary>
        public float CurrentSpeed { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
        }

        /// <summary>Off during conversations, cutscenes, the dance and pause.</summary>
        public void SetGameplayInputEnabled(bool isEnabled)
        {
            _gameplayInputEnabled = isEnabled;
            if (!isEnabled)
            {
                IsRunning = false;
                CurrentSpeed = 0f;
            }
        }

        private void Update()
        {
            Vector2 move = _gameplayInputEnabled && _input != null ? _input.Move : Vector2.zero;
            bool runHeld = _gameplayInputEnabled && _input != null && _input.RunHeld;

            float yaw = _cameraRig != null ? _cameraRig.Yaw : transform.eulerAngles.y;
            Vector3 direction = MovementRules.CameraRelativeDirection(move, yaw);
            float speed = MovementRules.TargetSpeed(move, runHeld);

            if (direction.sqrMagnitude > 0f)
            {
                Quaternion facing = Quaternion.LookRotation(direction.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, MovementRules.TurnRateDegrees * Time.deltaTime);
            }

            if (_controller.isGrounded && _verticalSpeed < 0f)
            {
                _verticalSpeed = -2f; // keeps the controller pressed onto slopes and stairs
            }
            _verticalSpeed += MovementRules.Gravity * Time.deltaTime;

            Vector3 velocity = direction.normalized * speed;
            velocity.y = _verticalSpeed;
            _controller.Move(velocity * Time.deltaTime);

            CurrentSpeed = speed;
            IsRunning = runHeld && speed > 0f;
            if (_animator != null)
            {
                _animator.SetFloat(SpeedHash, speed);
            }
        }
    }
}
