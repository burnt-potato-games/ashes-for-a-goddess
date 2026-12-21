// AI-assisted: Claude Code, 11.12.2026, loads Tuana's sound variants from Resources by name and picks one at random, never the same twice in a row (Phase 19 Audio pass, part 1). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, Merve's remade sounds in Resources/Merve/ (any subfolder) replace the old ones of the same name. Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, Merve's own recordings (Resources/Sound: voice lines, steps, music, dances) found by name. Reviewed by: pending.
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Ashes.Audio
{
    /// <summary>
    /// Plain C# cache: a SoundIds name ("UI/01_Core_Buttons_Conversation/S_UI_Click") finds its clips in Resources:
    /// the name itself, then _01, _02 ... and _Alt01, _Alt02 ... (Tuana's naming). Loaded once on first use.
    /// </summary>
    public static class SoundBank
    {
        private const int MaxNumbered = 20;
        private const int MaxAlt = 5;

        private static readonly Dictionary<string, AudioClip[]> Cache = new Dictionary<string, AudioClip[]>();
        private static readonly Dictionary<string, int> LastPick = new Dictionary<string, int>();

        /// <summary>All variants of a sound (empty when none exist).</summary>
        public static AudioClip[] Variants(string id)
        {
            if (string.IsNullOrEmpty(id)) return new AudioClip[0];
            if (Cache.TryGetValue(id, out AudioClip[] found)) return found;
            // Merve's remakes win: a file of the same name (with or without _01 ...) anywhere under Resources/Merve/.
            if (Remakes().TryGetValue(BaseName(id), out List<AudioClip> remade) && remade.Count > 0)
            {
                AudioClip[] mine = remade.ToArray();
                Cache[id] = mine;
                foreach (AudioClip c in mine) if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
                return mine;
            }
            var clips = new List<AudioClip>();
            AudioClip exact = Resources.Load<AudioClip>(id);
            if (exact != null) clips.Add(exact);
            for (int i = 1; i <= MaxNumbered; i++)
            {
                AudioClip c = Resources.Load<AudioClip>(id + "_" + i.ToString("00"));
                if (c == null) { if (i > 1) break; continue; }
                clips.Add(c);
            }
            for (int i = 1; i <= MaxAlt; i++)
            {
                AudioClip c = Resources.Load<AudioClip>(id + "_Alt" + i.ToString("00"));
                if (c == null) break;
                clips.Add(c);
            }
            AudioClip[] result = clips.ToArray();
            Cache[id] = result;
            // Tuana's clips have "Preload Audio Data" off: a clip that is not loaded yet plays nothing (or late) the
            // first time. Load every variant as soon as the set is first asked for (Merve 11.12: steps "not working
            // half of the time": each of the 10 variants was silent on its first play).
            foreach (AudioClip c in result)
                if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
            if (result.Length == 0) Debug.LogWarning("[Ashes Audio] No clip found for " + id + ".");
            return result;
        }

        /// <summary>One variant at random (not the one picked last time, when there are two or more); null when none.</summary>
        public static AudioClip Pick(string id)
        {
            AudioClip[] all = Variants(id);
            if (all.Length == 0) return null;
            LastPick.TryGetValue(id, out int last);
            int index = PickIndex(all.Length, LastPick.ContainsKey(id) ? last : -1, Random.value);
            LastPick[id] = index;
            return all[index];
        }

        /// <summary>The variant index for a random value 0..1, skipping the previous index when there are two or more.</summary>
        public static int PickIndex(int count, int previous, float random)
        {
            if (count <= 1) return 0;
            bool skip = previous >= 0 && previous < count;
            int choices = skip ? count - 1 : count;
            int index = Mathf.Min(choices - 1, Mathf.FloorToInt(Mathf.Clamp01(random) * choices));
            if (skip && index >= previous) index++;
            return index;
        }

        /// <summary>True when Merve has remade this sound (a file of that name under Resources/Merve/).</summary>
        public static bool IsRemade(string id) => Remakes().ContainsKey(BaseName(id));

        /// <summary>The remade clip of exactly this name ("S_Dance_Night3"), or null.</summary>
        public static AudioClip Remade(string name) => Remakes().TryGetValue(name, out List<AudioClip> c) && c.Count > 0 ? c[0] : null;

        /// <summary>Merve's sounds: voice lines per character, steps, music and dance songs (11.12.2026).</summary>
        public const string RemakeFolder = "Sound";
        private static readonly Regex Variant = new Regex(@"_(\d{2}|Alt\d{2})$");
        // AI-assisted: Codex, 21.12.2026, standardized voice WAV names. Reviewer pending.
        private static readonly Regex VoiceLine = new Regex(@"^voice_(?<who>[a-z]+)_line_[0-9]{2}_[0-9]{2}$");
        // Longer names first: "PalaceDay_Ch4" is not a take of "PalaceDay".
        private static readonly string[] Tracks =
        {
            "S_Music_PalaceDay_Ch4", "S_Music_PalaceDay", "S_Music_PalaceNight", "S_Music_GhostPalace", "S_Music_Menu", "S_Music_Journal", "S_Music_Stealth",
            "S_Music_Tension", "S_Music_Vashir", "S_Music_Romance", "S_Music_Finale", "S_Music_Prologue", "S_Music_Credits", "S_Music_Death",
        };
        private static Dictionary<string, List<AudioClip>> _remakes;

        /// <summary>"UI/06_Footsteps_Foley/S_Step_Sahra_Stone_Walk" -> "S_Step_Sahra_Stone_Walk"; "S_X_03" -> "S_X".</summary>
        public static string BaseName(string idOrFile)
        {
            string name = idOrFile.Substring(idOrFile.LastIndexOf('/') + 1);
            Match voice = VoiceLine.Match(name);
            if (voice.Success)
            {
                string who = voice.Groups["who"].Value;
                return "S_Voice_" + char.ToUpperInvariant(who[0]) + who.Substring(1);
            }
            // Merve named her tracks: "S_Music_PalaceDay_Courtyard_of_Dunes" is a take of "S_Music_PalaceDay".
            foreach (string track in Tracks) if (name == track || name.StartsWith(track + "_")) return track;
            return Variant.Replace(name, "");
        }

        private static Dictionary<string, List<AudioClip>> Remakes()
        {
            if (_remakes != null) return _remakes;
            _remakes = new Dictionary<string, List<AudioClip>>();
            foreach (AudioClip c in Resources.LoadAll<AudioClip>(RemakeFolder))
            {
                string key = BaseName(c.name);
                if (!_remakes.TryGetValue(key, out List<AudioClip> list)) _remakes[key] = list = new List<AudioClip>();
                list.Add(c);
            }
            foreach (List<AudioClip> list in _remakes.Values) list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return _remakes;
        }

        /// <summary>Tests and domain reloads: forget the loaded clips.</summary>
        public static void Clear()
        {
            _remakes = null;
            Cache.Clear();
            LastPick.Clear();
        }
    }
}
