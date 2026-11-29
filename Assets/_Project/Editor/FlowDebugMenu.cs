// AI-assisted: Claude Code, 22.11.2026, Ashes > Debug > Flow menu to step the chapter flow in Play Mode and manage the save (Phase 8; Give Next Clue: Phase 9, 23.11.2026; Start Fresh On Play toggle: Phase 9 playtest fix, 23.11.2026). Reviewed by: pending.
using Ashes.Core;
using UnityEditor;
using UnityEngine;

namespace Ashes.EditorTools
{
    public static class FlowDebugMenu
    {
        [MenuItem("Ashes/Debug/Flow/Next Phase")]
        public static void NextPhase()
        {
            if (!Ready(out DayNightManager manager)) return;
            manager.Advance();
            Log();
        }

        [MenuItem("Ashes/Debug/Flow/Go To Perform (nightfall)")]
        public static void Nightfall()
        {
            if (!Ready(out DayNightManager manager)) return;
            if (!manager.ForceNightfall()) Debug.Log("[Ashes Flow] Night can only fall by day.");
            Log();
        }

        [MenuItem("Ashes/Debug/Flow/Restart Chapter (Caught)")]
        public static void Restart()
        {
            if (!Ready(out _)) return;
            GameManager.Instance.RestartChapter();
            Log();
        }

        [MenuItem("Ashes/Debug/Flow/Start Chapter 1")] public static void Chapter1() => Start(1);
        [MenuItem("Ashes/Debug/Flow/Start Chapter 2")] public static void Chapter2() => Start(2);
        [MenuItem("Ashes/Debug/Flow/Start Chapter 3")] public static void Chapter3() => Start(3);
        [MenuItem("Ashes/Debug/Flow/Start Chapter 4")] public static void Chapter4() => Start(4);
        [MenuItem("Ashes/Debug/Flow/Start Chapter 5")] public static void Chapter5() => Start(5);
        [MenuItem("Ashes/Debug/Flow/Start Chapter 6")] public static void Chapter6() => Start(6);
        [MenuItem("Ashes/Debug/Flow/Start Chapter 7")] public static void Chapter7() => Start(7);

        [MenuItem("Ashes/Debug/Flow/Give Next Clue")]
        public static void GiveClue()
        {
            if (!Ready(out _)) return;
            GameManager game = GameManager.Instance;
            foreach (var clue in game.Journal.CluesIn(game.Flow.Chapter))
            {
                if (game.Journal.Check(clue.Id, game.Flow.Chapter) == ClueAddResult.Added)
                {
                    game.AddClue(clue.Id);
                    return;
                }
            }
            Debug.Log("[Ashes Clue] No more clues to give in Chapter " + game.Flow.Chapter + (game.Journal.HasCatalog ? "." : " (the journal has no SO_Clues; run Ashes > Setup > Phase 9 Clues)."));
        }

        [MenuItem("Ashes/Debug/Flow/Show Save File")]
        public static void ShowSave()
        {
            var saves = new SaveSystem(Application.persistentDataPath);
            Debug.Log(saves.HasSave ? "[Ashes Save] " + saves.FilePath + "\n" + System.IO.File.ReadAllText(saves.FilePath) : "[Ashes Save] No save at " + saves.FilePath);
        }

        // ---------------------------------------------------------------- Start Fresh On Play (Phase 9 playtest fix, 23.11.2026)
        private const string StartFreshKey = "Ashes.StartFreshOnPlay";
        private const string StartFreshMenu = "Ashes/Debug/Flow/Start Fresh On Play";

        /// <summary>On (default): every Play in the editor starts a new game at the Chapter 1 morning instead of continuing the save.</summary>
        public static bool StartFreshOnPlay
        {
            get => EditorPrefs.GetBool(StartFreshKey, true);
            set
            {
                EditorPrefs.SetBool(StartFreshKey, value);
                GameManager.StartFreshInEditor = value;
            }
        }

        // Runs after every script reload and before Play, so GameManager sees the setting without polling.
        [InitializeOnLoadMethod]
        private static void ApplyStartFresh()
        {
            GameManager.StartFreshInEditor = StartFreshOnPlay;
        }

        [MenuItem(StartFreshMenu)]
        public static void ToggleStartFresh()
        {
            StartFreshOnPlay = !StartFreshOnPlay;
            Debug.Log("[Ashes Save] Start Fresh On Play: " + (StartFreshOnPlay ? "on (every Play starts a new game)" : "off (Play continues the save)"));
        }

        [MenuItem(StartFreshMenu, true)]
        private static bool ToggleStartFreshValidate()
        {
            Menu.SetChecked(StartFreshMenu, StartFreshOnPlay);
            return true;
        }

        [MenuItem("Ashes/Debug/Flow/Delete Save File")]
        public static void DeleteSave()
        {
            new SaveSystem(Application.persistentDataPath).Delete();
            Debug.Log("[Ashes Save] Deleted the save in " + Application.persistentDataPath);
        }

        private static void Start(int chapter)
        {
            if (!Ready(out _)) return;
            GameManager.Instance.Flow.StartChapter(chapter);
            Log();
        }

        private static bool Ready(out DayNightManager manager)
        {
            manager = DayNightManager.Instance;
            if (EditorApplication.isPlaying && manager != null && GameManager.Instance != null) return true;
            Debug.Log("[Ashes Flow] Enter Play Mode in a scene with the day/night flow first (Ashes > Setup > Phase 8 Day Night Flow).");
            return false;
        }

        private static void Log()
        {
            ChapterFlow flow = GameManager.Instance.Flow;
            Debug.Log("[Ashes Flow] Now: Chapter " + flow.Chapter + " · " + flow.Phase + " · goal \"" + flow.GoalLine() + "\"");
        }
    }
}
