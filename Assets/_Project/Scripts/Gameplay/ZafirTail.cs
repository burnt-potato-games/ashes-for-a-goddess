// AI-assisted: Claude Code, 24.11.2026, Chapter 1 Do 2: after the dance Zafir walks from the Throne Hall to the fountain, glancing back; Sahra tails him; at the fountain he turns his back and "E: Take his knife" lifts it (flag knife_taken), then the key scene can open (Phase 12). Reviewed by: pending.
using System.Collections;
using Ashes.Core;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;
using UnityEngine.AI;

namespace Ashes.Gameplay
{
    /// <summary>
    /// P_ZafirTail. When the dance ends (KeyScene) in its chapter, Zafir is moved to the start point and walks
    /// to his night spot (where the day/night manager put him, by the fountain). He waits if Sahra falls far
    /// behind and glances back every few seconds; if he sees her (or she walks on his heels) the knife line changes.
    /// A guard catching her goes to the after-dance checkpoint and the tail starts again.
    /// </summary>
    public class ZafirTail : MonoBehaviour
    {
        [SerializeField] private TalkableNPC _zafir;
        [Tooltip("Where he starts walking after the dance (the Throne Hall door side).")]
        [SerializeField] private Transform _start;
        [SerializeField] private int _chapter = 1;
        [SerializeField, Min(0.5f)] private float _walkSpeed = 1.5f;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private NavMeshAgent _agent;
        private Animator _animator;
        private PlayerMovement _sahra;
        private Vector3 _goal;
        private Quaternion _goalRotation;
        private Coroutine _running;
        private GameObject _knifeTarget;

        /// <summary>True from the end of the dance until the knife is taken: Zafir can't be talked to yet.</summary>
        public static bool Active { get; private set; }

        /// <summary>True once he arrived and turned his back: the knife can be taken.</summary>
        public static bool AtFountain { get; private set; }

        /// <summary>He noticed her on the way (changes his line; she gets the knife either way).</summary>
        public static bool SeenByZafir { get; private set; }

        private GameManager _game;

        private void OnEnable() => StartCoroutine(Hook());

        private IEnumerator Hook()
        {
            while (GameManager.Instance == null) yield return null;
            _game = GameManager.Instance;
            _game.Flow.PhaseChanged += OnPhaseChanged;
            SuspicionMeter.Caught += OnCaught;
            if (_game.Flow.IsRunning && _game.Flow.Phase == DayPhase.KeyScene) Begin();
        }

        private void OnDisable()
        {
            if (_game != null) _game.Flow.PhaseChanged -= OnPhaseChanged;
            SuspicionMeter.Caught -= OnCaught;
            Stop();
        }

        private void OnPhaseChanged(DayPhase old, DayPhase phase)
        {
            if (phase == DayPhase.KeyScene) Begin();
            else Stop();
        }

        // Caught by a guard: the after-dance checkpoint puts Sahra back; Zafir starts his walk again.
        private void OnCaught()
        {
            if (!Active) return;
            Stop();
            StartCoroutine(RestartLater());
        }

        private IEnumerator RestartLater()
        {
            yield return new WaitForSeconds(1.6f);
            if (_game != null && _game.Flow.IsRunning && _game.Flow.Phase == DayPhase.KeyScene) Begin();
        }

        private void Begin()
        {
            if (_zafir == null || _start == null || _game == null || _game.Flow.Chapter != _chapter || _game.HasFlag(TailRules.KnifeFlag)) return;
            Stop();
            _running = StartCoroutine(Walk());
        }

        private void Stop()
        {
            if (_running != null) StopCoroutine(_running);
            _running = null;
            if (_knifeTarget != null) Destroy(_knifeTarget);
            if (_agent != null) Destroy(_agent);
            _agent = null;
            if (Active && _zafir != null && _goal != Vector3.zero) _zafir.transform.SetPositionAndRotation(_goal, _goalRotation);
            Active = false;
            AtFountain = false;
        }

