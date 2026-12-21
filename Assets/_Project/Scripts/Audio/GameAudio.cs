// AI-assisted: Claude Code, 11.12.2026, the game's sound player: UI, 2D and 3D sources, named loops, room ambience by day and night, and the game events that play Tuana's sounds (Phase 19 Audio pass, part 1). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, a soft bell for each moon of the Opening and a higher one for the title; the court claps or boos the moment the dance is judged; the cast at their own pitch. Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, voice lines: one fitting take after another instead of one murmur. Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, puts the dancers' room music in place, a sound when the sun rises in the opening, the story videos' cues, and the Music / Sound effects / Voice sliders of the Settings (polish list B1, B2, B4, B8). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, no dance music in the dancers' room any more (Merve 15.12: "i dont like dancers room music remove that please"). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, every voice goes to a group of the Audio Mixer AM_Main and the Settings sliders set the groups (course audio requirement, Merve 15.12 22:24). Reviewed by Merve Özal.
using System.Collections;
using System.Collections.Generic;
using Ashes.Core;
using Ashes.Data;
using Ashes.Gameplay;
using Ashes.Level;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashes.Audio
{
    /// <summary>
    /// Made in code when the game starts (no scene or prefab holds it) and kept across scenes. Plays what Sfx asks for,
    /// and listens to game events that need no change in their own scripts: new clue, hiding, suspicion, restricted
    /// rooms, locked doors, the dance result, chapter end, story videos. Each scene load it gives the scene's buttons
    /// their hover and click sounds, footsteps to Sahra and the walkers, and loops to fountains and fires.
    /// Volume groups (UI, effects, ambience, and Music for the songs that come later) multiply with the master volume
    /// of the Settings screen (AudioListener.volume).
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        // Group volumes (0..1); the master volume is GameSettings.Volume. Music is for the BGM and dance songs (later).
        // UI can go above 1 (Tuana's UI files are mastered quiet): the part above 1 plays the same clip a second time on
        // the same voice in the same frame, which adds up to +6 dB at 2. Merve 11.12: "UI sounds are very low".
        // With the Audio Mixer (AM_Main, 15.12) the sliders set its groups, so here they count only when the mixer is missing.
        public static float UiVolume => 1.8f * AudioMixing.Slider(GameSettings.Effects);
        public static float SfxVolume => AudioMixing.Slider(GameSettings.Effects);
        public static float AmbienceVolume => 0.35f * AudioMixing.Slider(GameSettings.Effects);
        public static float MusicVolume => 0.8f * AudioMixing.Slider(GameSettings.Music);
        public static float VoiceVolume => AudioMixing.Slider(GameSettings.Voice); // The Settings sliders (Merve 14.12) scale each group.

        private const int UiVoices = 4, SfxVoices = 8, WorldVoices = 10;
        private const float AmbienceCheckSeconds = 1f, AmbienceFadeSeconds = 2f;
        private const float RoomRadius = 30f;

        private static GameAudio _instance;
        private static bool _quitting;

        private readonly List<AudioSource> _ui = new List<AudioSource>();
        private readonly List<AudioSource> _sfx = new List<AudioSource>();
        private readonly List<AudioSource> _world = new List<AudioSource>();
        private readonly Dictionary<string, AudioSource> _loops = new Dictionary<string, AudioSource>();
        private AudioSource _ambA, _ambB;
        private string _ambienceId;
        private float _ambienceDuck = 1f;
        private int _nextUi, _nextSfx, _nextWorld;

        private GameManager _game;
        private ChapterFlow _flow;
        private MusicDirector _music;

        /// <summary>The music (title, palace, stealth, Vashir, journal, ghost palace).</summary>
        public MusicDirector Music => _music;
        private CelestialMotion _motion;
        private PlayerMovement _player;
        private MapLocation[] _markers = new MapLocation[0];
        private float _lastSuspicion;
        private float _suspicionSoundAt;

        /// <summary>The player, made on first use (null while the game is quitting).</summary>
        public static GameAudio Get()
        {
            if (_instance != null || _quitting || !Application.isPlaying) return _instance;
            var go = new GameObject("GameAudio");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<GameAudio>();
            return _instance;
        }

        /// <summary>The player if it exists (never makes one).</summary>
        public static GameAudio Find() => _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            _quitting = false;
            SoundBank.Clear();
            Get();
        }

        private void Awake()
        {
            for (int i = 0; i < UiVoices; i++) _ui.Add(NewSource("UI", true, false));
            for (int i = 0; i < SfxVoices; i++) _sfx.Add(NewSource("Sfx", false, false));
            for (int i = 0; i < WorldVoices; i++) _world.Add(NewSource("World", false, true));
            _ambA = NewSource("AmbienceA", false, false);
            _ambB = NewSource("AmbienceB", false, false);
            _ambA.loop = _ambB.loop = true;
            _ambA.priority = _ambB.priority = 64;
            // Unity plays 32 voices at once and silences the lowest priority first: the steps and the UI must never be the
            // ones cut (Merve 11.12: "steps feel clipped"); the many fountain and fire loops give way first.
            foreach (AudioSource s in _ui) s.priority = 16;
            foreach (AudioSource s in _sfx) s.priority = 24;
            foreach (AudioSource s in _world) s.priority = 48;
            _music = gameObject.AddComponent<MusicDirector>();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            HidingSpot.HiddenChanged += OnHiddenChanged;
            SuspicionMeter.Changed += OnSuspicion;
            SuspicionMeter.Caught += OnCaught;
            SuspicionMeter.WatchedChanged += OnWatched;
            RestrictedZone.TrespassChanged += OnTrespass;
            DanceMinigame.Judged += OnDanceJudged;
            StoryVideo.Started += OnVideoStarted;
            StoryVideo.Ended += OnVideoEnded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            HidingSpot.HiddenChanged -= OnHiddenChanged;
            SuspicionMeter.Changed -= OnSuspicion;
            SuspicionMeter.Caught -= OnCaught;
            SuspicionMeter.WatchedChanged -= OnWatched;
            RestrictedZone.TrespassChanged -= OnTrespass;
            DanceMinigame.Judged -= OnDanceJudged;
            StoryVideo.Started -= OnVideoStarted;
            StoryVideo.Ended -= OnVideoEnded;
            Unwatch();
        }

        private void Start()
        {
            // The Settings sliders onto the mixer's groups, now and whenever they move; and any source nobody routed.
            ApplyMix();
            GameSettings.Changed += ApplyMix;
            StartCoroutine(RouteLeftovers());
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
            StartCoroutine(AmbienceLoop());
        }

        private void OnApplicationQuit() => _quitting = true;

        private void OnDestroy()
        {
            GameSettings.Changed -= ApplyMix;
            if (_instance == this) _instance = null;
        }

        private static void ApplyMix() => AudioMixing.ApplySettings(GameSettings.Music, GameSettings.Effects, GameSettings.Voice);

        // Sources from the scene, prefabs and other scripts (decor loops, bells, the dance music) join a mixer group too.
        private static IEnumerator RouteLeftovers()
        {
            var wait = new WaitForSecondsRealtime(2f);
            while (true)
            {
                AudioMixing.RouteAll();
                yield return wait;
            }
        }

        // ------------------------------------------------------------------ playing

        private AudioSource NewSource(string label, bool ui, bool world)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.ignoreListenerPause = ui;
            AudioMixing.Route(s, label == "Voice" ? MixGroup.Voice : label.StartsWith("Ambience") ? MixGroup.Ambience : ui ? MixGroup.UI : label.StartsWith("Loop ") ? MixGroup.Ambience : MixGroup.SFX);
            s.spatialBlend = world ? 1f : 0f;
            if (world)
            {
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 2f;
                s.maxDistance = 25f;
                s.dopplerLevel = 0f;
            }
            return s;
        }

        // Carpet steps (Merve 11.12: "muffle step sounds so it's like carpet"): Tuana's sand steps through a low-pass
        // filter, on their own voices so nothing else gets muffled. A few 2D voices for Sahra, a few 3D for the others.
        private const float CarpetCutoff = 700f;
        private readonly List<AudioSource> _carpet2D = new List<AudioSource>(), _carpet3D = new List<AudioSource>();
        private int _nextCarpet2D, _nextCarpet3D;

        public void PlayMuffled(string id, Vector3? position, float volume)
        {
            AudioClip clip = SoundBank.Pick(id);
            if (clip == null) return;
            bool world = position != null;
            List<AudioSource> pool = world ? _carpet3D : _carpet2D;
            if (pool.Count == 0)
            {
                for (int i = 0; i < 3; i++)
                {
                    AudioSource voice = NewSource(world ? "Carpet 3D" : "Carpet 2D", false, world);
                    voice.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = CarpetCutoff;
                    pool.Add(voice);
                }
            }
            AudioSource s = world ? Next(pool, ref _nextCarpet3D) : Next(pool, ref _nextCarpet2D);
            if (world) s.transform.position = position.Value;
            s.pitch = Random.Range(0.9f, 0.98f); // a little lower: softer, heavier
            s.PlayOneShot(clip, Mathf.Clamp01(volume * SfxVolume));
        }

        private static AudioSource Next(List<AudioSource> pool, ref int next)
        {
            for (int i = 0; i < pool.Count; i++)
            {
                AudioSource s = pool[(next + i) % pool.Count];
                if (!s.isPlaying) { next = (next + i + 1) % pool.Count; return s; }
            }
            AudioSource oldest = pool[next];
            next = (next + 1) % pool.Count;
            return oldest;
        }

        public void PlayUi(string id, float volume, float pitch = 1f)
        {
            AudioClip clip = SoundBank.Pick(id);
            if (clip == null) return;
            AudioSource s = Next(_ui, ref _nextUi);
            s.pitch = pitch;
            float v = volume * UiVolume;
            s.PlayOneShot(clip, Mathf.Clamp01(v));
            if (v > 1f) s.PlayOneShot(clip, Mathf.Clamp01(v - 1f));
        }

        public void Play2D(string id, float volume)
        {
            AudioClip clip = SoundBank.Pick(id);
            if (clip == null) return;
            AudioSource s = Next(_sfx, ref _nextSfx);
            s.pitch = Random.Range(0.97f, 1.03f);
            s.PlayOneShot(clip, Mathf.Clamp01(volume * SfxVolume));
        }

        public void PlayAt(string id, Vector3 position, float volume)
        {
            AudioClip clip = SoundBank.Pick(id);
            if (clip == null) return;
            AudioSource s = Next(_world, ref _nextWorld);
            s.transform.position = position;
            s.pitch = Random.Range(0.95f, 1.05f);
            s.PlayOneShot(clip, Mathf.Clamp01(volume * SfxVolume));
        }

        public void StartLoop(string key, string id, bool ui, float volume)
        {
            if (_loops.TryGetValue(key, out AudioSource playing) && playing != null && playing.isPlaying) return;
            AudioClip clip = SoundBank.Pick(id);
            if (clip == null) return;
            if (playing == null)
            {
                playing = NewSource("Loop " + key, ui, false);
                playing.loop = true;
                _loops[key] = playing;
            }
            playing.clip = clip;
            playing.volume = Mathf.Clamp01(volume * (ui ? Mathf.Min(1f, UiVolume) : SfxVolume));
            playing.Play();
        }

        // ------------------------------------------------------------------ a character's murmur under a line

        private AudioSource _voice;
        private Coroutine _murmur;
        private float _murmurUntil;
        private string _voiceId, _person;

        /// <summary>
        /// Keeps one person murmuring for at least `seconds` more (calling it again while the words stream keeps it
        /// going). Merve 11.12: the murmur must stay one person: every person gets one fixed take of their voice set
        /// and a fixed pitch, both picked from their name, and only that take repeats (from a different point each time).
        /// Plays while paused, like the UI.
        /// </summary>
        public void Murmur(string voiceId, string person, float seconds)
        {
            if (_murmur != null && person != _person)
            {
                // A new speaker: the old one stops first.
                StopCoroutine(_murmur);
                _murmur = null;
                if (_voice != null) _voice.Stop();
                _murmurUntil = 0f;
            }
            _voiceId = voiceId;
            _person = person ?? "";
            _murmurUntil = Mathf.Max(_murmurUntil, Time.unscaledTime + seconds);
            if (_murmur == null) _murmur = StartCoroutine(MurmurRoutine());
        }

        public void StopMurmur() => _murmurUntil = 0f;

        private IEnumerator MurmurRoutine()
        {
            if (_voice == null) { _voice = NewSource("Voice", true, false); _voice.priority = 20; }
            AudioClip[] takes = SoundBank.Variants(_voiceId);
            if (takes.Length == 0) { _murmur = null; yield break; }
            if (SoundBank.IsRemade(_voiceId)) { yield return SpeakLines(takes); _murmur = null; yield break; }
            int seed = AudioRules.StableHash(_person);
            AudioClip clip = takes[seed % takes.Length];
            _voice.clip = clip; if (_voiceLevel != null) _voiceLevel.Gain = 1f;
            _voice.pitch = AudioRules.VoicePitch(_person);
            _voice.volume = VoiceVolume;
            bool first = true;
            while (Time.unscaledTime < _murmurUntil)
            {
                _voice.time = first ? 0f : Random.Range(0f, clip.length * 0.5f);
                first = false;
                _voice.Play();
                while (_voice.isPlaying && Time.unscaledTime < _murmurUntil) yield return null;
            }
            for (float from = _voice.volume, t = 0f; _voice.isPlaying && t < 0.3f; t += Time.unscaledDeltaTime)
            {
                _voice.volume = Mathf.Lerp(from, 0f, t / 0.3f);
                yield return null;
            }
            _voice.Stop();
            _murmur = null;
        }

        private VoiceLevel _voiceLevel;
        private readonly Dictionary<string, List<string>> _usedLines = new Dictionary<string, List<string>>(); // per voice, also when a passer-by borrows it

        // Merve 11.12: her recordings as voice lines, "fast or slow according to speech". One take after another with a
        // breath between, each chosen and paced to fit the time left; the last one fades when the line is over.
        private IEnumerator SpeakLines(AudioClip[] takes)
        {
            var names = new string[takes.Length];
            if (!_usedLines.TryGetValue(_voiceId, out List<string> used)) _usedLines[_voiceId] = used = new List<string>();
            var lengths = new float[takes.Length];
            for (int i = 0; i < takes.Length; i++) { lengths[i] = takes[i].length; names[i] = takes[i].name; }
            bool first = true;
            while (_murmurUntil - Time.unscaledTime > (first ? 0f : 0.7f))
            {
                float left = _murmurUntil - Time.unscaledTime;
                int take = AudioRules.NextTake(names, lengths, left, used, Random.value);
                _voice.clip = takes[take];
                _voice.time = 0f;
                _voice.pitch = AudioRules.LinePitch(_person, AudioRules.IsFemale(_person));
                _voice.volume = VoiceVolume;
                if (_voiceLevel == null) _voiceLevel = _voice.gameObject.AddComponent<VoiceLevel>();
                _voiceLevel.Gain = Mathf.Pow(10f, AudioRules.VoiceGainDb(_voiceId.Replace("S_Voice_", "")) / 20f);
                _voice.Play();
                first = false;
                while (_voice.isPlaying && Time.unscaledTime < _murmurUntil) yield return null;
                if (_voice.isPlaying) break;
                for (float t = Random.Range(0.12f, 0.3f); t > 0f; t -= Time.unscaledDeltaTime) yield return null;
            }
            for (float from = _voice.volume, t = 0f; _voice.isPlaying && t < 0.35f; t += Time.unscaledDeltaTime)
            {
                _voice.volume = Mathf.Lerp(from, 0f, t / 0.35f);
                yield return null;
            }
            _voice.Stop();
        }

        public void StopLoop(string key)
        {
            if (_loops.TryGetValue(key, out AudioSource s) && s != null && s.isPlaying) StartCoroutine(FadeOut(s, 0.25f));
        }

        private static IEnumerator FadeOut(AudioSource s, float seconds)
        {
            float from = s.volume;
            for (float t = 0f; t < seconds && s != null; t += Time.unscaledDeltaTime)
            {
                s.volume = Mathf.Lerp(from, 0f, t / seconds);
                yield return null;
            }
            if (s != null) s.Stop();
        }

        // ------------------------------------------------------------------ scenes

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            // Loops belong to their scene, except the loading ritual's, which runs across the load.
            foreach (KeyValuePair<string, AudioSource> loop in _loops) if (loop.Value != null && loop.Key != "loading") loop.Value.Stop();
            _player = null;
            StartCoroutine(SetUpScene());
        }

        private IEnumerator SetUpScene()
        {
            // Twice: once after Start of the scene's scripts (UI built in code), once a moment later (pins, rim items).
            yield return null;
            DressScene();
            yield return new WaitForSecondsRealtime(1.5f);
            DressScene();
        }

        private void DressScene()
        {
            UISoundHook.AttachAll(null);
            _player = FindFirstObjectByType<PlayerMovement>();
            _markers = FindObjectsByType<MapLocation>(FindObjectsSortMode.None);
            if (_player != null && _player.GetComponent<Footsteps>() == null) _player.gameObject.AddComponent<Footsteps>().SetUp(Footsteps.Walker.Sahra);
            foreach (GuardAI guard in FindObjectsByType<GuardAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (guard.GetComponent<Footsteps>() == null) guard.gameObject.AddComponent<Footsteps>().SetUp(Footsteps.Walker.Guard);
            foreach (TalkableNPC npc in FindObjectsByType<TalkableNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (npc.GetComponent<Footsteps>() == null && npc.GetComponent<GuardAI>() == null)
                    npc.gameObject.AddComponent<Footsteps>().SetUp(AudioRules.IsFemale(npc.CharacterId) ? Footsteps.Walker.Woman : Footsteps.Walker.Man);
            // The other people of the palace (servants, villagers): everyone with acts who has no steps yet.
            foreach (CharacterActs walker in FindObjectsByType<CharacterActs>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (walker.GetComponentInParent<Footsteps>() == null && walker.GetComponentInParent<PlayerMovement>() == null &&
                    walker.GetComponentInParent<TalkableNPC>() == null && walker.GetComponentInParent<GuardAI>() == null)
                    walker.gameObject.AddComponent<Footsteps>().SetUp(AudioRules.IsFemale(walker.name) ? Footsteps.Walker.Woman : Footsteps.Walker.Man);
            foreach (LockedDoor door in FindObjectsByType<LockedDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                door.TriedLocked -= OnTriedLocked;
                door.TriedLocked += OnTriedLocked;
            }
            Footsteps.FindCarpets();
            // A soft tick when something Sahra can use comes into reach (the [E] prompt appears).
            Interactor interactor = FindFirstObjectByType<Interactor>();
            if (interactor != null) { interactor.FocusChanged -= OnFocusChanged; interactor.FocusChanged += OnFocusChanged; }
            // The soul embers hum where they wait (3D loop).
            foreach (SoulEmber ember in FindObjectsByType<SoulEmber>(FindObjectsSortMode.None))
                if (ember.GetComponentInChildren<AudioSource>() == null) WorldLoops.AddLoop(ember.transform, SoundIds.EmberIdle, 0.35f, 8f);
            // Load the sets that must answer at once (steps, the common UI) before they are first needed.
            foreach (string id in new[] { SoundIds.StepSahraStoneWalk, SoundIds.StepSahraStoneRun, SoundIds.StepSahraSandWalk,
                         SoundIds.StepSahraSandRun, SoundIds.StepSahraStairs, SoundIds.AnkletJingle, SoundIds.StepGuardStone,
                         SoundIds.StepGuardWood, SoundIds.GuardArmor, SoundIds.StepFemaleStone, SoundIds.StepFemaleSand,
                         SoundIds.StepFemaleWood, SoundIds.StepMaleStone, SoundIds.StepMaleSand, SoundIds.StepMaleWood,
                         SoundIds.UiHover, SoundIds.UiClick, SoundIds.UiBack })
                SoundBank.Variants(id);
            // The dancers practise in their quarters the whole day: their music plays there (3D), Merve 14.12.
            WorldLoops.Dress();
            Watch();
        }

        // Game manager events (it lives across scenes; the flow may be made again).
        private void Watch()
        {
            GameManager game = GameManager.Instance;
            if (game == _game && (game == null || game.Flow == _flow)) return;
            Unwatch();
            _game = game;
            if (_game == null) return;
            _game.Journal.ClueAdded += OnClueAdded;
            _game.IntroCompleted += OnIntroCompleted;
            _flow = _game.Flow;
            if (_flow != null) _flow.PhaseChanged += OnPhaseChanged;
        }

        private void Unwatch()
        {
            if (_game != null) { _game.Journal.ClueAdded -= OnClueAdded; _game.IntroCompleted -= OnIntroCompleted; }
            if (_flow != null) _flow.PhaseChanged -= OnPhaseChanged;
            _game = null;
            _flow = null;
        }

        // ------------------------------------------------------------------ ambience

        private IEnumerator AmbienceLoop()
        {
            var wait = new WaitForSecondsRealtime(AmbienceCheckSeconds);
            while (true)
            {
                if (_game != GameManager.Instance || (_game != null && _game.Flow != _flow)) Watch();
                if (CelestialMotion.Instance != _motion) WatchMotion();
                // The loading ritual's loop never outlives the ritual (a transition cut short sends no Finished).
                if (_loops.TryGetValue("loading", out AudioSource loading) && loading != null && loading.isPlaying &&
                    (_motion == null || _motion.Current != CelestialClip.LoadingRitual)) StopLoop("loading");
                SetAmbience(CurrentAmbience());
                yield return wait;
            }
        }

        private string CurrentAmbience()
        {
            if (_player == null)
            {
                // Title and other scenes without Sahra: a soft desert wind.
                return SceneManager.GetActiveScene().name == "Title" ? SoundIds.AmbWindSoft : null;
            }
            GameManager game = GameManager.Instance;
            bool running = game != null && game.Flow != null && game.Flow.IsRunning;
            int chapter = running ? game.Flow.Chapter : 0;
            bool night = running && AudioRules.IsNight(game.Flow.Phase);
            Vector3 at = _player.transform.position;
            bool inPalace = Inside(at, PalaceMapView.InsetArea);
            return AudioRules.AmbienceFor(RoomAt(at), inPalace, night, chapter);
        }

        private static bool Inside(Vector3 p, Rect area) => p.x >= area.xMin && p.x <= area.xMax && p.z >= area.yMin && p.z <= area.yMax;

        /// <summary>The nearest MapLocation marker's room, else the nearest known place of the palace map.</summary>
        private RoomId? RoomAt(Vector3 at)
        {
            RoomId? best = null;
            float bestDistance = RoomRadius;
            foreach (MapLocation m in _markers)
            {
                if (m == null) continue;
                float d = Vector3.Distance(m.transform.position, at);
                if (d < bestDistance) { bestDistance = d; best = m.Room; }
            }
            if (best != null) return best;
            foreach (KeyValuePair<MapPlace, RoomId> pair in PlaceRooms)
            {
                Vector3? where = PalaceMapView.WorldOf(pair.Key);
                if (where == null) continue;
                Vector3 d = where.Value - at;
                d.y = 0f;
                if (d.magnitude < bestDistance) { bestDistance = d.magnitude; best = pair.Value; }
            }
            return best;
        }

        private static readonly Dictionary<MapPlace, RoomId> PlaceRooms = new Dictionary<MapPlace, RoomId>
        {
            { MapPlace.ThroneHall, RoomId.ThroneHall },
            { MapPlace.KingsChamber, RoomId.KingsChamber },
            { MapPlace.DancersQuarters, RoomId.DancersQuarters },
            { MapPlace.GardenOfDusk, RoomId.GardenOfDusk },
            { MapPlace.CityGate, RoomId.GuardPost },
        };

        private void SetAmbience(string id)
        {
            float target = AmbienceVolume * _ambienceDuck;
            if (id == _ambienceId)
            {
                _pendingAmbience = null;
                if (_fade == null && _ambA.isPlaying) _ambA.volume = Mathf.MoveTowards(_ambA.volume, target, Mathf.Max(0.05f, target * AmbienceCheckSeconds / AmbienceFadeSeconds));
                return;
            }
            // A new room must hold for two checks (no flapping at a doorway), except the first loop of a scene.
            if (_ambienceId != null && id != _pendingAmbience)
            {
                _pendingAmbience = id;
                return;
            }
            _pendingAmbience = null;
            _ambienceId = id;
            AudioClip clip = string.IsNullOrEmpty(id) ? null : SoundBank.Pick(id);
            // Swap: the old loop fades out on B while the new one fades in on A.
            if (_fade != null) StopCoroutine(_fade);
            AudioSource old = _ambA;
            _ambA = _ambB;
            _ambB = old;
            _fade = StartCoroutine(Crossfade(_ambB, _ambA, clip, target));
        }

        private string _pendingAmbience;
        private Coroutine _fade;

        private IEnumerator Crossfade(AudioSource fadeOut, AudioSource fadeIn, AudioClip clip, float target)
        {
            yield return CrossfadeSteps(fadeOut, fadeIn, clip, target);
            _fade = null;
        }

        private static IEnumerator CrossfadeSteps(AudioSource fadeOut, AudioSource fadeIn, AudioClip clip, float target)
        {
            float outFrom = fadeOut.volume;
            if (clip != null)
            {
                fadeIn.clip = clip;
                fadeIn.volume = 0f;
                fadeIn.time = Random.Range(0f, Mathf.Max(0f, clip.length - 1f));
                fadeIn.Play();
            }
            for (float t = 0f; t < AmbienceFadeSeconds; t += Time.unscaledDeltaTime)
            {
                float k = t / AmbienceFadeSeconds;
                fadeOut.volume = Mathf.Lerp(outFrom, 0f, k);
                if (clip != null) fadeIn.volume = Mathf.Lerp(0f, target, k);
                yield return null;
            }
            fadeOut.Stop();
            if (clip != null) fadeIn.volume = target;
        }

        // ------------------------------------------------------------------ game events

        // The Celestial transitions (Tuana's frame videos have no sound track): each gets its sound; the loading ritual loops.
        private void WatchMotion()
        {
            if (_motion != null) { _motion.Started -= OnMotionStarted; _motion.Finished -= OnMotionFinished; }
            _motion = CelestialMotion.Instance;
            if (_motion != null) { _motion.Started += OnMotionStarted; _motion.Finished += OnMotionFinished; }
        }

        private void OnMotionStarted(CelestialClip clip)
        {
            switch (clip)
            {
                case CelestialClip.Opening: Sfx.Ui(SoundIds.MotionOpening); StartCoroutine(OpeningBells()); break;
                case CelestialClip.Eclipse: Sfx.Ui(SoundIds.MotionEclipse); break;
                case CelestialClip.EmberBurn: Sfx.Ui(SoundIds.MotionEmberBurn); break;
                case CelestialClip.AstrolabeIris: Sfx.Ui(SoundIds.MotionAstrolabeIris); break;
                case CelestialClip.LoadingRitual: Sfx.StartLoop("loading", SoundIds.MotionLoadingLoop, true, 0.8f); break;
            }
        }

        // The notes the eight moons climb, in half tones from the bell's own: the Hijaz scale of the dance songs.
        private static readonly int[] MoonNotes = { 0, 1, 4, 5, 7, 8, 10, 12 };

        // Merve 14.12: "a simple sound for each moon when they show up, then the font comes up and we hear a higher pitched one".
        private IEnumerator OpeningBells()
        {
            int rung = 0;
            bool sun = false;
            while (_motion != null && _motion.Current == CelestialClip.Opening)
            {
                long frame = _motion.Frame;
                // Merve 14.12: after the moons go out and the sun comes, a piano (it was silent there).
                if (!sun && frame >= AudioRules.OpeningSunFrame) { sun = true; Sfx.Ui(SoundIds.SunRise, 0.7f); }
                if (frame >= CelestialMotion.OpeningTitleFrame) { Sfx.Ui(SoundIds.TitleAppear, 0.55f); yield break; }
                int up = CelestialMotion.MoonsUp(frame);
                if (up > rung)
                {
                    rung = up;
                    PlayUi(SoundIds.MoonAppear, 0.4f, Mathf.Pow(2f, MoonNotes[up - 1] / 12f));
                }
                yield return null;
            }
        }

        private void OnMotionFinished(CelestialClip clip)
        {
            if (clip != CelestialClip.LoadingRitual) return;
            Sfx.StopLoop("loading");
            Sfx.Ui(SoundIds.MotionLoadingBurst, 0.8f);
        }

        // The chapter's question appears after its intro (Chapter 1: after meeting Nura).
        private void OnIntroCompleted(ChapterInfo info) => Sfx.Play(SoundIds.QuestionNew, 0.8f);

        private void OnClueAdded(ClueData clue)
        {
            Sfx.Play(clue != null && clue.Source == ClueSource.Eavesdrop ? SoundIds.SecretOverheard : SoundIds.ClueNew);
            // An overheard secret also gets the mysterious motif over the music.
            if (clue != null && clue.Source == ClueSource.Eavesdrop && _music != null) _music.Sting(MusicRules.MysteryMotif);
        }

        private void OnPhaseChanged(DayPhase old, DayPhase phase)
        {
            if (phase == DayPhase.Ending) Sfx.Play(SoundIds.StingerChapterEnd, 0.8f);
        }

        private void OnHiddenChanged(HidingSpot spot, bool hidden)
        {
            Vector3 at = spot != null ? spot.transform.position : Vector3.zero;
            if (spot != null) Sfx.At(hidden ? SoundIds.HideEnter : SoundIds.HideExit, at);
            else Sfx.Play(hidden ? SoundIds.HideEnter : SoundIds.HideExit);
        }

        private void OnSuspicion(float value)
        {
            // A soft rising tone while it climbs (at most every 1.2 s), a release when it is gone.
            if (value > _lastSuspicion + 0.001f && Time.unscaledTime >= _suspicionSoundAt)
            {
                Sfx.Play(SoundIds.SuspicionRise, 0.5f + 0.5f * value);
                _suspicionSoundAt = Time.unscaledTime + 1.2f;
            }
            else if (value <= 0f && _lastSuspicion > 0.05f) Sfx.Play(SoundIds.SuspicionClear, 0.7f);
            _lastSuspicion = value;
        }

        private void OnWatched(bool watched)
        {
            if (!watched) return;
            Sfx.Play(SoundIds.SuspicionWatched, 0.8f);
            GuardAI nearest = NearestGuard();
            if (nearest != null) Sfx.At(SoundIds.GuardNotice, nearest.transform.position + Vector3.up * 1.6f);
        }

        private GuardAI NearestGuard()
        {
            if (_player == null) return null;
            GuardAI best = null;
            float bestDistance = 20f;
            foreach (GuardAI g in FindObjectsByType<GuardAI>(FindObjectsSortMode.None))
            {
                float d = Vector3.Distance(g.transform.position, _player.transform.position);
                if (d < bestDistance) { bestDistance = d; best = g; }
            }
            return best;
        }

        private void OnCaught()
        {
            Sfx.Play(SoundIds.CaughtCue, 0.9f); // Merve 11.12: the cartoony stinger is out; a dark, serious cue instead
            _lastSuspicion = 0f;
        }

        private void OnTrespass(RestrictedZone zone, bool inside)
        {
            if (inside) Sfx.Play(SoundIds.RestrictedEnter, 0.8f);
        }

        private void OnFocusChanged(IInteractable target)
        {
            if (target != null && !ConversationController.AnyOpen) Sfx.Ui(SoundIds.UiHover, 0.35f);
        }

        private void OnTriedLocked(LockedDoor door)
        {
            if (door != null) Sfx.At(SoundIds.DoorLocked, door.transform.position + Vector3.up);
        }

        private void OnDanceJudged(DanceOutcome outcome)
        {
            if (Ashes.Core.GameManager.Instance != null && DanceRules.ForTheKingAlone(Ashes.Core.GameManager.Instance.Flow.Chapter))
            {
                // Merve 14.12: in the King's Chamber nobody else is there; only Vashir says something.
                Murmur(AudioRules.VoiceFor("Vashir", false), "Vashir", outcome == DanceOutcome.Great ? 8f : 4.5f);
                return;
            }
            switch (outcome)
            {
                case DanceOutcome.Great: Sfx.Play(SoundIds.DanceResultGood); break;
                case DanceOutcome.Fine: Sfx.Play(SoundIds.DanceResultMid); break;
                default: Sfx.Play(SoundIds.DanceResultBad); break;
            }
        }

        // The story videos have their own sound (or silence): the ambience steps back while they play.
        private void OnVideoStarted(string clip)
        {
            _ambienceDuck = 0f;
            if (_videoCues != null) StopCoroutine(_videoCues);
            // AI-assisted: Codex, 19.12.2026, avoid replaying effects already in the film. Review pending.
            _videoCues = StoryVideo.HasSoundtrack ? null : StartCoroutine(VideoCues(clip));
        }

        private Coroutine _videoCues;

        // Fallback cues for silent clips only.
        private IEnumerator VideoCues(string clip)
        {
            AudioRules.VideoCue[] cues = AudioRules.VideoCues(clip);
            foreach (AudioRules.VideoCue cue in cues) SoundBank.Variants(cue.Id);
            int next = 0;
            while (next < cues.Length && StoryVideo.Playing)
            {
                double t = StoryVideo.Seconds;
                while (next < cues.Length && t >= cues[next].At)
                {
                    if (t - cues[next].At < 1.5) Sfx.Ui(cues[next].Id, cues[next].Volume); // not a burst of late ones after a stall
                    next++;
                }
                yield return null;
            }
            _videoCues = null;
        }

        private void OnVideoEnded(string clip)
        {
            _ambienceDuck = 1f;
            if (_videoCues != null) { StopCoroutine(_videoCues); _videoCues = null; }
        }
    }
}
