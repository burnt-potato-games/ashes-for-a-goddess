// AI-assisted: Claude Code, 17.11.2026, the ~600-word lore bible every prompt starts from (Phase 4). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Data
{
    [CreateAssetMenu(menuName = "Ashes/Data/SO_LoreBible", fileName = "SO_LoreBible")]
    public class LoreBible : ScriptableObject
    {
        [TextArea(10, 40)]
        [SerializeField] private string _text = "";

        public string Text => _text;

        public void SetText(string text)
        {
            _text = text ?? "";
        }
    }
}
