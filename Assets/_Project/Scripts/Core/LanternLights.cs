// AI-assisted: Codex, 18.12.2026, limit oversized fixture ranges and fade distant lights independently of camera rotation. Reviewer: pending.
// AI-assisted: Codex, 18.12.2026, smooth fire and lamp intensity with the sky transition, preserving authored night levels. Reviewer: pending.
// AI-assisted: Codex, 18.12.2026, leave candles and braziers burning all day. Reviewer: pending.
// AI-assisted: Claude Code, 07.12.2026, lantern lights are off in the day (Merve 07.12: "turn off the lantern lights in day"): every "Lantern Light" in the scene, and the glow of its glass. Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, every lamp of the palace, not only the two named "Lantern Light" (Merve 14.12: "lanterns and lamps should not be bright in the morning"). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, candle flames glow much less by day (polish list D4). Reviewed by: pending.
using System.Collections.Generic;
using UnityEngine;

namespace Ashes.Core
{
    public static class LanternLights
    {
        private static readonly string[] Lamps = { "Lantern", "Lamp" };

        /// <summary>A lamp by its own name or its prefab's; the open fires (TFD_Fire) and the soul embers are not lamps.</summary>
        public static bool IsLamp(string lightName, string parentName)
        {
            foreach (string lamp in Lamps) if ((lightName ?? "").Contains(lamp) || (parentName ?? "").Contains(lamp)) return true;
            return false;
        }

        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly Dictionary<Light, (float intensity, float range, bool lamp)> Sources = new Dictionary<Light, (float, float, bool)>();
        private static Vector3? _focus;
        private static readonly List<(Renderer renderer, int slot, Color color, bool lamp)> Glow =
            new List<(Renderer, int, Color, bool)>();
        private static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
        private static Object _owner;
        private static float _night = -1f;

        public static bool IsFire(string name) => name != null &&
            (name.Contains("Candl") || name.Contains("Candel") || name.Contains("Brazier") || name.Contains("FireBowl") ||
             name.Contains("Sconce") || name.Contains("Chandelier") || name.StartsWith("TFD_Fire"));

        public static float Strength(float night, bool lamp) =>
            Mathf.SmoothStep(lamp ? 0f : 0.32f, 1f, Mathf.Clamp01(night));

        public static float DistanceWeight(float distance) =>
            1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(25f, 43f, distance));

        public static void Follow(Object owner, Vector3 position)
        {
            if (_owner != owner || (_focus.HasValue && (_focus.Value - position).sqrMagnitude < 0.01f)) return;
            _focus = position;
            ApplySources();
        }

        private static void ApplySources()
        {
            foreach (var entry in Sources)
            {
                Light light = entry.Key;
                if (light == null) continue;
                float distance = _focus.HasValue ? Vector3.Distance(_focus.Value, light.transform.position) : 0f;
                float amount = Strength(_night, entry.Value.lamp) * DistanceWeight(distance);
                float intensity = entry.Value.intensity * amount;
                if (!Mathf.Approximately(light.intensity, intensity)) light.intensity = intensity;
                if (light.enabled != (amount > 0f)) light.enabled = amount > 0f;
            }
        }

        public static void Set(Object owner, float night)
        {
            if (!Application.isPlaying) return;
            if (_owner != owner) Find(owner);
            else if (Mathf.Approximately(night, _night)) return;
            _night = night;
            ApplySources();
            foreach (var glow in Glow)
            {
                if (glow.renderer == null) continue;
                glow.renderer.GetPropertyBlock(Block, glow.slot);
                Block.SetColor(Emission, glow.color * Strength(night, glow.lamp));
                glow.renderer.SetPropertyBlock(Block, glow.slot);
            }
        }

        private static void Find(Object owner)
        {
            _owner = owner;
            _focus = null;
            foreach (var entry in Sources)
                if (entry.Key != null) { entry.Key.intensity = entry.Value.intensity; entry.Key.range = entry.Value.range; entry.Key.enabled = true; }
            Sources.Clear();
            Glow.Clear();
            var seen = new HashSet<Renderer>();
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (light.type != LightType.Point || !light.enabled) continue;
                Transform fixture = light.transform.parent;
                string parent = fixture != null ? fixture.name : "";
                // Packed fire VFX include their own 24 m point light. The brazier already has a tuned light.
                if (parent.StartsWith("TFD_Fire"))
                {
                    Transform root = fixture;
                    while (root.parent != null && root.parent.name.StartsWith("TFD_Fire")) root = root.parent;
                    Light primary = root.parent != null && IsFire(root.parent.name)
                        ? root.parent.Find("Light")?.GetComponent<Light>() : null;
                    if ((primary != null && primary.enabled) || (root != fixture && root.Find("Point Light") != null))
                    {
                        light.enabled = false;
                        continue;
                    }
                }
                bool lamp = IsLamp(light.name, parent);
                if (!lamp && !IsFire(light.name) && !IsFire(parent)) continue;
                Sources.Add(light, (light.intensity, light.range, lamp));
                light.range = Mathf.Min(light.range, 18f);
                if (fixture == null) continue;
                foreach (Renderer renderer in fixture.GetComponentsInChildren<Renderer>(true))
                {
                    if (!seen.Add(renderer)) continue;
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        Material m = materials[i];
                        if (m == null || !m.HasProperty(Emission)) continue;
                        if (m.name.Contains(lamp ? "LanternGlow" : "Atlas_Lights"))
                            Glow.Add((renderer, i, m.GetColor(Emission), lamp));
                    }
                }
            }
        }
    }
}
