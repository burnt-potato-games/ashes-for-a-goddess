// AI-assisted: Codex, 20.12.2026, persist Zafir greeting. Reviewed by pending.
// AI-assisted: Claude Code, 22.11.2026, persistent game state: chapter flow, checkpoint save at chapter start, New Game / Continue / restart (Phase 8; ClueJournal kept in the save state, saved on each new clue: Phase 9, 23.11.2026; spent day conversations: Phase 9 fix, 23.11.2026; editor Start Fresh On Play, chapter intro: Phase 9 playtest fix, 23.11.2026; load progress for the loading ritual: Phase 15, 04.12.2026). Reviewed by: pending.
using System;
using System.Collections;
using System.Collections.Generic;
using Ashes.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashes.Core
{
    /// <summary>How the game starts when a scene is played directly in the editor.</summary>
    public enum StartMode
    {
        /// <summary>Wait for the title screen (New Game / Continue).</summary>
        WaitForTitle,

        /// <summary>Continue from the checkpoint if there is one, else a new game (play Palace directly).</summary>
        ContinueOrNewGame,

        /// <summary>Always start Chapter 1 (the old save is kept until the first checkpoint).</summary>
        NewGame,
    }

    /// <summary>
    /// The persistent object (P_GameManager, DontDestroyOnLoad). Owns the ChapterFlow and the save data;
    /// writes the checkpoint at the start of every chapter. DayNightManager in the Palace scene shows the flow.
    /// Values, clues and memories are added to State by their systems (Phase 9 ClueJournal, NPCBrain).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private StartMode _startMode = StartMode.ContinueOrNewGame;

        [Tooltip("Chapter for a new game (1 normally; another number to test a later chapter).")]
        [SerializeField, Range(1, 7)] private int _newGameChapter = 1;

        [Tooltip("Write the checkpoint at each chapter start (off for throwaway tests).")]
        [SerializeField] private bool _saveCheckpoints = true;

        [Tooltip("SO_Clues: the clues the Rumor Journal accepts.")]
        [SerializeField] private ClueTable _clues;

        [Tooltip("Chapter facts until SO_Chapters exists; empty = the defaults from level-design.md.")]
        [SerializeField] private List<ChapterInfo> _chapters = new List<ChapterInfo>();

        private SaveSystem _saveSystem;
        private string _saveFolder;

        /// <summary>The one GameManager; null before the first scene with P_GameManager loaded.</summary>
        public static GameManager Instance { get; private set; }

        public ChapterFlow Flow { get; private set; }

        /// <summary>The Rumor Journal's clues (saved in State.FoundClues).</summary>
        public ClueJournal Journal { get; } = new ClueJournal();

        /// <summary>The live state of this run; copied into the checkpoint at each chapter start.</summary>
        public AshesSaveData State { get; private set; } = new AshesSaveData();

        /// <summary>The state as it was at the last chapter start (restored on Caught).</summary>
        public AshesSaveData Checkpoint { get; private set; }

        public SaveSystem Saves => _saveSystem ??= new SaveSystem(string.IsNullOrEmpty(_saveFolder) ? Application.persistentDataPath : _saveFolder);

        /// <summary>How the game starts in Start (set before the first frame, e.g. by Play Mode tests).</summary>
        public StartMode Mode
        {
            get => _startMode;
            set => _startMode = value;
        }

        /// <summary>
        /// Editor only (set by the Ashes > Debug > Flow > Start Fresh On Play menu from EditorPrefs): a level played
        /// directly starts a new game instead of continuing the save. Ignored in builds.
        /// </summary>
        public static bool StartFreshInEditor { get; set; }

        /// <summary>Tests: write the save into another folder instead of Application.persistentDataPath.</summary>
        public void UseSaveFolder(string folder)
        {
            _saveFolder = folder;
            _saveSystem = null;
        }

        public bool HasSave => Saves.HasSave;

        /// <summary>New game or Continue started (the Palace scene can now show the chapter).</summary>
        public event Action GameStarted;

        /// <summary>A checkpoint was written for this chapter.</summary>
        public event Action<int> CheckpointSaved;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (transform.parent == null) DontDestroyOnLoad(gameObject);
            Flow = new ChapterFlow(_chapters.Count > 0 ? _chapters : null);
            Flow.ChapterStarted += OnChapterStarted;
            Flow.Finished += OnFinished;
            if (_clues != null) Journal.SetCatalog(_clues.Rows);
            Journal.ClueAdded += OnClueAdded;
        }

        private void Start()
        {
            if (Flow.IsRunning) return;
            switch (_startMode)
            {
                case StartMode.ContinueOrNewGame:
                    // Editor only: Ashes > Debug > Flow > Start Fresh On Play (on by default) starts every Play at the
                    // Chapter 1 morning, so a tester is not stuck in yesterday's save. Builds and the Title's Continue are unchanged.
                    if (Application.isEditor && StartFreshInEditor)
                    {
                        Debug.Log("[Ashes Save] Start Fresh On Play is on: new game (the save is ignored and overwritten).");
                        NewGame();
                    }
                    else if (!Continue()) NewGame();
                    break;
                case StartMode.NewGame:
                    NewGame();
                    break;
            }
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Flow.ChapterStarted -= OnChapterStarted;
            Flow.Finished -= OnFinished;
            Journal.ClueAdded -= OnClueAdded;
            Instance = null;
        }

        /// <summary>Title screen: New Game. Starts the first chapter with an empty state.</summary>
        public void NewGame()
        {
            State = new AshesSaveData();
            Journal.Load(State.FoundClues);
            Flow.StartChapter(_newGameChapter);
            GameStarted?.Invoke();
        }

        /// <summary>Title screen: Continue. Returns false when there is no readable save.</summary>
        public bool Continue()
        {
            if (!Saves.TryLoad(out AshesSaveData data))
            {
                if (Saves.HasSave) Debug.LogWarning("[Ashes Save] " + Saves.LastError);
                return false;
            }
            State = data;
            Journal.Load(State.FoundClues);
            if (data.Chapter > Flow.LastChapter)
            {
                Debug.Log("[Ashes Save] The save is after the last chapter (Epilogue); starting Chapter " + Flow.LastChapter + " again.");
                State.Chapter = Flow.LastChapter;
            }
            Flow.StartChapter(State.Chapter);
            GameStarted?.Invoke();
            return true;
        }

        /// <summary>
        /// Title screen: loads the scene (the Palace), then Continue (or New Game when there is no save).
        /// Runs on this persistent object, so it survives the title scene being unloaded; the chapter starts
        /// after the load, so the scene's DayNightManager hears ChapterStarted.
        /// </summary>
        public void StartInScene(string sceneName, bool continueGame)
        {
            StartCoroutine(LoadThenStart(sceneName, continueGame));
        }

        private IEnumerator LoadThenStart(string sceneName, bool continueGame)
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(sceneName);
            IsLoading = true;
            LoadProgress = 0f;
            while (load != null && !load.isDone)
            {
                LoadProgress = Mathf.Clamp01(load.progress / 0.9f); // Unity reports 0.9 when the load itself is done
                yield return null;
            }
            LoadProgress = 1f;
            IsLoading = false;
            if (!continueGame || !Continue()) NewGame();
        }

        /// <summary>True while StartInScene loads its scene (the Celestial loading ritual shows the progress).</summary>
        public bool IsLoading { get; private set; }

        /// <summary>0..1 progress of the StartInScene load.</summary>
        public float LoadProgress { get; private set; }

        /// <summary>Caught or a failed tail: back to this chapter's checkpoint with the state it had then.</summary>
        public void RestartChapter()
        {
            if (Checkpoint != null) State = Checkpoint.Clone();
            Journal.Load(State.FoundClues);
            Flow.RestartChapter();
        }

        /// <summary>Changes a saved value (e.g. Vashir's favor after the dance), kept in 0..100; returns the new value.</summary>
        public int AddValue(string character, string value, int delta)
        {
            if (!State.Values.TryGetValue(character, out Dictionary<string, int> values))
            {
                values = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                State.Values[character] = values;
            }
            values.TryGetValue(value, out int current);
            current = Mathf.Clamp(current + delta, 0, 100);
            values[value] = current;
            return current;
        }

        /// <summary>The state right after the night's dance (Merve 24.11: caught at night must not bring the day back).</summary>
        public AshesSaveData NightCheckpoint { get; private set; }

        /// <summary>Taken when the dance is over (KeyScene starts); cleared at each chapter start.</summary>
        public void TakeNightCheckpoint() => NightCheckpoint = State.Clone();

        /// <summary>Caught after the dance: back to the state just after it (the phase stays). False = no night checkpoint.</summary>
        public bool RestoreNightCheckpoint()
        {
            if (NightCheckpoint == null || !Flow.IsRunning || Flow.Phase != DayPhase.KeyScene) return false;
            State = NightCheckpoint.Clone();
            Journal.Load(State.FoundClues);
            return true;
        }

        /// <summary>Removes the save file (debug menu).</summary>
        public void DeleteSave()
        {
            Saves.Delete();
            Debug.Log("[Ashes Save] Save deleted: " + Saves.FilePath);
        }

        /// <summary>Gives the journal the clue table when the scene has one and the prefab has none.</summary>
        public void UseClues(ClueTable clues)
        {
            if (clues != null && !Journal.HasCatalog) Journal.SetCatalog(clues.Rows);
        }

        /// <summary>Adds a clue found in the current chapter; holder = the character who gave it (talk clues).</summary>
        public ClueAddResult AddClue(string id, string holder = null)
        {
            return Journal.TryAdd(id, Flow.IsRunning ? Flow.Chapter : ChapterDefaults.FirstChapter, holder);
        }

        /// <summary>True when this day conversation was already held (it gives its repeat line instead).</summary>
        public bool IsSceneSpent(string sceneId) => State.SpentScenes != null && State.SpentScenes.Contains(sceneId);

        /// <summary>A day conversation was held (at least one turn); saved, so Continue keeps it. Caught restores the checkpoint.</summary>
        public void MarkSceneSpent(string sceneId)
        {
            if (string.IsNullOrEmpty(sceneId)) return;
            if (State.SpentScenes == null) State.SpentScenes = new List<string>();
            if (State.SpentScenes.Contains(sceneId)) return;
            State.SpentScenes.Add(sceneId);
            if (_saveCheckpoints && Flow.IsRunning) TrySave();
        }

        /// <summary>
        /// True by day while the chapter's intro conversation has not been held yet (Chapter 1: meet Nura first).
        /// The goal line shows the intro goal, and the other characters keep their clue questions back.
        /// </summary>
        public bool IntroPending => Flow != null && Flow.IsRunning && Flow.Phase == DayPhase.Day && Flow.Info.HasIntro && !HasFlag(Flow.Info.IntroFlag);

        /// <summary>The intro conversation closed: the chapter question opens (goal line, toast, clue questions).</summary>
        public event Action<ChapterInfo> IntroCompleted;

        /// <summary>Ends the intro (saved as a story flag, so Continue keeps it; New Game and Caught bring it back).</summary>
        public void CompleteIntro()
        {
            if (!IntroPending) return;
            ChapterInfo info = Flow.Info;
            SetFlag(info.IntroFlag);
            if (_saveCheckpoints) TrySave();
            Debug.Log("[Ashes Flow] Intro done: Chapter " + info.Number + " question \"" + info.Question + "\"");
            IntroCompleted?.Invoke(info);
        }

        public bool HasFlag(string flag) => State.StoryFlags.Contains(flag);

        // AI-assisted: Codex, 21.12.2026, send Zafir back inside after the gate meeting. Reviewer pending.
        public event Action FirstMeetingCompleted;

        public bool ZafirUnknown => IntroPending && Flow.Chapter == 1 && !HasFlag(QuestRules.MetZafir);

        public void CompleteFirstMeeting()
        {
            if (!ZafirUnknown) return;
            SetFlag(QuestRules.AtPalace);
            SetFlag(QuestRules.MetZafir);
            if (_saveCheckpoints) TrySave();
            FirstMeetingCompleted?.Invoke();
        }

        public void SetFlag(string flag)
        {
            if (!string.IsNullOrEmpty(flag) && !State.StoryFlags.Contains(flag)) State.StoryFlags.Add(flag);
        }

        private void OnChapterStarted(ChapterInfo info)
        {
            State.Chapter = info.Number;
            Checkpoint = State.Clone();
            NightCheckpoint = null;
            if (!_saveCheckpoints) return;
            if (TrySave())
            {
                Debug.Log("[Ashes Save] Checkpoint: Chapter " + info.Number + " → " + Saves.FilePath);
                CheckpointSaved?.Invoke(info.Number);
            }
        }

        private bool TrySave()
        {
            try
            {
                Saves.Save(State);
                return true;
            }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("[Ashes Save] Could not write the save: " + e.Message);
                return false;
            }
        }

        private void OnClueAdded(ClueData clue)
        {
            if (!State.FoundClues.Contains(clue.Id)) State.FoundClues.Add(clue.Id);
            // Continue keeps the clues found today; Caught still goes back to the morning checkpoint (in memory).
            if (_saveCheckpoints && Flow.IsRunning) TrySave();
            Debug.Log("[Ashes Clue] " + clue.Id + " (" + Journal.CountIn(clue.Chapter) + " found in Chapter " + clue.Chapter + ")");
        }

        private void OnFinished()
        {
            State.Chapter = ChapterDefaults.Epilogue;
            if (_saveCheckpoints) Saves.Save(State);
            Debug.Log("[Ashes Flow] Chapter " + Flow.LastChapter + " finished: the Epilogue comes next.");
        }
    }
}
