// AI-assisted: Claude Code, 19.11.2026, testable math for the always-third-person camera (Merve: "camera gets stuck on stairs, sometimes first person"). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Player
{
    /// <summary>
    /// Plain math behind CameraRig's obstacle handling and slope tilt. No scene state.
    /// </summary>
    public static class CameraAssistRules
    {
        /// <summary>The camera never comes closer to Sahra than this, so her whole body stays in view (metres).</summary>
        public const float MinDistance = 1.8f;

        /// <summary>Most the camera may be raised above the player's chosen pitch to see over steps and floors (degrees).</summary>
        public const float MaxRaise = 40f;

        /// <summary>Highest total pitch (looking down) the assist may reach (degrees).</summary>
        public const float MaxAssistedPitch = 70f;

        /// <summary>How far the camera may slide sideways to look past a column or a corner (metres).</summary>
        public const float SideStep = 0.6f;

        /// <summary>Time to move toward a closer / higher camera (fast, so it never sits inside a wall).</summary>
        public const float InTime = 0.06f;

        /// <summary>Time to ease back out once the way is clear (slow, so it doesn't pop).</summary>
        public const float OutTime = 0.45f;

        /// <summary>Objects smaller than this (largest half-size, metres) never push the camera: plants, vases, cushions.</summary>
        public const float SmallPropExtent = 0.5f;

        /// <summary>
        /// Camera position of Cinemachine's Third Person Follow for a target position and rotation:
        /// shoulder offset turned by the yaw, arm turned by the full rotation, then 'distance' straight back.
        /// </summary>
        public static Vector3 CameraPosition(Vector3 target, float pitch, float yaw, Vector3 shoulderOffset,
                                             float verticalArm, float distance, float sideShift)
        {
            Quaternion full = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 hand = HandPosition(target, pitch, yaw, shoulderOffset, verticalArm, sideShift);
            return hand - full * Vector3.forward * distance;
        }

        /// <summary>The point the camera boom starts from (the shoulder), see CameraPosition.</summary>
        public static Vector3 HandPosition(Vector3 target, float pitch, float yaw, Vector3 shoulderOffset,
                                           float verticalArm, float sideShift)
        {
            Quaternion full = Quaternion.Euler(pitch, yaw, 0f);
            Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
            Vector3 shoulder = new Vector3(shoulderOffset.x + sideShift, shoulderOffset.y, shoulderOffset.z);
            return target + heading * shoulder + full * new Vector3(0f, verticalArm, 0f);
        }

        /// <summary>
        /// Should a hit block the camera? Not when it is small (plants, props), or entirely below Sahra's feet + 0.3 m
        /// (the steps she stands on and the floor), because those are handled by raising the camera instead.
        /// </summary>
        public static bool Blocks(Bounds hitBounds, float feetY)
        {
            if (hitBounds.extents.x < SmallPropExtent && hitBounds.extents.y < SmallPropExtent && hitBounds.extents.z < SmallPropExtent)
                return false;
            return hitBounds.max.y > feetY + 0.3f;
        }

        /// <summary>Moves 'current' toward 'target': quickly when 'fast' (toward the safer camera), slowly otherwise.</summary>
        public static float Approach(float current, float target, ref float velocity, bool fast, float deltaTime)
        {
            return Mathf.SmoothDamp(current, target, ref velocity, fast ? InTime : OutTime, Mathf.Infinity, deltaTime);
        }

        /// <summary>
        /// Extra pitch while walking on a slope or stairs: look down a little going down, up a little going up
        /// (degrees, positive = down). Zero while standing.
        /// </summary>
        public static float SlopeTilt(float verticalSpeed, float horizontalSpeed)
        {
            if (horizontalSpeed < 0.5f) return 0f;
            float slope = Mathf.Atan2(verticalSpeed, horizontalSpeed) * Mathf.Rad2Deg;
            return Mathf.Clamp(-slope * 0.4f, -12f, 12f);
        }
    }
}
