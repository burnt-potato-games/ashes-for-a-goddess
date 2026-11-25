// AI-assisted: Claude Code, 24.11.2026, Zafir's Chapter 1 schedule (Merve 25.11): practice area with Nura and Aisha → walks to the fountain after Sahra meets Nura → walks to the dance floor at nightfall → after the dance Sahra tails him to the knife spot (this object), glancing back; "E: Take his knife" (flag knife_taken), then the key scene (Phase 12). Reviewed by: pending.
using System.Collections;
using Ashes.Core;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;
using UnityEngine.AI;

namespace Ashes.Gameplay
{
    /// <summary>
    /// P_ZafirTail (this object's position = where the tail ends and the knife is taken). In its chapter it takes
    /// over Zafir's place from the spawn points: he walks between the spots, never jumping while in view. Caught by
    /// a guard during the tail → the after-dance checkpoint, and he walks from the dance floor again.
    /// </summary>
    public class ZafirTail : MonoBehaviour
    {
        [SerializeField] private TalkableNPC _zafir;
        [Tooltip("Day, until Sahra has met Nura: the dancers' practice area.")]
        [SerializeField] private Transform _practice;
        [Tooltip("Day, after meeting Nura: by the fountain.")]
        [SerializeField] private Transform _fountain;
        [Tooltip("Night: beside the dance floor in front of the throne. The tail starts here.")]
        [SerializeField] private Transform _danceFloor;
        [Tooltip("Old start point (Phase 12 first version); unused when the dance floor spot is set.")]
        [SerializeField] private Transform _start;
        [SerializeField] private int _chapter = 1;
        [SerializeField, Min(0.5f)] private float _walkSpeed = 1.5f;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private NavMeshAgent _agent;
        private Animator _animator;
        private PlayerMovement _sahra;
        private Coroutine _running;
        private GameObject _knifeTarget;
        private GameManager _game;
        private Vector3 _lastPosition;
        private bool _placedOnce;

        /// <summary>True from the end of the dance until the knife is taken: Zafir can't be talked to yet.</summary>
        public static bool Active { get; private set; }

        /// <summary>True once he arrived and turned his back: the knife can be taken.</summary>
        public static bool AtFountain { get; private set; }

        /// <summary>He noticed her on the way (changes his line; she gets the knife either way).</summary>
        public static bool SeenByZafir { get; private set; }

        private void OnEnable() => StartCoroutine(Hook());

        private IEnumerator Hook()
        {
            while (GameManager.Instance == null) yield return null;
            _game = GameManager.Instance;
            _game.Flow.ChapterStarted += OnChapterStarted;
            _game.Flow.PhaseChanged += OnPhaseChanged;
            _game.IntroCompleted += OnIntroCompleted;
            SuspicionMeter.Caught += OnCaught;
            // Merve 25.11 "he has been standing near the fountain all this time": the day/night manager may place the
            // world after this, so wait two frames before putting him in the practice room.
            yield return null;
            yield return null;
            if (_game.Flow.IsRunning) Schedule(walk: false);
            var wait = new WaitForSeconds(0.25f);
            while (true)
            {
                if (_zafir != null) _lastPosition = _zafir.transform.position;
                yield return wait;
            }
        }

        private void OnDisable()
        {
            if (_game != null)
            {
                _game.Flow.ChapterStarted -= OnChapterStarted;
                _game.Flow.PhaseChanged -= OnPhaseChanged;
                _game.IntroCompleted -= OnIntroCompleted;
            }
            SuspicionMeter.Caught -= OnCaught;
            StopAll();
        }

        private bool InChapter => _zafir != null && _game != null && _game.Flow.IsRunning && _game.Flow.Chapter == _chapter;

        // A chapter start (new game, Continue, caught by day) happens behind the chapter card: placing him is fine.
        private void OnChapterStarted(ChapterInfo info)
        {
            _chapterStartFrame = Time.frameCount;
            if (!InChapter) { StopAll(); return; }
            StartCoroutine(Later(() => Schedule(walk: false)));
        }

        private int _chapterStartFrame = -1;

        // Phase changes happen in view: he walks from where he stood (the spawn points may have moved him this frame).
        private void OnPhaseChanged(DayPhase old, DayPhase phase)
        {
            if (old == phase || Time.frameCount == _chapterStartFrame) return; // a chapter start places him instead
            Vector3 from = _lastPosition;
            StartCoroutine(Later(() => Schedule(walk: _placedOnce, from)));
        }

        private void OnIntroCompleted(ChapterInfo info)
        {
            // The spark ("Zafir brushes past you"): he walks out of the practice room toward the fountain, in view.
            if (InChapter) Schedule(walk: true, _practice != null ? _practice.position : _zafir.transform.position);
        }

