// AI-assisted: Claude Code, 11.12.2026, the dance songs of Merve's mastered pack (09.12) for each night, their tempo and first beat (measured from the files), and a chart whose notes fall on the song's beats (Phase 19 Audio pass, part 2). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, Merve's six songs evened out in loudness. Reviewed by: pending.
using System.Collections.Generic;
using Ashes.Data;
using UnityEngine;

namespace Ashes.Audio
{
    /// <summary>One dance song: where it is, its tempo, its first beat and where its music ends (seconds).</summary>
    public sealed class DanceSong
    {
        public string Id;
        public float Bpm, FirstBeat, SoundEnd;
        public AudioClip Clip; // set for a remade song (found by name anywhere under Resources/Sound/)

        public DanceSong(string id, float bpm, float firstBeat, float soundEnd)
        {
            Id = id;
            Bpm = bpm;
            FirstBeat = firstBeat;
            SoundEnd = soundEnd;
        }
    }

    /// <summary>
    /// Which song plays on which night, and the chart built on its beat. Tempo and first beat were measured from the
    /// files on 11.12.2026 (onset strength + autocorrelation); if a song feels off the beat, change its numbers here.
    /// Plain C# apart from loading the clip (tested in AudioTests).
    /// </summary>
    public static class DanceSongs
    {
        public const string Folder = "Music/02_Dance_Songs/";

        public static readonly DanceSong Night1 = new DanceSong(Folder + "S_Dance_Night1", 70.2f, 0.030f, 28.61f);
        public static readonly DanceSong Night3 = new DanceSong(Folder + "S_Dance_Night3", 80.9f, 0.010f, 27.50f);
        public static readonly DanceSong Night5 = new DanceSong(Folder + "S_Dance_Night5", 117.6f, 0.575f, 44.43f);
        public static readonly DanceSong Night6 = new DanceSong(Folder + "S_Dance_Night6", 125.0f, 1.690f, 46.94f);
        public static readonly DanceSong OneSong = new DanceSong(Folder + "S_Dance_OneSong", 104.4f, 0.050f, 48.45f);

        /// <summary>Nights 1, 3, 5 and 6 have their own song; the other nights dance to "One Song".</summary>
        public static DanceSong ForChapter(int chapter)
        {
            // Merve's remade songs (S_Dance_Night1..6 under Resources/Sound/): made at a set tempo, starting on beat 1.
            AudioClip remade = SoundBank.Remade("S_Dance_Night" + chapter);
            if (remade != null && chapter >= 1 && chapter <= RemadeBpm.Length)
                return new DanceSong(SoundBank.RemakeFolder + "/" + remade.name, RemadeBpm[chapter - 1], 0f, remade.length - 0.3f) { Clip = remade };
            switch (chapter)
            {
                case 1: return Night1;
                case 3: return Night3;
                case 5: return Night5;
                case 6: return Night6;
                default: return OneSong;
            }
        }

        /// <summary>Evens out Merve's six songs (RMS measured 14.12.2026) to the loudness of the pack before.</summary>
        public static float Level(string clipName)
        {
            switch (clipName)
            {
                case "S_Dance_Night1": case "S_Dance_Night3": return 0.68f;
                case "S_Dance_Night2": case "S_Dance_Night4": return 0.78f;
                case "S_Dance_Night5": return 0.73f;
                default: return 1f;
            }
        }

        /// <summary>The design length of a night's dance (level-design: 30 s on night 1, 3 s more each night).</summary>
        public static float DesignSeconds(int chapter) => 27f + 3f * chapter;

        /// <summary>How long the dance runs on this song: the night's length, or less when the song ends sooner
        /// (one second before its music fades out).</summary>
        public static float Length(DanceSong song, int chapter) => Mathf.Min(DesignSeconds(chapter), song.SoundEnd - song.FirstBeat - 1f);

        private static readonly int[] Pattern = { 1, 2, 3, 4, 2, 1, 4, 3, 1, 3, 2, 4 };

        /// <summary>
        /// Notes on the song's beats from its first beat on: every beat but the last of each 8 (a breath). Later nights
        /// add off-beat notes: nights 3-4 on every 4th beat, nights 5 and later on every other beat.
        /// </summary>
        public static List<DanceNote> Notes(DanceSong song, int chapter)
        {
            var notes = new List<DanceNote>();
            int beats = Mathf.FloorToInt(Length(song, chapter) * song.Bpm / 60f);
            int offEvery = chapter >= 5 ? 2 : chapter >= 3 ? 4 : 0;
            for (int b = 0, p = 0; b < beats; b++)
            {
                if (b % 8 == 7) continue;
                int lane = Pattern[p++ % Pattern.Length];
                notes.Add(new DanceNote { Beat = b, Lane = lane });
                if (offEvery > 0 && b % offEvery == 1 && b + 1 < beats && b % 8 != 6)
                    notes.Add(new DanceNote { Beat = b + 0.5f, Lane = lane % 4 + 1 });
            }
            return notes;
        }

        /// <summary>A chart for this night on its song (the clip loaded from Resources); null when the song is missing.
        /// Keeps the reward clue and fixed outcome of the authored chart when there is one.</summary>
        /// <summary>The tempos the remade songs are made at, nights 1 to 6.</summary>
        public static readonly float[] RemadeBpm = { 90f, 96f, 100f, 108f, 116f, 124f };

        public static DanceChart Chart(int chapter, DanceChart authored, string rewardClue)
        {
            DanceSong song = ForChapter(chapter);
            AudioClip clip = song.Clip != null ? song.Clip : Resources.Load<AudioClip>(song.Id);
            if (clip == null) return null;
            return new DanceChart
            {
                Id = "Night" + chapter,
                Song = clip,
                Bpm = song.Bpm,
                TempoMultiplier = 1f,
                LengthSeconds = Length(song, chapter),
                Notes = Notes(song, chapter),
                RewardClue = authored != null && !string.IsNullOrEmpty(authored.RewardClue) ? authored.RewardClue : rewardClue,
                FixedOutcome = authored != null ? authored.FixedOutcome : "",
            };
        }
    }
}
