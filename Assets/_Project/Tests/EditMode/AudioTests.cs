// AI-assisted: Claude Code, 11.12.2026, Edit Mode tests for the Phase 19 sound hookup: every sound name finds Tuana's clips, variant picking, ambience, floors and voices. Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, Merve's sounds found by name, one voice per person. Reviewed by: pending.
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
            Assert.AreEqual(3, SoundBank.Variants(SoundIds.StepSahraStoneWalk).Length, "Merve's 3 takes replace the 10 before");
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
            Assert.AreEqual(SoundIds.StepSahraStoneRun, AudioRules.SahraStep(Surface.Stone, true));
            Assert.AreEqual(SoundIds.StepSahraSandRun, AudioRules.SahraStep(Surface.Sand, true));
            Assert.AreEqual(SoundIds.StepSahraStoneWalk, AudioRules.SahraStep(Surface.Wood, false));
            Assert.AreEqual(Surface.Stone, AudioRules.SurfaceOf("Ground", "M_Ground"), "stone ground is not sand");
            Assert.AreEqual(Surface.Carpet, AudioRules.SurfaceOf("P_Decor_RedCarpet_Runner", "M_Decor_RedCarpet_Runner"));
            Assert.AreEqual(Surface.Carpet, AudioRules.SurfaceOf("P_Decor_Rug_Round", ""));
            Assert.IsFalse(AudioRules.IsCarpet("P_Decor_Wall_Carpet_Blue", "M_Decor_Wall_Carpet_Blue"));
            Assert.AreEqual(Surface.Sand, AudioRules.TerrainSurface("Layer_TFD_Terrain_Sand_02A"));
            Assert.AreEqual(Surface.Stone, AudioRules.TerrainSurface("Layer_TFD_Terrain_Pavement_01A"));
            Assert.AreEqual(SoundIds.StepSahraSandWalk, AudioRules.SahraStep(Surface.Carpet, false));
            Assert.AreEqual(SoundIds.StepFemaleSand, AudioRules.PersonStep(Surface.Carpet, true));
        }

        [Test]
        public void StepVolume_EvensOutTheSets()
        {
            // The stone walk set is about 6 dB louder than the stone run set: walking must not be louder than running.
            Assert.AreEqual(AudioRules.StepVolume(SoundIds.StepSahraStoneWalk), AudioRules.StepVolume(SoundIds.StepSahraStoneRun), "a run is not louder");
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
            Assert.AreEqual(MusicRules.Romance, MusicRules.Choose(new MusicState { Chapter = 5, Night = true, TalkingTo = "Zafir" }));
            Assert.AreEqual(MusicRules.Prologue, MusicRules.Choose(new MusicState { Video = true, VideoClip = Ashes.UI.StoryVideo.Prologue }));
            Assert.Less(MusicRules.Duck(true, false), 1f);
        }

        [Test]
        public void EveryMusicTrackAndDanceSong_IsInResources()
        {
            foreach (string id in new[] { MusicRules.Title, MusicRules.PalaceDay, MusicRules.PalaceDayCh4, MusicRules.PalaceNight, MusicRules.Stealth,
                         MusicRules.Vashir, MusicRules.Journal, MusicRules.GhostPalace, MusicRules.MysteryMotif })
                Assert.IsNotNull(Resources.Load<AudioClip>(id), id);
            for (int chapter = 1; chapter <= 7; chapter++)
                {
                DanceSong song = DanceSongs.ForChapter(chapter);
                Assert.IsTrue(song.Clip != null || Resources.Load<AudioClip>(song.Id) != null, "night " + chapter);
            }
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
        public void MervesSounds_AreFoundByName()
        {
            Assert.AreEqual("S_Voice_Nura", SoundBank.BaseName("Nura_Voiceline_3.1"));
            Assert.AreEqual("S_Voice_Omar", SoundBank.BaseName("Omar_VoiceLines_2.2"));
            Assert.AreEqual("S_Music_PalaceDay_Ch4", SoundBank.BaseName("S_Music_PalaceDay_Ch4_Royal_Dunes"));
            Assert.AreEqual("S_Music_PalaceDay", SoundBank.BaseName("S_Music_PalaceDay_Courtyard_of_Dunes"));
            Assert.AreEqual("S_Step_Guard_Sand", SoundBank.BaseName("S_Step_Guard_Sand_04"));
            foreach (string who in new[] { "Sahra", "Zafir", "Vashir", "Idris", "Omar", "Ilyas", "Tariq", "Nura", "Aisha" })
                Assert.GreaterOrEqual(SoundBank.Variants("S_Voice_" + who).Length, 6, who);
            foreach (string id in new[] { MusicRules.Title, MusicRules.PalaceDay, MusicRules.PalaceDayCh4, MusicRules.PalaceNight, MusicRules.Stealth, MusicRules.Vashir,
                         MusicRules.Journal, MusicRules.GhostPalace, MusicRules.Romance, MusicRules.Tension, MusicRules.Prologue, MusicRules.Finale })
                Assert.IsTrue(SoundBank.IsRemade(id), id);
            for (int chapter = 1; chapter <= 6; chapter++) Assert.IsNotNull(DanceSongs.ForChapter(chapter).Clip, "night " + chapter);
        }

        [Test]
        public void VoiceLines_OnePersonOneVoice()
        {
            string noble = AudioRules.VoiceFor("P_Noble_3_F", AudioRules.IsFemale("P_Noble_3_F"));
            Assert.AreEqual(noble, AudioRules.VoiceFor("P_Noble_3_F", true), "always the same");
            Assert.That(noble, Is.EqualTo("S_Voice_Nura").Or.EqualTo("S_Voice_Aisha"));
            Assert.IsFalse(AudioRules.IsFemale("P_Guard_Fountain"));
            Assert.AreEqual(1f, AudioRules.LinePitch("Zafir", false), 0f, "his own recording, untouched");
            Assert.AreNotEqual(AudioRules.LinePitch("P_Noble_3_F", true), AudioRules.LinePitch("P_Noble_4_F", true), "neighbours sound different");
            Assert.IsTrue(Ashes.Core.LanternLights.IsLamp("Light", "P_Decor_Brazier_Standing (28)"));
            Assert.IsFalse(Ashes.Core.LanternLights.IsLamp("Light", "P_SoulEmber_1_knife"));
            Assert.AreEqual(0, Ashes.UI.CelestialMotion.MoonsUp(73));
            Assert.AreEqual(8, Ashes.UI.CelestialMotion.MoonsUp(102));
            Assert.Greater(Mathf.Abs(AudioRules.LinePitch("P_Noble_3_F", true) - 1f), 0.05f, "not the lender");
            Assert.AreEqual(1, AudioRules.BestTake(new[] { 1f, 3f, 6f }, 3.2f, 0));
            Assert.AreNotEqual(1, AudioRules.BestTake(new[] { 1f, 3f, 6f }, 3.2f, 1), "not twice in a row");
        }

        [Test]
        public void NextTake_NeverTheSameLineTwiceInARow_AndAllLinesGetATurn()
        {
            var names = new[] { "Omar_VoiceLines_1.1", "Omar_VoiceLines_1.2", "Omar_VoiceLines_2.1", "Omar_VoiceLines_2.2", "Omar_VoiceLines_3.1", "Omar_VoiceLines_3.2" };
            var lengths = new[] { 2f, 2f, 3f, 3f, 4f, 4f };
            var used = new System.Collections.Generic.List<string>();
            string last = "";
            for (int i = 0; i < 60; i++)
            {
                var three = AudioRules.LineNumber(names[AudioRules.NextTake(names, lengths, i % 5 * 1.3f, used, i * 0.37f % 1f)]);
                Assert.AreNotEqual(last, three, "turn " + i);
                last = three;
                Assert.LessOrEqual(used.Count, 3);
            }
            Assert.AreEqual(0, AudioRules.NextTake(new[] { "X_1.1" }, new[] { 1f }, 2f, new System.Collections.Generic.List<string> { "1" }, 0f), "one recording: that one");
        }

        [Test]
        public void VoiceLevel_VashirIsLifted_AndNothingClips()
        {
            Assert.Greater(AudioRules.VoiceGainDb("Vashir"), AudioRules.VoiceGainDb("Zafir"));
            Assert.AreEqual(0.5f, VoiceLevel.Soft(0.5f));
            Assert.Less(VoiceLevel.Soft(2.2f), 1.0001f);
            Assert.Greater(VoiceLevel.Soft(-2.2f), -1.0001f);
        }

        [Test]
        public void PrivateDances_AreForTheKingAlone()
        {
            Assert.IsTrue(Ashes.Gameplay.DanceRules.ForTheKingAlone(3));
            Assert.IsTrue(Ashes.Gameplay.DanceRules.ForTheKingAlone(6));
            Assert.IsFalse(Ashes.Gameplay.DanceRules.ForTheKingAlone(2));
        }

        [Test]
        public void GuardPair_WatchesThenTalks()
        {
            Assert.IsFalse(Ashes.Gameplay.GuardAI.Gossip(1f));
            Assert.IsTrue(Ashes.Gameplay.GuardAI.Gossip(Ashes.Gameplay.GuardAI.WatchSeconds + 1f));
            Assert.IsFalse(Ashes.Gameplay.GuardAI.Gossip(Ashes.Gameplay.GuardAI.WatchSeconds + Ashes.Gameplay.GuardAI.GossipSeconds + 1f));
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
