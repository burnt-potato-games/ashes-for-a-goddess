// AI-assisted: Claude Code, 07.12.2026, lantern lights are off in the day (Merve 07.12: "turn off the lantern lights in day"): every "Lantern Light" in the scene, and the glow of its glass. Reviewed by: pending.
using System.Collections.Generic;
using UnityEngine;

namespace Ashes.Core
{
    public static class LanternLights
    {
        private const string LightName = "Lantern Light";
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly List<Light> Lights = new List<Light>();
        private static readonly List<Renderer> Glass = new List<Renderer>();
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
        }

        private static void Find(Object owner)
        {
            _owner = owner;
            Lights.Clear();
            Glass.Clear();
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (light.name != LightName || !light.enabled) continue;
                Lights.Add(light);
                Transform lantern = light.transform.parent;
                if (lantern != null) Glass.AddRange(lantern.GetComponentsInChildren<Renderer>(true));
            }
        }
    }
}
