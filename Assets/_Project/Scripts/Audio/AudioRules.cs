// AI-assisted: Claude Code, 11.12.2026, which of Tuana's sounds fits where: room ambience by day and night, the floor under a step, a character's voice (Phase 19 Audio pass, part 1). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, Merve's voice lines: whose voice, pitch, pace and take; her steps are already even. Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, carpets, the Terrain's paint layers, step loudness evened out between Tuana's step sets (Merve: steps off and wrong floors). Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Core;

namespace Ashes.Audio
{
    /// <summary>What a step sounds like on.</summary>
    public enum Surface
    {
        Stone,
        Sand,
        Wood,
        Carpet,
    }

    /// <summary>Plain C# choices, tested in AudioTests (no Unity state).</summary>
    public static class AudioRules
    {
        /// <summary>Night ambience for Night and the night key scene; Day and Ending use the day loop.</summary>
        public static bool IsNight(DayPhase phase) => phase == DayPhase.Night || phase == DayPhase.KeyScene;

        /// <summary>
        /// The ambience loop for where Sahra is. Chapter 7 is the ghost palace everywhere; outside the palace walls the
        /// desert wind (by day) or the mystic desert (at night); inside, the room's own loop (the Garden when unknown).
        /// </summary>
        public static string AmbienceFor(RoomId? room, bool inPalace, bool night, int chapter)
        {
            if (chapter == 7) return SoundIds.AmbCh7Ghost;
            if (!inPalace) return night ? SoundIds.AmbMysticDesert : SoundIds.AmbDesertWind;
            switch (room)
            {
                case RoomId.DancersQuarters: return night ? SoundIds.AmbDancersNight : SoundIds.AmbDancersDay;
                case RoomId.GuardPost:
                case RoomId.CityGate: return night ? SoundIds.AmbGuardPostNight : SoundIds.AmbGuardPostDay;
                case RoomId.ThroneHall: return night ? SoundIds.AmbThroneHallNight : SoundIds.AmbThroneHallDay;
                case RoomId.KingsChamber: return SoundIds.AmbKingsChamber;
                case RoomId.RooftopTerrace: return night ? SoundIds.AmbRooftopNight : SoundIds.AmbRooftopDay;
                case RoomId.Temple: return SoundIds.AmbMysticDesert;
                default: return night ? SoundIds.AmbGardenNight : SoundIds.AmbGardenDay;
            }
        }

        /// <summary>The floor from the names of what is under the foot (collider object, material); stone when unsure.</summary>
        public static Surface SurfaceOf(string objectName, string materialName)
        {
            string s = ((objectName ?? "") + " " + (materialName ?? "")).ToLowerInvariant();
            if (s.Contains("wood") || s.Contains("plank") || s.Contains("timber") || s.Contains("deck")) return Surface.Wood;
            if (s.Contains("stone") || s.Contains("tile") || s.Contains("marble") || s.Contains("brick") || s.Contains("stair")) return Surface.Stone;
            if (IsCarpet(objectName, materialName)) return Surface.Carpet;
            if (s.Contains("sand") || s.Contains("dune")) return Surface.Sand;
            return Surface.Stone;
        }

        /// <summary>A carpet or rug lying on the floor (the Decor rugs and red carpets; the wall carpets are not floors).</summary>
        public static bool IsCarpet(string objectName, string materialName)
        {
            string s = ((objectName ?? "") + " " + (materialName ?? "")).ToLowerInvariant();
            if (s.Contains("wall")) return false;
            return s.Contains("carpet") || s.Contains("rug_") || s.Contains("_rug") || s.Contains("kilim");
        }

        /// <summary>The Terrain is sand, except where it is painted with pavement, stone, tiles or a road.</summary>
        public static Surface TerrainSurface(string layerName)
        {
            string s = (layerName ?? "").ToLowerInvariant();
            if (s.Contains("pavement") || s.Contains("stone") || s.Contains("tile") || s.Contains("cobble") || s.Contains("road") || s.Contains("brick") || s.Contains("rock")) return Surface.Stone;
            return Surface.Sand;
        }

        /// <summary>Sahra's step on a surface. Wood uses the stone steps (Tuana made no wooden steps for her); carpet uses
        /// the soft sand steps, played quieter by Footsteps (there are no carpet steps yet).</summary>
        public static string SahraStep(Surface surface, bool running, bool stairs)
        {
            if (stairs) return SoundIds.StepSahraStairs;
            if (surface == Surface.Sand || surface == Surface.Carpet) return running ? SoundIds.StepSahraSandRun : SoundIds.StepSahraSandWalk;
            return running ? SoundIds.StepSahraStoneRun : SoundIds.StepSahraStoneWalk;
        }

        /// <summary>A guard's step (no sand set for guards: sand uses the stone steps).</summary>
        public static string GuardStep(Surface surface) =>
            surface == Surface.Wood ? SoundIds.StepGuardWood :
            surface == Surface.Sand && SoundBank.IsRemade(GuardSand) ? GuardSand : SoundIds.StepGuardStone;

