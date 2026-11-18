// AI-assisted: Claude Code, 19.11.2026, foot IK for natural stepping on stairs (Merve: "the stepping anim should look natural"). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Player
{
    /// <summary>
    /// Puts Sahra's feet on the real steps. Add it to the GameObject that has her humanoid Animator and tick
    /// "IK Pass" on the Animator Controller's base layer. Each foot is raycast down against the real level
    /// geometry (Default layer; the invisible WalkSurface ramps are ignored), the foot is placed on the hit and
    /// tilted to its normal, and the hips are lowered so the lower foot can reach its step. Everything is
    /// smoothed. Does nothing without a humanoid Animator (the placeholder capsule has none).
    /// Optional: an animation float curve named "LeftFootIK"/"RightFootIK" (1 while the foot is planted)
    /// sets the per-foot weight; without curves the weight is 1 while Sahra is grounded.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class FootPlacement : MonoBehaviour
    {
        [Tooltip("Real ground and steps only. Leave WalkSurface out so feet land on the actual steps.")]
        [SerializeField] private LayerMask _groundLayers = 1; // Default
        [SerializeField] private PlayerMovement _movement;
        [Tooltip("Height of the ankle above the sole, in metres.")]
        [SerializeField] private float _ankleHeight = 0.08f;
        [Tooltip("How far above the foot the ray starts and how far below it may reach, in metres.")]
        [SerializeField] private float _rayUp = 0.5f;
        [SerializeField] private float _rayDown = 0.6f;
        [Tooltip("Most the hips may be lowered for a low foot, in metres.")]
        [SerializeField] private float _maxPelvisDrop = 0.35f;
        [SerializeField] private float _pelvisSmoothTime = 0.08f;
        [SerializeField] private float _weightSmoothTime = 0.06f;

        private static readonly int LeftCurve = Animator.StringToHash("LeftFootIK");
        private static readonly int RightCurve = Animator.StringToHash("RightFootIK");

        private Animator _animator;
        private bool _hasLeftCurve, _hasRightCurve;
        private float _pelvisOffset, _pelvisVelocity;
        private float _leftWeight, _rightWeight, _leftWeightVel, _rightWeightVel;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (_movement == null) _movement = GetComponentInParent<PlayerMovement>();
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                foreach (AnimatorControllerParameter p in _animator.parameters)
                {
                    if (p.nameHash == LeftCurve) _hasLeftCurve = true;
                    if (p.nameHash == RightCurve) _hasRightCurve = true;
                }
            }
        }

        // Unity calls this during the Animator's IK pass (only when "IK Pass" is ticked on the layer).
        private void OnAnimatorIK(int layerIndex)
        {
            if (_animator == null || !_animator.isHuman) return;
            bool grounded = _movement == null || _movement.IsGrounded;

            float leftTarget = grounded ? (_hasLeftCurve ? _animator.GetFloat(LeftCurve) : 1f) : 0f;
            float rightTarget = grounded ? (_hasRightCurve ? _animator.GetFloat(RightCurve) : 1f) : 0f;
            _leftWeight = Mathf.SmoothDamp(_leftWeight, leftTarget, ref _leftWeightVel, _weightSmoothTime);
            _rightWeight = Mathf.SmoothDamp(_rightWeight, rightTarget, ref _rightWeightVel, _weightSmoothTime);

            bool leftHit = Solve(AvatarIKGoal.LeftFoot, out Vector3 leftPos, out Quaternion leftRot, out float leftDelta);
            bool rightHit = Solve(AvatarIKGoal.RightFoot, out Vector3 rightPos, out Quaternion rightRot, out float rightDelta);

            // Lower the hips toward the lower foot so it can reach its step without stretching the leg.
            float drop = GroundingRules.PelvisDrop(leftHit ? leftDelta * _leftWeight : 0f,
                                                   rightHit ? rightDelta * _rightWeight : 0f, _maxPelvisDrop);
            _pelvisOffset = Mathf.SmoothDamp(_pelvisOffset, drop, ref _pelvisVelocity, _pelvisSmoothTime);
            _animator.bodyPosition += Vector3.up * _pelvisOffset;

            Apply(AvatarIKGoal.LeftFoot, leftHit, leftPos, leftRot, _leftWeight);
            Apply(AvatarIKGoal.RightFoot, rightHit, rightPos, rightRot, _rightWeight);
        }

        private bool Solve(AvatarIKGoal goal, out Vector3 position, out Quaternion rotation, out float delta)
        {
            // The animated foot this frame (bone pose before IK).
            Transform foot = _animator.GetBoneTransform(goal == AvatarIKGoal.LeftFoot ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
            Vector3 animated = foot != null ? foot.position : _animator.GetIKPosition(goal);
            Quaternion animatedRot = foot != null ? foot.rotation : _animator.GetIKRotation(goal);
            position = animated;
            rotation = animatedRot;
            delta = 0f;
            if (!Physics.Raycast(animated + Vector3.up * _rayUp, Vector3.down, out RaycastHit hit,
                                 _rayUp + _rayDown, _groundLayers, QueryTriggerInteraction.Ignore))
            {
                return false;
            }
            // Humanoid IK goal rotations are normalised: identity = foot pointing along the character's forward.
            GroundingRules.FootTarget(hit.point, hit.normal, transform.forward, _ankleHeight,
                                      out position, out rotation);
            delta = position.y - animated.y;
            return true;
        }

        private void Apply(AvatarIKGoal goal, bool hit, Vector3 position, Quaternion rotation, float weight)
        {
            float w = hit ? weight : 0f;
            _animator.SetIKPositionWeight(goal, w);
            _animator.SetIKRotationWeight(goal, w);
            if (w > 0f)
            {
                _animator.SetIKPosition(goal, position);
                _animator.SetIKRotation(goal, rotation);
            }
        }
    }
}
