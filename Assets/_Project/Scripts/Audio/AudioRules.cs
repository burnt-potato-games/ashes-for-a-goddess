// AI-assisted: Claude Code, 11.12.2026, which of Tuana's sounds fits where: room ambience by day and night, the floor under a step, a character's voice (Phase 19 Audio pass, part 1). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, the cast's recordings stay untouched, everybody else has a clearly different pitch; floors are sand, carpet or stone only (Merve 14.12). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, Merve's voice lines: whose voice, pitch, pace and take; her steps are already even. Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, carpets, the Terrain's paint layers, step loudness evened out between Tuana's step sets (Merve: steps off and wrong floors). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, the story videos' sound cues and the opening's sunrise frame (polish list B1, B2). Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Core;
using Ashes.UI;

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
        // AI-assisted: Codex, 21.12.2026, gravel under outdoor walkers. Reviewer pending.
        public static bool PebbleSteps(string actor, Surface surface) =>
            surface == Surface.Sand && actor != null &&
            (actor.StartsWith("P_Villager_", System.StringComparison.Ordinal) ||
             actor.StartsWith("P_Pilgrim_", System.StringComparison.Ordinal));

        // AI-assisted: Codex, 20.12.2026, hold the first wet steps then ease back to dry. Reviewer pending.
        public static float WetSandWeight(float secondsOut) =>
            UnityEngine.Mathf.SmoothStep(1f, 0f, (secondsOut - 1.5f) / 6.5f);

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

        /// <summary>Sahra's step: sand on the Terrain, carpet (played by Footsteps) on carpets, stone everywhere else, stairs and wood too (Merve 14.12).</summary>
        public static string SahraStep(Surface surface, bool running)
        {
            if (surface == Surface.Sand || surface == Surface.Carpet) return running ? SoundIds.StepSahraSandRun : SoundIds.StepSahraSandWalk;
            return running ? SoundIds.StepSahraStoneRun : SoundIds.StepSahraStoneWalk;
        }

        /// <summary>A guard's step (no sand set for guards: sand uses the stone steps).</summary>
        public static string GuardStep(Surface surface) =>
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
            if (stepId != null && SoundBank.IsRemade(stepId)) return 0.6f; // a run is fuller, not louder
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

        private static readonly float[] WomenPitches = { 0.86f, 0.9f, 0.94f, 1.06f, 1.1f, 1.14f, 1.18f };
        private static readonly float[] MenPitches = { 0.82f, 0.86f, 0.9f, 0.94f, 1.06f, 1.1f, 1.14f };

        /// <summary>
        /// The pitch of a voice line. The cast: exactly as recorded (Merve 14.12: "don't change them"). Everybody else borrows
        /// a voice, so they get a pitch of their own, clearly off the lender's and the same every time.
        /// </summary>
        public static float LinePitch(string person, bool female)
        {
            if (HasOwnLines(person)) return 1f;
            // AI-assisted: Codex, 21.12.2026, keep the Water Temple pilgrim's borrowed voice light. Reviewer pending.
            if (person == "P_Villager_1_F" && female) return 1.06f;
            float[] pitches = female ? WomenPitches : MenPitches;
            return pitches[StableHash(person) % pitches.Length];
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

        /// <summary>Extra level in dB per voice: the recordings measured -15 (Aisha) to -23 dB (Ilyas) on 14.12.2026; about -17 for all, the king's deep voice -14.</summary>
        public static float VoiceGainDb(string voice)
        {
            switch (voice)
            {
                case "Aisha": return -2f;
                case "Idris": return 1.5f;
                case "Ilyas": return 6f;
                case "Nura": return 2f;
                case "Omar": return 3f;
                case "Sahra": return 2f;
                case "Tariq": return 2f;
                case "Vashir": return 7f;
                case "Zafir": return 1.5f;
                default: return 0f;
            }
        }

        // AI-assisted: Codex, 21.12.2026, group both WAV takes by line. Reviewer pending.
        /// <summary>Both takes of voice_omar_line_01 return the same line key, "01".</summary>
        public static string LineNumber(string clipName)
        {
            int marker = clipName.LastIndexOf("_line_", System.StringComparison.Ordinal);
            if (marker >= 0 && clipName.Length == marker + 11)
                return clipName.Substring(marker + 6, 2);
            string take = clipName.Substring(clipName.LastIndexOf('_') + 1);
            int dot = take.IndexOf('.');
            return dot > 0 ? take.Substring(0, dot) : take;
        }

        /// <summary>
        /// The next take: every line number gets its turn before one comes back, and never the same number twice in a row
        /// (Merve 14.12). Among those, the length that fits the line. "used" is the memory of this voice and is updated.
        /// </summary>
        public static int NextTake(string[] names, float[] lengths, float lineSeconds, List<string> used, float random)
        {
            var open = new List<int>();
            for (int i = 0; i < names.Length; i++) if (!used.Contains(LineNumber(names[i]))) open.Add(i);
            if (open.Count == 0)
            {
                string last = used.Count > 0 ? used[used.Count - 1] : null;
                used.Clear();
                if (last != null) used.Add(last);
                for (int i = 0; i < names.Length; i++) if (LineNumber(names[i]) != last) open.Add(i);
                if (open.Count == 0) for (int i = 0; i < names.Length; i++) open.Add(i); // only one line was recorded
            }
            var some = new float[open.Count];
            for (int i = 0; i < some.Length; i++) some[i] = lengths[open[i]];
            // A streamed reply has no known length yet: any of them.
            int take = open[lineSeconds < 1f ? UnityEngine.Mathf.Min(some.Length - 1, (int)(random * some.Length)) : BestTake(some, lineSeconds, -1, random)];
            string number = LineNumber(names[take]);
            used.Remove(number);
            used.Add(number);
            return take;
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

        /// <summary>One sound at a moment of a story video (seconds from its start).</summary>
        public readonly struct VideoCue
        {
            public readonly float At;
            public readonly string Id;
            public readonly float Volume;
            public VideoCue(float at, string id, float volume) { At = at; Id = id; Volume = volume; }
        }

        // Read from the videos' frames (15.12.2026): the Prologue (50 s) and the two Epilogues (48 s, the same beats).
        private static readonly VideoCue[] PrologueCues =
        {
            new VideoCue(2.4f, SoundIds.TitleAppear, 0.45f),     // the plate "Prologue: Ash"
            new VideoCue(24.4f, SoundIds.MotionEmberBurn, 0.75f), // the festival fire bursts
            new VideoCue(36.6f, SoundIds.PhoenixRise, 0.6f),      // the ember opens its wings
            new VideoCue(39.6f, SoundIds.RevealHorizon, 0.45f),   // the gate of Sama'zar
            new VideoCue(45.2f, SoundIds.GateLight, 0.7f),        // the gate opens in light
        };

        private static readonly VideoCue[] EpilogueCues =
        {
            new VideoCue(2.4f, SoundIds.TitleAppear, 0.45f),      // the plate "Epilogue: The Long Flame"
            new VideoCue(15.6f, SoundIds.MotionEmberBurn, 0.6f),  // the pyre flares
            new VideoCue(20.2f, SoundIds.PhoenixRise, 0.65f),     // she rises with wings of fire
            new VideoCue(27.0f, SoundIds.FireRedToGold, 0.6f),    // Vashir burns in his own fire
            new VideoCue(33.0f, SoundIds.SunRise, 0.6f),          // the sun comes back
            new VideoCue(44.0f, SoundIds.Shine, 0.4f),            // the light between their hands
            new VideoCue(45.6f, SoundIds.TitleDrop, 0.8f),        // "Ashes for a Goddess"
        };

        /// <summary>The sounds of a story video in time order (Merve 14.12: "SFX at the important moments, the title drop").</summary>
        public static VideoCue[] VideoCues(string clip)
        {
            if (clip == StoryVideo.Prologue) return PrologueCues;
            if (clip == StoryVideo.EpilogueRomance || clip == StoryVideo.EpilogueComrade) return EpilogueCues;
            return new VideoCue[0];
        }

        /// <summary>The opening's frame where the sun breaks through after the eighth moon (Merve 14.12: it was silent there).</summary>
        public const int OpeningSunFrame = 106;
    }
}