        /// <summary>Guards on sand: only once Merve has made them (Tuana made no sand steps for guards).</summary>
        public const string GuardSand = "S_Step_Guard_Sand";

        /// <summary>A man's or woman's step of the cast and the palace people (carpet: their soft sand steps).</summary>
        public static string PersonStep(Surface surface, bool female)
        {
            switch (surface)
            {
                case Surface.Sand:
                case Surface.Carpet: return female ? SoundIds.StepFemaleSand : SoundIds.StepMaleSand;
                case Surface.Wood: return female ? SoundIds.StepFemaleWood : SoundIds.StepMaleWood;
                default: return female ? SoundIds.StepFemaleStone : SoundIds.StepMaleStone;
            }
        }

        // Average loudness (RMS, dB) of each of Tuana's step sets, measured from her files on 11.12.2026: the stone walk
        // set is about 6 dB louder than the stone run set, which made walking louder than running.
        private static readonly Dictionary<string, float> StepLoudness = new Dictionary<string, float>
        {
            { SoundIds.StepSahraStoneWalk, -24.2f }, { SoundIds.StepSahraStoneRun, -30.2f },
            { SoundIds.StepSahraSandWalk, -28.4f }, { SoundIds.StepSahraSandRun, -27.8f },
            { SoundIds.StepSahraStairs, -32.2f },
            { SoundIds.StepFemaleStone, -24.1f }, { SoundIds.StepFemaleSand, -28.3f }, { SoundIds.StepFemaleWood, -24.4f },
            { SoundIds.StepMaleStone, -26.7f }, { SoundIds.StepMaleSand, -26.8f }, { SoundIds.StepMaleWood, -24.2f },
            { SoundIds.StepGuardStone, -26.9f }, { SoundIds.StepGuardWood, -24.3f },
        };

        /// <summary>The volume that brings a step set to the same loudness as the others (walks a little softer than runs).</summary>
        public static float StepVolume(string stepId)
        {
            // Merve's steps were evened out to one loudness in the files (14.12.2026).
            if (stepId != null && SoundBank.IsRemade(stepId)) return stepId.Contains("Walk") ? 0.6f : 0.7f;
            if (stepId == null || !StepLoudness.TryGetValue(stepId, out float rms)) return 0.7f;
            float volume = UnityEngine.Mathf.Pow(10f, (-30f - rms) / 20f);
            if (stepId.Contains("Walk")) volume *= 0.85f;
            return UnityEngine.Mathf.Clamp01(volume);
        }

        /// <summary>True for the women of the cast (everyone else, guards included, uses the male sounds).</summary>
        public static bool IsFemale(string characterId)
        {
            switch (characterId)
            {
                case "Sahra":
                case "Nura":
                case "Aisha":
                    return true;
                default:
                    if (characterId == null) return false;
                    if (FemaleMark.IsMatch(characterId)) return true; // "Servant_F2", "P_Villager_0_F"; not "P_Guard_Fountain"
                    // One-line speakers by what they are called ("Servant girl: ...", "A dancer: ...").
                    string s = characterId.ToLowerInvariant();
                    foreach (string w in FemaleWords) if (s.Contains(w)) return true;
                    return false;
            }
        }

        /// <summary>The murmur under a character's first words in a talk.</summary>
        public static string TalkVoice(string characterId)
        {
            switch (characterId)
            {
                case "Nura": return SoundIds.TalkFemaleWarm;
                case "Aisha": return SoundIds.TalkFemaleBright;
                case "Vashir":
                case "Idris":
                case "Omar": return SoundIds.TalkMaleDeep;
                default: return IsFemale(characterId) ? SoundIds.TalkFemaleBright : SoundIds.TalkMaleLight;
            }
        }

        private static readonly System.Text.RegularExpressions.Regex FemaleMark = new System.Text.RegularExpressions.Regex(@"_F(\d|_|$)");
        private static readonly string[] FemaleWords = { "woman", "girl", "maid", "dancer", "lady", "queen", "mother", "sister", "wife", "priestess", "she " };

        /// <summary>
        /// The talk voice of a person, always the same for the same person and always of their gender: the cast have
        /// their own (Nura warm, Aisha bright, Vashir, Idris and Omar deep); anyone else gets one of the two voices of
        /// their gender, picked from their name.
        /// </summary>
        public static string VoiceFor(string person, bool female)
        {
            // Merve's remakes: the person's own voice (S_Voice_Zafir ...), else one of two generic voices of their gender.
            if (!string.IsNullOrEmpty(person) && SoundBank.IsRemade("S_Voice_" + person)) return "S_Voice_" + person;
            // Everybody else borrows the lines of one of the cast, always the same one, at their own pitch (VoicePitch).
            string[] lenders = female ? FemaleLenders : MaleLenders;
            string lender = "S_Voice_" + lenders[StableHash(person) % lenders.Length];
            if (SoundBank.IsRemade(lender)) return lender;
            string generic = "S_Voice_" + (female ? "Female" : "Male") + "Generic_" + (StableHash(person) % 2 == 1 ? "B" : "A");
            if (SoundBank.IsRemade(generic)) return generic;
            switch (person)
            {
                case "Nura": return SoundIds.TalkFemaleWarm;
                case "Aisha": return SoundIds.TalkFemaleBright;
                case "Vashir":
                case "Idris":
                case "Omar": return SoundIds.TalkMaleDeep;
            }
            bool other = StableHash(person) % 2 == 1;
            if (female) return other ? SoundIds.TalkFemaleBright : SoundIds.TalkFemaleWarm;
            return other ? SoundIds.TalkMaleDeep : SoundIds.TalkMaleLight;
        }

