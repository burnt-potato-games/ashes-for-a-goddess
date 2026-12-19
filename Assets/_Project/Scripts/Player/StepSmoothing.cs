// AI-assisted: Codex, 18.12.2026, let the model follow the jump arc instead of snapping back to the floor. Reviewer: pending.
// AI-assisted: Claude Code, 19.11.2026, smooths the visible body and camera target height on stairs so the view does not bob. Reviewed by: pending.
// AI-assisted: Claude Code, 22.11.2026, stands the character model on the real ground under her (Merve: "her feet get buried in the ground"). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Player
{
    /// <summary>
    /// Sits on P_Sahra next to PlayerMovement. The CharacterController may still step up and down on stairs,
    /// but the camera target follows its height smoothly (about 0.1 s), so the camera does not bob.
    /// The character model is stood on the REAL ground right under her (the visible floor or step, not the invisible
    /// walk surface, and not wherever the controller's skin width leaves the capsule), also smoothed, so her feet
    /// are neither buried nor floating. Horizontal movement is untouched. Runs before Cinemachine reads the target.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class StepSmoothing : MonoBehaviour
    {
        [Tooltip("Children whose height follows the controller smoothly (the CameraTarget).")]
        [SerializeField] private Transform[] _smoothed = new Transform[0];
        [Tooltip("The character model: stood on the real ground under the character.")]
        [SerializeField] private Transform _groundedModel;
        [Tooltip("The real ground and steps (Default). Leave WalkSurface out.")]
        [SerializeField] private LayerMask _groundLayers = 1;
        [SerializeField] private float _smoothTime = GroundingRules.VisualSmoothTime;

        private float[] _baseHeights;
        private float _smoothedY;
        private float _velocity;
        private float _groundY, _groundVelocity;
        private bool _hasGround;
        private PlayerMovement _movement;

        /// <summary>The active body stood on the ground (outfit change).</summary>
        public void SetGroundedModel(Transform model) => _groundedModel = model;

        /// <summary>Current visual offset (smoothed minus real height) in metres; for debugging and tests.</summary>
        public float CurrentOffset { get; private set; }

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _baseHeights = new float[_smoothed.Length];
            for (int i = 0; i < _smoothed.Length; i++)
            {
                if (_smoothed[i] != null) _baseHeights[i] = _smoothed[i].localPosition.y;
            }
            _smoothedY = transform.position.y;
            _groundY = transform.position.y;
        }

        /// <summary>Jumps the smoothing to the current height (after a teleport or a cutscene cut).</summary>
        public void ResetSmoothing()
        {
            _smoothedY = transform.position.y;
            _velocity = 0f;
            _hasGround = false;
            Apply(0f);
        }

        // The visible height has to follow the capsule every frame, after it moved.
        private void LateUpdate()
        {
            float y = transform.position.y;
            _smoothedY = Mathf.SmoothDamp(_smoothedY, y, ref _velocity, _smoothTime);
            float offset = GroundingRules.VisualOffset(_smoothedY, y);
            if (offset == 0f && Mathf.Abs(_smoothedY - y) > GroundingRules.TeleportHeight)
            {
                _smoothedY = y;
                _velocity = 0f;
            }
            else
            {
                _smoothedY = y + offset; // keep the lag inside the clamp
            }
            Apply(offset);
            StandModelOnGround(y);
        }

        private void Apply(float offset)
        {
            CurrentOffset = offset;
            for (int i = 0; i < _smoothed.Length; i++)
            {
                Transform t = _smoothed[i];
                if (t == null) continue;
                Vector3 p = t.localPosition;
                p.y = _baseHeights[i] + offset;
                t.localPosition = p;
            }
        }

        /// <summary>The model's feet level = the real ground right under the character (smoothed), within reach.</summary>
        private void StandModelOnGround(float rootY)
        {
            if (_groundedModel == null) return;
            if (_movement != null && _movement.IsJumping)
            {
                var airborne = _groundedModel.localPosition;
                airborne.y = 0f;
                _groundedModel.localPosition = airborne;
                _hasGround = false;
                return;
            }
            // Cast from inside the capsule (so it is not hit) down to just below the feet.
            bool hit = Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, out RaycastHit info,
                                       0.4f + GroundingRules.SnapDistance, _groundLayers, QueryTriggerInteraction.Ignore);
            float target = hit ? info.point.y : rootY;
            if (!_hasGround || Mathf.Abs(target - _groundY) > GroundingRules.TeleportHeight)
            {
                _groundY = target;
                _groundVelocity = 0f;
                _hasGround = true;
            }
            else
            {
                _groundY = Mathf.SmoothDamp(_groundY, target, ref _groundVelocity, _smoothTime);
            }
            Vector3 p = _groundedModel.localPosition;
            p.y = GroundingRules.ModelGroundOffset(_groundY, rootY);
            _groundedModel.localPosition = p;
        }
    }
}
