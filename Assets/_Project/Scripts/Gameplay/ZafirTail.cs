// AI-assisted: Claude Code, 24.11.2026, Zafir's Chapter 1 schedule (Merve 25.11): practice area with Nura and Aisha → walks to the fountain after Sahra meets Nura → walks to the dance floor at nightfall → after the dance Sahra tails him to the knife spot (this object), glancing back; "E: Take his knife" (flag knife_taken), then the key scene (Phase 12). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, the Chapter 4 tail leaves the palace for the Temple of the Last Spring, where the king's rider waits and takes Zafir's letter (polish list C2). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, OnHisWay: he is walking between his day spots (Merve 15.12, the brush-off camera). Reviewed by: pending.
// AI-assisted: Claude Code, 16.12.2026, no jumps on stairs: his feet go to the floor nearest his walking height, and the end of a broken path is finished out of sight (Merve 16.12). Reviewed by Merve Özal.
using System.Collections;
using System.Linq;
using Ashes.Core;
using Ashes.Level;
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

        [Header("Other chapters' tails (Chapter 4: midnight, to the City Gate)")]
        [Tooltip("Chapter 1: the knife is taken where he stops. Off: he hands his letter over, then the meeting below.")]
        [SerializeField] private bool _takeKnife = true;
        [Tooltip("Off (Chapter 1): being seen only changes his line. On (Chapter 4): being seen restarts the tail.")]
        [SerializeField] private bool _seenFails;
        [SerializeField] private string _startLine = "Zafir slips out of the Throne Hall. Follow him, and don't let him see you.";
        [SerializeField] private string _arriveLine = "";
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

        /// <summary>True while he walks between his day spots (out of the practice room, to the fountain): no camera shot on him then.</summary>
        public static bool OnHisWay { get; private set; }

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
            _game.FirstMeetingCompleted += LeaveGate;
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
                _game.FirstMeetingCompleted -= LeaveGate;
            }
            SuspicionMeter.Caught -= OnCaught;
            StopAll();
        }

        private bool InChapter => _zafir != null && _game != null && _game.Flow.IsRunning && _game.Flow.Chapter == _chapter;

        // A chapter start (new game, Continue, caught by day) happens behind the chapter card: placing him is fine.
        private void OnChapterStarted(ChapterInfo info)
        {
            _chapterStartFrame = Time.frameCount;
            _tailFrom = null;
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

        // AI-assisted: Codex, 21.12.2026, gate to rehearsal to fountain without snapping back to the hall. Reviewer pending.
        private void LeaveGate()
        {
            if (InChapter && _chapter == 1) Schedule(true, _zafir.transform.position);
        }

        private void OnIntroCompleted(ChapterInfo info)
        {
            // The spark ("Zafir brushes past you"): he walks out of the practice room toward the fountain, in view.
            if (InChapter) Schedule(walk: true, _zafir.transform.position);
        }

        private IEnumerator Later(System.Action action)
        {
            yield return null; // after DayNightManager placed everyone for the new phase
            action();
        }

        private void Schedule(bool walk, Vector3? from = null)
        {
            if (!InChapter) return;
            Debug.Log("[Ashes Zafir] schedule: " + _game.Flow.Phase + (walk ? " (walk)" : " (place)"));
            StopAll();
            ShowRider(false);
            _placedOnce = true;
            if (_chapter == 1 && _game.ZafirUnknown)
            {
                _lastPosition = Ground(Arrival.StrangerAtGate(out Quaternion facing));
                _zafir.transform.SetPositionAndRotation(_lastPosition, facing);
                return;
            }
            ChapterInfo info = _game.Flow.Info;
            ZafirSpot spot = TailRules.SpotFor(_game.Flow.Phase, !info.HasIntro || _game.HasFlag(info.IntroFlag));
            if (spot == ZafirSpot.TailEnd)
            {
                if (_game.Flow.Phase == DayPhase.KeyScene && !_game.HasFlag(_takeKnife ? TailRules.KnifeFlag : TailDoneFlag))
                {
                    // Every tail starts where he really stood at the dance (Merve 06.12: Chapter 4 jumped to the Dancers' Quarters).
                    if (from.HasValue) _tailFrom = from;
                    else if (!_tailFrom.HasValue && !_takeKnife) _tailFrom = HallSpot();
                    _running = StartCoroutine(Tail(_tailFrom ?? DanceFloorPosition));
                    return;
                }
                Vector3 spotOnFloor = ToSpring ? Ground(Snap(MeetingSpot)) : KnifeSpot;
                _zafir.transform.SetPositionAndRotation(spotOnFloor, transform.rotation);
                _lastPosition = spotOnFloor;
                return;
            }
            Transform target = spot == ZafirSpot.Practice ? _practice : spot == ZafirSpot.Fountain ? _fountain : _danceFloor;
            if (target == null) return;
            if (walk && from.HasValue) _running = StartCoroutine(WalkTo(from.Value, target));
            else Place(target);
        }

        /// <summary>
        /// The knife spot: this object (Merve's marker by the waterfall). Merve 25.11 "he floats / moves over water": the
        /// marker hangs above the pool, so he stops at the closest point he can really walk to from the dance floor.
        /// </summary>
        private Vector3 KnifeSpot
        {
            get
            {
                var nav = new NavMeshPath();
                if (NavMesh.CalculatePath(Snap(_tailFrom ?? DanceFloorPosition), Snap(transform.position), NavMesh.AllAreas, nav) && nav.status != NavMeshPathStatus.PathInvalid && nav.corners.Length > 0)
                {
                    // The last step of a partial path can climb onto a railing by the pool: stop on the floor before it.
                    int last = nav.corners.Length - 1;
                    while (last > 0 && nav.status == NavMeshPathStatus.PathPartial && ClimbsOntoProp(nav.corners[last - 1], nav.corners[last])) last--;
                    return Ground(nav.corners[last]);
                }
                return Ground(Snap(transform.position));
            }
        }

        /// <summary>Chapter 4: the tail ends outside the palace, at the Temple of the Last Spring (Merve 14.12).</summary>
        private bool ToSpring => !_takeKnife;

        /// <summary>Merve's MAP marker for the temple, or its place when the level has no markers.</summary>
        private static Vector3 MeetingSpot
        {
            get
            {
                GameObject marker = GameObject.Find(TailRules.SpringMarker);
                return marker != null ? marker.transform.position : TailRules.SpringSpot;
            }
        }

        // ------------------------------------------------------------------ the king's rider (Chapter 4)
        private GameObject _rider;

        /// <summary>The rider waits at the temple, facing the way Zafir comes in; he is only there during the Chapter 4 tail.</summary>
        private void ShowRider(bool show, Vector3 at = default, Vector3 zafirComesFrom = default)
        {
            if (!show)
            {
                if (_rider != null) _rider.SetActive(false);
                return;
            }
            if (_rider == null)
            {
                // The carriage driver's model (Resources/Driver): one of the king's own riders.
                GameObject look = Resources.LoadAll<GameObject>("Driver").Where(g => g.GetComponentInChildren<Animator>(true) != null).OrderBy(g => g.name).FirstOrDefault();
                if (look == null) return;
                _rider = Instantiate(look);
                _rider.name = "P_KingsRider";
            }
            Vector3 toZafir = zafirComesFrom - at;
            toZafir.y = 0f;
            Quaternion facing = toZafir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toZafir) : Quaternion.identity;
            _rider.transform.SetPositionAndRotation(NPCSpawnPoint.FloorBelow(at, _rider.transform), facing);
            _rider.SetActive(true);
        }

        // Ahead of Zafir on the floor he walks on; if that is the pool's rim or the water, to his left or right instead.
        private static Vector3 RiderSpot(Vector3 zafirAt, Vector3 ahead)
        {
            foreach (float turn in new[] { 0f, 90f, -90f, 45f, -45f })
            {
                Vector3 wanted = zafirAt + Quaternion.Euler(0f, turn, 0f) * ahead * TailRules.RiderGap;
                if (NavMesh.SamplePosition(wanted, out NavMeshHit hit, 0.4f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - zafirAt.y) < 0.25f) return hit.position;
            }
            return zafirAt + ahead * TailRules.RiderGap;
        }

        // A short, steep last step (a railing or a ledge), not a ramp or a long staircase.
        private static bool ClimbsOntoProp(Vector3 a, Vector3 b)
        {
            float rise = b.y - a.y, run = new Vector2(b.x - a.x, b.z - a.z).magnitude;
            return rise > 0.3f && rise > run * 0.6f;
        }

        /// <summary>Feet on the floor: the first solid surface under a point that is not a character (Merve 25.11 "Zafir is floating").</summary>
        private Vector3 Ground(Vector3 p)
        {
            RaycastHit[] hits = Physics.RaycastAll(p + Vector3.up * 1.2f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore);
            // Merve 16.12 "Zafir teleports on stairs": the highest hit could be a railing or the floor above a stair; the floor
            // nearest to the walking height is the one under his feet.
            float best = float.MaxValue;
            Vector3 result = p;
            foreach (RaycastHit h in hits)
            {
                if (_zafir != null && h.transform.IsChildOf(_zafir.transform)) continue;
                if (h.collider.GetComponentInParent<CharacterController>() != null) continue;
                float off = Mathf.Abs(h.point.y - p.y);
                if (off >= best) continue;
                best = off;
                result = h.point;
            }
            return result;
        }

        private Vector3? _tailFrom;

        // A save loaded after the dance: beside the Throne Hall dance floor (Chapter 1's schedule has the spot).
        private Vector3? HallSpot()
        {
            foreach (ZafirTail other in FindObjectsByType<ZafirTail>(FindObjectsSortMode.None))
                if (other._takeKnife && other._danceFloor != null) return other._danceFloor.position;
            return null;
        }

        private Vector3 DanceFloorPosition => _danceFloor != null ? _danceFloor.position : _start != null ? _start.position : _zafir.transform.position;

        private void Place(Transform target)
        {
            Vector3 at = Ground(target.position);
            _zafir.transform.SetPositionAndRotation(at, target.rotation);
            _lastPosition = at;
        }

        // ------------------------------------------------------------------ walking (own path follower)
        // Merve 25.11 "he is still standing there": a NavMeshAgent added in the practice room (not on the baked
        // NavMesh) can't be placed, its SetDestination throws and the walk died. He now follows the NavMesh path's
        // corners when there is one (complete or partial, then on to the goal), otherwise a straight line; never stuck.
        private readonly System.Collections.Generic.List<Vector3> _path = new System.Collections.Generic.List<Vector3>();
        private int _corner;
        private bool _paused;

        private static Vector3 Snap(Vector3 p) => NavMesh.SamplePosition(p, out NavMeshHit hit, 5f, NavMesh.AllAreas) ? hit.position : p;

        private void BuildPath(Vector3 from, Vector3 to, string what)
        {
            _path.Clear();
            _corner = 1;
            _paused = false;
            _bestToCorner = float.MaxValue;
            _stuckFor = 0f;
            Vector3 a = Snap(from), b = Snap(to);
            var nav = new NavMeshPath();
            bool found = NavMesh.CalculatePath(a, b, NavMesh.AllAreas, nav) && nav.status != NavMeshPathStatus.PathInvalid && nav.corners.Length > 1;
            _path.Add(from);
            if (found) for (int i = 1; i < nav.corners.Length; i++) _path.Add(nav.corners[i]);
            // Merve 25.11 "he moves over water": a partial path ends where he can really walk; no straight line on from there.
            if (!found) _path.Add(to);
            Debug.Log("[Ashes Zafir] " + what + ": " + (found ? nav.status + " NavMesh path, " + _path.Count + " points" : "no NavMesh path (from " + from + " to " + to + "), walking straight"));
            _animator = _zafir.GetComponentInChildren<Animator>();
            if (_animator != null) _animator.applyRootMotion = false;
            _zafir.transform.position = from;
        }

        private float _bestToCorner = float.MaxValue, _stuckFor;

        /// <summary>One step along the path; true once at the end.</summary>
        private bool Step(float seconds)
        {
            if (_paused || _corner >= _path.Count) { SetSpeed(0f); return _corner >= _path.Count; }
            Transform z = _zafir.transform;
            // Merve 26.11 "he is stuck there": grounding put his feet on the stair steps, a little off the NavMesh
            // corner's height, so a 3D distance check never reached the corner. Walk and arrive on the flat only.
            Vector3 corner = _path[_corner];
            Vector3 flat = new Vector3(corner.x - z.position.x, 0f, corner.z - z.position.z);
            float speed = _walkSpeed * (Active ? TailRules.TailSpeedScale : 1f);
            float stride = speed * seconds;
            if (flat.sqrMagnitude > 0.0001f) z.rotation = Quaternion.Slerp(z.rotation, Quaternion.LookRotation(flat), 10f * seconds);
            Vector3 next;
            if (flat.magnitude <= stride) { next = corner; _corner++; }
            else next = z.position + flat.normalized * stride;
            next.y = Mathf.Lerp(next.y, corner.y, 0.5f); // toward the path height, then onto the floor
            z.position = Ground(next);
            // Safety net: no headway toward this corner for 1.5 s → go on to the next one.
            float d = flat.magnitude;
            if (d < _bestToCorner - 0.05f) { _bestToCorner = d; _stuckFor = 0f; }
            else if ((_stuckFor += seconds) > 1.5f && _corner < _path.Count)
            {
                Debug.LogWarning("[Ashes Zafir] no headway toward corner " + _corner + ", going on to the next one.");
                _corner++;
                _stuckFor = 0f;
            }
            if (flat.magnitude <= stride) { _bestToCorner = float.MaxValue; _stuckFor = 0f; }
            _lastPosition = z.position;
            SetSpeed(speed);
            return _corner >= _path.Count;
        }

        private IEnumerator WalkTo(Vector3 from, Transform target)
        {
            OnHisWay = true;
            BuildPath(from, target.position, "walk to " + target.name);
            while (!Step(Time.deltaTime)) yield return null;
            OnHisWay = false;
            SetSpeed(0f);
            // A path that ends short of the place (a gap in the NavMesh) is finished out of Sahra's sight, never as a jump before her eyes.
            Vector3 left = target.position - _zafir.transform.position;
            left.y = 0f;
            while (left.magnitude > 1.5f && NpcWalk.VisibleToPlayer(_zafir.transform.position, _zafir.transform)) yield return new WaitForSeconds(0.5f);
            Place(target);
            Debug.Log("[Ashes Zafir] arrived at " + target.name);
            _running = null;
        }

        private void StopAgent()
        {
            if (_agent != null) Destroy(_agent);
            _agent = null;
            _paused = false;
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
            OnHisWay = false;
        }

        // Caught by a guard: the after-dance checkpoint puts Sahra back; Zafir starts from the dance floor again.
        private void OnCaught()
        {
            if (!InChapter || !Active) return;
            StopAll();
            StartCoroutine(RestartLater());
        }

        private IEnumerator RestartLater()
        {
            yield return new WaitForSeconds(1.6f);
            if (InChapter && _game.Flow.Phase == DayPhase.KeyScene) Schedule(walk: false);
        }

        private const string MidnightLine = "The midnight bell. Zafir slips out of the Throne Hall. Follow him, unseen.";

        private IEnumerator Tail(Vector3 from)
        {
            Active = true;
            AtFountain = false;
            SeenByZafir = false;
            _zafir.gameObject.SetActive(true);
            _sahra = FindFirstObjectByType<PlayerMovement>();
            Vector3 end = ToSpring ? Snap(MeetingSpot) : KnifeSpot;
            BuildPath(from, end, ToSpring ? "tail to the Temple of the Last Spring" : "tail to the knife spot");
            Vector3 comesFrom = _path.Count > 1 ? _path[_path.Count - 2] : from;
            Vector3 riderAt = end;
            if (ToSpring)
            {
                Vector3 way = end - comesFrom;
                way.y = 0f;
                riderAt = RiderSpot(end, way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward);
                ShowRider(true, riderAt, end);
            }
            ToastView.Show(_takeKnife ? _startLine : MidnightLine);
            Transform z = _zafir.transform;
            float lastGlance = Time.time, nextCheck = 0f, started = Time.time;
            while (!Step(Time.deltaTime))
            {
                yield return null;
                if (_sahra == null || Time.time < nextCheck) continue;
                nextCheck = Time.time + 0.1f;
                float distance = Vector3.Distance(z.position, _sahra.transform.position);
                _paused = TailRules.ShouldWait(distance);
                // Merve 06.12: Sahra stands next to him when the tail starts; he only starts watching after a head start.
                if (!TailRules.InHeadStart(Time.time - started) && TailRules.IsTooClose(distance) && !HidingSpot.SahraHidden) Notice();
                if (!TailRules.InHeadStart(Time.time - started) && TailRules.GlanceDue(Time.time - lastGlance))
                {
                    lastGlance = Time.time;
                    yield return Glance(z);
                }
            }
            SetSpeed(0f);
            Vector3 toRider = riderAt - end;
            toRider.y = 0f;
            z.SetPositionAndRotation(end, ToSpring && toRider.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toRider) : transform.rotation);
            _lastPosition = end;
            if (!_takeKnife)
            {
                // Chapter 4: he hands his letter to the king's rider at the temple and they talk; Sahra goes back before him and
                // hides in his room (StoryQuests). The scene's own line still names the City Gate, so the spring has its own.
                ToastView.Show(ToSpring ? TailRules.SpringArriveLine : _arriveLine);
                yield return new WaitForSeconds(1.5f);
                foreach (string line in TailRules.RiderTalk)
                {
                    SpeechView.Say(line);
                    yield return new WaitForSeconds(SpeechRules.Seconds(line) + 0.4f);
                }
                _game.SetFlag(TailDoneFlag);
                Active = false;
                if (SuspicionMeter.Instance != null) SuspicionMeter.Instance.TakeNightSpot();
                if (StoryQuests.Instance != null) StoryQuests.Instance.LetterSeen();
                _running = null;
                yield break;
            }
            AtFountain = true;
            Debug.Log("[Ashes Zafir] at the knife spot " + end);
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
            _paused = true;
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
            _paused = false;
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

        private string TailDoneFlag => "tail_done_ch" + _chapter;

        private void Notice()
        {
            // Merve 25.11 "when he turns back he does not get angry... we must not be seen by him": every tail fails when he
            // sees her; the same fade as a guard catch puts Sahra back where the dance ended, and he starts again.
            if (!TailRules.FailsTail(true, HidingSpot.SahraHidden)) return;
            if (SuspicionMeter.Instance != null)
            {
                Debug.Log("[Ashes Zafir] saw Sahra: the tail starts again.");
                StopAll();
                if (_sahra != null)
                {
                    Vector3 look = _sahra.transform.position - _zafir.transform.position;
                    look.y = 0f;
                    if (look.sqrMagnitude > 0.01f) _zafir.transform.rotation = Quaternion.LookRotation(look);
                }
                SuspicionMeter.Instance.CatchNow(TailRules.SeenFailLine); // OnCaught does not fire twice: Active is off now
                StartCoroutine(RestartLater());
                return;
            }
            if (_seenFails || _takeKnife)
            {
                // Chapter 4: being seen fails the tail; he doubles back and starts again (level-design §7).
                ToastView.Show("Zafir turns. He saw you. He starts again; stay out of his sight.");
                StopAll();
                StartCoroutine(RestartLater());
                return;
            }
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
            SpeechView.Say(TailRules.KnifeLine(SeenByZafir));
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