        // Not Sahra, Zafir or Vashir: theirs are known too well.
        private static readonly string[] FemaleLenders = { "Nura", "Aisha" };
        private static readonly string[] MaleLenders = { "Idris", "Ilyas", "Omar", "Tariq" };

        /// <summary>True when this person has voice lines of their own (Merve's recordings).</summary>
        public static bool HasOwnLines(string person) => !string.IsNullOrEmpty(person) && SoundBank.IsRemade("S_Voice_" + person);

        /// <summary>
        /// The pitch (and with it the pace) of a voice line: a person's own pitch, then up to 8 % slower or faster so the
        /// take fits the time the line is on screen. More would make them sound like somebody else.
        /// </summary>
        public static float LinePitch(string person, float clipSeconds, float lineSeconds)
        {
            float own = 1f;
            if (!HasOwnLines(person))
            {
                // Clearly not the lender: 6 to 12 % higher or lower, the same every time.
                int h = StableHash(person) / 11;
                own = 1f + (h % 2 == 0 ? 1f : -1f) * (0.06f + (h / 2 % 4) * 0.02f);
            }
            float pace = lineSeconds > 0.1f ? UnityEngine.Mathf.Clamp(clipSeconds / own / lineSeconds, 0.92f, 1.08f) : 1f;
            return own * pace;
        }

        /// <summary>One of the takes that fit the line about as well as the best one (within 1.2 s), never the last one again.</summary>
        public static int BestTake(float[] lengths, float lineSeconds, int last, float random = 0f)
        {
            float best = float.MaxValue;
            for (int i = 0; i < lengths.Length; i++)
                if (i != last || lengths.Length == 1) best = UnityEngine.Mathf.Min(best, UnityEngine.Mathf.Abs(lengths[i] - lineSeconds));
            var fit = new List<int>();
            for (int i = 0; i < lengths.Length; i++)
                if ((i != last || lengths.Length == 1) && UnityEngine.Mathf.Abs(lengths[i] - lineSeconds) <= best + 1.2f) fit.Add(i);
            return fit.Count == 0 ? -1 : fit[UnityEngine.Mathf.Min(fit.Count - 1, (int)(random * fit.Count))];
        }

        /// <summary>A number from a name that is the same in every run (string.GetHashCode is not).</summary>
        public static int StableHash(string s)
        {
            unchecked
            {
                int h = 23;
                foreach (char c in s ?? "") h = h * 31 + c;
                return h & 0x7fffffff;
            }
        }

        /// <summary>A person's own pitch for their voice, 0.94 to 1.06, the same every time.</summary>
        public static float VoicePitch(string person) => 0.94f + (StableHash(person) / 7 % 13) / 100f;

        /// <summary>A laugh, chuckle or sigh for an emotion word from the model ("amused", "sad" ...); null for the rest.</summary>
        public static string EmotionVoice(string emotion, bool female)
        {
            string e = (emotion ?? "").ToLowerInvariant();
            if (e.Contains("laugh") || e.Contains("joy") || e.Contains("delight")) return female ? SoundIds.FemaleLaugh : SoundIds.MaleLaugh;
            if (e.Contains("amus") || e.Contains("playful") || e.Contains("tease") || e.Contains("smirk") || e.Contains("flirt")) return female ? SoundIds.FemaleChuckle : SoundIds.MaleChuckle;
            if (e.Contains("sad") || e.Contains("tired") || e.Contains("sigh") || e.Contains("weary") || e.Contains("resign")) return female ? SoundIds.FemaleSigh : SoundIds.MaleSigh;
            // Phase 19: short "huh" reactions (Tuana's 16_Huh_Reactions) for offence, relief and surprise.
            if (e.Contains("offend") || e.Contains("insult") || e.Contains("annoy") || e.Contains("angr") || e.Contains("indign")) return SoundIds.HuhOffended;
            if (e.Contains("relie") || e.Contains("calm") || e.Contains("reassur")) return SoundIds.HuhRelief;
            if (e.Contains("surpris") || e.Contains("shock") || e.Contains("startl") || e.Contains("astonish") || e.Contains("alarm")) return SoundIds.HuhSurprised;
            return null;
        }
    }
}
