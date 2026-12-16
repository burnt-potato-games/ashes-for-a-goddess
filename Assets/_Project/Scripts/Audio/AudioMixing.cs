// AI-assisted: Claude Code, 15.12.2026, routes every AudioSource of the game to a group of the Audio Mixer AM_Main (Music, SFX, Ambience, UI, Voice) and lets the Settings sliders set the groups' exposed volumes (course audio requirement, Merve 15.12 22:24). Reviewed by Merve Özal.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Ashes.Audio
{
    public enum MixGroup { Music, SFX, Ambience, UI, Voice }

    /// <summary>
    /// The Audio Mixer (Resources/Mixer/AM_Main): Master with five groups. GameAudio routes its own voices when it makes
    /// them and sweeps the scene every few seconds for any other AudioSource without a group (decor loops, the dance
    /// music, sources in prefabs). The Settings sliders set the groups' exposed volumes; while the mixer is there the
    /// per-source volumes no longer include the sliders, so nothing is turned down twice.
    /// </summary>
    public static class AudioMixing
    {
        public const string ResourcePath = "Mixer/AM_Main";
        public static readonly string[] GroupNames = { "Music", "SFX", "Ambience", "UI", "Voice" };

        private static AudioMixer _mixer;
        private static bool _looked;
        private static readonly Dictionary<MixGroup, AudioMixerGroup> Groups = new Dictionary<MixGroup, AudioMixerGroup>();

        /// <summary>The exposed volume of a group ("MusicVolume"), or of the Master for null.</summary>
        public static string ParameterFor(string group) => (group ?? "Master") + "Volume";

        public static AudioMixer Mixer
        {
            get
            {
                if (!_looked) { _looked = true; _mixer = Resources.Load<AudioMixer>(ResourcePath); }
                return _mixer;
            }
        }

        /// <summary>True when the mixer is in the build: the sliders act on its groups.</summary>
        public static bool Active => Mixer != null;

        /// <summary>A Settings slider's level for the per-source volume: 1 while the mixer's group takes the slider.</summary>
        public static float Slider(float level) => Active ? 1f : level;

        public static AudioMixerGroup Group(MixGroup group)
        {
            if (Groups.TryGetValue(group, out AudioMixerGroup found) && found != null) return found;
            if (Mixer == null) return null;
            AudioMixerGroup[] matches = Mixer.FindMatchingGroups(group.ToString());
            foreach (AudioMixerGroup g in matches) if (g.name == group.ToString()) { Groups[group] = g; return g; }
            return null;
        }

        public static void Route(AudioSource source, MixGroup group)
        {
            if (source == null) return;
            AudioMixerGroup g = Group(group);
            if (g != null) source.outputAudioMixerGroup = g;
        }

        /// <summary>The group for a source nobody routed, from its name and where it sits.</summary>
        public static MixGroup Guess(string sourceName, string parentName, bool loop, bool spatial)
        {
            string n = ((sourceName ?? "") + " " + (parentName ?? "")).ToLowerInvariant();
            if (n.Contains("music") || n.Contains("dance") || n.Contains("song")) return MixGroup.Music;
            if (n.Contains("voice") || n.Contains("speech")) return MixGroup.Voice;
            if (n.Contains(" ui") || n.StartsWith("ui") || n.Contains("button")) return MixGroup.UI;
            if (loop || n.Contains("amb") || n.Contains("loop")) return MixGroup.Ambience;
            return MixGroup.SFX;
        }

        /// <summary>Every AudioSource in the loaded scenes without a group gets one. Returns how many were routed.</summary>
        public static int RouteAll()
        {
            if (!Active) return 0;
            int routed = 0;
            foreach (AudioSource s in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (s.outputAudioMixerGroup != null) continue;
                Transform parent = s.transform.parent;
                Route(s, Guess(s.name, parent != null ? parent.name : null, s.loop, s.spatialBlend > 0.5f));
                routed++;
            }
            return routed;
        }

        /// <summary>Linear 0..1 to the mixer's decibels (silent below 0.0001).</summary>
        public static float Decibels(float level) => level <= 0.0001f ? -80f : Mathf.Log10(level) * 20f;

        /// <summary>The Settings sliders onto the groups (Music; Sound effects for SFX, Ambience and UI; Voices).</summary>
        public static void ApplySettings(float music, float effects, float voices)
        {
            if (!Active) return;
            Mixer.SetFloat(ParameterFor("Music"), Decibels(music));
            Mixer.SetFloat(ParameterFor("SFX"), Decibels(effects));
            Mixer.SetFloat(ParameterFor("Ambience"), Decibels(effects));
            Mixer.SetFloat(ParameterFor("UI"), Decibels(effects));
            Mixer.SetFloat(ParameterFor("Voice"), Decibels(voices));
        }
    }
}