        private IEnumerator Later(System.Action action)
        {
            yield return null; // after DayNightManager placed everyone for the new phase
            action();
        }

        private void Schedule(bool walk, Vector3? from = null)
        {
            if (!InChapter) return;
            StopAll();
            _placedOnce = true;
            ChapterInfo info = _game.Flow.Info;
            ZafirSpot spot = TailRules.SpotFor(_game.Flow.Phase, !info.HasIntro || _game.HasFlag(info.IntroFlag));
            if (spot == ZafirSpot.TailEnd)
            {
                if (_game.Flow.Phase == DayPhase.KeyScene && !_game.HasFlag(TailRules.KnifeFlag))
                {
                    _running = StartCoroutine(Tail(from ?? DanceFloorPosition));
                    return;
                }
                Vector3 spotOnFloor = KnifeSpot;
                _zafir.transform.SetPositionAndRotation(spotOnFloor, transform.rotation);
                _lastPosition = spotOnFloor;
                return;
            }
            Transform target = spot == ZafirSpot.Practice ? _practice : spot == ZafirSpot.Fountain ? _fountain : _danceFloor;
            if (target == null) return;
            if (walk && from.HasValue) _running = StartCoroutine(WalkTo(from.Value, target));
            else Place(target);
        }

        /// <summary>The knife spot: this object (Merve's marker by the waterfall), dropped onto the walkable floor below or near it.</summary>
        private Vector3 KnifeSpot => NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 15f, NavMesh.AllAreas) ? hit.position : transform.position;

        private Vector3 DanceFloorPosition => _danceFloor != null ? _danceFloor.position : _start != null ? _start.position : _zafir.transform.position;

        private void Place(Transform target)
        {
            _zafir.transform.SetPositionAndRotation(target.position, target.rotation);
            _lastPosition = target.position;
        }

        private IEnumerator WalkTo(Vector3 from, Transform target)
        {
            StartAgent(from);
            _agent.SetDestination(target.position);
            var tick = new WaitForSeconds(0.1f);
            while (_agent != null && (_agent.pathPending || _agent.remainingDistance > _agent.stoppingDistance + 0.1f))
            {
                SetSpeed(_agent.velocity.magnitude);
                yield return tick;
            }
            StopAgent();
            Place(target);
            _running = null;
        }

        private void StartAgent(Vector3 from)
        {
            Transform z = _zafir.transform;
            _animator = _zafir.GetComponentInChildren<Animator>();
            z.position = from;
            _agent = _zafir.gameObject.AddComponent<NavMeshAgent>();
            _agent.speed = _walkSpeed;
            _agent.radius = 0.3f;
            _agent.stoppingDistance = 0.3f;
            _agent.Warp(from);
        }

        private void StopAgent()
        {
            if (_agent != null) Destroy(_agent);
            _agent = null;
            SetSpeed(0f);
        }

        private void StopAll()
        {
            if (_running != null) StopCoroutine(_running);
            _running = null;
            if (_knifeTarget != null) Destroy(_knifeTarget);
            StopAgent();
            Active = false;
            AtFountain = false;
        }

        // Caught by a guard: the after-dance checkpoint puts Sahra back; Zafir starts from the dance floor again.
        private void OnCaught()
        {
            if (!Active) return;
            StopAll();
            StartCoroutine(RestartLater());
        }

        private IEnumerator RestartLater()
        {
            yield return new WaitForSeconds(1.6f);
            if (InChapter && _game.Flow.Phase == DayPhase.KeyScene) Schedule(walk: false);
        }

        private IEnumerator Tail(Vector3 from)
        {
            Active = true;
            AtFountain = false;
            SeenByZafir = false;
            _sahra = FindFirstObjectByType<PlayerMovement>();
            StartAgent(from);
            Vector3 end = KnifeSpot;
            _agent.SetDestination(end);
            ToastView.Show("Zafir slips out of the Throne Hall. Follow him, and don't let him see you.");
            Transform z = _zafir.transform;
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
            StopAgent();
            _zafir.transform.SetPositionAndRotation(end, transform.rotation);
            _lastPosition = end;
            AtFountain = true;
            ToastView.Show("Zafir unwinds his sash to wash, his back to you.");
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
            Gizmos.color = new Color(0.42f, 0.12f, 0.18f, 0.8f); // Burgundy: the knife spot
            Gizmos.DrawWireSphere(transform.position, 0.6f);
            Gizmos.color = new Color(0.79f, 0.64f, 0.36f, 0.8f); // Old gold: his day and night spots
            foreach (Transform t in new[] { _practice, _fountain, _danceFloor })
                if (t != null) Gizmos.DrawWireSphere(t.position, 0.4f);
        }
    }
}
