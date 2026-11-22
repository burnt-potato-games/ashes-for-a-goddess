// AI-assisted: Claude Code, 17.11.2026, ScriptableObject table SO_Cutscenes (Phase 4). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Data
{
    [CreateAssetMenu(menuName = "Ashes/Data/SO_Cutscenes", fileName = "SO_Cutscenes")]
    public class CutsceneTable : DataTable<CutsceneLine>
    {
        public CutsceneLine FindFirst(string part) => FindBy(row => row.Part, part);
    }
}
