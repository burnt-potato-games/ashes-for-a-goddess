// AI-assisted: Claude Code, 11.12.2026, the music of the game from Merve's mastered pack (09.12): title, palace day and night, Chapter 4 day, stealth, Vashir, journal, ghost palace; crossfades, ducking, rests between loops (Phase 19 Audio pass, part 2). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, Merve's own tracks (11.12): takes in turn, long tracks overlap themselves instead of stopping, romance, tension, and music under the silent story videos. Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, a slow 6 s fade from the stealth music back to the palace music, held 8 s after the last alarm (polish list B5). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, own music outside the palace (oud by day, dark desert by night), in the Crimson Zenith (Sacred Ember) and none of its own in the dancers' room, which has its dance music (polish list B3, B4). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, gentler music under the Epilogues: the vow for the romance ending, the credits theme for the comrade ending (polish list C6). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, Merve's BGM outside (Sands of the Dying Sun) and in both temples (Sacred Ember); no dancers' room music. Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, the spring plays the desert theme; music changes always overlap (no rests, the old track waits for the new one to sound, 4 s crossfades) (Merve 15.12 22:24). Reviewed by Merve Özal.
// AI-assisted: Codex, 19.12.2026, embedded video audio and dialogue ducking. Review pending.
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
    /// <summary>Where Sahra is, for the music: inside the palace, outside it, in the Crimson Zenith or in the dancers' room.</summary>
    public enum MusicPlace { Palace, Outside, Zenith, WaterTemple }

    /// <summary>What the music depends on, read twice a second.</summary>
    public struct MusicState
    {
        public bool Title, Video, VideoHasSoundtrack, Dancing;
        public string VideoClip; // the story video's Resources path
        public int Chapter;
        public bool Night;
        public bool Stealth;
        public string TalkingTo;
        public bool JournalOpen;
        public MusicPlace Place;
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
        // Merve 14.12: "separate music for outside, palace by day and the Crimson Zenith".
        // Merve 15.12: "dont change the musics into previous musics. Use mainly sounds from the BGM musics ... that fits the place, that you
        // did not use yet, as desert sound and the temple music, the palace should stay as it is." The desert: her "Sands of the Dying Sun".
        public const string OutsideDay = "Sound/BGM/S_Music_Menu_Sands_of_the_Dying_Sun";
        public const string OutsideNight = OutsideDay;
        /// <summary>The temple's own track: Merve's "Sacred Ember", loaded by its exact path (it is also a take of the title music).</summary>
        public const string Zenith = "Sound/BGM/S_Music_Menu_Sacred_Ember";
        /// <summary>The temple of the Last Spring is part of the desert (Merve 15.12 22:24): the desert theme, not the temple music.</summary>
        public const string WaterTemple = OutsideDay;

        /// <summary>The Epilogues' music (Merve 14.12: "more emotional, less exciting"): the vow for the romance ending, the gentle
        /// credits theme for the comrade ending. The Finale stays for the pyre in game.</summary>
        public const string EpilogueRomance = "Sound/BGM/S_Music_Romance_Desert_Vow";
        public const string EpilogueComrade = "Sound/BGM/Cutscene Music/S_Music_Credits";

        /// <summary>The music under a story video, or null for none.</summary>
        public static string VideoTrack(string clip)
        {
            if (clip == StoryVideo.Prologue) return Prologue;
            if (clip == StoryVideo.EpilogueRomance) return EpilogueRomance;
            if (clip == StoryVideo.EpilogueComrade) return EpilogueComrade;
            return string.IsNullOrEmpty(clip) ? null : Finale;
        }

        /// <summary>True for an id loaded as one exact file, not as a set of takes.</summary>
        public static bool IsExact(string id) => id != null && id.StartsWith("Sound/");

        /// <summary>
        /// The track for this moment, or null for silence. Story videos and the dance have their own sound. Then, most
        /// important first: the title; Vashir's theme while talking to him; the journal's own music while it is open;
        /// stealth while Sahra is suspected, watched or trespassing; the ghost palace in Chapter 7; else the palace by
        /// day (its own variant in Chapter 4) or by night.
        /// </summary>
        public static string Choose(MusicState s)
        {
            if (s.Video) return s.VideoHasSoundtrack ? null : VideoTrack(s.VideoClip);
            if (s.Dancing) return null;
            if (s.Title) return Title;
            if (s.TalkingTo == "Vashir") return Vashir;
            if (s.TalkingTo == "Zafir" && s.Night && s.Chapter >= 3 && s.Chapter <= 6) return Romance;
            if (s.JournalOpen) return Journal;
            if (s.Stealth) return Stealth;
            if (s.Place == MusicPlace.Zenith) return Zenith;
            if (s.Place == MusicPlace.WaterTemple && s.Chapter < 7) return WaterTemple;
            if (s.Chapter == 7) return GhostPalace;
            if (s.Place == MusicPlace.Outside) return s.Night ? OutsideNight : OutsideDay;
            if (s.Chapter == 6) return Tension; // the last day: the plan
            if (s.Night) return PalaceNight;
            return s.Chapter == 4 ? PalaceDayCh4 : PalaceDay;
        }

        /// <summary>The background tracks that rest now and then, so a 20-30 s loop does not wear thin.</summary>
        public static bool Rests(string track) => track == OutsideDay || track == OutsideNight || track == PalaceDay || track == PalaceDayCh4 || track == PalaceNight || track == GhostPalace;

        // Loudness (RMS, dB) of Merve's tracks, measured from the files on 14.12.2026; they are 2 to 9 dB louder than the pack before.
        private static readonly Dictionary<string, float> Rms = new Dictionary<string, float>
        {
            { "S_Music_Finale_Pyre_Ascension", -14.4f }, { "S_Music_GhostPalace_Ashen_Spirit", -15.4f }, { "S_Music_Journal_Desert_Puzzle", -15.8f },
            { "S_Music_Menu_Sacred_Ember", -21.9f }, { "S_Music_Menu_Sands_of_the_Dying_Sun", -16.7f }, { "S_Music_PalaceDay_Ch4_Royal_Dunes", -13.6f },
            { "S_Music_PalaceDay_Courtyard_of_Dunes", -15.6f }, { "S_Music_PalaceNight_Moonlit_Palace", -16f }, { "S_Music_Romance_Desert_Vow", -14.7f },
            { "S_Music_Stealth_Desert_Veil", -16.3f }, { "S_Music_Tension_Sands_of_Suspicion", -16.9f }, { "S_Music_Vashir_Throne_of_Sand_and_Iron", -15.5f },
            { "S_Music_Lib_ArabicOud", -21.9f }, { "S_Music_Lib_DarkSahara", -23.8f },
            { "S_Music_Credits", -18.1f }, { "S_Music_Death", -23.8f }, { "S_Music_Finale", -16.6f }, { "S_Music_Prologue", -17.3f },
        };

        /// <summary>The volume that brings a track to the same loudness as the others (cutscene music is let a little louder).</summary>
        public static float Level(string clipName)
        {
            if (clipName == null || !Rms.TryGetValue(clipName, out float rms)) return 1f;
            // Cutscene music is let a little louder (the Prologue, the Finale, the Epilogues' tracks while a video plays).
            bool cutscene = clipName == "S_Music_Prologue" || clipName == "S_Music_Credits" || clipName.StartsWith("S_Music_Finale") ||
                            (StoryVideo.Playing && clipName == "S_Music_Romance_Desert_Vow");
            float target = cutscene ? -19f : -22.5f;
            return Mathf.Clamp01(Mathf.Pow(10f, (target - rms) / 20f));
        }

        // The Crimson Zenith: its aisle runs 30 m from the door to the fire (OutsideNobles.InZenith).
        private static readonly Vector3 ZenithMiddle = OutsideNobles.InZenith(15f, 0f);
        private const float ZenithReach = 24f;

        // The temple of the Last Spring: its courts reach from about z -121 to -184 round the spring (OutsideNobles' water-temple people).
        public static readonly Vector3 WaterTempleMiddle = new Vector3(-5f, -75.4f, -152f);
        private const float WaterTempleReach = 36f;

        /// <summary>Where a point is for the music: the two temples by their reach, the palace by the map's inset.</summary>
        public static MusicPlace PlaceOf(Vector3 p)
        {
            if (Flat(p - ZenithMiddle) < ZenithReach && Mathf.Abs(p.y - ZenithMiddle.y) < 12f) return MusicPlace.Zenith;
            if (Flat(p - WaterTempleMiddle) < WaterTempleReach && Mathf.Abs(p.y - WaterTempleMiddle.y) < 8f) return MusicPlace.WaterTemple;
            Rect palace = PalaceMapView.InsetArea;
            return p.x >= palace.xMin && p.x <= palace.xMax && p.z >= palace.yMin && p.z <= palace.yMax ? MusicPlace.Palace : MusicPlace.Outside;
        }

        private static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        /// <summary>Crossfade length: quick into stealth, slow back out of it (Merve 14.12: "smoother" back to the normal music).</summary>
        public static float FadeSeconds(string from, string to) => to == Stealth ? 1.2f : from == Stealth ? 6f : 4f;

        /// <summary>How loud the music sits under what else is happening (1 = full).</summary>
        // AI-assisted: Codex, 20.12.2026, keep brief exchanges quieter across line breaks. Review pending.
        public static float Duck(bool talking, bool mapOpen, bool chatScene = false, string speech = null)
        {
            if (talking) return 0.32f;
            if (mapOpen) return 0.6f;
            return chatScene || SpeechRules.IsSpoken(speech) ? 0.72f : 1f;
        }
    }

    /// <summary>
    /// Added by GameAudio. Two looping 2D voices crossfade between tracks (4 s; 1.2 s into stealth, 6 s out of it),
    /// always overlapping: near its end a track crossfades into its next take, never into silence (Merve 15.12).
    /// Music sits lower under talks and the map. The Music group volume is GameAudio.MusicVolume.
    /// </summary>
    public class MusicDirector : MonoBehaviour
    {
        /// <summary>Who Sahra is talking to (set by ConversationView), or null.</summary>
        public static string TalkingTo;

        private const float StealthHold = 8f;

        private AudioSource _a, _b;
        private string _track;
        private string _videoClip;
        private float _trackStarted, _restUntil, _stealthUntil, _stingUntil;
        private bool _video, _watched, _trespass;
        private float _suspicion;
        private Coroutine _fade;
        private RumorJournalView _journal;
        private PalaceMapView _map;
        private Transform _sahra;
        // AI-assisted: Codex, 21.12.2026, spatial rehearsal loop shares the music mixer and dialogue ducking. Reviewer pending.
        private HallRehearsal _rehearsal;
        private bool _rehearsalAllowed;
        public int RehearsalFigure(Vector3 dancer) => _rehearsal.Figure(dancer);

        private void Awake()
        {
            _a = NewVoice("Music A");
            _b = NewVoice("Music B");
            _rehearsal = new HallRehearsal(NewVoice("Hall rehearsal"));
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
            AudioMixing.Route(s, MixGroup.Music);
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
            _rehearsal.Stop();
            StopAllCoroutines();
            _fade = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _journal = null;
            _map = null;
            _sahra = null;
            _rehearsalAllowed = false;
            _rehearsal.Reset();
            _suspicion = 0f;
            _watched = _trespass = false;
            TalkingTo = null;
        }

        private void OnSuspicion(float value) { _suspicion = value; if (value > 0.05f) _stealthUntil = Time.unscaledTime + StealthHold; }
        private void OnWatched(bool watched) { _watched = watched; if (watched) _stealthUntil = Time.unscaledTime + StealthHold; }
        private void OnTrespass(RestrictedZone zone, bool inside) { _trespass = inside; if (inside) _stealthUntil = Time.unscaledTime + StealthHold; }
        private void OnVideoStarted(string clip)
        {
            _video = true;
            _rehearsal.Stop();
            _videoClip = clip;
            if (!StoryVideo.HasSoundtrack) return;
            // Stop both sides of any crossfade before the film's first frame.
            if (_fade != null) StopCoroutine(_fade);
            _fade = null;
            _a.Stop();
            _b.Stop();
            _track = null;
        }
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
            var wait = new WaitForSecondsRealtime(.05f);
            float next = 0f, last = Time.unscaledTime;
            while (true)
            {
                float now = Time.unscaledTime;
                if (now >= next)
                {
                    Tick();
                    next = now + .5f;
                }
                float dt = Mathf.Min(.25f, now - last);
                last = now;
                _rehearsal.Mix(_sahra, _rehearsalAllowed && !_video && !DanceMinigame.Dancing,
                    GameAudio.MusicVolume * Duck(), dt);
                AudioSource current = Current;
                if (_fade == null && current != null)
                    current.volume = Mathf.MoveTowards(current.volume, Target(current), dt * .5f);
                yield return wait;
            }
        }

        private void Tick()
        {
            // AI-assisted: Codex, 21.12.2026, recover if the movie player was destroyed before Ended. Reviewer pending.
            if (_video && !StoryVideo.Playing) _video = false;
            if (_journal == null) _journal = FindFirstObjectByType<RumorJournalView>();
            if (_map == null) _map = FindFirstObjectByType<PalaceMapView>();
            if (_sahra == null) { var p = FindFirstObjectByType<Ashes.Player.PlayerMovement>(); _sahra = p != null ? p.transform : null; }
            GameManager game = GameManager.Instance;
            bool running = game != null && game.Flow != null && game.Flow.IsRunning;
            var state = new MusicState
            {
                Title = SceneManager.GetActiveScene().name == "Title",
                Video = _video,
                VideoHasSoundtrack = _video && StoryVideo.HasSoundtrack,
                VideoClip = _videoClip,
                Dancing = DanceMinigame.Dancing,
                Chapter = running ? game.Flow.Chapter : 0,
                Night = running && AudioRules.IsNight(game.Flow.Phase),
                Stealth = _suspicion > 0.05f || _watched || _trespass || Time.unscaledTime < _stealthUntil,
                TalkingTo = TalkingTo,
                JournalOpen = _journal != null && _journal.IsOpen,
                Place = _sahra != null ? MusicRules.PlaceOf(_sahra.position) : MusicPlace.Palace,
            };
            string want = MusicRules.Choose(state);
            _rehearsalAllowed = running && RehearsalRules.Allowed(state, game.Flow.Phase);

            // Near its end a track either rests (the palace tracks, after at least 50 s) or overlaps into its next take:
            // Merve's tracks end on a fade or a hard cut, so they never just loop.
            bool ending = want != null && want == _track && _fade == null && Current != null && Current.clip != null &&
                          Current.clip.length > 15f && Current.clip.length - Current.time < 4.5f;
            // Merve 15.12 "there is total silence before it changes": no more rests; every track overlaps into its next take.
            if (ending)
            {
                Swap(want, 4f);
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
                Swap(want, MusicRules.FadeSeconds(_track, want));
                _track = want;
                return;
            }
        }

        private AudioSource Current => _a.isPlaying && (!_b.isPlaying || _a.volume >= _b.volume) ? _a : _b.isPlaying ? _b : null;

        private float Duck()
        {
            float duck = MusicRules.Duck(!string.IsNullOrEmpty(TalkingTo), _map != null && _map.IsOpen,
                StoryCinema.Playing, SpeechView.Current);
            if (Time.unscaledTime < _stingUntil) duck = Mathf.Min(duck, 0.35f);
            if (PauseMenu.GamePaused) duck = Mathf.Min(duck, 0.6f);
            return duck;
        }

        private float Target(AudioSource of) => Mathf.Clamp01(GameAudio.MusicVolume * Duck() *
            _rehearsal.BackgroundGain * MusicRules.Level(of != null && of.clip != null ? of.clip.name : null));

        private void Swap(string id, float seconds)
        {
            AudioClip clip = id == null ? null : MusicRules.IsExact(id) ? Resources.Load<AudioClip>(id) : SoundBank.Pick(id);
            // The louder voice fades out; the quieter one (silent, or the half-faded track of a change of mind) takes the new track.
            AudioSource from = Current;
            AudioSource to = from == _a ? _b : _a;
            if (clip != null && to.isPlaying && to.clip == clip && _fade != null) { StopCoroutine(_fade); _fade = StartCoroutine(Crossfade(from, to, seconds)); return; }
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
            // A streamed track can take a moment to start: the old one keeps playing until the new one is heard, so the two
            // always overlap and there is never a gap of silence.
            for (float wait = 0f; to != null && to.isPlaying && to.timeSamples == 0 && wait < 2f; wait += Time.unscaledDeltaTime) yield return null;
            float fromStart = from != null ? from.volume : 0f;
            float toStart = to != null ? to.volume : 0f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                if (from != null) from.volume = fromStart * Mathf.Cos(k * Mathf.PI / 2f);
                if (to != null) to.volume = Mathf.Max(toStart, Target(to) * Mathf.Sin(k * Mathf.PI / 2f));
                yield return null;
            }
            if (from != null && from != to) { from.Stop(); from.volume = 0f; }
            if (to != null) to.volume = Target(to);
            _fade = null;
        }
    }
}
