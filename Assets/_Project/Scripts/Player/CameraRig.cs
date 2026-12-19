// AI-assisted: Claude Code, 17.11.2026, third-person orbit: turns the camera target from mouse input; Cinemachine follows it (Phase 1). Reviewed by: pending.
// AI-assisted: Claude Code, 19.11.2026, always third person: own obstacle handling (raise, slide, then pull in to at least 1.8 m) and slope tilt on stairs (Merve: "camera gets stuck ... sometimes first person"). Reviewed by: pending.
using Unity.Cinemachine;
using UnityEngine;

namespace Ashes.Player
{
    /// <summary>
    /// Sits on P_Sahra. Rotates a child "CameraTarget" with the mouse; a Cinemachine camera with
    /// Third Person Follow tracks that target (distance 3.5 m, shoulder offset 0.5 m right, 0.6 m up).
    /// The target does not turn with Sahra's body, so the camera only moves when the mouse moves.
    /// Obstacles: Cinemachine's own "Avoid Obstacles" zooms straight into Sahra (first person) whenever a step,
    /// a plant or a railing is in the way, so this script turns it off and handles obstacles itself: it first
    /// raises the camera, then slides it sideways, and only then pulls it in, never closer than 1.8 m, so her
    /// whole body stays in view. It moves in fast and eases back out slowly. On slopes and stairs it tilts the
    /// view a little toward where she walks. It also aims at her middle (1.15 m) rather than above her head, so
    /// she is framed from feet to head. Cinemachine's own check also hit Sahra's own collider (the old first-person
    /// zoom); this one skips her.
    /// </summary>
    [DefaultExecutionOrder(-40)] // after StepSmoothing (-50), before Cinemachine reads the target
    public class CameraRig : MonoBehaviour
    {
        [SerializeField] private PlayerInputRouter _input;
        [SerializeField] private Transform _cameraTarget;
        [Tooltip("Degrees per pixel of mouse movement.")]
        [SerializeField] private float _sensitivity = 0.12f;
        [Tooltip("Keep Sahra in view: raise / slide / pull in the camera around walls and stairs.")]
        [SerializeField] private bool _assist = true;
        [Tooltip("Solid level geometry the camera must not look through (walls, rocks, columns). Not WalkSurface.")]
        [SerializeField] private LayerMask _obstacleLayers = 1; // Default
        [SerializeField] private float _probeRadius = 0.2f;
        [Tooltip("Height above Sahra's feet the camera aims at. About 1.15 m keeps her whole body (feet to head) in view.")]
        [SerializeField] private float _framingHeight = 1.15f;

        private float _yaw;
        private float _pitch = 10f;
        // AI-assisted: Codex, 19.12.2026, ease out of ground-level framing as Sahra bends or jumps. Reviewer: pending.
        private PlayerMovement _motion;
        private float _poseLift;

        private CinemachineThirdPersonFollow _follow;
        private float _baseDistance = 3.5f;
        private Vector3 _baseShoulder = new Vector3(0.5f, 0.6f, 0f);
        private float _raise, _raiseVel;
        private float _side, _sideVel;
        private float _distance, _distanceVel;
        private float _tilt, _tiltVel;
        private Vector3 _lastPosition;
        private float _vertSpeed, _horizSpeed;
        private readonly RaycastHit[] _hits = new RaycastHit[16];

        /// <summary>Current camera yaw in degrees; PlayerMovement walks relative to it.</summary>
        public float Yaw => _yaw;

