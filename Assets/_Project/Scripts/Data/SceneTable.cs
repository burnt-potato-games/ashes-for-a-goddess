// AI-assisted: Claude Code, 17.11.2026, ScriptableObject table SO_Scenes (Phase 4). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Data
{
    [CreateAssetMenu(menuName = "Ashes/Data/SO_Scenes", fileName = "SO_Scenes")]
    public class SceneTable : DataTable<SceneCard>
    {
        public SceneCard Find(string id) => FindBy(row => row.Id, id);
    }
}
