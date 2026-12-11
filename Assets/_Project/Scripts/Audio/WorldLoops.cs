// AI-assisted: Claude Code, 11.12.2026, gives the palace's fountains, basins and fires Tuana's water and fire loops at runtime (Phase 19 Audio pass, part 1). Reviewed by: pending.
using System.Collections.Generic;
using UnityEngine;

namespace Ashes.Audio
{
    /// <summary>
    /// Runs once per scene load (GameAudio). Two kinds of places get a loop:
    /// 1. AudioSources that loop but have no clip yet (the decor fountains' "Water Sound (add a looping clip)");
    /// 2. objects named like a fountain, basin, brazier, fire or lantern that have no sound (one per 4 m, at most 40).
    /// Nothing in the scene file changes; the sources are added while the game runs.
    /// </summary>
    public static class WorldLoops
    {
        private const int MaxNew = 16; // was 40: too many loops took the voices the steps needed
        private const float Spacing = 4f;

        /// <summary>The loop for an object name, or null when it is not a water or fire place.</summary>
        public static string LoopFor(string objectName)
        {
            string n = (objectName ?? "").ToLowerInvariant();
            if (n.Contains("sound") || n.Contains("water")) return n.Contains("basin") ? SoundIds.WaterBasinLoop : SoundIds.FountainLoop;
            if (n.Contains("fountain")) return SoundIds.FountainLoop;
            if (n.Contains("basin") || n.Contains("pool")) return SoundIds.WaterBasinLoop;
            if (n.Contains("brazier") || n.StartsWith("fire") || n.Contains("bonfire") || n.Contains("burningpoint")) return SoundIds.FireBrazierLoop;
            if (n.Contains("firebowl") || n.Contains("fire_bowl") || n.Contains("torch")) return SoundIds.FireBowlLoop;
            if (n.Contains("lantern")) return SoundIds.FireLanternLoop;
            return null;
        }

        public static void Dress()
        {
            var placed = new List<Vector3>();
            foreach (AudioSource s in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (s.GetComponentInParent<GameAudio>() != null) continue;
                if (s.clip != null || !s.loop) { if (s.clip != null) placed.Add(s.transform.position); continue; }
                string id = LoopFor(s.name) ?? LoopFor(s.transform.parent != null ? s.transform.parent.name : "");
                if (id == null) continue; // e.g. the dance music source, which gets its song from the dance chart
                StartLoop(s, id);
                placed.Add(s.transform.position);
            }

            int added = 0;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (added >= MaxNew) break;
                string id = LoopFor(t.name);
                if (id == null || t.GetComponentInParent<AudioSource>() != null || t.GetComponent<RectTransform>() != null) continue;
                if (t.name.ToLowerInvariant().Contains("lantern") && t.GetComponent<Light>() == null && t.GetComponentInChildren<ParticleSystem>() == null) continue; // a lantern with no flame
                if (Near(placed, t.position)) continue;
                var go = new GameObject("Loop " + t.name);
                go.transform.SetParent(t, false);
                AudioSource s = go.AddComponent<AudioSource>();
                s.loop = true;
                s.spatialBlend = 1f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 1.5f;
                s.maxDistance = id == SoundIds.FountainLoop ? 16f : 10f;
                s.dopplerLevel = 0f;
                StartLoop(s, id);
                placed.Add(t.position);
                added++;
            }
        }

        private static bool Near(List<Vector3> placed, Vector3 p)
        {
            foreach (Vector3 q in placed) if ((q - p).sqrMagnitude < Spacing * Spacing) return true;
            return false;
        }

        /// <summary>A 3D loop on a child of this transform (the soul embers' hum).</summary>
        public static void AddLoop(Transform on, string id, float volume, float maxDistance)
        {
            var go = new GameObject("Loop " + id.Substring(id.LastIndexOf('/') + 1));
            go.transform.SetParent(on, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.loop = true;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1f;
            s.maxDistance = maxDistance;
            s.dopplerLevel = 0f;
            StartLoop(s, id);
            s.volume = volume * GameAudio.SfxVolume;
        }

        private static void StartLoop(AudioSource s, string id)
        {
            s.priority = 200; // loops give way to steps, UI and voices
            AudioClip clip = SoundBank.Pick(id);
            if (clip == null) return;
            s.clip = clip;
            s.volume = (id == SoundIds.FountainLoop ? 0.5f : 0.4f) * GameAudio.SfxVolume;
            if (!s.gameObject.activeInHierarchy || !s.enabled) { s.playOnAwake = true; return; }
            s.time = Random.Range(0f, Mathf.Max(0f, clip.length - 0.5f));
            s.Play();
        }
    }
}
