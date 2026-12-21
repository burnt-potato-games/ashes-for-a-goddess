// AI-assisted: Claude Code, 22.11.2026, shows the chapter flow in the Palace: spawns, dressing, restricted rooms, locked doors, nightfall bell and light fade, ending → next chapter (Phase 8; night falls when the journal reaches the required clues: Phase 9, 23.11.2026; intro goal before the chapter question: Phase 9 playtest fix, 23.11.2026). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, Dawn(): the Chapter 7 night lifts into day light at "Rise Again" (polish list C5). Reviewed by: pending.
using System;
using System.Collections;
using System.Collections.Generic;
using Ashes.Dialogue;
using Ashes.Gameplay;
using Ashes.Level;
using Ashes.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashes.Core
{
    /// <summary>
    /// In the Palace scene (and Test). Listens to GameManager.Flow and makes the palace match it:
    /// Sahra to the checkpoint at chapter start, NPCSpawnPoint / ChapterDressing / RestrictedZone / LockedDoor
    /// per chapter and phase, the goal line, the nightfall bell and a smooth day → night light fade, the key
    /// scene's end (ConversationController) → in-engine ending → next chapter. Creates a GameManager when the
    /// scene is played without one.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class DayNightManager : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField] private PlayerMovement _player;

        [Header("Sky")]
        [SerializeField] private Light _sun;

        [Tooltip("Take the day look from the scene as it is when Play starts (keeps the level's own lighting).")]
        [SerializeField] private bool _dayFromScene = true;

        [SerializeField] private LightingPreset _day = LightingPreset.DefaultDay;
        [SerializeField] private LightingPreset _night = LightingPreset.DefaultNight;

        [Tooltip("Volume with the night profile (colour adjustments, vignette); its weight follows the fade.")]
        [SerializeField] private Volume _nightVolume;

        [SerializeField, Min(0f)] private float _fadeSeconds = 4f;

        [Header("Sound")]
        [Tooltip("Bell from the Throne Hall at nightfall (put the AudioSource there so the player can follow it).")]
        [SerializeField] private AudioSource _bell;

        [Header("Placeholders until the cutscenes exist")]
        [Tooltip("How long the in-engine ending lasts before the next chapter card.")]
        [SerializeField, Min(0f)] private float _endingSeconds = 3f;

        private readonly List<NPCSpawnPoint> _spawnPoints = new List<NPCSpawnPoint>();
        private readonly List<ChapterDressing> _dressing = new List<ChapterDressing>();
        private readonly List<RestrictedZone> _zones = new List<RestrictedZone>();
        private readonly List<LockedDoor> _doors = new List<LockedDoor>();
        private Coroutine _fade;
        private Coroutine _ending;
        private Coroutine _nightfallWait;
        private GameManager _game;

        public static DayNightManager Instance { get; private set; }

        public ChapterFlow Flow => _game != null ? _game.Flow : null;

        /// <summary>True while the night fade or the ending runs (placeholder triggers wait).</summary>
        public bool IsBusy => _fade != null || _ending != null;

        /// <summary>Goal line and time tag changed (goal, "Day 1 · Morning" / "Night 1").</summary>
        public event Action<string, string> GoalChanged;

        /// <summary>A chapter started: show its card (UI_ChapterCard).</summary>
        public event Action<ChapterInfo> ChapterCardRequested;

        /// <summary>The phase the palace now shows.</summary>
        public event Action<DayPhase> PhaseShown;

        public string Goal { get; private set; } = "";
        public string TimeTag { get; private set; } = "";

        private void Awake()
        {
            Instance = this;
            if (_player == null) _player = FindAnyObjectByType<PlayerMovement>();
            if (_sun == null) _sun = RenderSettings.sun != null ? RenderSettings.sun : FindDirectionalLight();
            if (_dayFromScene) _day = CaptureScene(_day);
            CollectSceneObjects();
        }

        private void Start()
        {
            _game = GameManager.Instance;
            if (_game == null)
            {
                _game = new GameObject("P_GameManager").AddComponent<GameManager>();
                Debug.Log("[Ashes Flow] No P_GameManager in the scene: made one (Continue or New Game).");
            }
            _game.Flow.ChapterStarted += OnChapterStarted;
            _game.Flow.PhaseChanged += OnPhaseChanged;
            ConversationController.SceneFinished += OnSceneFinished;
            _game.Journal.ClueAdded += OnClueAdded;
            _game.IntroCompleted += OnIntroCompleted;
            if (Application.isPlaying) SceneThrift.Apply();
            if (GetComponent<StoryQuests>() == null) gameObject.AddComponent<StoryQuests>(); // the story steps between the big scenes
            if (GetComponent<PalaceLife>() == null) gameObject.AddComponent<PalaceLife>(); // everyone walks about and does things
            if (_game.Flow.IsRunning) OnChapterStarted(_game.Flow.Info);
            StartCoroutine(FollowPlayerLights());
        }

        // AI-assisted: Codex, 18.12.2026, keep fixture selection stable when only the camera turns. Reviewer: pending.
        private IEnumerator FollowPlayerLights()
        {
            while (true)
            {
                if (_player != null) LanternLights.Follow(this, _player.transform.position);
                yield return null;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            ConversationController.SceneFinished -= OnSceneFinished;
            if (_game == null || _game.Flow == null) return;
            _game.Journal.ClueAdded -= OnClueAdded;
            _game.IntroCompleted -= OnIntroCompleted;
            _game.Flow.ChapterStarted -= OnChapterStarted;
            _game.Flow.PhaseChanged -= OnPhaseChanged;
        }

        /// <summary>"Go to perform": the player ends the day (only once the chapter's required clues are found).</summary>
        public bool GoToPerform()
        {
            return Flow != null && !IsBusy && !NightHeld && Flow.TryNightfall(FoundThisChapter, true);
        }

        /// <summary>Clues found in the current chapter.</summary>
        public int FoundThisChapter => _game != null && Flow != null ? _game.Journal.CountIn(Flow.Chapter) : 0;

        /// <summary>Clues still needed before night can fall (0 when enough).</summary>
        public int CluesMissing => Flow != null ? Math.Max(0, Flow.Info.RequiredClues - FoundThisChapter) : 0;

        /// <summary>A story step of this chapter has to come before the night (QuestRules).</summary>
        public bool NightHeld => _game != null && Flow != null && QuestRules.HoldsNight(Flow.Chapter, _game.HasFlag);

        /// <summary>Debug menu: night falls whatever the clues say.</summary>
        public bool ForceNightfall()
        {
            return Flow != null && !IsBusy && Flow.ForceNightfall();
        }

        /// <summary>ClueJournal (Phase 9) reports the clue count; night falls at the chapter's required count.</summary>
        public bool ReportClues(int foundClues)
        {
            return Flow != null && !IsBusy && !NightHeld && Flow.TryNightfall(foundClues, false);
        }

        /// <summary>Placeholder triggers and the debug menu: the next step of the chapter.</summary>
        public void Advance()
        {
            if (Flow == null) return;
            if (_ending != null)
            {
                StopCoroutine(_ending);
                _ending = null;
                Flow.CompleteEnding();
                return;
            }
            Flow.Advance();
        }

        /// <summary>Finds spawn points, dressing, zones and doors again (after the level was changed at runtime).</summary>
        public void CollectSceneObjects()
        {
            Collect(_spawnPoints);
            Collect(_dressing);
            Collect(_zones);
            Collect(_doors);
        }

        private void OnChapterStarted(ChapterInfo info)
        {
            StopRunning();
            ApplyLighting(info.FirstPhase == DayPhase.Day ? _day : _night);
            PlacePlayer(info.Number);
            ApplyWorld(info.Number, info.FirstPhase);
            ChapterCardRequested?.Invoke(info);
            Debug.Log("[Ashes Flow] " + info.Heading + " · " + info.FirstPhase);
            // The chapter's morning moment (Chapter 4: the anklet and Zafir's letter), after the card.
            if (_game != null && !string.IsNullOrEmpty(info.StartFlag)) _game.SetFlag(info.StartFlag);
            if (!string.IsNullOrEmpty(info.MorningLines))
                foreach (string line in info.MorningLines.Split('|')) Ashes.UI.ToastView.Show(line.Trim());
        }

        private void OnPhaseChanged(DayPhase old, DayPhase phase)
        {
            ChapterFlow flow = Flow;
            if (flow == null) return;
            ApplyWorld(flow.Chapter, phase);
            if (old == DayPhase.Day && phase != DayPhase.Day)
            {
                Ashes.Audio.Sfx.PlayOn(_bell, Ashes.Audio.SoundIds.BellNightfall); // Tuana's nightfall bell (the bell's own clip wins when it has one)
                if (_fade != null) StopCoroutine(_fade);
                _fade = StartCoroutine(FadeToNight());
            }
            if (phase == DayPhase.Ending)
            {
                if (_ending != null) StopCoroutine(_ending);
                _ending = StartCoroutine(PlayEnding());
            }
            if (old != phase) Debug.Log("[Ashes Flow] Chapter " + flow.Chapter + ": " + old + " → " + phase);
        }

        // The intro conversation closed: the goal line switches from the intro goal to the chapter question.
        private void OnIntroCompleted(ChapterInfo info)
        {
            ChapterFlow flow = Flow;
            if (flow == null) return;
            Goal = CurrentGoal(flow);
            TimeTag = flow.TimeTag();
            GoalChanged?.Invoke(Goal, TimeTag);
        }

        private string _goalOverride;

        private string CurrentGoal(ChapterFlow flow)
        {
            if (!string.IsNullOrEmpty(_goalOverride)) return _goalOverride;
            bool intro = _game != null && _game.IntroPending;
            string goal = flow.GoalLine(intro);
            // By day the goal says how far along she is.
            int needed = flow.Info.RequiredClues;
            return flow.Phase == DayPhase.Day && needed > 0 && !(intro && flow.Info.HasIntro) ? goal + " (" + Math.Min(FoundThisChapter, needed) + " / " + needed + " clues)" : goal;
        }

        /// <summary>
        /// A story step's goal line in front of the phase's own (Chapter 2: "Check where you hid the knife.");
        /// null or empty goes back to the phase goal. Cleared when the phase changes.
        /// </summary>
        public void SetGoalOverride(string goal)
        {
            _goalOverride = goal;
            ChapterFlow flow = Flow;
            if (flow == null) return;
            Goal = CurrentGoal(flow);
            GoalChanged?.Invoke(Goal, TimeTag);
        }

        // Night falls by itself at the required count, after the conversation that gave the clue is closed.
        private void OnClueAdded(Ashes.Data.ClueData clue)
        {
            if (Flow != null && string.IsNullOrEmpty(_goalOverride)) SetGoalOverride(null); // the clue count in the goal
            if (Flow != null && Flow.Phase == DayPhase.Day && clue != null && clue.Chapter == Flow.Chapter && FoundThisChapter == Flow.Info.RequiredClues)
                StartCoroutine(SayEnough(QuestRules.EnoughClues(Flow.Chapter)));
            NightfallIfReady();
        }

        // Sahra's own words once she knows enough: what she will do next and why.
        private static IEnumerator SayEnough(string line)
        {
            while (ConversationController.AnyOpen) yield return null;
            yield return new WaitForSeconds(1f);
            Ashes.UI.SpeechView.Say(line);
        }

        /// <summary>Night falls when the clues and the chapter's story steps are done (asked after each of them).</summary>
        public void NightfallIfReady()
        {
            if (_nightfallWait == null && Flow != null && Flow.Phase == DayPhase.Day && CluesMissing == 0 && Flow.Info.RequiredClues > 0 && !NightHeld)
            {
                _nightfallWait = StartCoroutine(NightfallWhenFree());
            }
        }

        private IEnumerator NightfallWhenFree()
        {
            while (ConversationController.AnyOpen || IsBusy) yield return null;
            yield return new WaitForSeconds(5f); // let the "New clue" toast be read first
            _nightfallWait = null;
            ReportClues(FoundThisChapter);
        }

        private void OnSceneFinished(string sceneId, SceneOutcome outcome)
        {
            ChapterFlow flow = Flow;
            if (flow == null || !flow.IsRunning) return;
            if (outcome == SceneOutcome.Caught)
            {
                _game.RestartChapter();
                return;
            }
            if (outcome == SceneOutcome.Resolved || outcome == SceneOutcome.ForcedClose)
            {
                flow.CompleteKeyScene(sceneId);
            }
        }

        private IEnumerator FadeToNight()
        {
            for (float time = 0f; time < _fadeSeconds; time += Time.deltaTime)
            {
                ApplyLighting(LightingPreset.Lerp(_day, _night, LightingPreset.Ease(time / _fadeSeconds)));
                yield return null;
            }
            ApplyLighting(_night);
            _fade = null;
        }

        /// <summary>
        /// Chapter 7 "Rise Again" (Merve 14.12: "before we actually see the epilogue the sky will be bright, we will actually see
        /// level lighten up"): the night lifts into the day light over these seconds.
        /// </summary>
        public IEnumerator Dawn(float seconds)
        {
            if (_fade != null) { StopCoroutine(_fade); _fade = null; }
            for (float time = 0f; time < seconds; time += Time.deltaTime)
            {
                ApplyLighting(LightingPreset.Lerp(_night, _day, LightingPreset.Ease(time / seconds)));
                yield return null;
            }
            ApplyLighting(_day);
        }

        private IEnumerator PlayEnding()
        {
            // Sahra reads the closing line and leaves the conversation first.
            while (ConversationController.AnyOpen) yield return null;
            // Placeholder for the in-engine ending (Timeline cutscene later): the chapter's ending line, then the next card.
            ChapterFlow flow = Flow;
            // Chapter 6: several lines ('|'), one after the other.
            string[] lines = flow != null && !string.IsNullOrEmpty(flow.Info.EndingLine) ? flow.Info.EndingLine.Split('|') : new string[0];
            foreach (string line in lines)
            {
                if (Ashes.UI.SpeechRules.IsSpoken(line)) Ashes.UI.SpeechView.Say(line); else Ashes.UI.ToastView.Show(line.Trim());
                if (lines.Length > 1) yield return new WaitForSeconds(3.5f);
            }
            yield return new WaitForSeconds(Mathf.Max(_endingSeconds, 3.5f));
            _ending = null;
            Flow?.CompleteEnding();
        }

        // After Chapter 7 the Epilogue video plays (StoryVideo listens to Flow.Finished).

        private void StopRunning()
        {
            if (_fade != null) StopCoroutine(_fade);
            if (_ending != null) StopCoroutine(_ending);
            if (_nightfallWait != null) StopCoroutine(_nightfallWait);
            _fade = null;
            _ending = null;
            _nightfallWait = null;
        }

        private void PlacePlayer(int chapter)
        {
            if (_player == null) return;
            // A new game opens at the carriage; caught or continued after she found the palace, it's her room again.
            if (_game != null && QuestRules.OnTheRoad(chapter, DayPhase.Day, _game.HasFlag, _game.IntroPending) && Arrival.Place(_player.transform)) return;
            PlayerSpawnPoint spawn = PlayerSpawnPoint.For(chapter);
            if (spawn != null) spawn.Place(_player.transform);
        }

        private readonly List<Coroutine> _walks = new List<Coroutine>();
        private int _worldChapter;
        private DayPhase _worldPhase;

        // Merve 06.12 "Zafir teleports after dances, he should walk". Chapters 1 and 4: his tail walks him (ZafirTail).
        private static bool WalksInView(GameObject character, NPCSpawnPoint point)
        {
            int chapter = GameManager.Instance != null ? GameManager.Instance.Flow.Chapter : 0;
            return chapter != 1 && chapter != 4 && character.activeInHierarchy
                   && character.TryGetComponent(out Ashes.Gameplay.TalkableNPC npc) && npc.CharacterId == "Zafir" && !npc.InConversation
                   && Vector3.Distance(character.transform.position, point.transform.position) > 1.5f;
        }

        // He walks off until the player has lost sight of him for 3 s, then he is at his place.
        private IEnumerator WalkTo(GameObject character, NPCSpawnPoint point)
        {
            Ashes.Gameplay.NpcWalk.Walking.Add(character);
            float lastSeen = Time.time;
            yield return Ashes.Gameplay.NpcWalk.Walk(character.transform, point.transform.position, 2.4f, () =>
            {
                if (Ashes.Gameplay.NpcWalk.VisibleToPlayer(character.transform.position, character.transform)) lastSeen = Time.time;
                return Time.time - lastSeen > 3f;
            }, 45f);
            point.Place();
            Ashes.Gameplay.NpcWalk.Walking.Remove(character);
        }

        private void ApplyWorld(int chapter, DayPhase phase)
        {
            foreach (Coroutine walk in _walks) if (walk != null) StopCoroutine(walk);
            if (_walks.Count > 0) Ashes.Gameplay.NpcWalk.Walking.Clear();
            _walks.Clear();
            bool walks = chapter == _worldChapter && phase > _worldPhase; // the day going on, not a chapter start or a checkpoint
            _worldChapter = chapter;
            _worldPhase = phase;
            var byCharacter = new Dictionary<GameObject, List<NPCSpawnPoint>>();
            foreach (NPCSpawnPoint point in _spawnPoints)
            {
                if (point == null || point.Character == null) continue;
                if (!byCharacter.TryGetValue(point.Character, out List<NPCSpawnPoint> list)) byCharacter[point.Character] = list = new List<NPCSpawnPoint>();
                list.Add(point);
            }
            foreach (KeyValuePair<GameObject, List<NPCSpawnPoint>> pair in byCharacter)
            {
                // Chapter 7 is the ghost palace: nobody is there (level-design §10).
                NPCSpawnPoint best = chapter == Ashes.Gameplay.StealthRules.GhostChapter ? null : ChapterRules.Pick(pair.Value, chapter, phase);
                if (best != null)
                {
                    if (walks && WalksInView(pair.Key, best)) _walks.Add(StartCoroutine(WalkTo(pair.Key, best)));
                    else best.Place();
                }
                else pair.Key.SetActive(false);
            }
            foreach (ChapterDressing item in _dressing) if (item != null) item.Apply(chapter, phase);
            foreach (RestrictedZone zone in _zones) if (zone != null) zone.Apply(chapter, phase);
            foreach (LockedDoor door in _doors) if (door != null) door.Apply(chapter);

            ChapterFlow flow = Flow;
            _goalOverride = null; // a story step's goal lasts until the phase changes
            Goal = flow != null ? CurrentGoal(flow) : "";
            TimeTag = flow != null ? flow.TimeTag() : "";
            GoalChanged?.Invoke(Goal, TimeTag);
            PhaseShown?.Invoke(phase);
        }

        private void ApplyLighting(LightingPreset preset)
        {
            if (_sun != null)
            {
                _sun.color = preset.SunColor;
                _sun.intensity = preset.SunIntensity;
                _sun.transform.rotation = Quaternion.Euler(preset.SunEuler);
            }
            if (RenderSettings.ambientMode == AmbientMode.Skybox)
            {
                RenderSettings.ambientIntensity = preset.AmbientIntensity;
            }
            else
            {
                RenderSettings.ambientSkyColor = preset.AmbientSky;
                RenderSettings.ambientEquatorColor = preset.AmbientEquator;
                RenderSettings.ambientGroundColor = preset.AmbientGround;
                RenderSettings.ambientLight = preset.AmbientSky;
            }
            RenderSettings.fogColor = preset.FogColor;
            if (preset.Skybox != null && RenderSettings.skybox != preset.Skybox)
            {
                RenderSettings.skybox = preset.Skybox;
                DynamicGI.UpdateEnvironment();
            }
            if (_nightVolume != null) _nightVolume.weight = preset.NightVolumeWeight;
            // AI-assisted: Codex, 18.12.2026, fade fixtures with the sky. Reviewer: pending.
            LanternLights.Set(this, preset.NightVolumeWeight);
        }

        private LightingPreset CaptureScene(LightingPreset fallback)
        {
            LightingPreset preset = fallback;
            if (_sun != null)
            {
                preset.SunColor = _sun.color;
                preset.SunIntensity = _sun.intensity;
                preset.SunEuler = _sun.transform.rotation.eulerAngles;
            }
            preset.AmbientSky = RenderSettings.ambientMode == AmbientMode.Flat ? RenderSettings.ambientLight : RenderSettings.ambientSkyColor;
            preset.AmbientEquator = RenderSettings.ambientEquatorColor;
            preset.AmbientGround = RenderSettings.ambientGroundColor;
            preset.AmbientIntensity = RenderSettings.ambientIntensity;
            preset.FogColor = RenderSettings.fogColor;
            preset.Skybox = RenderSettings.skybox;
            preset.NightVolumeWeight = 0f;
            // Merve 06.12: the starry night sky at night (Resources/M_NightSky, the pack's night globe).
            if (_night.Skybox == null) _night.Skybox = Resources.Load<Material>("M_NightSky");
            if (_night.Skybox == null) _night.Skybox = RenderSettings.skybox;
            return preset;
        }

        private static Light FindDirectionalLight()
        {
            foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type == LightType.Directional) return light;
            }
            return null;
        }

        private static void Collect<T>(List<T> list) where T : Component
        {
            list.Clear();
            list.AddRange(FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID));
        }
    }
}
