// AI-assisted: Codex, 18.12.2026, daytime brazier expectation. Reviewer: pending.
// AI-assisted: Claude Code, 11.12.2026, Edit Mode tests for the Phase 19 sound hookup: every sound name finds Tuana's clips, variant picking, ambience, floors and voices. Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, Merve's sounds found by name, one voice per person. Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, tests for the polish list part B: music by place, the slow way back from stealth, the dancers' room, the video cues, the prompts, the new settings. Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, music tests follow Merve's BGM outside and in the temples; the dancers' room music is gone. Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, music changes crossfade over 4 s. Reviewed by Merve Özal.
using Ashes.Audio;
using Ashes.Core;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class AudioTests
    {
        // AI-assisted: Codex, 21.12.2026, rehearsal route, priority and bar length. Reviewer pending.
        [Test]
        public void RehearsalCarriesAlongTheRouteAndYieldsToStoryMusic()
        {
            var day = new MusicState { Chapter = 1, Place = MusicPlace.Palace, TalkingTo = "Nura" };
            Assert.IsTrue(RehearsalRules.Allowed(day, DayPhase.Day));
            Assert.IsFalse(RehearsalRules.Allowed(day, DayPhase.Night));
            Assert.IsFalse(RehearsalRules.Allowed(day, DayPhase.KeyScene));
            foreach (var blocked in new[]
            {
                new MusicState { Chapter = 1, JournalOpen = true }, new MusicState { Chapter = 1, Video = true },
                new MusicState { Chapter = 1, Dancing = true }, new MusicState { Chapter = 2, Stealth = true },
                new MusicState { Chapter = 7 }, new MusicState { Chapter = 3, TalkingTo = "Vashir" }
            }) Assert.IsFalse(RehearsalRules.Allowed(blocked, DayPhase.Day));
            Assert.AreEqual(1f, RehearsalRules.Presence(Vector3.zero, 0));
            float gate = RehearsalRules.Presence(Vector3.forward * 105f, 1f);
            Assert.Greater(gate, 0f);
            Assert.Greater(RehearsalRules.Presence(Vector3.forward * 30f, 1f), gate);
            Assert.AreEqual(0f, RehearsalRules.Presence(Vector3.right * 40f, 20f));
            Assert.AreEqual(0f, RehearsalRules.Presence(Vector3.up * 9f, 20f));
            var clip = Resources.Load<AudioClip>(RehearsalRules.Track);
            Assert.IsNotNull(clip);
            Assert.AreEqual(128 * RehearsalRules.Beat, clip.length, .05f);
        }

        // AI-assisted: Codex, 20.12.2026, shore resources and drying curve. Reviewer pending.
        [Test]
        public void ShoreClipsAndDrying()
        {
            Assert.AreEqual(4, SoundBank.Variants(SoundIds.ShorePebbleStep).Length);
            Assert.IsTrue(AudioRules.PebbleSteps("P_Villager_3_M", Surface.Sand));
            Assert.IsTrue(AudioRules.PebbleSteps("P_Pilgrim_4_F", Surface.Sand));
            Assert.IsFalse(AudioRules.PebbleSteps("P_Pilgrim_4_F", Surface.Stone));
            Assert.IsFalse(AudioRules.PebbleSteps("P_Noble_4_F", Surface.Sand));
            Assert.AreEqual(4, SoundBank.Variants(SoundIds.ShoreWaterStep).Length);
            Assert.AreEqual(4, SoundBank.Variants(SoundIds.ShoreSandStep).Length);
            Assert.IsNotNull(SoundBank.Pick(SoundIds.ShoreWind));
            Assert.IsNotNull(SoundBank.Pick(SoundIds.ShoreRipples));
            Assert.AreEqual(1f, AudioRules.WetSandWeight(1.5f));
            Assert.AreEqual(.5f, AudioRules.WetSandWeight(4.75f), .001f);
            Assert.AreEqual(0f, AudioRules.WetSandWeight(8f));
            Assert.AreEqual(0f, AudioRules.WetSandWeight(float.PositiveInfinity));
        }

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

        // AI-assisted: Codex, 21.12.2026, check the temple pilgrim's voice. Reviewer pending.
        [Test]
        public void TemplePilgrim_UsesLightFemaleVoice()
        {
            const string person = "P_Villager_1_F";
            bool female = AudioRules.IsFemale(person);
            Assert.IsTrue(female);
            CollectionAssert.Contains(new[] { "S_Voice_Nura", "S_Voice_Aisha",
                "S_Voice_FemaleGeneric_A", "S_Voice_FemaleGeneric_B", SoundIds.TalkFemaleBright, SoundIds.TalkFemaleWarm },
                AudioRules.VoiceFor(person, female));
            Assert.AreEqual(1.06f, AudioRules.LinePitch(person, female));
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

        // AI-assisted: Codex, 19.12.2026, story audio priority and dialogue levels. Review pending.
        [Test]
        public void EmbeddedMusicOverridesTitleAndDialogue()
        {
            Assert.IsNull(MusicRules.Choose(new MusicState {
                Title = true, TalkingTo = "Vashir", Video = true, VideoHasSoundtrack = true,
                VideoClip = Ashes.UI.StoryVideo.Prologue
            }));
            Assert.AreEqual(0.32f, MusicRules.Duck(true, false));
            Assert.AreEqual(1f, MusicRules.Duck(false, false));
            Assert.AreEqual(0.6f, MusicRules.Duck(false, true));
        }

        // AI-assisted: Codex, 20.12.2026, short NPC exchanges and overlapping music reductions. Review pending.
        [Test]
        public void SmallTalk_LowersMusicUntilTheExchangeEnds()
        {
            Assert.AreEqual(0.72f, MusicRules.Duck(false, false, speech: "Noblewoman: Good evening."));
            Assert.AreEqual(0.72f, MusicRules.Duck(false, false, chatScene: true, speech: ""));
            Assert.AreEqual(0.32f, MusicRules.Duck(true, false, true));
            Assert.AreEqual(0.6f, MusicRules.Duck(false, true, true));
            Assert.AreEqual(1f, MusicRules.Duck(false, false, speech: "The door is locked."));
            Assert.AreEqual(1f, MusicRules.Duck(false, false, speech: ""));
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
            Assert.AreEqual(MusicRules.EpilogueRomance, MusicRules.Choose(new MusicState { Video = true, VideoClip = Ashes.UI.StoryVideo.EpilogueRomance }));
            Assert.AreEqual(MusicRules.EpilogueComrade, MusicRules.Choose(new MusicState { Video = true, VideoClip = Ashes.UI.StoryVideo.EpilogueComrade }));
            Assert.IsNotNull(Resources.Load<AudioClip>(MusicRules.EpilogueRomance));
            Assert.IsNotNull(Resources.Load<AudioClip>(MusicRules.EpilogueComrade));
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
            // AI-assisted: Codex, 21.12.2026, WAV key and take coverage. Reviewer pending.
            Assert.AreEqual("S_Voice_Nura", SoundBank.BaseName("voice_nura_line_03_01"));
            Assert.AreEqual("S_Voice_Idris", SoundBank.BaseName("voice_idris_line_02_02"));
            Assert.AreEqual("01", AudioRules.LineNumber("voice_omar_line_01_02"));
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
            Assert.IsFalse(Ashes.Core.LanternLights.IsLamp("Light", "P_Decor_Brazier_Standing (28)"));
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
            var names = new[] { "voice_omar_line_01_01", "voice_omar_line_01_02", "voice_omar_line_02_01", "voice_omar_line_02_02", "voice_omar_line_03_01", "voice_omar_line_03_02" };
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

        // ------------------------------------------------------------------ polish list B (15.12.2026)

        [Test]
        public void Music_OutsideAndTemples_PlayMervesBgm()
        {
            Assert.AreEqual(MusicRules.OutsideDay, MusicRules.Choose(new MusicState { Chapter = 2, Place = MusicPlace.Outside }));
            Assert.AreEqual(MusicRules.OutsideNight, MusicRules.Choose(new MusicState { Chapter = 4, Night = true, Place = MusicPlace.Outside }));
            Assert.AreEqual(MusicRules.Zenith, MusicRules.Choose(new MusicState { Chapter = 7, Place = MusicPlace.Zenith }), "the temple wins over the ghost palace");
            Assert.AreEqual(MusicRules.WaterTemple, MusicRules.Choose(new MusicState { Chapter = 3, Place = MusicPlace.WaterTemple }));
            StringAssert.StartsWith("Sound/BGM/", MusicRules.OutsideDay, "her BGM, not the old library tracks (Merve 15.12)");
            StringAssert.StartsWith("Sound/BGM/", MusicRules.WaterTemple);
            Assert.AreEqual(MusicRules.Stealth, MusicRules.Choose(new MusicState { Chapter = 4, Stealth = true, Place = MusicPlace.Outside }));
            Assert.AreEqual(MusicRules.PalaceDay, MusicRules.Choose(new MusicState { Chapter = 2, Place = MusicPlace.Palace }));
            Assert.IsTrue(MusicRules.IsExact(MusicRules.Zenith));
            Assert.IsNotNull(Resources.Load<AudioClip>(MusicRules.Zenith), "Sacred Ember is there");
            Assert.IsNotNull(Resources.Load<AudioClip>(MusicRules.OutsideDay), "Sands of the Dying Sun is there");
        }

        [Test]
        public void Music_PlaceOf_KnowsThePalaceAndTheTemples()
        {
            Assert.AreEqual(MusicPlace.Palace, MusicRules.PlaceOf(new Vector3(1.6f, -56f, -361f)), "throne hall");
            Assert.AreEqual(MusicPlace.WaterTemple, MusicRules.PlaceOf(new Vector3(-8.46f, -75.5f, -153.4f)), "the spring");
            Assert.AreEqual(MusicPlace.Zenith, MusicRules.PlaceOf(Ashes.Gameplay.OutsideNobles.InZenith(20f, 0f)));
            Assert.AreEqual(MusicPlace.Outside, MusicRules.PlaceOf(new Vector3(-91f, -71.2f, -84.5f)), "the road outside");
        }

        [Test]
        public void Music_ComesBackFromStealthSlowly()
        {
            Assert.AreEqual(1.2f, MusicRules.FadeSeconds(MusicRules.PalaceNight, MusicRules.Stealth));
            Assert.Greater(MusicRules.FadeSeconds(MusicRules.Stealth, MusicRules.PalaceNight), 4f);
            Assert.AreEqual(4f, MusicRules.FadeSeconds(MusicRules.PalaceDay, MusicRules.Journal)); // 4 s overlaps (Merve 15.12: no silence in between)
        }

        [Test]
        public void VideoCues_AreInOrderAndInsideTheVideos()
        {
            foreach (string clip in new[] { Ashes.UI.StoryVideo.Prologue, Ashes.UI.StoryVideo.EpilogueRomance, Ashes.UI.StoryVideo.EpilogueComrade })
            {
                AudioRules.VideoCue[] cues = AudioRules.VideoCues(clip);
                Assert.Greater(cues.Length, 3, clip);
                for (int i = 0; i < cues.Length; i++)
                {
                    Assert.That(cues[i].At, Is.InRange(0f, 48f), clip);
                    if (i > 0) Assert.Greater(cues[i].At, cues[i - 1].At, clip);
                    Assert.Greater(SoundBank.Variants(cues[i].Id).Length, 0, cues[i].Id);
                }
            }
            Assert.AreEqual(SoundIds.TitleDrop, AudioRules.VideoCues(Ashes.UI.StoryVideo.EpilogueRomance)[6].Id);
            Assert.AreEqual(0, AudioRules.VideoCues("StoryVideos/Other").Length);
            Assert.Greater(SoundBank.Variants(SoundIds.SunRise).Length, 0);
            Assert.That(AudioRules.OpeningSunFrame, Is.InRange(Ashes.UI.CelestialMotion.OpeningFirstMoonFrame + 7 * Ashes.UI.CelestialMotion.OpeningMoonEvery, Ashes.UI.CelestialMotion.OpeningTitleFrame - 1));
        }

        [Test]
        public void Prompts_AreBiggerAndTheDanceStandsOut()
        {
            Assert.IsTrue(Ashes.UI.InteractPromptView.IsAccent("Dance"));
            Assert.IsTrue(Ashes.UI.InteractPromptView.IsAccent("Rise Again"));
            Assert.IsFalse(Ashes.UI.InteractPromptView.IsAccent("Talk"));
            Assert.AreEqual(Ashes.UI.InteractPromptView.Grow, Ashes.UI.InteractPromptView.ScaleAt(2f, false), 1e-4f);
            Assert.Greater(Ashes.UI.InteractPromptView.ScaleAt(7f, false), Ashes.UI.InteractPromptView.ScaleAt(3f, false), "keeps its size further away");
            Assert.Greater(Ashes.UI.InteractPromptView.ScaleAt(2f, true), Ashes.UI.InteractPromptView.ScaleAt(2f, false));
        }

        [Test]
        public void Settings_LevelsAndBrightness_SnapAndLabel()
        {
            Assert.AreEqual(1.5f, GameSettings.SnapBrightness(9f), 1e-4f);
            Assert.AreEqual(-1f, GameSettings.SnapBrightness(-3f), 1e-4f);
            Assert.AreEqual(0.3f, GameSettings.SnapBrightness(0.27f), 1e-4f);
            Assert.AreEqual("0", GameSettings.BrightnessLabel(0.01f));
            Assert.AreEqual("+0.5", GameSettings.BrightnessLabel(0.5f));
            Assert.AreEqual(1.4f, BrightnessControl.Exposure(0.9f, 0.5f), 1e-4f);
            Assert.AreEqual(0.5f, Ashes.UI.SettingsTabs.FillFor(0.5f, 0.1f), 1e-4f);
            Assert.AreEqual(0.1f, Ashes.UI.SettingsTabs.FillFor(0f, 0.1f), 1e-4f);
            Assert.AreEqual("GRAPHICS", Ashes.UI.SettingsTabs.TabLabel(Ashes.UI.SettingsTab.Graphics));
        }
    }
}
