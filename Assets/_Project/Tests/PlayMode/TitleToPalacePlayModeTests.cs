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
        }
    }
}
#endif
