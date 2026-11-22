// AI-assisted: Claude Code, 22.11.2026, which spawn point and which chapter dressing apply in a chapter and phase (Phase 8). Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Core;

namespace Ashes.Level
{
    /// <summary>The chapter and phase filter on spawn points and dressing (0 = every chapter).</summary>
    public interface IChapterFilter
    {
        int FromChapter { get; }
        int ToChapter { get; }
        DayPhaseMask Phases { get; }
    }

    /// <summary>Plain C# rules for NPCSpawnPoint and ChapterDressing (Edit Mode testable).</summary>
    public static class ChapterRules
    {
        public static bool Matches(int fromChapter, int toChapter, DayPhaseMask phases, int chapter, DayPhase phase)
        {
            if (!phases.Includes(phase)) return false;
            if (fromChapter > 0 && chapter < fromChapter) return false;
            if (toChapter > 0 && chapter > toChapter) return false;
            return true;
        }

        public static bool Matches(IChapterFilter filter, int chapter, DayPhase phase)
        {
            return filter != null && Matches(filter.FromChapter, filter.ToChapter, filter.Phases, chapter, phase);
        }

        /// <summary>How narrow a filter is: a point for one chapter and one phase beats an "always" point.</summary>
        public static int Specificity(IChapterFilter filter)
        {
            int score = 0;
            if (filter.FromChapter > 0) score += 2;
            if (filter.ToChapter > 0) score += 2;
            if (filter.FromChapter > 0 && filter.FromChapter == filter.ToChapter) score += 4;
            int phaseCount = 0;
            for (int bits = (int)filter.Phases; bits != 0; bits &= bits - 1) phaseCount++;
            score += 4 - phaseCount;
            return score;
        }

        /// <summary>The best matching point (most specific, first on a tie), or default when none matches: hide the character.</summary>
        public static T Pick<T>(IEnumerable<T> points, int chapter, DayPhase phase) where T : class, IChapterFilter
        {
            T best = null;
            int bestScore = int.MinValue;
            foreach (T point in points)
            {
                if (!Matches(point, chapter, phase)) continue;
                int score = Specificity(point);
                if (score > bestScore)
                {
                    best = point;
                    bestScore = score;
                }
            }
            return best;
        }
    }
}
