// AI-assisted: Claude Code, 07.12.2026, lantern lights are off in the day (Merve 07.12: "turn off the lantern lights in day"): every "Lantern Light" in the scene, and the glow of its glass. Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, every lamp of the palace, not only the two named "Lantern Light" (Merve 14.12: "lanterns and lamps should not be bright in the morning"). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, candle flames glow much less by day (polish list D4). Reviewed by: pending.
using System.Collections.Generic;
using UnityEngine;

namespace Ashes.Core
{
    public static class LanternLights
    {
        private static readonly string[] Lamps = { "Lantern", "Candelabra", "Chandelier", "Sconce", "Brazier" };

        /// <summary>A lamp by its own name or its prefab's; the open fires (TFD_Fire) and the soul embers are not lamps.</summary>
        public static bool IsLamp(string lightName, string parentName)
        {
            foreach (string lamp in Lamps) if ((lightName ?? "").Contains(lamp) || (parentName ?? "").Contains(lamp)) return true;
            return false;
        }

        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly List<Light> Lights = new List<Light>();
        private static readonly List<Renderer> Glass = new List<Renderer>();
        private static readonly List<Renderer> Flames = new List<Renderer>();

        /// <summary>Merve 14.12 (polish D4): candle flames glow this much by day (their light is off; the flame stays visible).</summary>
        public const float DayFlame = 0.18f;

        /// <summary>A candle flame: the pack's light atlas, not an open fire (fires keep their glow).</summary>
        public static bool IsFlame(string materialName, string rendererName, string parentName)
        {
            if (string.IsNullOrEmpty(materialName) || !materialName.Contains("Atlas_Lights")) return false;
            return !(rendererName ?? "").Contains("Fire") && !(parentName ?? "").Contains("Fire");
        }
        private static Object _owner;
        private static bool _lit;

        /// <summary>Night: lit. Day: dark. Only does something when the answer changes.</summary>
        public static void Set(Object owner, bool lit)
        {
            if (!Application.isPlaying) return;
            if (_owner != owner) Find(owner);
            else if (_lit == lit) return;
            _lit = lit;
            foreach (Light light in Lights) if (light != null) light.enabled = lit;
            foreach (Renderer r in Glass)
            {
                if (r == null) continue;
                Material[] shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == null || !shared[i].name.Contains("LanternGlow")) continue;
                    var block = new MaterialPropertyBlock();
                    if (!lit) block.SetColor(Emission, Color.black);
                    r.SetPropertyBlock(lit ? null : block, i);
                }
            }
            foreach (Renderer r in Flames)
            {
                if (r == null) continue;
                Material[] shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == null || !shared[i].HasProperty(Emission) || !IsFlame(shared[i].name, r.name, ParentName(r.transform))) continue;
                    if (lit) { r.SetPropertyBlock(null, i); continue; }
                    var block = new MaterialPropertyBlock();
                    block.SetColor(Emission, shared[i].GetColor(Emission) * DayFlame);
                    r.SetPropertyBlock(block, i);
                }
            }
        }

        private static string ParentName(Transform t) => t != null && t.parent != null ? t.parent.name : "";

        private static void Find(Object owner)
        {
            _owner = owner;
            Lights.Clear();
            Glass.Clear();
            Flames.Clear();
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (Material m in r.sharedMaterials)
                    if (m != null && IsFlame(m.name, r.name, ParentName(r.transform))) { Flames.Add(r); break; }
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (light.type == LightType.Directional || !light.enabled || !IsLamp(light.name, light.transform.parent != null ? light.transform.parent.name : "")) continue;
                Lights.Add(light);
                Transform lantern = light.transform.parent;
                if (lantern != null) Glass.AddRange(lantern.GetComponentsInChildren<Renderer>(true));
            }
        }
    }
}
