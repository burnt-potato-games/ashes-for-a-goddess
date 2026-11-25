// AI-assisted: Claude Code, 25.11.2026, plain rules for Chapter 2 Do 1 (level-design §5): 3 knife hiding places ranked obvious / fair / best, the afternoon-bell search, and Zafir's closing line by hiding place (Phase 13). Reviewed by: pending.
namespace Ashes.Gameplay
{
    public enum HidingRank { None, Obvious, Fair, Best }

    public static class KnifeRules
    {
        public const int Chapter = 2;
        public const string SearchFlag = "ch2_search_done";
        public const string KnifeWithZafirFlag = "knife_with_zafir";
        public const string CheckedFlag = "ch2_knife_checked";

        public const string SearchSweepLine = "The afternoon bell. Guards sweep through the Dancers' Quarters, overturning chests and prying at tiles...";
        public const string CheckGoal = "Check where you hid the knife.";
        public const string EmptyLine = "Empty. Someone got here before the guards.";
        public const string SashEmptyLine = "You reach for your sash. The knife is gone. Someone got to it before the guards.";
        public const string AfterCheckGoal = "The knife is gone. Who took it? Zafir rehearses with you tonight.";

        /// <summary>After the search Sahra checks her own hiding place once (Merve 25.11: show the search happening).</summary>
        public static bool CanCheck(bool searchDone, bool isHerPlace, bool alreadyChecked) => searchDone && isHerPlace && !alreadyChecked;

        /// <summary>The afternoon bell rings once Sahra has 2 of the chapter's clues (she still needs a 3rd for nightfall).</summary>
        public const int CluesBeforeSearch = 2;

        /// <summary>Hiding is possible in Chapter 2 by day, after Nura's news about the search, before the search, once.</summary>
        public static bool CanHide(int chapter, bool isDay, bool nuraToldSearch, bool searchDone, bool alreadyHidden)
        {
            return chapter == Chapter && isDay && nuraToldSearch && !searchDone && !alreadyHidden;
        }

        public static bool SearchDue(int cluesFound, bool searchDone, bool nuraToldSearch = true) => nuraToldSearch && !searchDone && cluesFound >= CluesBeforeSearch;

        public static HidingRank Parse(string place)
        {
            return System.Enum.TryParse(place ?? "", true, out HidingRank rank) ? rank : HidingRank.None;
        }

        /// <summary>What Sahra finds when the guards reach the Dancers' Quarters: the knife is gone either way.</summary>
        public static string SearchLine(HidingRank hidden, string placeName)
        {
            return hidden == HidingRank.None
                ? "Zafir brushes past you in the corridor. When the guards turn out your things, the knife is already gone."
                : "The guards check the " + placeName + ". Empty. Your stomach drops: someone took the knife before them.";
        }

        public const string ZafirSearchedLine = "They search Zafir first, hands everywhere. He smiles at the ceiling. They find nothing.";

        /// <summary>Zafir's line when he gives the knife back (level-design: obvious or none / best; fair is ours).</summary>
        public static string ClosingLine(HidingRank hidden)
        {
            switch (hidden)
            {
                case HidingRank.Best: return "Zafir: \"Not bad. It took me a whole minute.\"";
                case HidingRank.Fair: return "Zafir: \"The loose tile? Every guard in the palace knows that tile, Little Ember.\"";
                default: return "Zafir: \"Hide it better, Little Ember.\"";
            }
        }
    }
}
