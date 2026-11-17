// AI-assisted: Claude Code, 17.11.2026, ScriptableObject table SO_OfflineTrees (Phase 4). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Data
{
    [CreateAssetMenu(menuName = "Ashes/Data/SO_OfflineTrees", fileName = "SO_OfflineTrees")]
    public class OfflineTreeTable : DataTable<OfflineNode>
    {
        public OfflineNode Find(string nodeId) => FindBy(row => row.NodeId, nodeId);
    }
}
