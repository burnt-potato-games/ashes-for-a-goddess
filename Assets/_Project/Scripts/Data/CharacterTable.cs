// AI-assisted: Claude Code, 17.11.2026, ScriptableObject table SO_Characters (Phase 4). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Data
{
    [CreateAssetMenu(menuName = "Ashes/Data/SO_Characters", fileName = "SO_Characters")]
    public class CharacterTable : DataTable<CharacterCard>
    {
        public CharacterCard Find(string id) => FindBy(row => row.Id, id);
    }
}
