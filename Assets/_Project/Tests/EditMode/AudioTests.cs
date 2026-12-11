// AI-assisted: Claude Code, 11.12.2026, Edit Mode tests for the Phase 19 sound hookup: every sound name finds Tuana's clips, variant picking, ambience, floors and voices. Reviewed by: pending.
using Ashes.Audio;
using Ashes.Core;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class AudioTests
    {
        [SetUp]
        public void ClearCache() => SoundBank.Clear();

        [Test]
        public void EverySoundName_FindsAtLeastOneClip()
        {
            foreach (string id in SoundIds.All())
            {
                Assert.Greater(SoundBank.Variants(id).Length, 0, "No clip in Resources for " + id);
            }
        }

        [Test]
        public void Variants_FindsNumberedAndAltFiles()
        {
            Assert.AreEqual(3, SoundBank.Variants(SoundIds.UiClick).Length, "S_UI_Click_01..03");
            Assert.AreEqual(10, SoundBank.Variants(SoundIds.StepSahraStoneWalk).Length, "S_Step_Sahra_Stone_Walk_01..10");
            Assert.GreaterOrEqual(SoundBank.Variants(SoundIds.SpiritWake).Length, 1, "S_Spirit_Wake_Alt01");
            Assert.AreEqual(2, SoundBank.Variants(SoundIds.DanceResultGood).Length, "Applause/S_Dance_Result_Good_01..02");
        }

        [Test]
        public void PickIndex_NeverRepeatsThePreviousOne()
        {
            for (int previous = 0; previous < 3; previous++)
                for (float r = 0f; r <= 1f; r += 0.05f)
                    Assert.AreNotEqual(previous, SoundBank.PickIndex(3, previous, r));
            Assert.AreEqual(0, SoundBank.PickIndex(1, 0, 0.9f));
            Assert.AreEqual(2, SoundBank.PickIndex(3, -1, 1f));
        }

        [Test]
        public void Ambience_ByRoomPhaseAndChapter()
        {
            Assert.AreEqual(SoundIds.AmbGardenDay, AudioRules.AmbienceFor(RoomId.GardenOfDusk, true, false, 1));
            Assert.AreEqual(SoundIds.AmbDancersNight, AudioRules.AmbienceFor(RoomId.DancersQuarters, true, true, 2));
            Assert.AreEqual(SoundIds.AmbGuardPostDay, AudioRules.AmbienceFor(RoomId.CityGate, true, false, 4));
            Assert.AreEqual(SoundIds.AmbGardenNight, AudioRules.AmbienceFor(null, true, true, 3));
            Assert.AreEqual(SoundIds.AmbDesertWind, AudioRules.AmbienceFor(RoomId.ThroneHall, false, false, 1));
            Assert.AreEqual(SoundIds.AmbMysticDesert, AudioRules.AmbienceFor(null, false, true, 1));
            Assert.AreEqual(SoundIds.AmbCh7Ghost, AudioRules.AmbienceFor(RoomId.ThroneHall, true, false, 7));
            Assert.IsTrue(AudioRules.IsNight(DayPhase.KeyScene));
            Assert.IsFalse(AudioRules.IsNight(DayPhase.Ending));
        }

        [Test]
        public void Surface_FromNames()
        {
            Assert.AreEqual(Surface.Wood, AudioRules.SurfaceOf("Bridge_Planks", ""));
            Assert.AreEqual(Surface.Sand, AudioRules.SurfaceOf("Dune_03", "M_Sand"));
            Assert.AreEqual(Surface.Stone, AudioRules.SurfaceOf("Ground_Stone_Tile", ""));
            Assert.AreEqual(Surface.Stone, AudioRules.SurfaceOf("Floor", "M_Floor"));
            Assert.AreEqual(SoundIds.StepSahraStairs, AudioRules.SahraStep(Surface.Sand, true, true));
            Assert.AreEqual(SoundIds.StepSahraSandRun, AudioRules.SahraStep(Surface.Sand, true, false));
            Assert.AreEqual(SoundIds.StepSahraStoneWalk, AudioRules.SahraStep(Surface.Wood, false, false));
            Assert.AreEqual(Surface.Stone, AudioRules.SurfaceOf("Ground", "M_Ground"), "stone ground is not sand");
            Assert.AreEqual(Surface.Carpet, AudioRules.SurfaceOf("P_Decor_RedCarpet_Runner", "M_Decor_RedCarpet_Runner"));
            Assert.AreEqual(Surface.Carpet, AudioRules.SurfaceOf("P_Decor_Rug_Round", ""));
            Assert.IsFalse(AudioRules.IsCarpet("P_Decor_Wall_Carpet_Blue", "M_Decor_Wall_Carpet_Blue"));
            Assert.AreEqual(Surface.Sand, AudioRules.TerrainSurface("Layer_TFD_Terrain_Sand_02A"));
            Assert.AreEqual(Surface.Stone, AudioRules.TerrainSurface("Layer_TFD_Terrain_Pavement_01A"));
            Assert.AreEqual(SoundIds.StepSahraSandWalk, AudioRules.SahraStep(Surface.Carpet, false, false));
            Assert.AreEqual(SoundIds.StepFemaleSand, AudioRules.PersonStep(Surface.Carpet, true));
        }

        [Test]
        public void StepVolume_EvensOutTheSets()
        {
            // The stone walk set is about 6 dB louder than the stone run set: walking must not be louder than running.
            Assert.Less(AudioRules.StepVolume(SoundIds.StepSahraStoneWalk), AudioRules.StepVolume(SoundIds.StepSahraStoneRun));
            foreach (string id in new[] { SoundIds.StepSahraStoneWalk, SoundIds.StepSahraSandRun, SoundIds.StepMaleWood })
            {
                float v = AudioRules.StepVolume(id);
                Assert.That(v, Is.InRange(0.2f, 1f), id);
            }
        }

        [Test]
        public void Voices_ByCharacterAndEmotion()
        {
            Assert.AreEqual(SoundIds.TalkFemaleWarm, AudioRules.TalkVoice("Nura"));
            Assert.AreEqual(SoundIds.TalkMaleDeep, AudioRules.TalkVoice("Vashir"));
            Assert.AreEqual(SoundIds.TalkMaleLight, AudioRules.TalkVoice("Zafir"));
            Assert.IsTrue(AudioRules.IsFemale("Servant_F2"));
            Assert.IsFalse(AudioRules.IsFemale("Servant_M1"));
            Assert.AreEqual(SoundIds.MaleChuckle, AudioRules.EmotionVoice("amused", false));
            Assert.AreEqual(SoundIds.FemaleSigh, AudioRules.EmotionVoice("Sad", true));
            Assert.IsNull(AudioRules.EmotionVoice("neutral", true));
        }

        [Test]
        public void WorldLoops_ByObjectName()
        {
            Assert.AreEqual(SoundIds.FountainLoop, WorldLoops.LoopFor("Garden_Fountain"));
            Assert.AreEqual(SoundIds.FountainLoop, WorldLoops.LoopFor("Water Sound (add a looping clip)"));
            Assert.AreEqual(SoundIds.FireBrazierLoop, WorldLoops.LoopFor("Fire (3)"));
            Assert.AreEqual(SoundIds.FireBrazierLoop, WorldLoops.LoopFor("P_KnifeHidingPlace_Brazier"));
            Assert.IsNull(WorldLoops.LoopFor("Pillar_02"));
        }

        [Test]
        public void Music_ByMoment()
        {
            Assert.AreEqual(MusicRules.Title, MusicRules.Choose(new MusicState { Title = true }));
            Assert.IsNull(MusicRules.Choose(new MusicState { Chapter = 2, Dancing = true }));
            Assert.IsNull(MusicRules.Choose(new MusicState { Chapter = 1, Video = true }));
            Assert.AreEqual(MusicRules.PalaceDay, MusicRules.Choose(new MusicState { Chapter = 1 }));
            Assert.AreEqual(MusicRules.PalaceDayCh4, MusicRules.Choose(new MusicState { Chapter = 4 }));
            Assert.AreEqual(MusicRules.PalaceNight, MusicRules.Choose(new MusicState { Chapter = 3, Night = true }));
            Assert.AreEqual(MusicRules.Stealth, MusicRules.Choose(new MusicState { Chapter = 3, Night = true, Stealth = true }));
            Assert.AreEqual(MusicRules.Vashir, MusicRules.Choose(new MusicState { Chapter = 3, Stealth = true, TalkingTo = "Vashir" }));
            Assert.AreEqual(MusicRules.Journal, MusicRules.Choose(new MusicState { Chapter = 2, JournalOpen = true }));
            Assert.AreEqual(MusicRules.GhostPalace, MusicRules.Choose(new MusicState { Chapter = 7, Night = true }));
            Assert.Less(MusicRules.Duck(true, false), 1f);
        }

        [Test]
        public void EveryMusicTrackAndDanceSong_IsInResources()
        {
            foreach (string id in new[] { MusicRules.Title, MusicRules.PalaceDay, MusicRules.PalaceDayCh4, MusicRules.PalaceNight, MusicRules.Stealth,
                         MusicRules.Vashir, MusicRules.Journal, MusicRules.GhostPalace, MusicRules.MysteryMotif })
                Assert.IsNotNull(Resources.Load<AudioClip>(id), id);
            for (int chapter = 1; chapter <= 7; chapter++)
                Assert.IsNotNull(Resources.Load<AudioClip>(DanceSongs.ForChapter(chapter).Id), "night " + chapter);
        }

        [Test]
        public void DanceNotes_FallOnTheSongAndGetDenser()
        {
            for (int chapter = 1; chapter <= 6; chapter++)
            {
                DanceSong song = DanceSongs.ForChapter(chapter);
                float length = DanceSongs.Length(song, chapter);
                Assert.LessOrEqual(length, DanceSongs.DesignSeconds(chapter));
                Assert.LessOrEqual(song.FirstBeat + length, song.SoundEnd, "the dance ends before the song's music does");
                foreach (var note in DanceSongs.Notes(song, chapter))
                    Assert.AreEqual(0f, note.Beat * 2f % 1f, 0.0001f, "on a beat or a half beat");
            }
            float Rate(int c) => DanceSongs.Notes(DanceSongs.ForChapter(c), c).Count / DanceSongs.Length(DanceSongs.ForChapter(c), c);
            Assert.Less(Rate(1), Rate(6), "night 6 is busier than night 1");
        }

        [Test]
        public void Reactions_UseTheHuhSounds()
        {
            Assert.AreEqual(SoundIds.HuhOffended, AudioRules.EmotionVoice("offended", true));
            Assert.AreEqual(SoundIds.HuhSurprised, AudioRules.EmotionVoice("Surprised", false));
            Assert.AreEqual(SoundIds.HuhRelief, AudioRules.EmotionVoice("relieved", false));
        }

        [Test]
        public void BackButtons_UseTheBackSound()
        {
            Assert.IsTrue(UISoundHook.IsBackName("BackButton"));
            Assert.IsTrue(UISoundHook.IsBackName("Leave"));
            Assert.IsFalse(UISoundHook.IsBackName("Send"));
        }
    }
}
