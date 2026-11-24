// AI-assisted: Claude Code, 24.11.2026, palace guard: waypoint patrol with timed stops on the NavMesh, a 70°/9 m view cone with a line-of-sight check at 10 Hz, Notice (stop and look) without chasing (Phase 10). Reviewed by: pending.
using System;
using System.Collections;
using System.Collections.Generic;
using Ashes.Core;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;
using UnityEngine.AI;

namespace Ashes.Gameplay
{
    /// <summary>
    /// P_Guard. Patrol → Notice → Patrol. Each tick (0.1 s) the guard checks whether he sees Sahra (cone, range,
    /// a clear line, not hidden, not in a conversation) and reports it to the <see cref="SuspicionMeter"/>.
    /// Seeing her do something suspicious, he stops and watches her for a moment, then walks on. No chasing.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class GuardAI : MonoBehaviour
    {
        [Serializable]
        public class Stop
        {
            public Transform Point;
            [Tooltip("Seconds he waits here (0 = walks through).")]
            public float Wait;
        }

        [SerializeField] private List<Stop> _route = new List<Stop>();
        [SerializeField] private Animator _animator;
        [SerializeField, Min(0.5f)] private float _walkSpeed = 1.6f;
        [SerializeField, Min(0f)] private float _noticeSeconds = 1.5f;
        [SerializeField] private float _eyeHeight = 1.6f;
        [Tooltip("What he calls out when he notices Sahra (one line, shown at most every 8 s).")]
        [SerializeField] private string _noticeLine = "Guard: \"You there! No running in the palace.\"";

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private NavMeshAgent _agent;
        private PlayerMovement _sahra;
        private float _noticeUntil;
        private float _nextBarkTime;
        private int _index;

        /// <summary>The stop he is waiting at now (null while walking).</summary>
        public Transform WaitingAt { get; private set; }

        /// <summary>True when he saw Sahra on the last tick.</summary>
        public bool SeesSahra { get; private set; }

        public bool IsStationary => _route.Count <= 1;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = _walkSpeed;
            if (_animator == null) _animator = GetComponentInChildren<Animator>();
        }

        private void OnEnable()
        {
            StartCoroutine(Patrol());
            StartCoroutine(Watch());
        }

        private IEnumerator Patrol()
        {
            var poll = new WaitForSeconds(0.2f);
            yield return null;
            if (_route.Count == 1 && _route[0].Point != null)
            {
                _agent.Warp(_route[0].Point.position);
                WaitingAt = _route[0].Point;
                Face(_route[0].Point.forward);
                yield break;
            }
            while (_route.Count > 1)
            {
                Stop stop = _route[_index];
                if (stop.Point != null && _agent.isOnNavMesh)
                {
                    _agent.SetDestination(stop.Point.position);
                    while (_agent.pathPending || _agent.remainingDistance > _agent.stoppingDistance + 0.1f) yield return poll;
                    if (stop.Wait > 0f)
                    {
                        WaitingAt = stop.Point;
                        Face(stop.Point.forward);
                        yield return new WaitForSeconds(stop.Wait);
                        WaitingAt = null;
                    }
                }
                else yield return poll;
                _index = (_index + 1) % _route.Count;
            }
        }

        private IEnumerator Watch()
        {
            var wait = new WaitForSeconds(SuspicionMeter.TickSeconds);
            while (true)
            {
                yield return wait;
                if (_animator != null) _animator.SetFloat(SpeedHash, _agent.velocity.magnitude, 0.15f, SuspicionMeter.TickSeconds);
                SeesSahra = CanSeeSahra();
                if (!SeesSahra)
                {
                    if (_agent.isOnNavMesh && _agent.isStopped && Time.time > _noticeUntil) _agent.isStopped = false;
                    continue;
                }
                SuspicionMeter meter = SuspicionMeter.Instance;
                float rate = StealthRules.RateWhileSeen(_sahra.IsRunning, meter != null && meter.Trespassing);
                if (meter != null) meter.ReportSeen(rate);
                if (rate > 0f) Notice();
            }
        }

        private void Notice()
        {
            _noticeUntil = Time.time + _noticeSeconds;
            if (_agent.isOnNavMesh) _agent.isStopped = true;
            Vector3 to = _sahra.transform.position - transform.position;
            Face(to);
            if (Time.time >= _nextBarkTime && !string.IsNullOrWhiteSpace(_noticeLine))
            {
                _nextBarkTime = Time.time + 8f;
                ToastView.Show(_noticeLine);
            }
        }

        private bool CanSeeSahra()
        {
            if (_sahra == null) _sahra = FindFirstObjectByType<PlayerMovement>();
            if (_sahra == null || HidingSpot.SahraHidden || ConversationController.AnyOpen) return false;
            DayNightManager dayNight = DayNightManager.Instance;
            if (dayNight != null && dayNight.IsBusy) return false;
            Vector3 eye = transform.position + Vector3.up * _eyeHeight;
            Vector3 chest = _sahra.transform.position + Vector3.up * 1.2f;
            if (!StealthRules.InViewCone(eye, transform.forward, chest)) return false;
            if (Physics.Linecast(eye, chest, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.transform == _sahra.transform || hit.transform.IsChildOf(_sahra.transform);
            }
            return true;
        }

        private void Face(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(direction);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.78f, 0.25f, 0.33f, 0.8f); // Rose red: view cone
            Vector3 eye = transform.position + Vector3.up * _eyeHeight;
            Vector3 left = Quaternion.Euler(0, -StealthRules.ViewHalfAngle, 0) * transform.forward * StealthRules.ViewRange;
            Vector3 right = Quaternion.Euler(0, StealthRules.ViewHalfAngle, 0) * transform.forward * StealthRules.ViewRange;
            Gizmos.DrawLine(eye, eye + left);
            Gizmos.DrawLine(eye, eye + right);
            Gizmos.DrawLine(eye + left, eye + right);
            Gizmos.color = new Color(0.79f, 0.64f, 0.36f, 0.8f);
            for (int i = 0; i < _route.Count; i++)
            {
                Transform a = _route[i].Point, b = _route[(i + 1) % _route.Count].Point;
                if (a != null && b != null) Gizmos.DrawLine(a.position, b.position);
            }
        }
    }
}
