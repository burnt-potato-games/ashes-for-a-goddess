// AI-assisted: Claude Code, 17.11.2026, picks a fallback line in the agreed order, never the same line twice in a row (Phase 4). Reviewed by: pending.
using System;
using System.Collections.Generic;
using System.Linq;
using Ashes.Data;

namespace Ashes.Dialogue
{
    /// <summary>
    /// Pick order (technical_design.md 4.7): scene + pushed beat + current emotion → scene + beat → scene + emotion →
    /// scene → lines for any scene → any line of that character of the same type. Never the same line twice in a row.
    /// </summary>
    public sealed class FallbackPicker
    {
        private readonly IReadOnlyList<FallbackLine> _lines;
        private readonly Random _random;
        private readonly Dictionary<string, string> _lastByCharacter = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public FallbackPicker(IReadOnlyList<FallbackLine> lines, int? seed = null)
        {
            _lines = lines ?? new List<FallbackLine>();
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public bool HasLinesFor(string character, FallbackType type)
        {
            return _lines.Any(l => Same(l.Character, character) && l.Type == type);
        }

        /// <summary>Returns null when the character has no line of this type.</summary>
        public FallbackLine Pick(string character, FallbackType type, string scene, string beat, string emotion)
        {
            List<FallbackLine> own = _lines.Where(l => Same(l.Character, character) && l.Type == type).ToList();
            if (own.Count == 0)
            {
                return null;
            }
            _lastByCharacter.TryGetValue(character ?? "", out string lastId);
            bool hasBeat = !string.IsNullOrEmpty(beat) && beat != FallbackLine.Any;
            bool hasEmotion = !string.IsNullOrEmpty(emotion);

            var tiers = new List<Func<FallbackLine, bool>>();
            if (hasBeat && hasEmotion) tiers.Add(l => Same(l.Scene, scene) && Same(l.Beat, beat) && Same(l.Emotion, emotion));
            if (hasBeat) tiers.Add(l => Same(l.Scene, scene) && Same(l.Beat, beat));
            if (hasEmotion) tiers.Add(l => Same(l.Scene, scene) && IsAny(l.Beat) && Same(l.Emotion, emotion));
            tiers.Add(l => Same(l.Scene, scene) && IsAny(l.Beat));
            tiers.Add(l => IsAny(l.Scene));
            tiers.Add(l => true);

            foreach (Func<FallbackLine, bool> tier in tiers)
            {
                List<FallbackLine> candidates = own.Where(tier).Where(l => l.Id != lastId).ToList();
                if (candidates.Count > 0)
                {
                    return Remember(character, candidates[_random.Next(candidates.Count)]);
                }
            }
            // Only one line exists: repeating it beats saying nothing.
            return Remember(character, own[0]);
        }

        private FallbackLine Remember(string character, FallbackLine line)
        {
            _lastByCharacter[character ?? ""] = line.Id;
            return line;
        }

        private static bool IsAny(string value) => string.IsNullOrEmpty(value) || Same(value, FallbackLine.Any);

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
