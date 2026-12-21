// AI-assisted: Claude Code, 15.12.2026, Play Mode test from the title menu into the palace: every AudioSource is routed to a group of the Audio Mixer, and the benches have their [E] Sit (Merve 15.12 22:24). Reviewed by Merve Özal.
#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Ashes.Audio;
using Ashes.Core;
using Ashes.Gameplay;
using Ashes.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Ashes.Tests
{
    public class StoryPlaybackTests
    {
        private GameObject _listener;

        [UnityTearDown]
        public IEnumerator CleanUpPlayback()
        {
            var video = Object.FindFirstObjectByType<Ashes.UI.StoryVideo>();
            if (video != null)
            {
                video.GetComponent<UnityEngine.Video.VideoPlayer>().Stop();
                Object.Destroy(video.gameObject);
            }
            if (_listener != null) Object.Destroy(_listener);
            yield return null;
        }

        // AI-assisted: Codex, 19.12.2026, check actual video startup and mixer routing. Review pending.
        [UnityTest, Timeout(30000)]
        public IEnumerator Prologue_PlaysItsEmbeddedTrackThroughVoice()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("VideoPlayer needs a graphics device.");

            if (Object.FindFirstObjectByType<AudioListener>() == null)
                _listener = new GameObject("Story playback test listener", typeof(AudioListener));
            Debug.Log("[Story playback test] Starting prologue");
            Assert.IsTrue(Ashes.UI.StoryVideo.Play(Ashes.UI.StoryVideo.Prologue, null));
            float deadline = Time.realtimeSinceStartup + 14f;
            while (Ashes.UI.StoryVideo.Playing && Ashes.UI.StoryVideo.Seconds < 0.25 &&
                   Time.realtimeSinceStartup < deadline) yield return null;

            Assert.GreaterOrEqual(Ashes.UI.StoryVideo.Seconds, 0.25);
            var player = Object.FindFirstObjectByType<Ashes.UI.StoryVideo>().GetComponent<UnityEngine.Video.VideoPlayer>();
            Assert.AreEqual(UnityEngine.Video.VideoAudioOutputMode.AudioSource, player.audioOutputMode);
            Assert.IsTrue(player.IsAudioTrackEnabled(0));
            Assert.AreEqual(AudioMixing.Group(MixGroup.Voice), player.GetTargetAudioSource(0).outputAudioMixerGroup);
            Debug.Log("[Story playback test] Prologue clock advanced and audio routed");
        }
    }

    public class TitleToPalacePlayModeTests
    {
        private string _folder;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameManager.StartFreshInEditor = false;
            // The game's lasting objects (game manager, audio, the local AI, the loading ritual) go, and the palace with them,
            // so the tests after this one start clean.
            var probe = new GameObject("probe");
            Object.DontDestroyOnLoad(probe);
            foreach (GameObject root in probe.scene.GetRootGameObjects()) Object.Destroy(root);
            Scene empty = SceneManager.CreateScene("AfterMixerTest_" + System.Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s != empty && s.isLoaded) yield return SceneManager.UnloadSceneAsync(s);
            }
            yield return null;
            if (_folder != null && Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator FromTheTitleMenu_EveryAudioSourceHasAMixerGroup_AndTheBenchesCanBeSatOn()
        {
            LogAssert.ignoreFailingMessages = true; // the local AI may not start on a test machine
            _folder = Path.Combine(Path.GetTempPath(), "AshesMixer_" + System.Guid.NewGuid().ToString("N"));
            GameManager.StartFreshInEditor = true;
            SceneManager.LoadScene("Title");
            for (int i = 0; i < 60 && GameManager.Instance == null; i++) yield return Wait(0.5f);
            Assert.IsNotNull(GameManager.Instance, "the title scene has the game manager");
            GameManager.Instance.UseSaveFolder(_folder);
            GameManager.Instance.StartInScene("Palace", false); // what New Game on the title menu does after the Prologue
            for (int i = 0; i < 120 && Object.FindFirstObjectByType<PlayerMovement>() == null; i++) yield return Wait(0.5f);
            yield return Wait(5f); // the sweep routes leftovers every 2 s

            Assert.IsNotNull(AudioMixing.Mixer, "Resources/" + AudioMixing.ResourcePath);
            foreach (string group in AudioMixing.GroupNames) Assert.IsNotNull(AudioMixing.Group((MixGroup)System.Enum.Parse(typeof(MixGroup), group)), group);
            AudioSource[] sources = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.Greater(sources.Length, 10);
            string[] loose = sources.Where(s => s.outputAudioMixerGroup == null).Select(s => s.name).ToArray();
            Assert.IsEmpty(loose, "AudioSources without a mixer group: " + string.Join(", ", loose));

            int sits = Object.FindObjectsByType<StoryPoint>(FindObjectsSortMode.None).Count(p => p.GetInteractPrompt() == BenchSeat.Prompt);
            Assert.Greater(sits, 40, "every bench has its [E] Sit, also when the game comes from the title menu");

            // AI-assisted: Codex, 20.12.2026, verify the opening handoff with the real Palace cast. Review pending.
            // AI-assisted: Codex, 21.12.2026, verify the framed quest label on the live HUD. Reviewer pending.
            var marker = Object.FindFirstObjectByType<Ashes.UI.QuestMarkerView>();
            Assert.IsNotNull(marker);
            var frame = marker.GetComponentsInChildren<Ashes.UI.QuestGlyph>(true).Single(g => g.DistanceFrame);
            Assert.IsFalse(frame.raycastTarget);
            var metres = frame.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            Assert.IsNotNull(metres);
            Assert.Less(metres.rectTransform.rect.width, frame.rectTransform.rect.width);
            var player = Object.FindFirstObjectByType<PlayerMovement>().gameObject;
            // AI-assisted: Codex, 21.12.2026, verify the live pilgrim and a walkable approach inside the temple. Reviewer pending.
            var pilgrim = Object.FindObjectsByType<StoryPoint>(FindObjectsSortMode.None)
                .Single(p => p.Speaker == "Pilgrim" && p.transform.parent.name.StartsWith("P_Villager_1_"));
            // AI-assisted: Codex, 21.12.2026, verify the voice identity used by SpeechView. Reviewer pending.
            Assert.AreEqual("P_Villager_1_F", pilgrim.transform.parent.name);
            var stop = pilgrim.transform.parent.position;
            Assert.Less(Vector3.Distance(stop, new Vector3(-8f, -75.4f, -150f)), 2f, stop.ToString());
            var road = Arrival.Road();
            Assert.IsTrue(Arrival.Spot(road, 1, out var target, out _));
            Assert.Less(Vector3.Distance(target, stop), 1f);
            var approach = new UnityEngine.AI.NavMeshPath();
            Assert.IsTrue(UnityEngine.AI.NavMesh.CalculatePath(road[0], target, UnityEngine.AI.NavMesh.AllAreas, approach));
            Assert.AreEqual(UnityEngine.AI.NavMeshPathStatus.PathComplete, approach.status);
            Assert.Less(Arrival.Progress(road, stop), .65f, "Keep the pilgrim objective active inside");
            var cast = Object.FindObjectsByType<TalkableNPC>(FindObjectsSortMode.None);
            var zafir = cast.First(n => n.CharacterId == "Zafir");
            var nura = cast.First(n => n.CharacterId == "Nura");
            // AI-assisted: Codex, 21.12.2026, meet the unnamed dancer at the actual palace gate. Reviewer pending.
            Vector3 gate = Arrival.StrangerAtGate(out var facing);
            Assert.Less(Vector3.Distance(gate, zafir.transform.position), 2f, "The stranger should wait beside the stairs");
            Assert.AreEqual(QuestRules.Stranger, zafir.DisplayName);
            Ashes.Level.Teleport.To(player.transform, gate + facing * Vector3.forward * 1.5f, facing * Quaternion.Euler(0,180,0));
            for (int i = 0; i < 20 && !GameManager.Instance.HasFlag(QuestRules.AtPalace); i++) yield return Wait(.25f);
            Assert.IsTrue(GameManager.Instance.HasFlag(QuestRules.AtPalace));
            StringAssert.Contains("mysterious stranger", DayNightManager.Instance.Goal);
            // AI-assisted: Codex, 21.12.2026, follow the actual rehearsal source from gate to hall. Reviewer pending.
            var rehearsal = sources.Single(s => s.name == "Hall rehearsal");
            Assert.AreEqual(AudioMixing.Group(MixGroup.Music), rehearsal.outputAudioMixerGroup);
            Assert.IsTrue(rehearsal.loop);
            for (int i = 0; i < 20 && rehearsal.volume <= 0f; ++i) yield return Wait(.5f);
            float gateVolume = rehearsal.volume;
            Assert.Greater(gateVolume, 0f, $"Music should reach the palace entrance at {player.transform.position}, source {rehearsal.transform.position}, phase {GameManager.Instance.Flow.Phase}");
            var filter = rehearsal.GetComponent<AudioLowPassFilter>();
            Assert.Less(filter.cutoffFrequency, 2500f);
            Assert.IsFalse(nura.CanInteract(player));
            Assert.IsTrue(zafir.CanInteract(player));
            zafir.Interact(player);
            for (int i = 0; i < 130 && !GameManager.Instance.HasFlag(QuestRules.MetZafir); i++)
                yield return Wait(0.5f);
            Assert.IsTrue(GameManager.Instance.HasFlag(QuestRules.MetZafir));
            Assert.AreEqual("Zafir", zafir.DisplayName);
            StringAssert.Contains("Nura", DayNightManager.Instance.Goal);
            yield return Wait(2f);
            Assert.Greater(Vector3.Distance(gate, zafir.transform.position), .5f, "Zafir sets off for rehearsal");
            Assert.IsTrue(nura.CanInteract(player));
            Assert.IsFalse(zafir.CanInteract(player));
            var hall = GameObject.Find("Room_HallOfDancers").transform;
            Assert.Less(Vector3.Distance(hall.position, rehearsal.transform.position), 2f);
            Ashes.Level.Teleport.To(player.transform, hall.position, Quaternion.identity);
            for (int i = 0; i < 40 && filter.cutoffFrequency < 20000f; i++) yield return Wait(.25f);
            Assert.Greater(rehearsal.volume, gateVolume * 2f);
            Assert.Greater(filter.cutoffFrequency, 15000f);
            Assert.Greater(rehearsal.spatialBlend, 0f);
            float full = rehearsal.volume;
            MusicDirector.TalkingTo = "Nura";
            for (int i = 0; i < 16 && rehearsal.volume >= full * .5f; i++) yield return Wait(.25f);
            Assert.Less(rehearsal.volume, full * .5f);
            Assert.Greater(rehearsal.volume, 0f);
            MusicDirector.TalkingTo = null;
        }
    }
}
#endif
