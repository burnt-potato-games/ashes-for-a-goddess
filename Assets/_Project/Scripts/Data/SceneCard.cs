// AI-assisted: Claude Code, 17.11.2026, scene card for key scenes (Phase 4; fields from the UE era FSceneCardRow; Facts and StockSuggestions Phase 6). Reviewed by: pending.
using System;
using System.Collections.Generic;

namespace Ashes.Data
{
    /// <summary>A story moment the model can claim in its "beats" array.</summary>
    [Serializable]
    public class BeatDef
    {
        public string Id = "";
        public string Rule = "";
        public bool Required;
    }

    [Serializable]
    public class SceneCard
    {
        public string Id = "";
        public int Chapter = 1;
        public string Place = "";
        public string Time = "";
        public string GoalText = "";

        /// <summary>Who holds what right now (13.11 playtest fix 2), e.g. who carries the knife.</summary>
        public string Facts = "";
        public List<BeatDef> Beats = new List<BeatDef>();
        public int TurnLimit = 5;
        public List<string> Characters = new List<string>();
        public string Opener = "";
        public string ClosingFull = "";
        public string ClosingWeaker = "";

        /// <summary>Safe reply choices that top up the model's suggestions to 3 and serve as choices offline (fix 4).</summary>
        public List<string> StockSuggestions = new List<string>();
    }
}
