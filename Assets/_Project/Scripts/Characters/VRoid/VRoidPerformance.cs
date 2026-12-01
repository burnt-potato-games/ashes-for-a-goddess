// AI-assisted: Claude Code, 01.12.2026, keeps the full VRoid cast cheap (Merve 01.12: "the game feels slightly less optimized"): NPCs that are off screen or far away stop their animation and hair/cloth physics, and only characters near the camera cast shadows. Reviewed by: pending.
using UniVRM10;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashes.Characters
{
    /// <summary>
    /// On each NPC's VRoid model (not on Sahra: she has a CharacterController). Four times a second it checks whether
    /// the model is seen and how far it is from the camera.
    /// </summary>
    public class VRoidPerformance : MonoBehaviour
    {
        [Tooltip("Hair and cloth physics run only on characters seen within this distance.")]
        [Min(1f)] public float PhysicsDistance = 25f;
        [Tooltip("Characters cast a shadow only within this distance of the camera.")]
        [Min(1f)] public float ShadowDistance = 20f;
        [Tooltip("Ambient characters who only stand (servants): no hair physics and no shadow at all.")]
        public bool StandingOnly;

        private Vrm10Instance _vrm;
        private Animator _animator;
        private Renderer[] _renderers;
        private float _next;

        private void Start()
        {
            if (GetComponentInParent<CharacterController>() != null) { enabled = false; return; } // Sahra
            _vrm = GetComponent<Vrm10Instance>();
            _animator = GetComponent<Animator>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            if (_animator != null) _animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms; // no pose work while unseen
        }

        private void Update()
        {
            if (Time.time < _next) return;
            _next = Time.time + 0.25f;
            Camera cam = Camera.main;
            if (cam == null) return;
            float distance = Vector3.Distance(cam.transform.position, transform.position);
            bool seen = false;
            foreach (Renderer r in _renderers) if (r != null && r.isVisible) { seen = true; break; }
            bool physics = !StandingOnly && seen && PerformanceRules.Near(distance, PhysicsDistance);
            if (_vrm != null && _vrm.enabled != physics) _vrm.enabled = physics;
            ShadowCastingMode shadow = !StandingOnly && PerformanceRules.Near(distance, ShadowDistance) ? ShadowCastingMode.On : ShadowCastingMode.Off;
            foreach (Renderer r in _renderers) if (r != null && r.shadowCastingMode != shadow) r.shadowCastingMode = shadow;
        }
    }

    public static class PerformanceRules
    {
        public static bool Near(float distance, float limit) => distance <= limit;
    }
}
