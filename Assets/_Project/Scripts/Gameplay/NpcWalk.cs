// AI-assisted: Claude Code, 07.12.2026, characters walk instead of jumping where Sahra can see them (Merve 06.12: "Zafir teleports after dances", "I want him to be next to the guard, starting to talk"): one walk along the NavMesh, feet on the floor, and "can the player see this place". Reviewed by: pending.
using System;
using System.Collections;
using System.Collections.Generic;
using Ashes.Level;
using UnityEngine;

namespace Ashes.Gameplay
{
    public static class NpcWalk
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        /// <summary>Characters walking now: they can't be talked to on the way.</summary>
        public static readonly HashSet<GameObject> Walking = new HashSet<GameObject>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => Walking.Clear();

        /// <summary>Walks a character to a place; stops early when "stop" says so. Run it as a coroutine.</summary>
        public static IEnumerator Walk(Transform t, Vector3 to, float speed, Func<bool> stop = null, float maxSeconds = 60f, bool straight = false)
        {
            Animator animator = t.GetComponentInChildren<Animator>();
            if (animator != null) animator.applyRootMotion = false;
            List<Vector3> path = straight ? new List<Vector3> { t.position, to } : NpcPath.Between(t.position, to);
            int corner = 1;
            float end = Time.time + maxSeconds;
            while (t != null && corner < path.Count && Time.time < end && (stop == null || !stop()))
            {
                if (Step(t, path[corner], speed)) corner++;
                SetSpeed(animator, speed);
                yield return null;
            }
            SetSpeed(animator, 0f);
        }

        /// <summary>One frame toward a point on the flat, feet on the floor; true when there.</summary>
        public static bool Step(Transform t, Vector3 to, float speed)
        {
            Vector3 flat = to - t.position;
            flat.y = 0f;
            float stride = speed * Time.deltaTime;
            bool there = flat.magnitude <= Mathf.Max(stride, 0.05f);
            Vector3 p = there ? new Vector3(to.x, t.position.y, to.z) : t.position + flat.normalized * stride;
            // The floor under his feet; only where there is none, along the slope toward the goal.
            if (!FloorAt(p, t, out float y)) y = there ? to.y : Mathf.Lerp(p.y, to.y, stride / flat.magnitude);
            t.position = new Vector3(p.x, y, p.z);
            if (flat.sqrMagnitude > 0.0004f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(flat), 10f * Time.deltaTime);
            return there;
        }

        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        // A stair is stepped up (half a metre at most: never onto a table or a bed); down, the floor counts up to 2 m below.
        private static bool FloorAt(Vector3 p, Transform self, out float y)
        {
            y = float.MinValue;
            int count = Physics.RaycastNonAlloc(p + Vector3.up * 0.5f, Vector3.down, Hits, 2.5f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = Hits[i];
                if (hit.transform.IsChildOf(self) || hit.point.y <= y) continue;
                if (hit.collider.GetComponentInParent<CharacterController>() != null || hit.collider.GetComponentInParent<Animator>() != null) continue;
                y = hit.point.y;
            }
            return y > float.MinValue;
        }

        private static readonly Dictionary<RuntimeAnimatorController, bool> HasSpeed = new Dictionary<RuntimeAnimatorController, bool>();

        public static void SetSpeed(Animator animator, float speed)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            // Asked once per controller: reading the parameter list every frame makes garbage.
            if (!HasSpeed.TryGetValue(animator.runtimeAnimatorController, out bool has))
            {
                if (!animator.isActiveAndEnabled) return;
                foreach (AnimatorControllerParameter p in animator.parameters) if (p.nameHash == SpeedHash) has = true;
                HasSpeed[animator.runtimeAnimatorController] = has;
            }
            if (has) animator.SetFloat(SpeedHash, speed);
        }

        /// <summary>Would the player see somebody standing here: on screen, within 45 m, nothing solid in between?</summary>
        public static bool VisibleToPlayer(Vector3 feet, Transform body = null)
        {
            Camera camera = Camera.main;
            if (camera == null) return false;
            Vector3 chest = feet + Vector3.up * 1.2f, eye = camera.transform.position;
            Vector3 v = camera.WorldToViewportPoint(chest);
            if (v.z < 0f || v.z > 45f || v.x < -0.1f || v.x > 1.1f || v.y < -0.1f || v.y > 1.1f) return false;
            foreach (RaycastHit hit in Physics.RaycastAll(eye, chest - eye, Vector3.Distance(eye, chest) - 0.4f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (body != null && hit.transform.IsChildOf(body)) continue;
                if (hit.collider.GetComponentInParent<CharacterController>() != null) continue;
                return false;
            }
            return true;
        }

        public static void Face(Transform t, Vector3 at)
        {
            Vector3 look = at - t.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(look);
        }
    }
}
