// AI-assisted: Claude Code, 17.11.2026, ambient barks, eavesdrops and dance gossip (Phase 4 data class; used from Phase 8). Reviewed by: pending.
using System;
using System.Collections.Generic;

namespace Ashes.Data
{
    [Serializable]
    public class BarkData
    {
        public string Id = "";
        public string Speaker = "";
        public int Chapter = 1;

        /// <summary>One line for a bark; several for an eavesdrop exchange.</summary>
        public List<string> Lines = new List<string>();
        public string ClueId = "";
    }
}
