// AI-assisted: Claude, 16.12.2026, finds the moment a foot lands from the humanoid foot bones and asks SandDustSystem for a dust puff there (Kayra's VFX task 1). Reviewed by: pending.
using UnityEngine;

namespace Ashes.VFX
{
    /// <summary>
    /// Added at runtime by SandDustSystem to Sahra and to guards and talking characters; changes nothing on them.
    /// After the animation and the foot IK (late LateUpdate) it reads both foot bones, measures their height above
    /// the soles (the model's pivot) and reports a landing when a lifted foot comes down (SandDustRules.FootPlant).
    /// Speed comes from how far the character really moved, so it works for Sahra and for walking NPCs alike.
    /// </summary>
    [DefaultExecutionOrder(600)]
    public class FootstepDust : MonoBehaviour
    {
        private const float TeleportSpeed = 20f;

        private Animator _animator;
        private Transform _leftFoot;
        private Transform _rightFoot;
        private SandDustRules.FootPlant _left;
        private SandDustRules.FootPlant _right;
        private Vector3 _last;
        private bool _hasLast;
        private float _speed;
        private float _retryAt;

        /// <summary>Adds the component once.</summary>
        public static void Attach(GameObject character)
        {
            if (character != null && !character.TryGetComponent(out FootstepDust _)) character.AddComponent<FootstepDust>();
        }

        // The active humanoid body (Sahra's outfits are separate bodies; only the active one is found).
        private bool FindBody()
        {
            if (_animator != null && _animator.isActiveAndEnabled && _leftFoot != null && _rightFoot != null) return true;
            if (Time.time < _retryAt) return false;
            _retryAt = Time.time + 1f;
            _animator = GetComponentInChildren<Animator>();
            _leftFoot = null;
            _rightFoot = null;
            _left.Reset();
            _right.Reset();
            if (_animator == null || !_animator.isHuman) return false;
            _leftFoot = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            _rightFoot = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
            return _leftFoot != null && _rightFoot != null;
        }

        private void LateUpdate()
        {
            SandDustSystem dust = SandDustSystem.Instance;
            float deltaTime = Time.deltaTime;
            if (dust == null || !dust.PuffsAllowed || deltaTime <= 0f || !FindBody())
            {
                _hasLast = false;
                return;
            }

            Vector3 position = transform.position;
            float range = dust.Settings.CharacterRange;
            if ((position - dust.CameraPosition).sqrMagnitude > range * range)
            {
                _hasLast = false;
                return;
            }

            Vector3 moved = position - _last;
            moved.y = 0f;
            bool hadLast = _hasLast;
            _last = position;
            _hasLast = true;
            if (!hadLast) return;

            float speedNow = moved.magnitude / deltaTime;
            if (speedNow > TeleportSpeed)
            {
                _speed = 0f;
                _left.Reset();
                _right.Reset();
                return;
            }
            _speed = Mathf.Lerp(_speed, speedNow, 1f - Mathf.Exp(-8f * deltaTime));

            float soles = _animator.transform.position.y;
            bool leftLanded = _left.Step(_leftFoot.position.y - soles, deltaTime);
            bool rightLanded = _right.Step(_rightFoot.position.y - soles, deltaTime);
            if (_speed < dust.Settings.MinStepSpeed) return;

            Vector3 direction = moved.sqrMagnitude > 0.000001f ? moved.normalized : transform.forward;
            if (leftLanded) dust.Puff(_leftFoot.position, direction, _speed);
            if (rightLanded) dust.Puff(_rightFoot.position, direction, _speed);
        }
    }
}
