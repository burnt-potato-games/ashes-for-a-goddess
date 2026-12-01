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
        public const float FollowDistance = 7f;
        public const float LoseAfterSeconds = 3f;
        public const float SightRange = 20f;
        public const string Clue = "ch5_servant_cord_stolen";
        public const string Holder = "The king's servant";
        public const string LostLine = "You've shaken off the king's servant. Now double back and corner him.";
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
        private NavMeshPath _path;
        private float _repath;

        public Vector3 PromptPosition => transform.position + Vector3.up * _promptHeight;

        private void OnEnable()
        {
            if (_path == null) _path = new NavMeshPath();
            _sahra = FindFirstObjectByType<PlayerMovement>();
            _animator = GetComponentInChildren<Animator>();
            GameManager game = GameManager.Instance;
            _cornered = game != null && game.Journal.FoundIds.Contains(ServantRules.Clue);
            _lost = _cornered;
            _unseen = 0f;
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
                SetSpeed(0f);
                if (sees && Vector3.Distance(transform.position, _sahra.transform.position) > 4f)
                {
                    // She walked back into his view from far away: he is on her again.
                    _lost = false;
                    _unseen = 0f;
                    ToastView.Show(ServantRules.FoundAgainLine);
                }
                return;
            }
            _unseen = sees ? 0f : _unseen + Time.deltaTime;
            Watching = sees;
            if (ServantRules.Lost(_unseen))
            {
                _lost = true;
                Watching = false;
                ToastView.Show(ServantRules.LostLine);
                if (DayNightManager.Instance != null) DayNightManager.Instance.SetGoalOverride("Double back and corner the king's servant.");
                return;
            }
            Follow();
        }

        private void Follow()
        {
            Vector3 target = _sahra.transform.position;
            float distance = Vector3.Distance(transform.position, target);
            Vector3 flatLook = target - transform.position; flatLook.y = 0f;
            if (flatLook.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flatLook), 6f * Time.deltaTime);
            if (!ServantRules.ShouldWalk(distance)) { SetSpeed(0f); return; }
            if ((_repath -= Time.deltaTime) <= 0f)
            {
                _repath = 0.5f;
                NavMesh.CalculatePath(transform.position, target, NavMesh.AllAreas, _path);
            }
            Vector3 next = _path.corners.Length > 1 ? _path.corners[1] : target;
            Vector3 flat = next - transform.position; flat.y = 0f;
            if (flat.sqrMagnitude < 0.0004f) { SetSpeed(0f); return; }
            Vector3 step = flat.normalized * Mathf.Min(_walkSpeed * Time.deltaTime, flat.magnitude);
            Vector3 p = transform.position + step;
            p.y = Mathf.Lerp(p.y, next.y, 0.5f);
            if (Physics.Raycast(p + Vector3.up, Vector3.down, out RaycastHit floor, 2.5f, ~0, QueryTriggerInteraction.Ignore) && !floor.transform.IsChildOf(transform)) p.y = floor.point.y;
            transform.position = p;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), 8f * Time.deltaTime);
            SetSpeed(_walkSpeed);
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
                ToastView.Show(line);
                yield return new WaitForSeconds(3.2f);
            }
            GameManager game = GameManager.Instance;
            if (game != null) game.AddClue(ServantRules.Clue, ServantRules.Holder);
            if (DayNightManager.Instance != null) DayNightManager.Instance.SetGoalOverride(null);
        }

        public void SetInteractionFocus(bool focused) { }
    }
}
