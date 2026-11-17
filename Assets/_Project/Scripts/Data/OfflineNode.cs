// AI-assisted: Claude Code, 17.11.2026, offline tree node shape (Phase 4 data class; the tree walker comes in Phase 7). Reviewed by: pending.
using System;
using System.Collections.Generic;

namespace Ashes.Data
{
    [Serializable]
    public class OfflineReply
    {
        public string Text = "";
        public string NextNode = "";
        public string ValueChanges = "";
        public List<string> Beats = new List<string>();
        public List<string> Clues = new List<string>();
    }

    [Serializable]
    public class OfflineNode
    {
        public string Scene = "";
        public string NodeId = "";
        public string CharacterLine = "";
        public string Emotion = "neutral";
        public string StandInLine = "";
        public List<OfflineReply> Replies = new List<OfflineReply>();
    }
}
