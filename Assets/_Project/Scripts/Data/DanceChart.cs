// AI-assisted: Claude Code, 17.11.2026, dance chart shape (Phase 4 data class; the minigame comes in Phase 11). Reviewed by: pending.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ashes.Data
{
    [Serializable]
    public class DanceNote
    {
        public float Beat;

        [Range(1, 4)]
        public int Lane = 1;
    }

    [Serializable]
    public class DanceChart
    {
        public string Id = "";
        public AudioClip Song;
        public float Bpm = 100f;
        public float TempoMultiplier = 1f;
        public float LengthSeconds = 30f;
        public List<DanceNote> Notes = new List<DanceNote>();
        public string RewardClue = "";
        public string FixedOutcome = "";
    }
}
