// AI-assisted: Claude Code, 18.11.2026, keeps the time to the first words of model replies (GDD 13.5 early warning number) (Phase 7). Reviewed by: pending.
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Ashes.Dialogue
{
    /// <summary>
    /// Times to the first words of model replies in this play session. The GDD speed rule: first words within
    /// 4 s on average; above that the early warning shows in the log (model too slow on this PC).
    /// Offline and fallback lines are not counted.
    /// </summary>
    public sealed class FirstWordsLog
    {
        public const float TargetSeconds = 4f;
        private readonly List<float> _times = new List<float>();

        public int Count => _times.Count;

        public float Average => _times.Count > 0 ? _times.Average() : 0f;

        public float Slowest => _times.Count > 0 ? _times.Max() : 0f;

        /// <summary>True once the average is over the 4 s target.</summary>
        public bool TooSlow => _times.Count > 0 && Average > TargetSeconds;

        /// <summary>Adds a model reply; returns false (not counted) for fallback lines or a missing time.</summary>
        public bool Record(TurnReply reply)
        {
            if (reply == null || reply.FromFallback || reply.FirstTokenSeconds < 0f)
            {
                return false;
            }
            _times.Add(reply.FirstTokenSeconds);
            return true;
        }

        /// <summary>"First words 0.8 s (average 1.1 s over 5 replies, slowest 2.1 s)".</summary>
        public string Describe(float last)
        {
            string text = "First words " + last.ToString("0.0", CultureInfo.InvariantCulture) + " s (average " + Average.ToString("0.0", CultureInfo.InvariantCulture) + " s over " + Count +
                          (Count == 1 ? " reply" : " replies") + ", slowest " + Slowest.ToString("0.0", CultureInfo.InvariantCulture) + " s)";
            return TooSlow ? text + ". EARLY WARNING: average over " + TargetSeconds.ToString("0", CultureInfo.InvariantCulture) + " s" : text;
        }
    }
}
