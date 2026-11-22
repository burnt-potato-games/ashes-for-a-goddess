// AI-assisted: Claude Code, 17.11.2026, ScriptableObject table SO_Barks (Phase 4). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Data
{
    [CreateAssetMenu(menuName = "Ashes/Data/SO_Barks", fileName = "SO_Barks")]
    public class BarkTable : DataTable<BarkData>
    {
        public BarkData Find(string id) => FindBy(row => row.Id, id);
    }
}
