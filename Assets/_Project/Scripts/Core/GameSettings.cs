// AI-assisted: Codex, 18.12.2026, brighter default exposure while preserving saved preferences. Reviewer: pending.
// AI-assisted: Claude Code, 04.12.2026, player settings (volume, AI mode) kept in PlayerPrefs and applied at once (Phase 15 Settings). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, Music, Sound effects and Voice volumes, the quality level and the brightness, kept like the others (polish list B8). Reviewed by: pending.
using System;
using Ashes.Dialogue;
using UnityEngine;

namespace Ashes.Core
{
    /// <summary>
    /// The Settings screen's values (GDD S6): master volume and AI mode (Online = the built-in model when it is ready,
    /// Offline = pre-written dialogue only). Kept in PlayerPrefs, so they survive a restart and are not part of the
    /// save game. Volume is applied through AudioListener.volume; ConversationController reads AIMode for every reply.
    /// </summary>
    public static class GameSettings
    {
        public const string VolumeKey = "Ashes.Settings.Volume";
        public const string AIModeKey = "Ashes.Settings.AIMode";
        public const float DefaultVolume = 0.8f;
        public const AIMode DefaultAIMode = AIMode.Online;
        public const string MusicKey = "Ashes.Settings.Music";
        public const string EffectsKey = "Ashes.Settings.Effects";
        public const string VoiceKey = "Ashes.Settings.Voice";
        public const string QualityKey = "Ashes.Settings.Quality";
        public const string BrightnessKey = "Ashes.Settings.Brightness";
        public const float DefaultLevel = 1f;
        /// <summary>Brightness is an exposure offset in stops, -1 .. +1.5 (0 = as built).</summary>
        public const float MinBrightness = -1f, MaxBrightness = 1.5f, BrightnessStep = 0.1f;

        /// <summary>Volume steps of 5% (the slider snaps to them).</summary>
        public const float VolumeStep = 0.05f;

        private static bool _loaded;
        private static float _volume = DefaultVolume;
        private static AIMode _aiMode = DefaultAIMode;
        private static float _music = DefaultLevel, _effects = DefaultLevel, _voice = DefaultLevel, _brightness;
        private static int _quality = -1;

        /// <summary>A value changed (the Settings screen and listeners refresh).</summary>
        public static event Action Changed;

        /// <summary>Master volume 0..1.</summary>
        public static float Volume
        {
            get { Load(); return _volume; }
            set
            {
                Load();
                float v = SnapVolume(value);
                if (Mathf.Approximately(v, _volume)) return;
                _volume = v;
                PlayerPrefs.SetFloat(VolumeKey, v);
                ApplyAudio();
                Changed?.Invoke();
            }
        }

        /// <summary>Music volume 0..1 (the songs and the dance music), on top of the master volume.</summary>
        public static float Music { get { Load(); return _music; } set => SetLevel(ref _music, MusicKey, value); }

        /// <summary>Sound effects 0..1 (UI, steps, doors, fire and water, ambience).</summary>
        public static float Effects { get { Load(); return _effects; } set => SetLevel(ref _effects, EffectsKey, value); }

        /// <summary>Voices 0..1 (the characters' lines and murmurs).</summary>
        public static float Voice { get { Load(); return _voice; } set => SetLevel(ref _voice, VoiceKey, value); }

