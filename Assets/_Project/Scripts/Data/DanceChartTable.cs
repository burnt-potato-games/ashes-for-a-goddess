// AI-assisted: Claude Code, 17.11.2026, ScriptableObject table SO_DanceCharts (Phase 4). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Data
{
    [CreateAssetMenu(menuName = "Ashes/Data/SO_DanceCharts", fileName = "SO_DanceCharts")]
    public class DanceChartTable : DataTable<DanceChart>
    {
        public DanceChart Find(string id) => FindBy(row => row.Id, id);
    }
}
