// AI-assisted: Claude Code, 17.11.2026, ScriptableObject table SO_OfflineTrees (Phase 4; lookup by scene Phase 7). Reviewed by: pending.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ashes.Data
{
    [CreateAssetMenu(menuName = "Ashes/Data/SO_OfflineTrees", fileName = "SO_OfflineTrees")]
    public class OfflineTreeTable : DataTable<OfflineNode>
    {
        /// <summary>The nodes of one scene's tree in file order (the first node is the start).</summary>
        public List<OfflineNode> ForScene(string sceneId)
        {
            return Rows.Where(n => string.Equals(n.Scene, sceneId, StringComparison.OrdinalIgnoreCase)).ToList();
        }
    }
}
