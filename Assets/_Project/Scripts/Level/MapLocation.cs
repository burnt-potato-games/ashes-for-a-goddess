// AI-assisted: Claude Code, 04.12.2026, a marker for the Celestial palace map: this spot belongs to this room ("you are here" uses the nearest marker) (Phase 15 Celestial step 6c). Reviewed by: pending.
using Ashes.Core;
using UnityEngine;

namespace Ashes.Level
{
    /// <summary>
    /// Put one in each room of Sama'zar (an empty object in the room's middle). The palace map (M) shows "you are here"
    /// at the room of the marker nearest to Sahra. Until markers are placed the map guesses from known spots (the
    /// fountain, the throne, Sahra's room, the King's Chamber zone).
    /// </summary>
    public class MapLocation : MonoBehaviour
    {
        [SerializeField] private RoomId _room = RoomId.GardenOfDusk;

        public RoomId Room => _room;

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.95f, 0.8f, 0.5f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, 1.5f);
        }
    }
}
