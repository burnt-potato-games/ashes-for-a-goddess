// AI-assisted: Claude Code, 22.11.2026, plain C# chapter state machine: Day → Night → KeyScene → Ending → next chapter (Phase 8; nightfall needs the required clues: Phase 9, 23.11.2026; intro goal before the question: Phase 9 playtest fix, 23.11.2026). Reviewed by: pending.
using System;
using System.Collections.Generic;

namespace Ashes.Core
{
    /// <summary>
    /// Runs the chapters 1–7 and their phases (technical_design.md 4.12). Plain C#, Edit Mode testable;
    /// GameManager owns it and DayNightManager shows it. Phases a chapter does not have are skipped
    /// (Chapter 7 has no day and no key scene). After Chapter 7 the flow is finished (Epilogue).
    /// </summary>
    public sealed class ChapterFlow
    {
        private readonly List<ChapterInfo> _chapters;

        public ChapterFlow(IReadOnlyList<ChapterInfo> chapters = null)
        {
            _chapters = new List<ChapterInfo>();
            foreach (ChapterInfo info in chapters ?? ChapterDefaults.All())
            {
                if (info != null) _chapters.Add(info);
            }
            if (_chapters.Count == 0) _chapters.AddRange(ChapterDefaults.All());
        }

        /// <summary>Current chapter number (1–7); 0 before the first StartChapter; 8 after the last chapter.</summary>
        public int Chapter { get; private set; }

        public DayPhase Phase { get; private set; } = DayPhase.Day;

        /// <summary>True between StartChapter and the end of the last chapter.</summary>
        public bool IsRunning => Chapter >= ChapterDefaults.FirstChapter && !IsFinished;

        /// <summary>True after the last chapter's ending (the Epilogue comes next).</summary>
        public bool IsFinished { get; private set; }

        public int LastChapter => _chapters[_chapters.Count - 1].Number;

        /// <summary>The current chapter's facts (the first chapter before StartChapter).</summary>
        public ChapterInfo Info => Find(Chapter) ?? _chapters[0];

        /// <summary>A chapter started (new game, Continue, next chapter or restart). Save the checkpoint here.</summary>
        public event Action<ChapterInfo> ChapterStarted;

        /// <summary>The phase changed (old phase, new phase).</summary>
        public event Action<DayPhase, DayPhase> PhaseChanged;

        /// <summary>The last chapter ended.</summary>
        public event Action Finished;

        public ChapterInfo Find(int number)
        {
            return _chapters.Find(c => c.Number == number);
        }

        /// <summary>Starts a chapter at its first phase. Unknown numbers fall back to the first chapter.</summary>
        public void StartChapter(int number)
        {
            ChapterInfo info = Find(number) ?? _chapters[0];
            IsFinished = false;
            Chapter = info.Number;
            DayPhase old = Phase;
            Phase = info.FirstPhase;
            ChapterStarted?.Invoke(info);
            PhaseChanged?.Invoke(old, Phase);
        }

        /// <summary>Caught (Suspicion 100) or a failed tail: the chapter starts again at its checkpoint.</summary>
        public void RestartChapter()
        {
            StartChapter(Chapter < ChapterDefaults.FirstChapter ? _chapters[0].Number : Chapter);
        }

        /// <summary>
        /// Nightfall rule (Phase 9): only by day and only once the required clues are found, so the key scene
        /// is always open at night. Chapters that need clues fall by themselves at the required count;
        /// chapters without (6, 7) wait for the player's "Go to perform".
        /// </summary>
        public static bool CanNightfall(DayPhase phase, int foundClues, int requiredClues, bool playerChose)
        {
            if (phase != DayPhase.Day || foundClues < requiredClues) return false;
            return playerChose || requiredClues > 0;
        }

        /// <summary>Debug menu and tests: night falls whatever the clues say.</summary>
        public bool ForceNightfall()
        {
            if (!IsRunning || Phase != DayPhase.Day) return false;
            MoveTo(After(DayPhase.Day));
            return true;
        }

        /// <summary>Tries to end the day. Returns true when night fell.</summary>
        public bool TryNightfall(int foundClues, bool playerChose)
        {
            if (!IsRunning || !CanNightfall(Phase, foundClues, Info.RequiredClues, playerChose)) return false;
            MoveTo(After(DayPhase.Day));
            return true;
        }

        /// <summary>The night (dance, tail) is over: the key scene comes next.</summary>
        public bool CompleteNight()
        {
            if (!IsRunning || Phase != DayPhase.Night) return false;
            MoveTo(After(DayPhase.Night));
            return true;
        }

        /// <summary>The key scene with this id ended; only the chapter's own key scene counts.</summary>
        public bool CompleteKeyScene(string sceneId)
        {
            if (!IsRunning || Phase != DayPhase.KeyScene) return false;
            if (!string.Equals(sceneId, Info.KeySceneId, StringComparison.OrdinalIgnoreCase)) return false;
            MoveTo(DayPhase.Ending);
            return true;
        }

        /// <summary>
        /// The in-engine ending is over: starts the next chapter, or finishes the flow after the last one.
        /// Returns the new chapter number (8 = Epilogue).
        /// </summary>
        public int CompleteEnding()
        {
            if (!IsRunning || Phase != DayPhase.Ending) return Chapter;
            int index = _chapters.IndexOf(Info);
            if (index < 0 || index + 1 >= _chapters.Count)
            {
                Chapter = ChapterDefaults.Epilogue;
                IsFinished = true;
                Finished?.Invoke();
                return Chapter;
            }
            StartChapter(_chapters[index + 1].Number);
            return Chapter;
        }

        /// <summary>Debug and placeholder triggers: the next step whatever the rules say.</summary>
        public void Advance()
        {
            if (!IsRunning)
            {
                if (Chapter < ChapterDefaults.FirstChapter) StartChapter(_chapters[0].Number);
                return;
            }
            switch (Phase)
            {
                case DayPhase.Day: ForceNightfall(); break;
                case DayPhase.Night: CompleteNight(); break;
                case DayPhase.KeyScene: CompleteKeyScene(Info.KeySceneId); break;
                default: CompleteEnding(); break;
            }
        }

        /// <summary>The goal line for the current phase; by day the intro goal while the intro is still to do.</summary>
        public string GoalLine(bool introPending = false)
        {
            ChapterInfo info = Info;
            switch (Phase)
            {
                case DayPhase.Day: return introPending && info.HasIntro && !string.IsNullOrEmpty(info.IntroGoal) ? info.IntroGoal : info.Question;
                case DayPhase.Night: return info.NightGoal;
                case DayPhase.KeyScene: return string.IsNullOrEmpty(info.KeySceneGoal) ? info.Question : info.KeySceneGoal;
                default: return "";
            }
        }

        /// <summary>The time-of-day tag next to the goal line: "Day 1 · Morning" or "Night 1".</summary>
        public string TimeTag()
        {
            int day = Math.Max(1, Chapter);
            return Phase == DayPhase.Day ? "Day " + day + " · Morning" : "Night " + day;
        }

        // The next phase this chapter has after the given one.
        private DayPhase After(DayPhase phase)
        {
            ChapterInfo info = Info;
            if (phase == DayPhase.Day && info.HasNight) return DayPhase.Night;
            if (phase <= DayPhase.Night && info.HasKeyScene) return DayPhase.KeyScene;
            return DayPhase.Ending;
        }

        private void MoveTo(DayPhase phase)
        {
            if (phase == Phase) return;
            DayPhase old = Phase;
            Phase = phase;
            PhaseChanged?.Invoke(old, phase);
        }
    }
}
