// AI-assisted: Claude Code, 24.11.2026, plain rules for the nightly dance: note times from the chart's beats, hit windows, misses, accuracy and the outcome (Phase 11; numbers from production_pipeline.md row 11). Reviewed by: pending.
using System;
using System.Collections.Generic;
using Ashes.Data;
using UnityEngine;

namespace Ashes.Gameplay
{
    public enum DanceOutcome { Great, Fine, Poor }

    /// <summary>
    /// One dance. Notes fall in 4 lanes (← ↑ ↓ →); a press within ±0.25 s of a note in its lane hits it, a note
    /// not hit by then is missed. Accuracy &gt; 80 % = Great (+10 Favor, reward clue), 40–80 % = Fine (nothing),
    /// &lt; 40 % = Poor (+10 Suspicion).
    /// </summary>
    public class DanceGrader
    {
        public const float HitWindow = 0.25f;
        public const float LeadIn = 2f;
        public const float GreatAbove = 0.8f;
        public const float PoorBelow = 0.4f;

        public readonly List<float> Times = new List<float>();
        public readonly List<int> Lanes = new List<int>();
        private readonly List<int> _state = new List<int>(); // 0 waiting, 1 hit, -1 missed

        public int Hits { get; private set; }
        public int Misses { get; private set; }
        public int Count => Times.Count;
        public bool Finished => Hits + Misses >= Count;
        public float Accuracy => Count == 0 ? 1f : (float)Hits / Count;
        public float EndTime => Count == 0 ? LeadIn : Times[Count - 1] + HitWindow;

        /// <summary>Note n was hit (true) or missed (false).</summary>
        public event Action<int, bool> Judged;

        public DanceGrader(DanceChart chart)
        {
            float secondsPerBeat = 60f / Mathf.Max(1f, chart.Bpm) / Mathf.Max(0.1f, chart.TempoMultiplier);
            var notes = new List<DanceNote>(chart.Notes);
            notes.Sort((a, b) => a.Beat.CompareTo(b.Beat));
            foreach (DanceNote note in notes)
            {
                Times.Add(LeadIn + note.Beat * secondsPerBeat);
                Lanes.Add(Mathf.Clamp(note.Lane, 1, 4));
                _state.Add(0);
            }
        }

        public bool IsWaiting(int note) => _state[note] == 0;

        /// <summary>A lane was pressed at this song time: hits the earliest waiting note in that lane within the window.</summary>
        public bool Press(int lane, float time)
        {
            for (int i = 0; i < Count; i++)
            {
                if (_state[i] != 0 || Lanes[i] != lane) continue;
                if (Times[i] > time + HitWindow) return false; // the next one is still too far away
                if (Mathf.Abs(Times[i] - time) <= HitWindow)
                {
                    _state[i] = 1;
                    Hits++;
                    Judged?.Invoke(i, true);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Marks every waiting note whose window has passed as missed.</summary>
        public void Expire(float time)
        {
            for (int i = 0; i < Count; i++)
            {
                if (_state[i] != 0 || Times[i] + HitWindow >= time) continue;
                _state[i] = -1;
                Misses++;
                Judged?.Invoke(i, false);
            }
        }

        public static DanceOutcome OutcomeFor(float accuracy)
        {
            if (accuracy > GreatAbove) return DanceOutcome.Great;
            return accuracy < PoorBelow ? DanceOutcome.Poor : DanceOutcome.Fine;
        }

        /// <summary>The chart's FixedOutcome ("great", "fine", "poor") overrides the score for story nights.</summary>
        public static DanceOutcome Outcome(DanceChart chart, float accuracy)
        {
            if (chart != null && Enum.TryParse(chart.FixedOutcome ?? "", true, out DanceOutcome fixedOutcome)) return fixedOutcome;
            return OutcomeFor(accuracy);
        }

        /// <summary>A placeholder chart until Tuana's: one note per beat, a repeating lane pattern, a rest every 8 beats.</summary>
        public static DanceChart PlaceholderChart(string id, float bpm = 100f, float seconds = 30f, string rewardClue = "")
        {
            var chart = new DanceChart { Id = id, Bpm = bpm, LengthSeconds = seconds, RewardClue = rewardClue };
            int[] pattern = { 1, 2, 3, 4, 2, 1, 4, 3, 1, 3, 2, 4 };
            int beats = Mathf.FloorToInt(seconds * bpm / 60f);
            for (int b = 0, p = 0; b < beats; b++)
            {
                if (b % 8 == 7) continue;
                chart.Notes.Add(new DanceNote { Beat = b, Lane = pattern[p++ % pattern.Length] });
            }
            return chart;
        }
    }
}
