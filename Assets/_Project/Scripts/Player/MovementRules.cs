// AI-assisted: Claude Code, 17.11.2026, plain C# movement and camera rules for Phase 1 (speeds, camera-relative direction, pitch clamp). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Player
{
    /// <summary>
    /// Testable movement and camera math. No MonoBehaviour, no scene state.
    /// Values come from technical_design.md section 3 (decided 10.11.2026).
    /// </summary>
    public static class MovementRules
    {
        /// <summary>Walking speed in m/s.</summary>
        public const float WalkSpeed = 2.75f; // Merve 10.12 "make Sahra a bit faster, the map is too big": +25% (was 2.2)

        /// <summary>Running speed in m/s (hold Left Shift).</summary>
        public const float RunSpeed = 5.6f; // +25% (was 4.5)

        /// <summary>The run clip's own speed in AC_Sahra's Locomotion blend; faster than this the clip plays faster so her feet don't slide.</summary>
        public const float RunClipSpeed = 4.84f;

        /// <summary>How fast the animator plays at this speed: 1 up to the run clip's speed, faster above it.</summary>
        public static float AnimatorSpeed(float speed) => speed > RunClipSpeed ? speed / RunClipSpeed : 1f;

        /// <summary>How fast Sahra turns toward her movement direction, in degrees per second.</summary>
        public const float TurnRateDegrees = 540f;

        /// <summary>Gravity in m/s² (pulls down).</summary>
        public const float Gravity = -9.81f;

        /// <summary>Lowest camera pitch: the camera looks down at most 60°.</summary>
        public const float PitchLookDownMax = 60f;

        /// <summary>Highest camera pitch: the camera looks up at most 25°.</summary>
        public const float PitchLookUpMax = 25f;

        /// <summary>Speed for this frame: 0 without input, otherwise walk or run.</summary>
        public static float TargetSpeed(Vector2 moveInput, bool runHeld)
        {
            if (moveInput.sqrMagnitude < 0.0001f)
            {
                return 0f;
            }
            float baseSpeed = runHeld ? RunSpeed : WalkSpeed;
            // Keyboard diagonals are normalised; analog sticks keep partial speed.
            return baseSpeed * Mathf.Min(1f, moveInput.magnitude);
        }

        /// <summary>
        /// World direction on the ground for a move input, relative to the camera's yaw.
        /// W walks away from the camera, A to the camera's left.
        /// </summary>
        public static Vector3 CameraRelativeDirection(Vector2 moveInput, float cameraYawDegrees)
        {
            if (moveInput.sqrMagnitude < 0.0001f)
            {
                return Vector3.zero;
            }
            Vector3 local = new Vector3(moveInput.x, 0f, moveInput.y);
            if (local.sqrMagnitude > 1f)
            {
                local.Normalize();
            }
            return Quaternion.Euler(0f, cameraYawDegrees, 0f) * local;
        }

        /// <summary>
        /// Applies a mouse movement to the camera pitch. Unity pitch: positive = looking down.
        /// Moving the mouse up (positive y) looks up.
        /// </summary>
        public static float ApplyPitch(float currentPitch, float mouseDeltaY, float sensitivity)
        {
            float pitch = currentPitch - mouseDeltaY * sensitivity;
            return Mathf.Clamp(pitch, -PitchLookUpMax, PitchLookDownMax);
        }
    }
}
