// AI-assisted: Claude Code, 17.11.2026, offline tree node shape (Phase 4 data class; per-reply answer, emotion and closing for the Phase 7 tree walker, 18.11.2026). Reviewed by: pending.
using System;
using System.Collections.Generic;

namespace Ashes.Data
{
    /// <summary>How a tree reply ends the scene.</summary>
    public enum OfflineClosing
    {
        None,
        Full,
        Weaker,
    }

    /// <summary>One of Sahra's 3 choices at a node and the character's answer to it.</summary>
    [Serializable]
    public class OfflineReply
    {
        /// <summary>What Sahra says (the choice button).</summary>
        public string Text = "";

        /// <summary>The character's answer; may be empty when the closing line is the answer.</summary>
        public string Answer = "";
        public string Emotion = "neutral";

        /// <summary>Node id to go to; "end" (or empty on the last node) ends the scene.</summary>
        public string NextNode = "";

        /// <summary>Value changes, e.g. "trust+2|affection+3".</summary>
        public string ValueChanges = "";
        public List<string> Beats = new List<string>();
        public List<string> Clues = new List<string>();
        public OfflineClosing Closing = OfflineClosing.None;
    }

    /// <summary>A node of a key-scene tree: the 3 choices Sahra has at that point.</summary>
    [Serializable]
    public class OfflineNode
    {
        public string Scene = "";
        public string NodeId = "";

        /// <summary>Optional line the character says when the node starts (most nodes have none).</summary>
        public string CharacterLine = "";
        public string Emotion = "neutral";

        /// <summary>Said instead of an answer when a reply's beat may not count yet (beat rule fails).</summary>
        public string StandInLine = "";
        public List<OfflineReply> Replies = new List<OfflineReply>();
    }
}
