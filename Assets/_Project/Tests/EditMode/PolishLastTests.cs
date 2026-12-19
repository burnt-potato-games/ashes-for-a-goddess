// AI-assisted: Codex, 18.12.2026, seat bounds, smooth daylight and voice regression checks. Reviewer: pending.
// AI-assisted: Codex, 18.12.2026, daylight classification and crouch sight threshold. Reviewer: pending.
// AI-assisted: Claude Code, 15.12.2026, Edit Mode tests for polish list part D and Merve's 15.12 changes: gossip clues, fog, candles by day, benches, the court inside the palace, the music by place. Reviewed by: pending.
// AI-assisted: Claude Code, 16.12.2026, the Throne Hall holds two talking pairs now (Merve 16.12). Reviewed by Merve Özal.
using System.Collections.Generic;
using Ashes.Audio;
using Ashes.Core;
using Ashes.Data;
using Ashes.Gameplay;
using Ashes.Level;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class PolishLastTests
    {
        [Test]
        public void CouchFacesOutAndAvoidsArmrests()
        {
            var sofa = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Decor/P_Decor_Seat_Palace.prefab");
            var sitter = new GameObject("Seat test");
            try
            {
                var seat = BenchSeat.Seat(sitter, sofa.transform, sofa.transform.position - Vector3.forward, 2f);
                Assert.IsNotNull(seat);
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var target = (Vector3)typeof(BenchSeat).GetField("_seat", flags).GetValue(seat);
                Assert.That(target.y, Is.InRange(0.40f, 0.44f));
                Assert.That(target.z, Is.InRange(0.15f, 0.30f));
                Assert.Less(Mathf.Abs(target.x), 0.50f);
            }
            finally { Object.DestroyImmediate(sitter); }
        }

        [Test]
        public void FlamesStayLitAndFadeSmoothly()
        {
            Assert.AreEqual(1f, LanternLights.DistanceWeight(25f));
            Assert.AreEqual(0.5f, LanternLights.DistanceWeight(34f), 0.001f);
            Assert.AreEqual(0f, LanternLights.DistanceWeight(43f));
            Assert.IsTrue(LanternLights.IsFire("P_Decor_Brazier_Standing"));
            Assert.IsTrue(LanternLights.IsFire("P_Decor_Candelabra_Table"));
            Assert.IsTrue(LanternLights.IsFire("Candles (1)"));
            Assert.AreEqual(0.32f, LanternLights.Strength(0f, false));
            Assert.AreEqual(0f, LanternLights.Strength(0f, true));
            Assert.AreEqual(1f, LanternLights.Strength(1f, false));
            Assert.That(LanternLights.Strength(0.5f, false), Is.InRange(0.55f, 0.75f));
        }

        [Test]
        public void CaptainIdrisUsesHisOwnVoiceBeforeAndAfterNura()
        {
            Assert.AreEqual("Idris", Ashes.UI.SpeechRules.VoiceId("Captain Idris"));
            Assert.AreEqual("Idris", Ashes.UI.SpeechRules.VoiceId("Idris"));
        }

        private static ClueJournal Journal()
        {
            return new ClueJournal(new List<ClueData>
            {
                new ClueData { Id = "ch1_nura_disappears", Chapter = 1, Holder = "Nura", Source = ClueSource.Talk },
                new ClueData { Id = "ch1_guards_blade", Chapter = 1, Holder = "Guards at the lattice screen", Source = ClueSource.Eavesdrop },
                new ClueData { Id = "ch1_nobles_doors", Chapter = 1, Holder = "Nobles in the Throne Hall", Source = ClueSource.DanceReward },
            });
        }

        [Test]
        public void Gossip_RetellsAnOverheardClue_ThenPointsToTheCast()
        {
            ClueJournal journal = Journal();
            string line = Gossip.Pick(journal, 1, out string clue);
            Assert.AreEqual("ch1_guards_blade", clue, "the overheard clue first");
            StringAssert.Contains("blade", line);
            journal.TryAdd(clue, 1);
            line = Gossip.Pick(journal, 1, out clue);
            Assert.IsNull(clue, "a pointer gives no clue");
            StringAssert.Contains("Nura", line);
            journal.TryAdd("ch1_nura_disappears", 1, "Nura");
            Assert.IsNull(Gossip.Pick(journal, 1, out _), "nothing left to tell (the dance keeps its own clue)");
        }

        [Test]
        public void Gossip_NotBeforeTheMissionStarts_AndOnlyEveryThirdPerson()
        {
            Assert.IsFalse(Gossip.MissionStarted(true, true, 3), "Merve 15.12: no clue before the chapter's mission");
            Assert.IsTrue(Gossip.MissionStarted(false, true, 3));
            Assert.IsFalse(Gossip.MissionStarted(false, false, 0), "nothing to find");
            int talkers = 0;
            for (int who = 0; who < 30; who++) if (Gossip.Gossips(who, 2)) talkers++;
            Assert.AreEqual(10, talkers);
            Assert.AreEqual("Servant", Gossip.Speaker(new[] { "Sahra: Hello.", "Servant: Mind the hem." }));
            foreach (string id in Gossip.Retold.Keys) StringAssert.StartsWith("ch", id);
        }

        [Test]
        public void Fog_HidesTheFarAndKeepsTheNear()
        {
            Assert.Greater(SceneThrift.SeenThroughFog(20f), 0.98f);
            Assert.Greater(SceneThrift.SeenThroughFog(100f), 0.7f);
            Assert.Less(SceneThrift.SeenThroughFog(300f), 0.1f);
        }

        [Test]
        public void OnlyLampsSwitchOffByDay()
        {
            Assert.IsTrue(LanternLights.IsLamp("Lantern Light", "Wall"));
            Assert.IsTrue(LanternLights.IsLamp("Light", "P_Lamp"));
            Assert.IsFalse(LanternLights.IsLamp("Candle_03", "P_Decor_Candelabra_Table"));
            Assert.IsFalse(LanternLights.IsLamp("Light", "P_Decor_Brazier_Standing"));
        }

        [Test]
        public void CrouchReducesSightButDoesNotHideAtCloseRange()
        {
            float range = Ashes.Gameplay.StealthRules.SightRange(true);
            Assert.AreEqual(5.85f, range, 0.001f);
            Assert.AreEqual(9f, Ashes.Gameplay.StealthRules.SightRange(false));
            Assert.IsTrue(Ashes.Gameplay.StealthRules.InViewCone(UnityEngine.Vector3.zero, UnityEngine.Vector3.forward, UnityEngine.Vector3.forward * 3f, range));
            Assert.IsFalse(Ashes.Gameplay.StealthRules.InViewCone(UnityEngine.Vector3.zero, UnityEngine.Vector3.forward, UnityEngine.Vector3.forward * 7f, range));
        }

        [Test]
        public void Benches_SitterFacesTheSideSheCameFrom_AndStaysOnTheSeat()
        {
            Assert.IsTrue(BenchSeat.IsBench("PF_Bench_Stone (3)"));
            Assert.IsTrue(BenchSeat.IsBench("P_Decor_Seat_Palace"));
            Assert.IsFalse(BenchSeat.IsBench("PF_Table_Low"));
            Assert.AreEqual(1, BenchSeat.SideToward(Vector3.forward, new Vector3(0.2f, 0f, 1f)));
            Assert.AreEqual(-1, BenchSeat.SideToward(Vector3.forward, new Vector3(0f, 0f, -1f)));
            Assert.AreEqual(1.05f, BenchSeat.Along(5f, 1.4f), 1e-4f);
            Assert.AreEqual(0f, BenchSeat.Along(0f, 1.4f));
        }

        [Test]
        public void Court_FillsTheThroneHall_ByDayAndBeforeTheDance()
        {
            int hall = 0, sitting = 0;
            foreach (PalaceNobles.Place p in PalaceNobles.Places)
            {
                if (p.InThroneHall) hall++;
                if (p.Sits) sitting++;
                Assert.IsTrue(PalaceNobles.Here(p, 3, DayPhase.Day));
                Assert.IsFalse(PalaceNobles.Here(p, 7, DayPhase.Day), "the ghost palace is empty");
                Assert.IsFalse(PalaceNobles.Here(p, 3, DayPhase.KeyScene));
                Assert.AreEqual(p.InThroneHall, PalaceNobles.Here(p, 3, DayPhase.Night), "only the Throne Hall waits for the dance");
            }
            Assert.GreaterOrEqual(hall, 6); // two talking pairs and the two on the couches (Merve 16.12: not crowded by the steps)
            Assert.AreEqual(2, sitting);
            for (int chapter = 1; chapter <= 6; chapter++)
                for (int i = 0; i < PalaceNobles.Places.Length; i++)
                    StringAssert.StartsWith("Noble", PalaceNobles.For(chapter, i)[0]);
        }

        [Test]
        public void Music_ZenithDoorsAndTempleSpring_UseMervesTracks()
        {
            Assert.AreEqual(MusicPlace.WaterTemple, MusicRules.PlaceOf(MusicRules.WaterTempleMiddle));
            Assert.AreEqual(MusicRules.GhostPalace, MusicRules.Choose(new MusicState { Chapter = 7, Place = MusicPlace.WaterTemple }), "Chapter 7 keeps the ghost palace");
            Assert.AreEqual(MusicRules.PalaceDay, MusicRules.Choose(new MusicState { Chapter = 2, Place = MusicPlace.Palace }), "the palace stays as it is");
            Assert.AreEqual(MusicRules.OutsideDay, MusicRules.Choose(new MusicState { Chapter = 3, Place = MusicPlace.WaterTemple }), "the spring is part of the desert (Merve 15.12 22:24)");
            Assert.AreEqual(MusicRules.Zenith, MusicRules.Choose(new MusicState { Chapter = 3, Place = MusicPlace.Zenith }), "only the Crimson Zenith has Sacred Ember");
        }

        [Test]
        public void Mixer_HasMusicSfxAmbienceUiVoice_WithExposedVolumes()
        {
            var mixer = Resources.Load<UnityEngine.Audio.AudioMixer>(AudioMixing.ResourcePath);
            Assert.IsNotNull(mixer, "Resources/" + AudioMixing.ResourcePath + " (Ashes > Audio > Build Main Mixer)");
            foreach (string group in AudioMixing.GroupNames)
            {
                Assert.IsTrue(System.Array.Exists(mixer.FindMatchingGroups(group), g => g.name == group), group);
                Assert.IsTrue(mixer.GetFloat(AudioMixing.ParameterFor(group), out _), AudioMixing.ParameterFor(group) + " is exposed");
            }
            Assert.AreEqual(0f, AudioMixing.Decibels(1f), 0.001f);
            Assert.AreEqual(-80f, AudioMixing.Decibels(0f));
            Assert.AreEqual(-6.02f, AudioMixing.Decibels(0.5f), 0.01f);
            Assert.AreEqual(1f, AudioMixing.Slider(0.3f), "with the mixer the slider acts on the group, not on each source");
        }

        [Test]
        public void Mixer_GuessesTheGroupOfASourceNobodyRouted()
        {
            Assert.AreEqual(MixGroup.Music, AudioMixing.Guess("Music A", "MusicDirector", true, false));
            Assert.AreEqual(MixGroup.Voice, AudioMixing.Guess("Voice", "GameAudio", false, false));
            Assert.AreEqual(MixGroup.Ambience, AudioMixing.Guess("Water Sound (add a looping clip)", "Fountain", true, true));
            Assert.AreEqual(MixGroup.SFX, AudioMixing.Guess("Bell", "Throne Hall", false, true));
        }

        [Test]
        public void Fires_EveryBrazierCrackles_TheLiliesAreNotWater()
        {
            Assert.AreEqual(SoundIds.FireBrazierLoop, WorldLoops.LoopFor("P_Decor_Brazier_Standing (48)"));
            Assert.IsNull(WorldLoops.LoopFor("TFD_Water_Lily_02A"), "a water lily is a plant");
            Assert.IsNull(WorldLoops.LoopFor("TFD_Fountain_01A_LOD1"), "only the fountain itself, not its LOD parts");
            Assert.Less(Vector3.Distance(WorldLoops.ZenithFire, OutsideNobles.InZenith(36f, 0f)), 4f, "the big brazier stands at the end of the Zenith's aisle");
        }
    }
}
