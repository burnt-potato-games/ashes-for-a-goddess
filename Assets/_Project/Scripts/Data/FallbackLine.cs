// AI-assisted: Claude Code, 17.11.2026, fallback lines for offline answers and evasive lines (Phase 4). Reviewed by: pending.
using System;

namespace Ashes.Data
{
    [Serializable]
    public class FallbackLine
    {
        /// <summary>Wildcard for Scene and Beat.</summary>
        public const string Any = "any";

        public string Id = "";
        public string Character = "";
        public FallbackType Type;
        public string Scene = Any;
        public string Beat = Any;
        public string Emotion = "neutral";
        public string Clue = "";

        /// <summary>Spoken line; text in [square brackets] is a gesture.</summary>
        public string Line = "";
        public bool AIAssisted;
    }
}
