// AI-assisted: Claude Code, 22.11.2026, what the chapter checkpoint saves (Phase 8; spent day conversations: Phase 9 fix, 23.11.2026). Reviewed by: pending.
using System;
using System.Collections.Generic;

namespace Ashes.Core
{
    /// <summary>
    /// The checkpoint written at the start of each chapter (technical_design.md 6: save system).
    /// Settings (text speed, volume, AI mode) go to a separate settings.json in Phase 15.
    /// </summary>
    [Serializable]
    public class AshesSaveData
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;

        /// <summary>The chapter to start at on Continue (1–7; 8 = Epilogue).</summary>
        public int Chapter = ChapterDefaults.FirstChapter;

        /// <summary>When it was written (UTC, ISO 8601), for the Continue button.</summary>
        public string SavedAtUtc = "";

        /// <summary>Character id → value name → 0–100 (trust, affection, favor, suspicion).</summary>
        public Dictionary<string, Dictionary<string, int>> Values = new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Clue ids found in earlier chapters (topics stay unlocked).</summary>
        public List<string> FoundClues = new List<string>();

        /// <summary>Story flags set by the game, e.g. knife_taken.</summary>
        public List<string> StoryFlags = new List<string>();

        /// <summary>Character id → memories in their own words.</summary>
        public Dictionary<string, List<string>> Memories = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Chapter number → Sahra's stored line (replayed by the Chapter 7 embers).</summary>
        public Dictionary<int, string> PlayerLines = new Dictionary<int, string>();

        /// <summary>Where Sahra hid the knife in Chapter 2 (for the closing line).</summary>
        public string Ch2HidingPlace = "";

        /// <summary>Day conversations already held (scene ids): talking again gives the repeat line, not a new scene.</summary>
        public List<string> SpentScenes = new List<string>();

        /// <summary>Sahra's outfit (0 = the first dress), changed at the wardrobe in her room (Merve 25.11).</summary>
        public int Outfit;

        /// <summary>A deep copy, so the checkpoint is not changed by play after it was taken.</summary>
        public AshesSaveData Clone()
        {
            var copy = new AshesSaveData
            {
                Version = Version,
                Chapter = Chapter,
                SavedAtUtc = SavedAtUtc,
                FoundClues = new List<string>(FoundClues ?? new List<string>()),
                StoryFlags = new List<string>(StoryFlags ?? new List<string>()),
                PlayerLines = new Dictionary<int, string>(PlayerLines ?? new Dictionary<int, string>()),
                Ch2HidingPlace = Ch2HidingPlace,
                Outfit = Outfit,
                SpentScenes = new List<string>(SpentScenes ?? new List<string>()),
            };
            if (Values != null)
            {
                foreach (KeyValuePair<string, Dictionary<string, int>> pair in Values)
                {
                    copy.Values[pair.Key] = new Dictionary<string, int>(pair.Value ?? new Dictionary<string, int>(), StringComparer.OrdinalIgnoreCase);
                }
            }
            if (Memories != null)
            {
                foreach (KeyValuePair<string, List<string>> pair in Memories)
                {
                    copy.Memories[pair.Key] = new List<string>(pair.Value ?? new List<string>());
                }
            }
            return copy;
        }
    }
}
