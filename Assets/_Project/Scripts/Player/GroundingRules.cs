// AI-assisted: Claude Code, 19.11.2026, testable math for smooth stair walking (ground snap, smoothed body/camera height, foot IK). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Player
{
    /// <summary>
    /// Plain math behind PlayerMovement's ground snap, StepSmoothing and FootPlacement. No scene state.
    /// </summary>
    public static class GroundingRules
    {
        /// <summary>How far down Sahra is pulled back onto the ground after walking off a step edge, in metres.</summary>
        public const float SnapDistance = 0.5f;

        /// <summary>Time the visible body and the camera target take to catch up with a height change, in seconds.</summary>
        public const float VisualSmoothTime = 0.1f;

        /// <summary>Largest gap the smoothing may leave between the capsule and the visible body, in metres.</summary>
        public const float MaxVisualOffset = 0.45f;

        /// <summary>Bigger height jumps than this (teleports, falls) are not smoothed, in metres.</summary>
        public const float TeleportHeight = 1.5f;

        /// <summary>
        /// Snap down only when Sahra was on the ground last frame, is not on it now, is not moving up,
        /// and there is ground within reach that is not steeper than the controller's slope limit.
        /// </summary>
        public static bool ShouldSnap(bool wasGrounded, bool isGrounded, float verticalSpeed,
                                      float hitDistance, float groundAngle, float slopeLimit)
        {
            if (!wasGrounded || isGrounded || verticalSpeed > 0f) return false;
            if (hitDistance < 0f || hitDistance > SnapDistance) return false;
            return groundAngle <= slopeLimit + 0.5f;
        }

        /// <summary>
        /// Offset to add to the visible body/camera height so it lags smoothly behind the capsule:
        /// smoothedY - actualY, clamped. Returns 0 (no smoothing) for teleport-sized jumps.
        /// </summary>
        public static float VisualOffset(float smoothedY, float actualY)
        {
            float offset = smoothedY - actualY;
            if (Mathf.Abs(offset) > TeleportHeight) return 0f;
            return Mathf.Clamp(offset, -MaxVisualOffset, MaxVisualOffset);
        }

        /// <summary>
        /// Foot IK target: the ground point under the foot, lifted by the ankle height, and a rotation that
        /// keeps the foot's forward direction but lays its sole on the ground normal.
        /// </summary>
        public static void FootTarget(Vector3 hitPoint, Vector3 hitNormal, Vector3 footForward, float ankleHeight,
                                      out Vector3 position, out Quaternion rotation)
        {
            Vector3 normal = hitNormal.sqrMagnitude > 0f ? hitNormal.normalized : Vector3.up;
            position = hitPoint + normal * ankleHeight;
            Vector3 forward = Vector3.ProjectOnPlane(footForward, normal);
            if (forward.sqrMagnitude < 1e-6f) forward = Vector3.ProjectOnPlane(Vector3.forward, normal);
            rotation = Quaternion.LookRotation(forward.normalized, normal);
        }

        /// <summary>
        /// How far to lower the hips so the lower foot can reach its step: the more negative of the two
        /// foot height differences (target minus animated), never raising the body, limited to maxDrop.
        /// </summary>
        public static float PelvisDrop(float leftDelta, float rightDelta, float maxDrop)
        {
            float drop = Mathf.Min(0f, Mathf.Min(leftDelta, rightDelta));
            return Mathf.Max(drop, -Mathf.Abs(maxDrop));
        }
    }
}
