// AI-assisted: Claude Code, 22.11.2026, Sahra's start and checkpoint spot in the Dancers' Quarters (Phase 8). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Level
{
    /// <summary>
    /// Where Sahra wakes up at the start of a chapter (and after being caught). The Dancers' Quarters by
    /// default (level-design.md: start and checkpoint). A point for one chapter beats a point for every chapter.
    /// </summary>
    public class PlayerSpawnPoint : MonoBehaviour
    {
        [Tooltip("Chapter this spawn is for (0 = every chapter).")]
        [SerializeField, Range(0, 7)] private int _chapter;

        public int Chapter => _chapter;

        /// <summary>The spawn for a chapter: its own point, else one for every chapter, else null.</summary>
        public static PlayerSpawnPoint For(int chapter)
        {
            PlayerSpawnPoint any = null;
            foreach (PlayerSpawnPoint point in FindObjectsByType<PlayerSpawnPoint>(FindObjectsSortMode.InstanceID))
            {
                if (point._chapter == chapter) return point;
                if (point._chapter == 0 && any == null) any = point;
            }
            return any;
        }

        public void Place(Transform player)
        {
            Teleport.To(player, transform.position, transform.rotation);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.91f, 0.45f, 0.18f); // Ember orange
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.9f, new Vector3(0.6f, 1.8f, 0.6f));
            Gizmos.DrawLine(transform.position + Vector3.up * 0.1f, transform.position + Vector3.up * 0.1f + transform.forward);
        }
    }
}
