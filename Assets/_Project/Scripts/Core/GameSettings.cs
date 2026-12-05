// AI-assisted: Claude Code, 04.12.2026, player settings (volume, AI mode) kept in PlayerPrefs and applied at once (Phase 15 Settings). Reviewed by: pending.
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

        /// <summary>Volume steps of 5% (the slider snaps to them).</summary>
        public const float VolumeStep = 0.05f;

        private static bool _loaded;
        private static float _volume = DefaultVolume;
        private static AIMode _aiMode = DefaultAIMode;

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
            ApplyAudio();
        }

        /// <summary>Writes the values to disk (PlayerPrefs saves on quit too; the Settings screen calls this on Back).</summary>
        public static void Save() => PlayerPrefs.Save();

        /// <summary>Tests: forget the cached values so the next read loads PlayerPrefs again.</summary>
        public static void ResetCacheForTests() => _loaded = false;

        private static void ApplyAudio() => AudioListener.volume = _volume;
    }
}
