// AI-assisted: Claude Code, 23.11.2026, the Rumor Journal's rules: which clues count, duplicates, required-clue links, the key scene gate (Phase 9). Reviewed by: pending.
using System;
using System.Collections.Generic;
using System.Linq;
using Ashes.Data;

namespace Ashes.Core
{
    /// <summary>Why a clue was or was not added.</summary>
    public enum ClueAddResult
    {
        Added,

        /// <summary>No clue with this id in SO_Clues.</summary>
        Unknown,

        /// <summary>Already in the journal.</summary>
        Duplicate,

        /// <summary>The clue belongs to another chapter.</summary>
        WrongChapter,

        /// <summary>Someone else holds this clue (a character cannot hand out another's clue).</summary>
        WrongHolder,

        /// <summary>Its "requires clue" link is not met yet (e.g. Nura's second clue needs any other clue first).</summary>
        Locked,
    }

    /// <summary>
    /// Found clues across the chapters (technical_design.md: ClueJournal). Plain C#, owned by GameManager;
    /// the Rumor Journal, the toast, the nightfall rule and the conversations read it. Talk clues come from
    /// the validated model reply or the offline tree, eavesdrop clues from EavesdropZone (Phase 10), the
    /// dance reward from DanceMinigame (Phase 11).
    /// </summary>
    public sealed class ClueJournal
    {
        private readonly List<ClueData> _catalog = new List<ClueData>();
        private readonly List<string> _found = new List<string>();

        public ClueJournal(IEnumerable<ClueData> catalog = null)
        {
            SetCatalog(catalog);
        }

        /// <summary>A clue went into the journal (show the "New clue" toast).</summary>
        public event Action<ClueData> ClueAdded;

        /// <summary>The journal was reloaded (Continue, Caught).</summary>
        public event Action Reloaded;

        public IReadOnlyList<ClueData> Catalog => _catalog;

        /// <summary>Found clue ids in the order they were found.</summary>
        public IReadOnlyList<string> FoundIds => _found;

        public bool HasCatalog => _catalog.Count > 0;

        public void SetCatalog(IEnumerable<ClueData> catalog)
        {
            _catalog.Clear();
            if (catalog != null) _catalog.AddRange(catalog.Where(c => c != null && !string.IsNullOrWhiteSpace(c.Id)));
        }

        public ClueData Find(string id)
        {
            return _catalog.FirstOrDefault(c => string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase));
        }

        public bool Has(string id)
        {
            return _found.Any(f => string.Equals(f, id, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>All clues of a chapter (found or not) for the "?" slots.</summary>
        public List<ClueData> CluesIn(int chapter)
        {
            return _catalog.Where(c => c.Chapter == chapter).ToList();
        }

        /// <summary>Found clues of a chapter, in the order they were found.</summary>
        public List<ClueData> FoundIn(int chapter)
        {
            var list = new List<ClueData>();
            foreach (string id in _found)
            {
                ClueData clue = Find(id);
                if (clue != null && clue.Chapter == chapter) list.Add(clue);
            }
            return list;
        }

        public int CountIn(int chapter) => FoundIn(chapter).Count;

        /// <summary>The key scene opens with the chapter's required clue count (3 of 6; 0 in Chapters 6–7).</summary>
        public bool KeySceneOpen(int chapter, int required)
        {
            return required <= 0 || CountIn(chapter) >= required;
        }

        /// <summary>Its "requires clue" link is met by the clues found so far.</summary>
        public bool IsUnlocked(ClueData clue)
        {
            if (clue == null) return false;
            if (string.IsNullOrEmpty(clue.RequiresClue)) return true;
            if (clue.RequiresClue == ClueData.AnyOtherClue)
            {
                return FoundIn(clue.Chapter).Any(c => !string.Equals(c.Id, clue.Id, StringComparison.OrdinalIgnoreCase));
            }
            return Has(clue.RequiresClue);
        }

        /// <summary>
        /// Checks the rules and adds the clue. holder: the character who gave it (talk clues); null for
        /// eavesdrop, dance and object clues.
        /// </summary>
        public ClueAddResult Check(string id, int chapter, string holder = null)
        {
            ClueData clue = Find(id);
            if (clue == null) return ClueAddResult.Unknown;
            if (Has(clue.Id)) return ClueAddResult.Duplicate;
            if (clue.Chapter != chapter) return ClueAddResult.WrongChapter;
            if (holder != null && !string.Equals(clue.Holder, holder, StringComparison.OrdinalIgnoreCase)) return ClueAddResult.WrongHolder;
            if (!IsUnlocked(clue)) return ClueAddResult.Locked;
            return ClueAddResult.Added;
        }

        public ClueAddResult TryAdd(string id, int chapter, string holder = null)
        {
            ClueAddResult result = Check(id, chapter, holder);
            if (result != ClueAddResult.Added) return result;
            ClueData clue = Find(id);
            _found.Add(clue.Id);
            ClueAdded?.Invoke(clue);
            return result;
        }

        /// <summary>Topics of found clues that another character can be asked about (suggested replies).</summary>
        public List<string> TopicsFor(string characterId, int chapter)
        {
            return FoundIn(chapter)
                .Where(c => !string.IsNullOrWhiteSpace(c.Topic) && !string.Equals(c.Holder, characterId, StringComparison.OrdinalIgnoreCase))
                .Select(c => c.Topic)
                .ToList();
        }

        /// <summary>Replaces the found clues (from the save or the checkpoint); unknown ids are kept for later data.</summary>
        public void Load(IEnumerable<string> ids)
        {
            _found.Clear();
            if (ids != null)
            {
                foreach (string id in ids)
                {
                    if (!string.IsNullOrWhiteSpace(id) && !Has(id)) _found.Add(id);
                }
            }
            Reloaded?.Invoke();
        }
    }
}
