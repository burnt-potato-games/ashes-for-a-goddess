// AI-assisted: Claude Code, 01.12.2026, the king's servant in Chapter 5 (level-design §8, Do 1): he follows Sahra all day at 6–10 m; out of his sight for 3 s she has shaken him off, then she doubles back and corners him for a fixed three-line exchange (no LLM) and the clue. While he watches her, the eavesdrop stops don't play. Reviewed by: pending.
using System.Collections;
using System.Linq;
using Ashes.Core;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;
using UnityEngine.AI;

namespace Ashes.Gameplay
{
    /// <summary>Plain rules for the king's servant (Edit Mode testable).</summary>
    public static class ServantRules
    {
        public const float FollowDistance = 11f;
        public const float LoseAfterSeconds = 3f;
        /// <summary>A wall or a pillar between them is not enough: she has to get this far ahead, or hide.</summary>
        public const float LoseDistance = 14f;
        public const float SightRange = 28f;
        public const string Clue = "ch5_servant_cord_stolen";
        public const string Holder = "The king's servant";
        public const float FoundRange = 12f;
        public const float SearchAfterSeconds = 5f;

        public static string LostLine(string where) => "You've shaken off the king's servant. He goes to ask " + where + " about you.";
        public static string LostGoal(string where) => "The king's servant is asking " + where + " about you. Come up behind him and corner him.";
        public const string FoundAgainLine = "The king's servant has found you again.";
        public const string CornerLines = "Servant: All right! All right. I was told to watch you, that's all.|Servant: Your cord? I never got it to the temple's fire. Someone took it off me in the dark. Beat me for it.|Servant: Don't tell the king. Please. He'll think I sold it.";

        /// <summary>He has lost her once she has been out of his sight long enough.</summary>
        public static bool Lost(float secondsUnseen) => secondsUnseen >= LoseAfterSeconds;

        /// <summary>He only walks when she is further than his following distance.</summary>
        public static bool ShouldWalk(float distance) => distance > FollowDistance;
    }

    /// <summary>P_KingsServant (Chapter 5 by day; his spawn point hides him otherwise).</summary>
    public class KingsServant : MonoBehaviour, IInteractable
    {
        [SerializeField, Min(0.5f)] private float _walkSpeed = 2.6f;
        [SerializeField] private float _eyeHeight = 1.6f;
        [SerializeField] private float _promptHeight = 2f;
        [SerializeField, Range(0, 7)] private int _chapter = 5;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        /// <summary>True while he follows and sees Sahra (eavesdrops can't play).</summary>
        public static bool Watching { get; private set; }

        private PlayerMovement _sahra;
        private Animator _animator;
        private float _unseen;
        private bool _lost, _cornered;
        private float _repath;

        public Vector3 PromptPosition => transform.position + Vector3.up * _promptHeight;

        private void OnEnable()
        {
            _sahra = FindFirstObjectByType<PlayerMovement>();
            _animator = GetComponentInChildren<Animator>();
            GameManager game = GameManager.Instance;
            _cornered = game != null && game.Journal.FoundIds.Contains(ServantRules.Clue);
            _lost = _cornered;
            _unseen = 0f;
            _route = null;
            _asks = null;
            _trail.Clear();
        }

        private void OnDisable() => Watching = false;

        private bool OnDuty
        {
            get
            {
                GameManager game = GameManager.Instance;
                return game != null && game.Flow.IsRunning && game.Flow.Chapter == _chapter && game.Flow.Phase == DayPhase.Day && !_cornered;
            }
        }

        private void Update()
        {
            if (_sahra == null || !OnDuty) { Watching = false; SetSpeed(0f); return; }
            bool sees = Sees();
            if (_lost)
            {
                Watching = false;
                Search();
                // Only in front of him: she can come up from behind (Merve 06.12 "it's too hard to double back on him").
                Vector3 eye = transform.position + Vector3.up * _eyeHeight;
                float away = Vector3.Distance(transform.position, _sahra.transform.position);
                if (sees && Time.time - _lostAt > ServantRules.SearchAfterSeconds && away > 4f
                    && StealthRules.InViewCone(eye, transform.forward, _sahra.transform.position + Vector3.up * 1.2f, ServantRules.FoundRange))
                {
                    // She walked back into his view from far away: he is on her again.
                    _lost = false;
                    _trail.Clear();
                    _unseen = 0f;
                    ToastView.Show(ServantRules.FoundAgainLine);
                    if (DayNightManager.Instance != null) DayNightManager.Instance.SetGoalOverride(null);
                }
                return;
            }
            bool ahead = HidingSpot.SahraHidden || Vector3.Distance(transform.position, _sahra.transform.position) > ServantRules.LoseDistance;
            _unseen = sees || !ahead ? 0f : _unseen + Time.deltaTime;
            Watching = sees || !ahead;
            if (ServantRules.Lost(_unseen))
            {
                _lost = true;
                Watching = false;
                _lostAt = Time.time;
                string where = ChooseSearchSpot();
                ToastView.Show(ServantRules.LostLine(where));
                if (DayNightManager.Instance != null) DayNightManager.Instance.SetGoalOverride(ServantRules.LostGoal(where));
                return;
            }
            LeaveTrail();
            Follow(sees);
        }

