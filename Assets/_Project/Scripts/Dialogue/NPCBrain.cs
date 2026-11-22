// AI-assisted: Claude Code, 18.11.2026, relationship values of one character: clamps, unlocks, value words for the prompt, hint lines, route (Phase 7). Reviewed by: pending.
using System;
using System.Collections.Generic;
using Ashes.Data;

namespace Ashes.Dialogue
{
    /// <summary>Zafir's route, decided by his Affection (technical_design.md: Romance at Affection 60+).</summary>
    public enum Route
    {
        Comrade,
        Romance,
    }

    /// <summary>
    /// The values one character holds toward Sahra (Trust / Affection for Zafir, Favor / Suspicion for Vashir).
    /// Plain C# so Edit Mode tests can run it; ConversationController keeps one per character across talks
    /// (GameManager takes this over in a later phase). SceneDirector applies the validated deltas here.
    /// </summary>
    public sealed class NPCBrain
    {
        public const string Trust = "trust";
        public const string Affection = "affection";
        public const string Favor = "favor";
        public const string Suspicion = "suspicion";
        public const int RomanceAffection = 60;

        /// <summary>A change of this size or more shows the value's hint line.</summary>
        public const int HintStep = 3;

        private readonly Dictionary<string, int> _values = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _unlocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public NPCBrain(CharacterCard card)
        {
            Card = card ?? throw new ArgumentNullException(nameof(card));
            foreach (RelationshipValueDef def in card.Values)
            {
                _values[def.Name] = Clamp100(def.Start);
            }
        }

        public CharacterCard Card { get; }

        public IReadOnlyDictionary<string, int> Values => _values;

        public IReadOnlyCollection<string> Unlocked => _unlocked;

        /// <summary>name, old value, new value.</summary>
        public event Action<string, int, int> ValueChanged;

        /// <summary>An unlock id was reached for the first time (e.g. one_true_thing, caught).</summary>
        public event Action<string> ThresholdReached;

        /// <summary>A hint line to show instead of numbers ("Zafir looks at you a moment too long.").</summary>
        public event Action<string> HintShown;

        public bool Has(string name) => _values.ContainsKey(name);

        public int Get(string name) => _values.TryGetValue(name, out int value) ? value : 0;

        public bool IsUnlocked(string id) => _unlocked.Contains(id);

        /// <summary>
        /// New = Clamp(Current + Clamp(delta, -MaxDecrease, +MaxIncrease), 0, 100). Unknown names are ignored.
        /// Returns the change that was applied.
        /// </summary>
        public int ApplyDelta(string name, int delta)
        {
            RelationshipValueDef def = Def(name);
            if (def == null || delta == 0)
            {
                return 0;
            }
            int step = Math.Max(-def.MaxDecrease, Math.Min(def.MaxIncrease, delta));
            int before = Get(def.Name);
            int after = Clamp100(before + step);
            if (after == before)
            {
                return 0;
            }
            _values[def.Name] = after;
            ValueChanged?.Invoke(def.Name, before, after);

            string hint = after - before >= HintStep ? def.HintUp : before - after >= HintStep ? def.HintDown : "";
            if (!string.IsNullOrWhiteSpace(hint))
            {
                HintShown?.Invoke(hint);
            }
            CheckUnlocks(def);
            return after - before;
        }

        /// <summary>Sets a value directly (loading a save, tests, debug). Unlocks still fire; no hint line.</summary>
        public void Set(string name, int value)
        {
            RelationshipValueDef def = Def(name);
            if (def == null)
            {
                return;
            }
            int before = Get(def.Name);
            _values[def.Name] = Clamp100(value);
            if (before != _values[def.Name])
            {
                ValueChanged?.Invoke(def.Name, before, _values[def.Name]);
            }
            CheckUnlocks(def);
        }

        /// <summary>The value as a word for the prompt: 0–19 cold, 20–39 wary, 40–59 warming, 60–79 close, 80–100 devoted.</summary>
        public string GetWord(string name) => PromptBuilder.ValueToWord(Get(name));

        /// <summary>Romance when Affection is 60 or more (checked at the end of Chapter 5), else Comrade.</summary>
        public Route GetRoute() => Has(Affection) && Get(Affection) >= RomanceAffection ? Route.Romance : Route.Comrade;

        /// <summary>True once Suspicion reached 100 (or a "caught" unlock fired).</summary>
        public bool IsCaught => (Has(Suspicion) && Get(Suspicion) >= 100) || _unlocked.Contains("caught");

        private void CheckUnlocks(RelationshipValueDef def)
        {
            int value = Get(def.Name);
            foreach (ValueUnlock unlock in def.Unlocks)
            {
                if (value >= unlock.At && !string.IsNullOrEmpty(unlock.Id) && _unlocked.Add(unlock.Id))
                {
                    ThresholdReached?.Invoke(unlock.Id);
                }
            }
        }

        private RelationshipValueDef Def(string name)
        {
            foreach (RelationshipValueDef def in Card.Values)
            {
                if (string.Equals(def.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return def;
                }
            }
            return null;
        }

        private static int Clamp100(int value) => Math.Max(0, Math.Min(100, value));
    }
}
