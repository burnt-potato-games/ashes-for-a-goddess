// AI-assisted: Claude Code, 22.11.2026, where a character stands in a chapter and phase (Phase 8). Reviewed by: pending.
using Ashes.Core;
using UnityEngine;

namespace Ashes.Level
{
    /// <summary>
    /// P_NPCSpawnPoint: put one per character, chapter and phase (e.g. Zafir, Ch1, Night) where the character
    /// should stand. At every chapter start and phase change DayNightManager moves each character to its best
    /// matching point and hides characters that have none. Characters without any spawn point are left alone.
    /// </summary>
    public class NPCSpawnPoint : MonoBehaviour, IChapterFilter
    {
        [Tooltip("The character in the scene (e.g. P_Zafir). Several points can name the same character.")]
        [SerializeField] private GameObject _character;

        [Tooltip("First chapter this point is used in (0 = from the start).")]
        [SerializeField, Range(0, 7)] private int _fromChapter = 1;

        [Tooltip("Last chapter this point is used in (0 = to the end).")]
        [SerializeField, Range(0, 7)] private int _toChapter = 1;

        [SerializeField] private DayPhaseMask _phases = DayPhaseMask.Day;

        public GameObject Character => _character;
        public int FromChapter => _fromChapter;
        public int ToChapter => _toChapter;
        public DayPhaseMask Phases => _phases;

        /// <summary>Sets the filter from code (setup tools and tests).</summary>
        public void Configure(GameObject character, int fromChapter, int toChapter, DayPhaseMask phases)
        {
            _character = character;
            _fromChapter = fromChapter;
            _toChapter = toChapter;
            _phases = phases;
        }

        /// <summary>Moves the character here (a NavMeshAgent is warped, a CharacterController paused for the move).</summary>
        public void Place()
        {
            if (_character == null) return;
            // Merve 01.12: Omar stood 16 cm above the floor; every character placed here stands on the floor below the point.
            Teleport.To(_character.transform, FloorBelow(transform.position, _character.transform), transform.rotation);
            _character.SetActive(true);
        }

        /// <summary>The first solid surface under a point (within 1 m above and 2 m below), ignoring triggers and the character itself.</summary>
        public static Vector3 FloorBelow(Vector3 p, Transform ignore)
        {
            float best = float.MaxValue;
            Vector3 result = p;
            foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.distance >= best || (ignore != null && h.transform.IsChildOf(ignore)) || h.collider.GetComponentInParent<CharacterController>() != null) continue;
                best = h.distance;
                result = h.point;
            }
            return result;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = _character != null ? new Color(0.79f, 0.64f, 0.36f) : Color.gray; // Old gold
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.9f, 0.35f);
            Gizmos.DrawLine(transform.position, transform.position + transform.forward * 0.8f);
        }
    }
}