        private void Follow(bool sees)
        {
            float distance = Vector3.Distance(transform.position, _sahra.transform.position);
            if (sees && !ServantRules.ShouldWalk(distance))
            {
                Vector3 look = _sahra.transform.position - transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 6f * Time.deltaTime);
                SetSpeed(0f);
                return;
            }
            // He hurries when she is well ahead.
            float speed = distance > ServantRules.FollowDistance - 1f ? _walkSpeed * 1.5f : _walkSpeed;
            while (_trail.Count > 1 && (_trail[1] - transform.position).sqrMagnitude < (_trail[0] - transform.position).sqrMagnitude) _trail.RemoveAt(0);
            if (_trail.Count == 0) { SetSpeed(0f); return; }
            if (NpcWalk.Step(transform, _trail[0], speed)) _trail.RemoveAt(0);
            SetSpeed(speed);
        }

        // Merve 06.12 "he was not able to leave the Dancers' Quarters" (her room is off the NavMesh): he walks in her footsteps,
        // so he gets through every door she went through.
        private readonly System.Collections.Generic.List<Vector3> _trail = new System.Collections.Generic.List<Vector3>();

        private void LeaveTrail()
        {
            Vector3 at = _sahra.transform.position;
            if (_trail.Count > 0 && (_trail[_trail.Count - 1] - at).sqrMagnitude < 0.8f * 0.8f) return;
            _trail.Add(at);
            if (_trail.Count > 200) _trail.RemoveAt(0);
        }

        private System.Collections.Generic.List<Vector3> _route;
        private int _corner;
        private Vector3 _routeTo;

        private void GoTo(Vector3 target, float speed)
        {
            _repath -= Time.deltaTime;
            bool moved = (_routeTo - target).sqrMagnitude > 1f, ended = _route != null && _corner >= _route.Count;
            if (_route == null || (_repath <= 0f && (moved || ended)))
            {
                _repath = 0.5f;
                _routeTo = target;
                _route = NpcPath.Between(transform.position, target);
                _corner = 1;
            }
            if (_corner >= _route.Count) { SetSpeed(0f); return; }
            if (NpcWalk.Step(transform, _route[_corner], speed)) _corner++;
            SetSpeed(speed);
        }

        private float _lostAt;
        private Vector3 _searchSpot;
        private TalkableNPC _asks;
        private float _outOfView;

        /// <summary>Whom he goes to ask about her: somebody 14 m or more from Sahra. Returns the name for the goal line.</summary>
        private string ChooseSearchSpot()
        {
            _route = null;
            _outOfView = 0f;
            _asks = FindObjectsByType<TalkableNPC>(FindObjectsSortMode.None)
                .Where(n => n.isActiveAndEnabled && Vector3.Distance(n.transform.position, _sahra.transform.position) > 14f)
                .OrderBy(n => Mathf.Abs(Vector3.Distance(n.transform.position, _sahra.transform.position) - 25f)).FirstOrDefault();
            _searchSpot = transform.position;
            if (_asks == null) return "everyone";
            _searchSpot = _asks.transform.position + _asks.transform.forward * 1.8f;
            if (NavMesh.SamplePosition(_searchSpot, out NavMeshHit hit, 2f, NavMesh.AllAreas)) _searchSpot = hit.position;
            return _asks.DisplayName;
        }

        // Off to ask about her; once the player can't see him any more he is simply there, with his back to the room.
        private void Search()
        {
            if (_asks == null) { SetSpeed(0f); return; }
            Vector3 left = _searchSpot - transform.position;
            left.y = 0f;
            if (left.magnitude < 0.6f)
            {
                SetSpeed(0f);
                NpcWalk.Face(transform, _asks.transform.position);
                return;
            }
            GoTo(_searchSpot, _walkSpeed);
            _outOfView = NpcWalk.VisibleToPlayer(transform.position, transform) ? 0f : _outOfView + Time.deltaTime;
            if (_outOfView > 3f && !NpcWalk.VisibleToPlayer(_searchSpot))
                transform.position = Ashes.Level.NPCSpawnPoint.FloorBelow(_searchSpot, transform);
        }

        private bool Sees()
        {
            if (HidingSpot.SahraHidden) return false;
            Vector3 eye = transform.position + Vector3.up * _eyeHeight;
            Vector3 chest = _sahra.transform.position + Vector3.up * 1.2f;
            if ((chest - eye).sqrMagnitude > ServantRules.SightRange * ServantRules.SightRange) return false;
            if (Physics.Linecast(eye, chest, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
                return hit.transform == _sahra.transform || hit.transform.IsChildOf(_sahra.transform) || hit.transform.IsChildOf(transform);
            return true;
        }

        private void SetSpeed(float speed)
        {
            if (_animator != null && _animator.runtimeAnimatorController != null) _animator.SetFloat(SpeedHash, speed, 0.1f, Time.deltaTime);
        }

        public string GetInteractPrompt() => "Corner him";

        public bool CanInteract(GameObject interactor) => OnDuty && _lost;

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return;
            _cornered = true;
            StartCoroutine(Corner());
        }

        private IEnumerator Corner()
        {
            Vector3 look = _sahra.transform.position - transform.position; look.y = 0f;
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
            foreach (string line in ServantRules.CornerLines.Split('|'))
            {
                SpeechView.Say(line);
                yield return new WaitForSeconds(3.2f);
            }
            GameManager game = GameManager.Instance;
            if (game != null) game.AddClue(ServantRules.Clue, ServantRules.Holder);
            if (DayNightManager.Instance != null) DayNightManager.Instance.SetGoalOverride(null);
        }

        public void SetInteractionFocus(bool focused) { }
    }
}
