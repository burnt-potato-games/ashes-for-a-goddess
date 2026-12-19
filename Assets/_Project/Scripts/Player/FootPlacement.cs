// AI-assisted: Codex, 18.12.2026, use the player facing axes for VRoid models imported facing backwards. Reviewer: pending.
// AI-assisted: Codex, 18.12.2026, phase jump tuck, arm balance, crouch steps and landing compression. Reviewer: pending.
// AI-assisted: Codex, 18.12.2026, blend crouch and airborne poses on Sahra’s humanoid IK rig. Reviewer: pending.
// AI-assisted: Claude Code, 19.11.2026, foot IK for natural stepping on stairs (Merve: "the stepping anim should look natural"). Reviewed by: pending.
// AI-assisted: Claude Code, 22.11.2026, reads the animated foot from the IK goals, keeps the animated foot rotation, plants only feet the animation puts on the ground, measured ankle height (Merve: "her feet is reverse", "feet get buried when I walk"). Reviewed by: pending.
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
        private bool _ankleMeasured;
        private float _crouch, _jump, _stride;
        private Transform Facing => _movement != null ? _movement.transform : transform;
        private Ashes.Characters.GownWalk _gown;

        /// <summary>Last IK weights and foot targets (for debugging and tests).</summary>
        public float LeftWeight { get; private set; }
        public float RightWeight { get; private set; }
        public Vector3 LeftTarget { get; private set; }
        public Vector3 RightTarget { get; private set; }
        public float PelvisOffset => _pelvisOffset;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _gown = GetComponent<Ashes.Characters.GownWalk>();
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
            if (_movement != null && !_movement.isActiveAndEnabled)
            {
                _jump = _crouch = 0f;
                if (_gown != null) _gown.PoseWeight = 0f;
                return;
            }
            bool grounded = _movement == null || _movement.IsGrounded;
            float speed = _movement != null ? _movement.CurrentSpeed : 0f;
            float groundY = transform.position.y;   // the model's pivot is at the soles (it is sunk by the skin width)

            // The real ankle-to-sole height of this model, measured once from the animated pose while standing.
            if (!_ankleMeasured && grounded && speed < 0.01f)
            {
                float lowest = Mathf.Min(_animator.GetIKPosition(AvatarIKGoal.LeftFoot).y, _animator.GetIKPosition(AvatarIKGoal.RightFoot).y) - groundY;
                if (lowest > 0.02f && lowest < 0.2f) _ankleHeight = lowest;
                _ankleMeasured = true;
            }

            float leftTarget = grounded ? (_hasLeftCurve ? _animator.GetFloat(LeftCurve) : 1f) : 0f;
            float rightTarget = grounded ? (_hasRightCurve ? _animator.GetFloat(RightCurve) : 1f) : 0f;
            _leftWeight = Mathf.SmoothDamp(_leftWeight, leftTarget, ref _leftWeightVel, _weightSmoothTime);
            _rightWeight = Mathf.SmoothDamp(_rightWeight, rightTarget, ref _rightWeightVel, _weightSmoothTime);

            bool leftHit = Solve(AvatarIKGoal.LeftFoot, groundY, speed, out Vector3 leftPos, out Quaternion leftRot, out float leftDelta, out float leftPlant, out bool leftUneven);
            bool rightHit = Solve(AvatarIKGoal.RightFoot, groundY, speed, out Vector3 rightPos, out Quaternion rightRot, out float rightDelta, out float rightPlant, out bool rightUneven);
            float lw = _leftWeight * leftPlant, rw = _rightWeight * rightPlant;

            // Lower the hips toward a planted foot that has to reach a lower step; never on flat ground (there the
            // animation already has the right height, and lowering the hips would push the feet into the floor).
            float drop = GroundingRules.PelvisDrop(leftHit && leftUneven ? leftDelta * lw : 0f,
                                                   rightHit && rightUneven ? rightDelta * rw : 0f, _maxPelvisDrop);
            _pelvisOffset = Mathf.SmoothDamp(_pelvisOffset, drop, ref _pelvisVelocity, _pelvisSmoothTime);
            bool crouched = _movement != null && _movement.IsCrouching;
            bool jumping = _movement != null && _movement.IsJumping;
            _crouch = Mathf.MoveTowards(_crouch, crouched ? 1f : 0f, Time.deltaTime * 4.8f);
            float phase = jumping ? _movement.JumpPhase : 0f;
            _jump = jumping ? Mathf.Sin(Mathf.PI * phase) : 0f;
            float landing = _movement != null ? _movement.Landing : 0f;
            float impact = Mathf.Sin(Mathf.PI * Mathf.Pow(landing, 2f));
            float low = Mathf.SmoothStep(0f, 1f, _crouch);
            _stride += speed * Time.deltaTime * 5.4f;
            float step = low * Mathf.Clamp01(speed) * Mathf.Sin(_stride);
            float bend = low * 0.255f + impact * 0.105f;
            _animator.bodyPosition += Vector3.up * (_pelvisOffset - bend + Mathf.Abs(step) * 0.025f)
                                    - Facing.forward * (bend * 0.36f) + Facing.right * (step * 0.025f);
            _animator.bodyRotation = Quaternion.AngleAxis(15f * low + 7f * _jump + 9f * impact, Facing.right) * _animator.bodyRotation;
            if (low > 0f)
            {
                _animator.SetLookAtWeight(low, 0f, 0.75f, 0f, 0.5f);
                _animator.SetLookAtPosition(_animator.bodyPosition + Vector3.up * 0.7f + Facing.forward * 4f);
            }
            float pose = Mathf.Max(low, _jump, impact);
            if (_gown != null) _gown.PoseWeight = pose;
            if (pose > 0f)
            {
                PoseFoot(AvatarIKGoal.LeftFoot, ref leftPos, ref lw, ref leftHit, 0.30f, -1f, pose);
                PoseFoot(AvatarIKGoal.RightFoot, ref rightPos, ref rw, ref rightHit, 0.16f, 1f, pose);
                Balance(AvatarIKGoal.LeftHand, -1f, phase, step, pose);
                Balance(AvatarIKGoal.RightHand, 1f, phase, step, pose);
            }

            LeftWeight = leftHit ? lw : 0f; RightWeight = rightHit ? rw : 0f; LeftTarget = leftPos; RightTarget = rightPos;
            Apply(AvatarIKGoal.LeftFoot, leftHit, leftPos, leftRot, lw);
            Apply(AvatarIKGoal.RightFoot, rightHit, rightPos, rightRot, rw);
        }

        private void Balance(AvatarIKGoal hand, float side, float phase, float step, float weight)
        {
            Vector3 reach = Facing.right * (side * (0.27f + _jump * 0.17f))
                + Vector3.up * (0.05f + _jump * (0.20f + side * 0.10f))
                + Facing.forward * (0.34f + step * side * 0.10f + _jump * (0.5f - phase) * side * 0.35f);
            _animator.SetIKPositionWeight(hand, weight * 0.82f);
            _animator.SetIKPosition(hand, _animator.bodyPosition + reach);
        }

        private void PoseFoot(AvatarIKGoal goal, ref Vector3 target, ref float weight, ref bool hit,
                              float lift, float side, float pose)
        {
            Vector3 animated = _animator.GetIKPosition(goal);
            Vector3 planted = Vector3.Lerp(animated, target, hit ? weight : 0f);
            Vector3 tuck = animated + Vector3.up * lift - Facing.forward * (side > 0f ? 0.23f : 0.04f);
            target = Vector3.Lerp(planted, tuck, _jump) + Facing.right * (side * 0.045f * _crouch);
            weight = Mathf.Max(weight, pose);
            hit = true;
            var hint = side < 0f ? AvatarIKHint.LeftKnee : AvatarIKHint.RightKnee;
            _animator.SetIKHintPositionWeight(hint, pose);
            _animator.SetIKHintPosition(hint, target + Facing.forward * 0.55f + Facing.right * (side * 0.09f));
        }

        private bool Solve(AvatarIKGoal goal, float groundY, float speed, out Vector3 position, out Quaternion rotation,
                           out float delta, out float plant, out bool uneven)
        {
            // The animated foot this frame: at the start of the IK pass the IK goals hold the animation's own foot pose
            // (the bone transforms would still show last frame's IK result and the hips would never be lowered).
            Vector3 animated = _animator.GetIKPosition(goal);
            Quaternion animatedRot = _animator.GetIKRotation(goal);
            position = animated;
            rotation = animatedRot;
            delta = 0f;
            plant = 0f;
            uneven = false;
            if (!Physics.Raycast(animated + Vector3.up * _rayUp, Vector3.down, out RaycastHit hit,
                                 _rayUp + _rayDown, _groundLayers, QueryTriggerInteraction.Ignore))
            {
                return false;
            }
            GroundingRules.FootTarget(hit.point, hit.normal, animatedRot, _ankleHeight,
                                      out position, out rotation);
            delta = position.y - animated.y;
            uneven = Mathf.Abs(hit.point.y - groundY) > GroundingRules.FlatTolerance;
            // Only a foot the animation puts (almost) on the ground under it is planted; a lifted foot keeps its swing,
            // and a foot that would sink into the floor or a step is always lifted out.
            float heightInAnimation = animated.y - _ankleHeight - hit.point.y;
            plant = GroundingRules.PlantWeight(heightInAnimation, speed, uneven);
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
