// AI-assisted: Claude Code, 11.12.2026, Ashes > Audio menu for listening tests: list every sound playing now, log Sahra's steps with the floor under her foot (Phase 19 Audio pass; Merve: "a constant shhhk sound, what is that?"). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, menu Set Up Merve's Sounds (import settings). Reviewed by: pending.
using System.Linq;
using System.Text;
using Ashes.Audio;
using UnityEditor;
using UnityEngine;

namespace Ashes.EditorTools
{
    public static class AudioDebugMenu
    {
        private const string StepsItem = "Ashes/Audio/Log Sahra's Steps";

        [MenuItem("Ashes/Audio/List Playing Sounds")]
        private static void ListPlaying()
        {
            AudioListener ear = Object.FindFirstObjectByType<AudioListener>();
            var playing = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)
                .Where(s => s.isPlaying)
                .OrderByDescending(s => s.volume)
                .ToList();
            var sb = new StringBuilder();
            sb.AppendLine("[Ashes Audio] " + playing.Count + " sources playing (one-shots on a pool voice show the voice's last clip):");
            foreach (AudioSource s in playing)
            {
                string distance = s.spatialBlend > 0.5f && ear != null
                    ? Vector3.Distance(ear.transform.position, s.transform.position).ToString("0.0") + " m"
                    : "2D";
                sb.AppendLine("  " + (s.clip != null ? s.clip.name : "(one-shot)") + (s.loop ? "  LOOP" : "") +
                              "  vol " + s.volume.ToString("0.00") + "  " + distance + "  on '" + Path(s.transform) + "'");
            }
            Debug.Log(sb.ToString());
        }

        [MenuItem("Ashes/Audio/List Playing Sounds", true)]
        private static bool CanList() => Application.isPlaying;

        [MenuItem(StepsItem)]
        private static void ToggleSteps()
        {
            Footsteps.LogSteps = !Footsteps.LogSteps;
            Debug.Log("[Ashes Audio] Logging Sahra's steps: " + (Footsteps.LogSteps ? "on" : "off"));
        }

        [MenuItem(StepsItem, true)]
        private static bool StepsCheck()
        {
            Menu.SetChecked(StepsItem, Footsteps.LogSteps);
            return true;
        }

        /// <summary>Import settings for Merve's sounds (Resources/Sound): music streams; voices, steps and dances are ready at once.</summary>
        [MenuItem("Ashes/Audio/Set Up Merve's Sounds")]
        public static void SetUpSounds()
        {
            int changed = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Audio/Resources/Sound" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is AudioImporter importer)) continue;
                AudioImporterSampleSettings s = importer.defaultSampleSettings;
                bool music = path.Contains("/BGM/"), steps = path.Contains("/Steps/");
                s.loadType = music ? AudioClipLoadType.Streaming : steps ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
                s.compressionFormat = steps ? AudioCompressionFormat.ADPCM : AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
                s.preloadAudioData = !music;
                importer.defaultSampleSettings = s;
                importer.SaveAndReimport();
                changed++;
            }
            Debug.Log("[Ashes Audio] Import settings set on " + changed + " of Merve's sounds.");
        }

        private static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;
    }
}
