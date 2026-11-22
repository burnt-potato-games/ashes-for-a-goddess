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
        /// keeps the animated foot rotation, tilted from straight up to the ground normal.
        /// </summary>
        public static void FootTarget(Vector3 hitPoint, Vector3 hitNormal, Quaternion animatedRotation, float ankleHeight,
                                      out Vector3 position, out Quaternion rotation)
        {
            // Keep the animation's own foot rotation (which way the toes point) and only tilt it by the slope.
            // (22.11.2026: building the rotation from a forward vector flipped the feet when the model was turned.)
            Vector3 normal = hitNormal.sqrMagnitude > 0f ? hitNormal.normalized : Vector3.up;
            position = hitPoint + normal * ankleHeight;
            rotation = Quaternion.FromToRotation(Vector3.up, normal) * animatedRotation;
        }

        /// <summary>
        /// Local height for the character model so its feet stand on the ground under the character: the ground
        /// height minus the controller's height, limited so a missing or far-away ground never moves it much.
        /// </summary>
        public static float ModelGroundOffset(float groundY, float controllerY)
        {
            return Mathf.Clamp(groundY - controllerY, -MaxVisualOffset, MaxVisualOffset);
        }

        /// <summary>Ground closer to the character's own level than this counts as flat (metres).</summary>
        public const float FlatTolerance = 0.03f;

        /// <summary>A foot more than this above the ground in the animation is in mid-step and is not planted (metres).</summary>
        public const float PlantFadeHeight = 0.08f;

        /// <summary>
        /// How strongly a foot is pinned to the ground under it. A foot the animation would put BELOW that ground
        /// (inside a step or the floor) is always lifted out (1). Otherwise 1 while it is on the ground, fading to 0 as
        /// it lifts (PlantFadeHeight); on flat ground, while moving, the pinning eases down to 30% (stairs keep it full).
        /// </summary>
        public static float PlantWeight(float footHeightInAnimation, float speed, bool unevenGround)
        {
            if (footHeightInAnimation < 0f) return 1f;
            float plant = Mathf.Clamp01(1f - footHeightInAnimation / PlantFadeHeight);
            if (!unevenGround) plant *= Mathf.Lerp(1f, 0.3f, Mathf.Clamp01(speed / MovementRules.WalkSpeed));
            return plant;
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
