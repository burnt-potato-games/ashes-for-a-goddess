// AI-assisted: Claude Code, 17.11.2026, base for the SO_ data tables: a list of rows with lookup by id (Phase 4). Reviewed by: pending.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ashes.Data
{
    /// <summary>A ScriptableObject that holds rows imported from CSV (Ashes > Data > Import).</summary>
    public abstract class DataTable<T> : ScriptableObject
    {
        [SerializeField] private List<T> _rows = new List<T>();

        public IReadOnlyList<T> Rows => _rows;

        /// <summary>Replaces every row (used by the CSV importer and tests).</summary>
        public void SetRows(IEnumerable<T> rows)
        {
            _rows = new List<T>(rows);
        }

        protected T FindBy(Func<T, string> id, string wanted)
        {
            foreach (T row in _rows)
            {
                if (string.Equals(id(row), wanted, StringComparison.OrdinalIgnoreCase))
                {
                    return row;
                }
            }
            return default;
        }
    }
}
