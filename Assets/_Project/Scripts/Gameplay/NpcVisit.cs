// AI-assisted: Claude Code, 25.11.2026, a character's morning visit (Merve 25.11, Chapter 4: Omar comes to Sahra's door with the anklet, she talks to him, he walks back to his place): walks to the door at the chapter start and home after the chapter intro (Phase 13). Reviewed by: pending.
using System.Collections;
using System.Collections.Generic;
using Ashes.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Ashes.Gameplay
{
    /// <summary>P_NpcVisit. In its chapter, before the intro: the character walks to the visit spot; after the intro he walks home.</summary>
    public class NpcVisit : MonoBehaviour
    {
        [SerializeField] private TalkableNPC _visitor;
        [Tooltip("Where he stands at Sahra's door (this object if empty).")]
        [SerializeField] private Transform _spot;
        [SerializeField] private int _chapter = 4;
        [Tooltip("Story flag set when the visit's talk is over (Chapter 4: anklet_on).")]
        [SerializeField] private string _flagAfter = "anklet_on";
        [SerializeField, Min(0.5f)] private float _walkSpeed = 1.6f;
        [Tooltip("Walking home after the talk (brisk: he has errands).")]
        [SerializeField, Min(0.5f)] private float _leaveSpeed = 2.8f;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private GameManager _game;
        private Vector3 _home;
        private Quaternion _homeRotation;
        private Coroutine _walk;

        private IEnumerator Start()
        {
            while (GameManager.Instance == null) yield return null;
            _game = GameManager.Instance;
            _game.Flow.ChapterStarted += OnChapterStarted;
            _game.IntroCompleted += OnIntroCompleted;
            yield return null;
            yield return null;
            if (_game.Flow.IsRunning) Arrive();
        }

        private void OnDestroy()
        {
            if (_game == null) return;
            _game.Flow.ChapterStarted -= OnChapterStarted;
            _game.IntroCompleted -= OnIntroCompleted;
        }

        private void OnChapterStarted(ChapterInfo info) => StartCoroutine(Later());

        private IEnumerator Later()
        {
            yield return null; // after the day/night manager placed him at home
            Arrive();
        }

        // Before the intro: from his place to Sahra's door (the chapter card covers the start).
        private void Arrive()
        {
            if (_visitor == null || _game.Flow.Chapter != _chapter || !_game.IntroPending) return;
            _home = _visitor.transform.position;
            _homeRotation = _visitor.transform.rotation;
            Transform spot = _spot != null ? _spot : transform;
            if (_walk != null) StopCoroutine(_walk);
            _walk = null;
            // Merve 25.11: he is already at the door when the chapter starts (no long walk in).
            _visitor.transform.SetPositionAndRotation(Ashes.Level.NPCSpawnPoint.FloorBelow(spot.position, _visitor.transform), spot.rotation);
        }

        private void OnIntroCompleted(ChapterInfo info)
        {
            if (_visitor == null || info.Number != _chapter) return;
            if (!string.IsNullOrEmpty(_flagAfter)) _game.SetFlag(_flagAfter);
            if (_flagAfter == OutfitRules.SilksFlag) Ashes.UI.ToastView.Show("The king's gift dress is in your wardrobe. Change into it whenever you like.");
            if (_walk != null) StopCoroutine(_walk);
            _walk = StartCoroutine(Walk(_home, _homeRotation, _leaveSpeed));
        }

        private IEnumerator Walk(Vector3 to, Quaternion endRotation, float speed)
        {
            Transform t = _visitor.transform;
            Animator animator = _visitor.GetComponentInChildren<Animator>();
            if (animator != null) animator.applyRootMotion = false;
            List<Vector3> path = NpcPath.Between(t.position, to);
            for (int i = 1; i < path.Count; i++)
            {
                while ((path[i] - t.position).sqrMagnitude > 0.0025f)
                {
                    Vector3 step = path[i] - t.position;
                    Vector3 flat = new Vector3(step.x, 0f, step.z);
                    if (flat.sqrMagnitude > 0.0001f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(flat), 10f * Time.deltaTime);
                    t.position = Vector3.MoveTowards(t.position, path[i], speed * Time.deltaTime);
                    SetSpeed(animator, speed);
                    yield return null;
                }
            }
            SetSpeed(animator, 0f);
            t.rotation = endRotation;
            _walk = null;
        }

        private static void SetSpeed(Animator animator, float speed)
        {
            if (animator == null) return;
            foreach (AnimatorControllerParameter p in animator.parameters)
                if (p.nameHash == SpeedHash) { animator.SetFloat(SpeedHash, speed); return; }
        }
    }

    /// <summary>A walking route: the NavMesh corners when there is a path (complete or partial, then on to the goal), else a straight line.</summary>
    public static class NpcPath
    {
        public static List<Vector3> Between(Vector3 from, Vector3 to)
        {
            var points = new List<Vector3> { from };
            Vector3 a = NavMesh.SamplePosition(from, out NavMeshHit ha, 5f, NavMesh.AllAreas) ? ha.position : from;
            Vector3 b = NavMesh.SamplePosition(to, out NavMeshHit hb, 5f, NavMesh.AllAreas) ? hb.position : to;
            var nav = new NavMeshPath();
            bool found = NavMesh.CalculatePath(a, b, NavMesh.AllAreas, nav) && nav.status != NavMeshPathStatus.PathInvalid && nav.corners.Length > 1;
            if (found) for (int i = 1; i < nav.corners.Length; i++) points.Add(nav.corners[i]);
            if (!found || nav.status == NavMeshPathStatus.PathPartial) points.Add(to);
            return points;
        }
    }
}
