// AI-assisted: Claude Code, 17.11.2026, third-person orbit: turns the camera target from mouse input; Cinemachine follows it (Phase 1). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Player
{
    /// <summary>
    /// Sits on P_Sahra. Rotates a child "CameraTarget" with the mouse; a Cinemachine camera with
    /// Third Person Follow tracks that target (distance 3.5 m, shoulder offset 0.5 m right, 0.6 m up).
    /// The target does not turn with Sahra's body, so the camera only moves when the mouse moves.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        [SerializeField] private PlayerInputRouter _input;
        [SerializeField] private Transform _cameraTarget;
        [Tooltip("Degrees per pixel of mouse movement.")]
        [SerializeField] private float _sensitivity = 0.12f;

        private float _yaw;
        private float _pitch = 10f;

        /// <summary>Current camera yaw in degrees; PlayerMovement walks relative to it.</summary>
        public float Yaw => _yaw;

        private void Awake()
        {
            _yaw = transform.eulerAngles.y;
            ApplyRotation();
        }

        // Camera input must be read every frame.
        private void LateUpdate()
        {
            if (_input == null || _cameraTarget == null)
            {
                return;
            }
            Vector2 look = _input.Look;
            if (look.sqrMagnitude <= 0f)
            {
                ApplyRotation();
                return;
            }
            _yaw += look.x * _sensitivity;
            _pitch = MovementRules.ApplyPitch(_pitch, look.y, _sensitivity);
            ApplyRotation();
        }

        private void ApplyRotation()
        {
            if (_cameraTarget != null)
            {
                // World rotation, so turning Sahra's body never swings the camera.
                _cameraTarget.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            }
        }
    }
}
