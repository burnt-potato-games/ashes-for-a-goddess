// AI-assisted: Claude Code, 17.11.2026, ScriptableObject table SO_Clues (Phase 4). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Data
{
    [CreateAssetMenu(menuName = "Ashes/Data/SO_Clues", fileName = "SO_Clues")]
    public class ClueTable : DataTable<ClueData>
    {
        public ClueData Find(string id) => FindBy(row => row.Id, id);
    }
}