        private IEnumerator Walk()
        {
            Active = true;
            AtFountain = false;
            SeenByZafir = false;
            yield return null; // let the day/night manager place him at his night spot first: that is the goal
            Transform z = _zafir.transform;
            _goal = z.position;
            _goalRotation = z.rotation;
            _animator = _zafir.GetComponentInChildren<Animator>();
            _sahra = FindFirstObjectByType<PlayerMovement>();
            z.position = _start.position;
            _agent = _zafir.gameObject.AddComponent<NavMeshAgent>();
            _agent.speed = _walkSpeed;
            _agent.radius = 0.3f;
            _agent.stoppingDistance = 0.3f;
            if (!_agent.isOnNavMesh) _agent.Warp(_start.position);
            _agent.SetDestination(_goal);
            ToastView.Show("Zafir slips out of the Throne Hall. Follow him, and don't let him see you.");

            var tick = new WaitForSeconds(0.1f);
            float lastGlance = Time.time;
            while (_agent.pathPending || _agent.remainingDistance > _agent.stoppingDistance + 0.1f)
            {
                yield return tick;
                if (_sahra == null) continue;
                float distance = Vector3.Distance(z.position, _sahra.transform.position);
                _agent.isStopped = TailRules.ShouldWait(distance);
                if (TailRules.IsTooClose(distance) && !HidingSpot.SahraHidden) Notice();
                if (TailRules.GlanceDue(Time.time - lastGlance))
                {
                    lastGlance = Time.time;
                    yield return Glance(z);
                }
                SetSpeed(_agent.velocity.magnitude);
            }

            // At the fountain: back turned, washing; the knife in his sash.
            Destroy(_agent);
            _agent = null;
            SetSpeed(0f);
            z.SetPositionAndRotation(_goal, _goalRotation);
            AtFountain = true;
            ToastView.Show("At the fountain Zafir unwinds his sash to wash, his back to you.");
            _knifeTarget = new GameObject("KnifeTake");
            _knifeTarget.transform.SetParent(z, false);
            _knifeTarget.transform.localPosition = new Vector3(0f, 1f, -0.4f);
            var trigger = _knifeTarget.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.2f;
            _knifeTarget.AddComponent<KnifeTake>().Owner = this;
            _running = null;
        }

        private IEnumerator Glance(Transform z)
        {
            _agent.isStopped = true;
            Quaternion before = z.rotation;
            Vector3 back = _sahra.transform.position - z.position;
            back.y = 0f;
            if (back.sqrMagnitude > 0.01f) z.rotation = Quaternion.LookRotation(back);
            SetSpeed(0f);
            for (float t = 0f; t < TailRules.GlanceSeconds; t += 0.1f)
            {
                if (SeesSahra(z)) Notice();
                yield return new WaitForSeconds(0.1f);
            }
            z.rotation = before;
            _agent.isStopped = false;
        }

        private bool SeesSahra(Transform z)
        {
            if (_sahra == null || HidingSpot.SahraHidden) return false;
            Vector3 eye = z.position + Vector3.up * 1.6f;
            Vector3 chest = _sahra.transform.position + Vector3.up * 1.2f;
            if (!StealthRules.InViewCone(eye, z.forward, chest)) return false;
            if (Physics.Linecast(eye, chest, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
                return hit.transform == _sahra.transform || hit.transform.IsChildOf(_sahra.transform);
            return true;
        }

        private void Notice()
        {
            if (SeenByZafir) return;
            SeenByZafir = true;
            ToastView.Show("Zafir's head turns, just slightly. Did he see you?");
        }

        private void SetSpeed(float speed)
        {
            if (_animator == null) return;
            foreach (AnimatorControllerParameter p in _animator.parameters)
                if (p.nameHash == SpeedHash) { _animator.SetFloat(SpeedHash, speed); return; }
        }

        /// <summary>Called by KnifeTake: Sahra lifts the knife; the key scene can open now.</summary>
        public void TakeKnife()
        {
            if (!AtFountain || _game == null) return;
            _game.SetFlag(TailRules.KnifeFlag);
            if (SeenByZafir) _game.AddValue("Zafir", "trust", -5);
            ToastView.Show(TailRules.KnifeLine(SeenByZafir));
            ToastView.Show("The knife is yours. Talk to Zafir.");
            Active = false;
            AtFountain = false;
            if (_knifeTarget != null) Destroy(_knifeTarget);
        }

        private void OnDrawGizmos()
        {
            if (_start == null) return;
            Gizmos.color = new Color(0.42f, 0.12f, 0.18f, 0.8f); // Burgundy
            Gizmos.DrawWireSphere(_start.position, 0.5f);
        }
    }
}