        /// <summary>Turns the camera behind Sahra after a story cut.</summary>
        public void LookAlong(Vector3 direction) => _yaw = Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.z)).eulerAngles.y;

        /// <summary>Pitch actually used this frame (player pitch + assist raise + slope tilt).</summary>
        public float EffectivePitch { get; private set; }

        /// <summary>Turns the obstacle / slope assist on or off (on by default).</summary>
        public bool Assist
        {
            get => _assist;
            set
            {
                _assist = value;
                if (_follow != null) _follow.AvoidObstacles.Enabled = !value; // fall back to Cinemachine's own
            }
        }

        private void Awake()
        {
            _yaw = transform.eulerAngles.y;
            _motion = GetComponent<PlayerMovement>();
            _lastPosition = transform.position;
            ApplyRotation(_pitch);
        }

        private void Start()
        {
            // The Cinemachine camera lives in the scene, not in the prefab: find the one following our target.
            foreach (var follow in FindObjectsByType<CinemachineThirdPersonFollow>(FindObjectsSortMode.None))
            {
                var cam = follow.GetComponent<CinemachineCamera>();
                if (cam != null && cam.Follow == _cameraTarget) { _follow = follow; break; }
            }
            if (_follow != null)
            {
                _baseDistance = _follow.CameraDistance;
                _baseShoulder = _follow.ShoulderOffset;
                if (_assist)
                {
                    // Aim at her middle instead of above her head, so the whole body is framed.
                    _baseShoulder.y = _framingHeight - _cameraTarget.localPosition.y;
                    _follow.ShoulderOffset = _baseShoulder;
                }
                _distance = _baseDistance;
                _follow.AvoidObstacles.Enabled = !_assist;
            }
        }

        // Camera input must be read every frame.
        private void LateUpdate()
        {
            if (_cameraTarget == null) return;
            if (_input != null)
            {
                Vector2 look = _input.Look;
                if (look.sqrMagnitude > 0f)
                {
                    _yaw += look.x * _sensitivity;
                    _pitch = MovementRules.ApplyPitch(_pitch, look.y, _sensitivity);
                }
            }

            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector3 p = transform.position;
            Vector3 delta = p - _lastPosition;
            _lastPosition = p;
            // Smoothed speeds (ignore teleports).
            if (delta.sqrMagnitude < 4f)
            {
                _vertSpeed = Mathf.Lerp(_vertSpeed, delta.y / dt, 1f - Mathf.Exp(-dt / 0.15f));
                _horizSpeed = Mathf.Lerp(_horizSpeed, new Vector2(delta.x, delta.z).magnitude / dt, 1f - Mathf.Exp(-dt / 0.15f));
            }

            bool lowPose = _motion != null && (_motion.IsJumping || _motion.IsCrouching || _motion.Landing > 0f);
            _poseLift = Mathf.MoveTowards(_poseLift, lowPose ? 1f : 0f, dt * (lowPose ? 7f : 3f));
            float framed = Mathf.Lerp(_pitch, Mathf.Max(_pitch, 8f), Mathf.SmoothStep(0f, 1f, _poseLift));
            if (!_assist || _follow == null)
            {
                EffectivePitch = framed;
                ApplyRotation(framed);
                return;
            }

            float tiltTarget = CameraAssistRules.SlopeTilt(_vertSpeed, _horizSpeed);
            _tilt = Mathf.SmoothDamp(_tilt, tiltTarget, ref _tiltVel, 0.35f, Mathf.Infinity, dt);
            float basePitch = framed + _tilt * (1f - _poseLift);

            Solve(basePitch, out float raiseTarget, out float sideTarget, out float distanceTarget);
            _raise = CameraAssistRules.Approach(_raise, raiseTarget, ref _raiseVel, raiseTarget > _raise, dt);
            _side = CameraAssistRules.Approach(_side, sideTarget, ref _sideVel, Mathf.Abs(sideTarget) > Mathf.Abs(_side), dt);
            _distance = CameraAssistRules.Approach(_distance, distanceTarget, ref _distanceVel, distanceTarget < _distance, dt);

            EffectivePitch = Mathf.Min(basePitch + _raise, CameraAssistRules.MaxAssistedPitch);
            _follow.CameraDistance = Mathf.Max(CameraAssistRules.MinDistance, _distance);
            _follow.ShoulderOffset = new Vector3(_baseShoulder.x + _side, _baseShoulder.y, _baseShoulder.z);
            ApplyRotation(EffectivePitch);
        }

        /// <summary>Finds the gentlest change that gives a clear view: raise first, then slide, then pull in.</summary>
        private void Solve(float basePitch, out float raise, out float side, out float distance)
        {
            float feetY = transform.position.y;
            float[] sides = { 0f, CameraAssistRules.SideStep, -CameraAssistRules.SideStep };
            for (float r = 0f; r <= CameraAssistRules.MaxRaise + 0.01f; r += 5f)
            {
                float pitch = Mathf.Min(basePitch + r, CameraAssistRules.MaxAssistedPitch);
                foreach (float s in sides)
                {
                    if (Mathf.Abs(s) > 0f && r < 10f) continue; // slide only after a small raise did not help
                    if (ClearDistance(pitch, s, _baseDistance, feetY) >= _baseDistance - 0.05f)
                    {
                        raise = pitch - basePitch; side = s; distance = _baseDistance;
                        return;
                    }
                }
            }
            // Nothing fully clear: keep a medium raise and pull in, but never closer than the minimum.
            raise = Mathf.Min(15f, CameraAssistRules.MaxAssistedPitch - basePitch);
            side = 0f;
            distance = Mathf.Max(CameraAssistRules.MinDistance, ClearDistance(basePitch + raise, 0f, _baseDistance, feetY) - 0.1f);
        }

        /// <summary>How far the camera can go back along the boom before a blocking obstacle.</summary>
        private float ClearDistance(float pitch, float side, float maxDistance, float feetY)
        {
            Vector3 target = _cameraTarget.position;
            Vector3 hand = CameraAssistRules.HandPosition(target, pitch, _yaw, _baseShoulder, _follow.VerticalArmLength, side);
            Vector3 cam = CameraAssistRules.CameraPosition(target, pitch, _yaw, _baseShoulder, _follow.VerticalArmLength, maxDistance, side);
            // Boom from Sahra's head to the shoulder, then shoulder to camera.
            float best = maxDistance;
            if (Cast(target, hand, feetY, out float _)) return 0f;
            if (Cast(hand, cam, feetY, out float hitDistance)) best = Mathf.Min(best, hitDistance);
            return best;
        }

        private bool Cast(Vector3 from, Vector3 to, float feetY, out float distance)
        {
            distance = 0f;
            Vector3 dir = to - from;
            float length = dir.magnitude;
            if (length < 1e-3f) return false;
            int n = Physics.SphereCastNonAlloc(from, _probeRadius, dir / length, _hits, length, _obstacleLayers, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                Collider c = _hits[i].collider;
                if (c == null || c.transform.IsChildOf(transform) || c is CharacterController) continue;
                if (_hits[i].distance <= 0f && _hits[i].point == Vector3.zero) continue; // started inside: ignore
                bool floorLike = _hits[i].normal.y > 0.5f;
                if (!floorLike && !CameraAssistRules.Blocks(c.bounds, feetY)) continue;
                nearest = Mathf.Min(nearest, _hits[i].distance);
            }
            if (nearest == float.MaxValue) return false;
            distance = nearest;
            return true;
        }

        private void ApplyRotation(float pitch)
        {
            if (_cameraTarget != null)
            {
                // World rotation, so turning Sahra's body never swings the camera.
                _cameraTarget.rotation = Quaternion.Euler(pitch, _yaw, 0f);
            }
        }
    }
}