        /// <summary>The quality level (QualitySettings.names), applied at once.</summary>
        public static int Quality
        {
            get { Load(); return _quality; }
            set
            {
                Load();
                int q = Mathf.Clamp(value, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
                if (q == _quality) return;
                _quality = q;
                PlayerPrefs.SetInt(QualityKey, q);
                QualitySettings.SetQualityLevel(q, true);
                Changed?.Invoke();
            }
        }

        /// <summary>Brightness in exposure stops (-1 .. +1.5); BrightnessControl adds it to the scene's exposure.</summary>
        public static float Brightness
        {
            get { Load(); return _brightness; }
            set
            {
                Load();
                float b = SnapBrightness(value);
                if (Mathf.Approximately(b, _brightness)) return;
                _brightness = b;
                PlayerPrefs.SetFloat(BrightnessKey, b);
                Changed?.Invoke();
            }
        }

        /// <summary>Clamps to the brightness range and snaps to 0.1 stops.</summary>
        public static float SnapBrightness(float value)
        {
            if (float.IsNaN(value)) return 0f;
            return Mathf.Round(Mathf.Clamp(value, MinBrightness, MaxBrightness) / BrightnessStep) * BrightnessStep;
        }

        /// <summary>"+0.5", "0", "-0.3": the brightness label.</summary>
        public static string BrightnessLabel(float stops)
        {
            float b = SnapBrightness(stops);
            return Mathf.Approximately(b, 0f) ? "0" : (b > 0f ? "+" : "\u2212") + Mathf.Abs(b).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static void SetLevel(ref float field, string key, float value)
        {
            Load();
            float v = SnapVolume(value);
            if (Mathf.Approximately(v, field)) return;
            field = v;
            PlayerPrefs.SetFloat(key, v);
            Changed?.Invoke();
        }

        /// <summary>Online (use the built-in model when ready) or Offline (pre-written dialogue).</summary>
        public static AIMode AIMode
        {
            get { Load(); return _aiMode; }
            set
            {
                Load();
                if (value == _aiMode) return;
                _aiMode = value;
                PlayerPrefs.SetInt(AIModeKey, (int)value);
                Changed?.Invoke();
            }
        }

        /// <summary>Clamps to 0..1 and snaps to 5% steps.</summary>
        public static float SnapVolume(float value)
        {
            if (float.IsNaN(value)) return DefaultVolume;
            float clamped = Mathf.Clamp01(value);
            return Mathf.Round(clamped / VolumeStep) * VolumeStep;
        }

        /// <summary>A stored AI mode number, or the default when it is not a known mode.</summary>
        public static AIMode ParseAIMode(int stored)
        {
            return Enum.IsDefined(typeof(AIMode), stored) ? (AIMode)stored : DefaultAIMode;
        }

        /// <summary>"80%".</summary>
        public static string VolumeLabel(float volume) => Mathf.RoundToInt(SnapVolume(volume) * 100f) + "%";

        /// <summary>
        /// The status line under the AI choice (GDD S6): "AI: ready", "AI: starting" or "AI: offline, pre-written dialogue".
        /// model = the built-in model's state, null when no model service exists yet (the title screen).
        /// </summary>
        public static string AIStatusLine(AIMode mode, LocalModelState? model)
        {
            if (mode == AIMode.Offline) return "AI: offline, pre-written dialogue";
            switch (model)
            {
                case null: return "AI: starts with the game";
                case LocalModelState.Ready: return "AI: ready";
                case LocalModelState.Starting: return "AI: starting";
                default: return "AI: not running, pre-written dialogue";
            }
        }

        /// <summary>Reads PlayerPrefs once and applies the volume (called by the first reader; also at game start).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _volume = SnapVolume(PlayerPrefs.GetFloat(VolumeKey, DefaultVolume));
            _aiMode = ParseAIMode(PlayerPrefs.GetInt(AIModeKey, (int)DefaultAIMode));
            _music = SnapVolume(PlayerPrefs.GetFloat(MusicKey, DefaultLevel));
            _effects = SnapVolume(PlayerPrefs.GetFloat(EffectsKey, DefaultLevel));
            _voice = SnapVolume(PlayerPrefs.GetFloat(VoiceKey, DefaultLevel));
            _brightness = SnapBrightness(PlayerPrefs.GetFloat(BrightnessKey, 0.5f));
            _quality = PlayerPrefs.HasKey(QualityKey) ? Mathf.Clamp(PlayerPrefs.GetInt(QualityKey), 0, Mathf.Max(0, QualitySettings.names.Length - 1)) : QualitySettings.GetQualityLevel();
            if (_quality != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(_quality, true);
            ApplyAudio();
        }

        /// <summary>Writes the values to disk (PlayerPrefs saves on quit too; the Settings screen calls this on Back).</summary>
        public static void Save() => PlayerPrefs.Save();

        /// <summary>Tests: forget the cached values so the next read loads PlayerPrefs again.</summary>
        public static void ResetCacheForTests() => _loaded = false;

        private static void ApplyAudio() => AudioListener.volume = _volume;
    }
}
