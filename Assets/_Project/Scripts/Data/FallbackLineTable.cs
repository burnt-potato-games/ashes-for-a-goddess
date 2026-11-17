// AI-assisted: Claude Code, 17.11.2026, ScriptableObject table SO_FallbackLines (Phase 4). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Data
{
    [CreateAssetMenu(menuName = "Ashes/Data/SO_FallbackLines", fileName = "SO_FallbackLines")]
    public class FallbackLineTable : DataTable<FallbackLine>
    {
        public FallbackLine Find(string id) => FindBy(row => row.Id, id);
    }
}
