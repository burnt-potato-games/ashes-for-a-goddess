// AI-assisted: Codex, 18.12.2026, track the jump arc and landing recovery for animation. Reviewer: pending.
// AI-assisted: Codex, 18.12.2026, grounded jump and slower crouched movement. Reviewer: pending.
// AI-assisted: Claude Code, 17.11.2026, CharacterController movement for Sahra: walk 2.2 m/s, run 4.5 m/s, no jump, camera-relative (Phase 1). Reviewed by: pending.
// AI-assisted: Claude Code, 19.11.2026, ground snapping on stairs (Merve: "the square keeps bobbing up and down") and a scripted-move hook for cutscenes and tests. Reviewed by: pending.
using UnityEngine;

namespace Ashes.Player
{
    /// <summary>
    /// Moves Sahra with a CharacterController relative to the camera's yaw.
    /// Movement must run every frame, so this is one of the few scripts with Update().
    /// After each move it snaps her back down onto the ground when she walks off a step edge,
    /// so going down stairs is a smooth walk instead of a series of small falls.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private PlayerInputRouter _input;
        [SerializeField] private CameraRig _cameraRig;
        [SerializeField] private Animator _animator;
        [Tooltip("Layers Sahra can stand on when snapping down. Default + WalkSurface; leave Everything if unsure.")]
        [SerializeField] private LayerMask _groundLayers = ~0;
        [Tooltip("Pull Sahra back onto the step below when she walks off an edge (smooth stair descent).")]
        [SerializeField] private bool _snapToGround = true;

        private CharacterController _controller;
        private float _verticalSpeed;
        private bool _gameplayInputEnabled = true;
        private bool _wasGrounded;
        private bool _hasScriptedMove;
        private Vector3 _scriptedDirection;
        private bool _scriptedRun;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        /// <summary>True while Sahra runs; guards read this (Phase 10).</summary>
        public bool IsCrouching { get; private set; }
        public bool IsJumping { get; private set; }
        private float _landingTime = float.NegativeInfinity;
        public float Landing => Mathf.Clamp01(1f - (Time.time - _landingTime) / 0.3f);
        public float JumpPhase => Mathf.Clamp01(0.5f * (1f - _verticalSpeed / LaunchSpeed));
        private static float LaunchSpeed => Mathf.Sqrt(-2f * MovementRules.Gravity * 0.75f);
        public bool IsRunning { get; private set; }

        /// <summary>True while Sahra is in a hiding spot (Phase 10).</summary>
        public bool IsHidden { get; set; }

        /// <summary>Current horizontal speed in m/s.</summary>
        public float CurrentSpeed { get; private set; }

        /// <summary>Ground snapping on/off (on by default).</summary>
        public bool SnapToGround { get => _snapToGround; set => _snapToGround = value; }

        /// <summary>True when the controller touched the ground this frame (after snapping).</summary>
        public bool IsGrounded { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
        }

        /// <summary>The active body's animator (Sahra's outfits are separate models, Merve 25.11).</summary>
        public void SetAnimator(Animator animator) => _animator = animator;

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

        /// <summary>
        /// Walks Sahra in a world direction (y ignored) instead of reading player input, e.g. for cutscenes
        /// and automated tests. A zero vector makes her stand still. Call ClearScriptedMove to give control back.
        /// </summary>
        public void SetScriptedMove(Vector3 worldDirection, bool run = false)
        {
            _hasScriptedMove = true;
            _scriptedDirection = new Vector3(worldDirection.x, 0f, worldDirection.z);
            _scriptedRun = run;
        }

        /// <summary>Returns control to the player's input.</summary>
        public void ClearScriptedMove()
        {
            _hasScriptedMove = false;
        }

        private void Update()
        {
            bool manual = !_hasScriptedMove && _gameplayInputEnabled && !IsHidden && _input != null && Time.timeScale > 0f;
            IsCrouching = manual && _controller.isGrounded && _input.CrouchHeld;
            bool jumpPressed = _input != null && _input.ConsumeJumpPress();
            if (manual && !IsCrouching && _controller.isGrounded && jumpPressed)
            {
                _verticalSpeed = LaunchSpeed;
                IsJumping = true;
            }
            Vector3 direction;
            bool runHeld;
            float speed;
            if (_hasScriptedMove)
            {
                direction = _scriptedDirection.sqrMagnitude > 1f ? _scriptedDirection.normalized : _scriptedDirection;
                runHeld = _scriptedRun;
                speed = direction.sqrMagnitude > 0.0001f ? (runHeld ? MovementRules.RunSpeed : MovementRules.WalkSpeed) : 0f;
            }
            else
            {
                Vector2 move = _gameplayInputEnabled && _input != null ? _input.Move : Vector2.zero;
                runHeld = _gameplayInputEnabled && _input != null && !IsCrouching && _input.RunHeld;
                float yaw = _cameraRig != null ? _cameraRig.Yaw : transform.eulerAngles.y;
                direction = MovementRules.CameraRelativeDirection(move, yaw);
                speed = MovementRules.TargetSpeed(move, runHeld) * (IsCrouching ? 0.5f : 1f);
            }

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

            bool grounded = _controller.isGrounded;
            if (!grounded && _snapToGround && TrySnapToGround())
            {
                grounded = true;
                _verticalSpeed = -2f;
            }
            IsGrounded = grounded;
            if (grounded && IsJumping) _landingTime = Time.time;
            if (grounded) IsJumping = false;
            else IsCrouching = false;
            _wasGrounded = grounded;

            CurrentSpeed = speed;
            IsRunning = runHeld && speed > 0f;
            if (_animator != null)
            {
                _animator.SetFloat(SpeedHash, IsJumping ? 0f : speed);
                _animator.speed = IsCrouching && speed > 0f ? 0.7f : MovementRules.AnimatorSpeed(speed);
            }
        }

        /// <summary>Pulls Sahra down onto the step below after she walked off an edge (not after a jump or a real fall).</summary>
        private bool TrySnapToGround()
        {
            if (!_wasGrounded || _verticalSpeed > 0f) return false;
            float radius = _controller.radius * 0.95f;
            Vector3 bottomSphere = transform.TransformPoint(_controller.center) +
                                   Vector3.down * (_controller.height * 0.5f - _controller.radius);
            Vector3 origin = bottomSphere + Vector3.up * 0.05f;
            if (!Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit hit,
                                    GroundingRules.SnapDistance + _controller.skinWidth + 0.05f,
                                    _groundLayers, QueryTriggerInteraction.Ignore))
            {
                return false;
            }
            float distance = hit.distance - 0.05f;
            float angle = Vector3.Angle(hit.normal, Vector3.up);
            if (!GroundingRules.ShouldSnap(_wasGrounded, false, _verticalSpeed, distance, angle, _controller.slopeLimit))
            {
                return false;
            }
            _controller.Move(Vector3.down * (distance + _controller.skinWidth));
            return _controller.isGrounded;
        }
    }
}
