// AI-assisted: Claude Code, 17.11.2026, scene card for key scenes (Phase 4; fields from the UE era FSceneCardRow; Facts and StockSuggestions Phase 6; beat turns, nudge note, romance closing Phase 7; repeat line: Phase 9 fix, 23.11.2026). Reviewed by: pending.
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

        /// <summary>The beat counts only from this turn on (0 = any turn), e.g. uneasy_truce from turn 4.</summary>
        public int FromTurn;

        /// <summary>The Director sets this beat itself after this many counted turns (0 = never), e.g. the Chapter 6 trap.</summary>
        public int ForceAtTurn;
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

        /// <summary>Closing line on the romance route (Zafir's Affection 60+); empty = ClosingFull.</summary>
        public string ClosingRomance = "";

        /// <summary>Steering note the Director adds to the prompt in the Nudge state (2 turns left or 3 stalled turns).</summary>
        public string NudgeNote = "";

        /// <summary>Safe reply choices that top up the model's suggestions to 3 and serve as choices offline (fix 4).</summary>
        public List<string> StockSuggestions = new List<string>();

        /// <summary>What the character says when Sahra comes back after this conversation was held (empty = a generic line).</summary>
        public string RepeatLine = "";

        /// <summary>What a side character says at night instead of talking: a nudge to the Throne Hall (empty = a generic line). Merve 24.11.</summary>
        public string NightLine = "";
    }
}
