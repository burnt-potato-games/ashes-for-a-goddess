// AI-assisted: Claude Code, 25.11.2026, a long skirt that moves with the walk instead of swinging on its own (Merve 25.11: "still clipping, make the dress move more with the player anim and less all over"): each skirt strip turns with the thigh it hangs over (front and back strips follow both), after the animation each frame. Reviewed by: pending.
using UnityEngine;

namespace Ashes.Characters
{
    /// <summary>
    /// On a VRoid model whose skirt springs were taken off (VRoidSkirtFix.FollowLegs): every skirt strip's top joint
    /// copies the swing of the nearer thigh, so the cloth stays around the legs and never lags behind them.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public class SkirtFollowLegs : MonoBehaviour
    {
        public Transform Hips;
        public Transform LeftThigh;
        public Transform RightThigh;
        public Transform[] Strips = new Transform[0];
        [Tooltip("How much of the thigh swing a side strip takes (1 = all of it). Merve 25.11: gentle.")]
        [Range(0f, 1f)] public float Follow = 0.45f;
        [Tooltip("How much the front and back strips (between both legs) take.")]
        [Range(0f, 1f)] public float FrontBackFollow = 0.25f;

        private Quaternion[] _stripRest;
        private float[] _leftWeight;
        private Quaternion _leftRest, _rightRest;

        private void Start()
        {
            if (Hips == null || LeftThigh == null || RightThigh == null) { enabled = false; return; }
            _leftRest = Quaternion.Inverse(Hips.rotation) * LeftThigh.rotation;
            _rightRest = Quaternion.Inverse(Hips.rotation) * RightThigh.rotation;
            _stripRest = new Quaternion[Strips.Length];
            _leftWeight = new float[Strips.Length];
            for (int i = 0; i < Strips.Length; i++)
            {
                if (Strips[i] == null) continue;
                _stripRest[i] = Quaternion.Inverse(Hips.rotation) * Strips[i].rotation;
                float dl = Vector3.Distance(Strips[i].position, LeftThigh.position), dr = Vector3.Distance(Strips[i].position, RightThigh.position);
                _leftWeight[i] = SkirtRules.LeftWeight(dl, dr);
            }
        }

        private void LateUpdate()
        {
            // The thighs' swing since the rest pose, in hip space.
            Quaternion left = (Quaternion.Inverse(Hips.rotation) * LeftThigh.rotation) * Quaternion.Inverse(_leftRest);
            Quaternion right = (Quaternion.Inverse(Hips.rotation) * RightThigh.rotation) * Quaternion.Inverse(_rightRest);
            for (int i = 0; i < Strips.Length; i++)
            {
                if (Strips[i] == null) continue;
                Quaternion swing = Quaternion.Slerp(right, left, _leftWeight[i]);
                swing = Quaternion.Slerp(Quaternion.identity, swing, SkirtRules.FollowFor(_leftWeight[i], Follow, FrontBackFollow));
                Strips[i].rotation = Hips.rotation * swing * _stripRest[i];
            }
        }
    }

    public static class SkirtRules
    {
        /// <summary>Side strips follow more, front and back strips (weight about 0.5) less.</summary>
        public static float FollowFor(float leftWeight, float sideFollow, float frontBackFollow)
        {
            float side = Mathf.Clamp01(Mathf.Abs(leftWeight - 0.5f) * 2f);
            return Mathf.Lerp(frontBackFollow, sideFollow, side);
        }

        /// <summary>How much a strip follows the left thigh: 1 right over it, 0.5 between both legs (front and back), 0 over the right one.</summary>
        public static float LeftWeight(float distanceToLeft, float distanceToRight)
        {
            float sum = distanceToLeft + distanceToRight;
            return sum <= 0.0001f ? 0.5f : Mathf.Clamp01(distanceToRight / sum);
        }
    }
}
