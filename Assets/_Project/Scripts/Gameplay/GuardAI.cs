// AI-assisted: Codex, 18.12.2026, lower crouched sight target and reduce range. Reviewer: pending.
// AI-assisted: Claude Code, 24.11.2026, palace guard: waypoint patrol with timed stops on the NavMesh, a 70°/9 m view cone with a line-of-sight check at 10 Hz, Notice (stop and look) without chasing (Phase 10). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, a guard on post turns back after he has looked at somebody; two guards on post together talk to each other now and then and then see nothing (Chapter 5 had no way out). Reviewed by: pending.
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
        [Tooltip("Only on duty in this chapter (0 = every chapter), e.g. 2 for the extra guard at the Dancers' Quarters.")]
        [SerializeField, Range(0, 7)] private int _onlyChapter;
        [Tooltip("Off duty once this story flag is set (empty = never), e.g. ch2_search_done.")]
        [SerializeField] private string _offDutyFlag = "";
        [SerializeField] private Animator _animator;
        [SerializeField, Min(0.5f)] private float _walkSpeed = 1.6f;
        [SerializeField, Min(0f)] private float _noticeSeconds = 1.5f;
        [SerializeField] private float _eyeHeight = 1.6f;
        [Tooltip("What he calls out when he notices Sahra (one line, shown at most every 8 s).")]
        [SerializeField] private string _noticeLine = "Guard: \"Hm? You there. What are you up to?\"";

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private NavMeshAgent _agent;
        private PlayerMovement _sahra;
        private float _noticeUntil;
        private CharacterController _sahraBody;
        private Vector3 _startPosition;
        private Quaternion _startRotation;
        private Coroutine _patrol;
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
            _startPosition = transform.position;
            _startRotation = transform.rotation;
        }

        private void OnEnable()
        {
            _patrol = StartCoroutine(Patrol());
            StartCoroutine(Watch());
        }

        /// <summary>Back to where he started, route from the top (after Sahra is caught).</summary>
        public void ResetToStart()
        {
            if (_patrol != null) StopCoroutine(_patrol);
            _index = 0;
            WaitingAt = null;
            _noticeUntil = 0f;
            if (_agent.isOnNavMesh && !IsStationary) { _agent.Warp(_startPosition); _agent.isStopped = false; }
            transform.rotation = _startRotation;
            if (isActiveAndEnabled) _patrol = StartCoroutine(Patrol());
        }

        /// <summary>Resets every guard in the scene.</summary>
        public static void ResetAll()
        {
            foreach (GuardAI guard in FindObjectsByType<GuardAI>(FindObjectsSortMode.None)) guard.ResetToStart();
        }

        private IEnumerator Patrol()
        {
            var poll = new WaitForSeconds(0.2f);
            yield return null;
            if (_route.Count <= 1)
            {
                // A guard on post stands where he was placed and never walks (Merve 24.11: he wandered into a corner).
                if (_agent.isOnNavMesh) _agent.isStopped = true;
                _agent.updatePosition = false;
                _agent.updateRotation = false;
                WaitingAt = _route.Count == 1 && _route[0].Point != null ? _route[0].Point : transform;
                Face(WaitingAt.forward);
                yield break;
            }
            while (_route.Count > 1)
            {
                Stop stop = _route[_index];
                if (stop.Point != null && _agent.isOnNavMesh && _agent.SetDestination(stop.Point.position))
                {
                    // Skip a stop he can't reach or gets stuck on (no progress for 3 s).
                    float best = float.MaxValue, lastProgress = Time.time;
                    while (_agent.pathPending || _agent.remainingDistance > _agent.stoppingDistance + 0.1f)
                    {
                        if (!_agent.pathPending && _agent.pathStatus != NavMeshPathStatus.PathComplete) break;
                        if (_agent.remainingDistance < best - 0.2f) { best = _agent.remainingDistance; lastProgress = Time.time; }
                        else if (!_agent.isStopped && Time.time - lastProgress > 3f) break;
                        if (_agent.isStopped) lastProgress = Time.time;
                        yield return poll;
                    }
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
                if (!OnDuty(GameManager.Instance)) { SeesSahra = false; continue; }
                if (IsStationary && ((!SeesSahra && Time.time > _noticeUntil) || (Gossip(Time.time) && Mate() != null))) Post();
                SeesSahra = CanSeeSahra();
                if (!SeesSahra)
                {
                    if (!IsStationary && _agent.isOnNavMesh && _agent.isStopped && Time.time > _noticeUntil) _agent.isStopped = false;
                    continue;
                }
                SuspicionMeter meter = SuspicionMeter.Instance;
                if (_sahraBody == null) _sahraBody = _sahra.GetComponent<CharacterController>();
                Vector3 v = _sahraBody != null ? _sahraBody.velocity : Vector3.zero;
                v.y = 0f;
                SahraMotion motion = StealthRules.MotionFrom(v.magnitude, _sahra.IsRunning);
                float distance = Vector3.Distance(transform.position, _sahra.transform.position);
                float rate = StealthRules.RateWhileSeen(distance, motion, meter != null && meter.Trespassing);
                if (meter != null) meter.ReportSeen(rate);
                Notice();
            }
        }

        /// <summary>Two guards on post side by side: this long they watch, then this long they talk to each other.</summary>
        public const float WatchSeconds = 9f, GossipSeconds = 9f, PairRange = 7f, GossipEarshot = 2f;
        private GuardAI _mate;
        private float _mateAt = -100f;
        private bool _gossiping;

        /// <summary>The pair's clock, the same for both: true while they talk and do not look.</summary>
        public static bool Gossip(float time) => Mathf.Repeat(time, WatchSeconds + GossipSeconds) >= WatchSeconds;

        // Merve 14.12 "how am I supposed to get out if two soldiers watch me all the time": he used to stay turned to her for good.
        private GuardAI Mate()
        {
            if (Time.time - _mateAt > 3f)
            {
                _mateAt = Time.time;
                _mate = null;
                foreach (GuardAI g in FindObjectsByType<GuardAI>(FindObjectsSortMode.None))
                    if (g != this && g._onlyChapter > 0 && _onlyChapter == g._onlyChapter && g.IsStationary && g.IsWatching && Vector3.Distance(g.transform.position, transform.position) < PairRange) _mate = g;
            }
            return _mate;
        }

        private void Post()
        {
            bool gossip = Mate() != null && Gossip(Time.time);
            if (StoryCinema.With(transform)) return;
            Vector3 want = gossip ? _mate.transform.position - transform.position : WaitingAt != null ? WaitingAt.forward : transform.forward;
            want.y = 0f;
            if (want.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(want), 0.35f);
            if (gossip && !_gossiping) CharacterActs.On(gameObject).Play(UnityEngine.Random.value < 0.5f ? "TalkCalm" : "Laugh1", GossipSeconds - 1f);
            _gossiping = gossip;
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
                SpeechView.Say(_noticeLine);
            }
        }

        private bool CanSeeSahra()
        {
            if (_sahra == null) _sahra = FindFirstObjectByType<PlayerMovement>();
            if (_sahra == null || HidingSpot.SahraHidden || ConversationController.AnyOpen || StoryCinema.Playing) return false;
            DayNightManager dayNight = DayNightManager.Instance;
            if (dayNight != null && dayNight.IsBusy) return false;
            GameManager game = GameManager.Instance;
            if (game != null && game.Flow.IsRunning && !StealthRules.GuardsActive(game.Flow.Phase)) return false;
            if (game != null && game.IntroPending) return false; // Merve 08.12: nobody suspects the new dancer before she has found Nura
            if (!OnDuty(game)) return false;
            if (Time.time < _ignoreSahraUntil) return false; // a scripted save (Chapter 3: Zafir distracts the door guard)
            if (game != null && game.Flow.IsRunning && game.Flow.Phase == DayPhase.KeyScene && DanceStage.PerformerExcused(_sahra.transform.position, transform.position)) return false;
            if (_gossiping && Gossip(Time.time) && _mate != null && Vector3.Distance(transform.position, _sahra.transform.position) > GossipEarshot) return false; // busy with each other
            Vector3 eye = transform.position + Vector3.up * _eyeHeight;
            Vector3 chest = _sahra.transform.position + Vector3.up * (_sahra.IsCrouching ? 0.86f : 1.2f);
            if (!StealthRules.InViewCone(eye, transform.forward, chest, StealthRules.SightRange(_sahra.IsCrouching))) return false;
            if (Physics.Linecast(eye, chest, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.transform == _sahra.transform || hit.transform.IsChildOf(_sahra.transform);
            }
            return true;
        }

        private static float _ignoreSahraUntil;

        /// <summary>No guard sees Sahra for a few seconds (scripted saves).</summary>
        public static void IgnoreSahraFor(float seconds) => _ignoreSahraUntil = Mathf.Max(_ignoreSahraUntil, Time.time + seconds);

        private Renderer[] _renderers;
        private bool _shown = true;

        /// <summary>Chapter guards (Phase 13): off duty and out of sight outside their chapter or after their flag.</summary>
        private bool OnDuty(GameManager game)
        {
            bool duty = game == null || !game.Flow.IsRunning
                        || StealthRules.OnDuty(_onlyChapter, game.Flow.Chapter, !string.IsNullOrEmpty(_offDutyFlag) && game.HasFlag(_offDutyFlag));
            if (duty != _shown)
            {
                _shown = duty;
                if (_renderers == null) _renderers = GetComponentsInChildren<Renderer>(true);
                foreach (Renderer r in _renderers) if (r != null) r.enabled = duty;
            }
            return duty;
        }

        /// <summary>On duty and shown this chapter.</summary>
        public bool IsWatching => isActiveAndEnabled && OnDuty(GameManager.Instance);

        /// <summary>He stops and turns to somebody for a moment (Chapter 3: Zafir talks to him).</summary>
        public void Attend(Transform who, float seconds)
        {
            _noticeUntil = Time.time + seconds;
            if (_agent.isOnNavMesh) _agent.isStopped = true;
            Face(who.position - transform.position);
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
