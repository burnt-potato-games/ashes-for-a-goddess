// AI-assisted: Claude Code, 11.12.2026, the music of the game from Merve's mastered pack (09.12): title, palace day and night, Chapter 4 day, stealth, Vashir, journal, ghost palace; crossfades, ducking, rests between loops (Phase 19 Audio pass, part 2). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, Merve's own tracks (11.12): takes in turn, long tracks overlap themselves instead of stopping, romance, tension, and music under the silent story videos. Reviewed by: pending.
using System.Collections;
using System.Collections.Generic;
using Ashes.Core;
using Ashes.Gameplay;
using Ashes.Level;
using Ashes.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashes.Audio
{
    /// <summary>What the music depends on, read twice a second.</summary>
    public struct MusicState
    {
        public bool Title, Video, Dancing;
        public string VideoClip; // the story video's Resources path
        public int Chapter;
        public bool Night;
        public bool Stealth;
        public string TalkingTo;
        public bool JournalOpen;
    }

    /// <summary>Which track plays when (plain C#, tested in AudioTests).</summary>
    public static class MusicRules
    {
        public const string Folder = "Music/01_Music/";
        public const string Title = Folder + "S_Music_Menu_Alt02";
        public const string PalaceDay = Folder + "S_Music_PalaceDay";
        public const string PalaceDayCh4 = Folder + "S_Music_PalaceDay_Ch4";
        public const string PalaceNight = Folder + "S_Music_PalaceNight";
        public const string Stealth = Folder + "S_Music_Stealth";
        public const string Vashir = Folder + "S_Music_Vashir";
        public const string Journal = Folder + "S_Music_Journal";
        public const string GhostPalace = Folder + "S_Music_GhostPalace_Alt01";
        public const string Romance = Folder + "S_Music_Romance";
        public const string Tension = Folder + "S_Music_Tension_Alt01";
        public const string Prologue = Folder + "S_Music_Prologue";
        public const string Finale = Folder + "S_Music_Finale";
        public const string MysteryMotif = Folder + "S_Music_Lib_MysteriousMotif";

        /// <summary>
        /// The track for this moment, or null for silence. Story videos and the dance have their own sound. Then, most
        /// important first: the title; Vashir's theme while talking to him; the journal's own music while it is open;
        /// stealth while Sahra is suspected, watched or trespassing; the ghost palace in Chapter 7; else the palace by
        /// day (its own variant in Chapter 4) or by night.
        /// </summary>
        public static string Choose(MusicState s)
        {
            // The story videos are silent (StoryVideo): Merve's cutscene music plays under them.
            if (s.Video) return s.VideoClip == StoryVideo.Prologue ? Prologue : string.IsNullOrEmpty(s.VideoClip) ? null : Finale;
            if (s.Dancing) return null;
            if (s.Title) return Title;
            if (s.TalkingTo == "Vashir") return Vashir;
            if (s.TalkingTo == "Zafir" && s.Night && s.Chapter >= 3 && s.Chapter <= 6) return Romance;
            if (s.JournalOpen) return Journal;
            if (s.Stealth) return Stealth;
            if (s.Chapter == 7) return GhostPalace;
            if (s.Chapter == 6) return Tension; // the last day: the plan
            if (s.Night) return PalaceNight;
            return s.Chapter == 4 ? PalaceDayCh4 : PalaceDay;
        }

        /// <summary>The background tracks that rest now and then, so a 20-30 s loop does not wear thin.</summary>
        public static bool Rests(string track) => track == PalaceDay || track == PalaceDayCh4 || track == PalaceNight || track == GhostPalace;

        // Loudness (RMS, dB) of Merve's tracks, measured from the files on 14.12.2026; they are 2 to 9 dB louder than the pack before.
        private static readonly Dictionary<string, float> Rms = new Dictionary<string, float>
        {
            { "S_Music_Finale_Pyre_Ascension", -14.4f }, { "S_Music_GhostPalace_Ashen_Spirit", -15.4f }, { "S_Music_Journal_Desert_Puzzle", -15.8f },
            { "S_Music_Menu_Sacred_Ember", -21.9f }, { "S_Music_Menu_Sands_of_the_Dying_Sun", -16.7f }, { "S_Music_PalaceDay_Ch4_Royal_Dunes", -13.6f },
            { "S_Music_PalaceDay_Courtyard_of_Dunes", -15.6f }, { "S_Music_PalaceNight_Moonlit_Palace", -16f }, { "S_Music_Romance_Desert_Vow", -14.7f },
            { "S_Music_Stealth_Desert_Veil", -16.3f }, { "S_Music_Tension_Sands_of_Suspicion", -16.9f }, { "S_Music_Vashir_Throne_of_Sand_and_Iron", -15.5f },
            { "S_Music_Credits", -18.1f }, { "S_Music_Death", -23.8f }, { "S_Music_Finale", -16.6f }, { "S_Music_Prologue", -17.3f },
        };

        /// <summary>The volume that brings a track to the same loudness as the others (cutscene music is let a little louder).</summary>
        public static float Level(string clipName)
        {
            if (clipName == null || !Rms.TryGetValue(clipName, out float rms)) return 1f;
            float target = clipName == "S_Music_Prologue" || clipName.StartsWith("S_Music_Finale") ? -19f : -22.5f;
            return Mathf.Clamp01(Mathf.Pow(10f, (target - rms) / 20f));
        }

        /// <summary>How loud the music sits under what else is happening (1 = full).</summary>
        public static float Duck(bool talking, bool mapOpen) => talking ? 0.4f : mapOpen ? 0.6f : 1f;
    }

    /// <summary>
    /// Added by GameAudio. Two looping 2D voices crossfade between tracks (2.5 s; 1.2 s into stealth). The palace
    /// tracks play at least 50 s, fade out at their end and rest 12-25 s with only the ambience, then come back.
    /// Music sits lower under talks and the map. The Music group volume is GameAudio.MusicVolume.
    /// </summary>
    public class MusicDirector : MonoBehaviour
    {
        /// <summary>Who Sahra is talking to (set by ConversationView), or null.</summary>
        public static string TalkingTo;

        private const float StealthHold = 6f;

        private AudioSource _a, _b;
        private string _track;
        private string _videoClip;
        private float _trackStarted, _restUntil, _stealthUntil, _stingUntil;
        private bool _video, _watched, _trespass;
        private float _suspicion;
        private Coroutine _fade;
        private RumorJournalView _journal;
        private PalaceMapView _map;

        private void Awake()
        {
            _a = NewVoice("Music A");
            _b = NewVoice("Music B");
        }

        private AudioSource NewVoice(string label)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = true;
            s.spatialBlend = 0f;
            s.priority = 32;
            s.ignoreListenerPause = true; // the pause menu keeps its music, a little lower
            return s;
        }

        private void OnEnable()
        {
            SuspicionMeter.Changed += OnSuspicion;
            SuspicionMeter.WatchedChanged += OnWatched;
            RestrictedZone.TrespassChanged += OnTrespass;
            StoryVideo.Started += OnVideoStarted;
            StoryVideo.Ended += OnVideoEnded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            StartCoroutine(Listen());
        }

        private void OnDisable()
        {
            SuspicionMeter.Changed -= OnSuspicion;
            SuspicionMeter.WatchedChanged -= OnWatched;
            RestrictedZone.TrespassChanged -= OnTrespass;
            StoryVideo.Started -= OnVideoStarted;
            StoryVideo.Ended -= OnVideoEnded;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _journal = null;
            _map = null;
            _suspicion = 0f;
            _watched = _trespass = false;
            TalkingTo = null;
        }

        private void OnSuspicion(float value) { _suspicion = value; if (value > 0.05f) _stealthUntil = Time.unscaledTime + StealthHold; }
        private void OnWatched(bool watched) { _watched = watched; if (watched) _stealthUntil = Time.unscaledTime + StealthHold; }
        private void OnTrespass(RestrictedZone zone, bool inside) { _trespass = inside; if (inside) _stealthUntil = Time.unscaledTime + StealthHold; }
        private void OnVideoStarted(string clip) { _video = true; _videoClip = clip; }
        private void OnVideoEnded(string clip) => _video = false;

        /// <summary>A short musical sting (the mysterious motif) over the music, which steps back while it plays.</summary>
        public void Sting(string id)
        {
            AudioClip clip = SoundBank.Pick(id);
            if (clip == null) return;
            Sfx.Ui(id, 0.55f);
            _stingUntil = Time.unscaledTime + clip.length;
        }

        private IEnumerator Listen()
        {
            var wait = new WaitForSecondsRealtime(0.5f);
            while (true)
            {
                Tick();
                yield return wait;
            }
        }

        private void Tick()
        {
            if (_journal == null) _journal = FindFirstObjectByType<RumorJournalView>();
            if (_map == null) _map = FindFirstObjectByType<PalaceMapView>();
            GameManager game = GameManager.Instance;
            bool running = game != null && game.Flow != null && game.Flow.IsRunning;
            var state = new MusicState
            {
                Title = SceneManager.GetActiveScene().name == "Title",
                Video = _video,
                VideoClip = _videoClip,
                Dancing = DanceMinigame.Dancing,
                Chapter = running ? game.Flow.Chapter : 0,
                Night = running && AudioRules.IsNight(game.Flow.Phase),
                Stealth = _suspicion > 0.05f || _watched || _trespass || Time.unscaledTime < _stealthUntil,
                TalkingTo = TalkingTo,
                JournalOpen = _journal != null && _journal.IsOpen,
            };
            string want = MusicRules.Choose(state);

            // Near its end a track either rests (the palace tracks, after at least 50 s) or overlaps into its next take:
            // Merve's tracks end on a fade or a hard cut, so they never just loop.
            bool ending = want != null && want == _track && _fade == null && Current != null && Current.clip != null &&
                          Current.clip.length > 15f && Current.clip.length - Current.time < 4.5f;
            if (ending && !(MusicRules.Rests(want) && Time.unscaledTime - _trackStarted > 50f))
            {
                float since = _trackStarted;
                Swap(want, 3.5f);
                _trackStarted = since;
                return;
            }
            if (ending)
            {
                _restUntil = Time.unscaledTime + Random.Range(12f, 25f);
                Swap(null, 4f);
                _track = want; // remembered, so it returns after the rest
                return;
            }
            if (want != null && MusicRules.Rests(want) && want == _track && Time.unscaledTime < _restUntil) return;
            if (want != null && want == _track && Time.unscaledTime >= _restUntil && (Current == null || !Current.isPlaying))
            {
                Swap(want, 3f); // back from the rest
                return;
            }
            if (want != _track)
            {
                _restUntil = 0f;
                Swap(want, want == MusicRules.Stealth ? 1.2f : 2.5f);
                _track = want;
                return;
            }
            // Volume follows the duck (talks, the map, a sting, the pause menu) and the Music group.
            AudioSource s = Current;
            if (_fade == null && s != null && s.isPlaying) s.volume = Mathf.MoveTowards(s.volume, Target(s), 0.25f);
        }

        private AudioSource Current => _a.isPlaying && (!_b.isPlaying || _a.volume >= _b.volume) ? _a : _b.isPlaying ? _b : null;

        private float Target(AudioSource of)
        {
            float duck = MusicRules.Duck(!string.IsNullOrEmpty(TalkingTo) && TalkingTo != "Vashir", _map != null && _map.IsOpen);
            if (Time.unscaledTime < _stingUntil) duck = Mathf.Min(duck, 0.35f);
            if (PauseMenu.GamePaused) duck = Mathf.Min(duck, 0.6f);
            return Mathf.Clamp01(GameAudio.MusicVolume * duck * MusicRules.Level(of != null && of.clip != null ? of.clip.name : null));
        }

        private void Swap(string id, float seconds)
        {
            AudioClip clip = id != null ? SoundBank.Pick(id) : null;
            AudioSource from = Current;
            AudioSource to = from == _a ? _b : _a;
            if (clip != null)
            {
                to.clip = clip;
                to.volume = 0f;
                to.Play();
                _trackStarted = Time.unscaledTime;
            }
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(Crossfade(from, clip != null ? to : null, seconds));
        }

        private IEnumerator Crossfade(AudioSource from, AudioSource to, float seconds)
        {
            float fromStart = from != null ? from.volume : 0f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                if (from != null) from.volume = fromStart * Mathf.Cos(k * Mathf.PI / 2f);
                if (to != null) to.volume = Target(to) * Mathf.Sin(k * Mathf.PI / 2f);
                yield return null;
            }
            if (from != null && from != to) { from.Stop(); from.volume = 0f; }
            if (to != null) to.volume = Target(to);
            _fade = null;
        }
    }
}
