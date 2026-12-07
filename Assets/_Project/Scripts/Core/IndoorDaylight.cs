// AI-assisted: Claude Code, 07.12.2026, with the lanterns off by day the rooms were too dark to play in: under a roof, by day, the ambient light is raised; outside and at night nothing changes. Reviewed by: pending.
using Ashes.Level;
using Ashes.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashes.Core
{
    public class IndoorDaylight : MonoBehaviour
    {
        [Tooltip("How many times brighter the ambient light is in a room by day.")]
        [SerializeField, Range(1f, 5f)] private float _roomLight = 2f;

        private LightingPreset _preset;
        private float _now = 1f, _roof;
        private Transform _sahra;
        private float _next;

        public static void Remember(DayNightManager day, LightingPreset preset)
        {
            if (!Application.isPlaying) return;
            IndoorDaylight light = day.GetComponent<IndoorDaylight>();
            if (light == null) light = day.gameObject.AddComponent<IndoorDaylight>();
            light._preset = preset;
            light.Apply();
        }

        private void Update()
        {
            if (Time.time >= _next)
            {
                _next = Time.time + 0.3f;
                if (_sahra == null)
                {
                    PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
                    if (player != null) _sahra = player.transform;
                }
                _roof = _sahra != null && Physics.Raycast(_sahra.position + Vector3.up * 2.2f, Vector3.up, 40f, 1, QueryTriggerInteraction.Ignore) ? 1f : 0f;
            }
            float day = 1f - Mathf.Clamp01(_preset.NightVolumeWeight);
            float want = Mathf.Lerp(1f, _roomLight, _roof * day);
            if (Mathf.Abs(want - _now) < 0.005f) return;
            _now = Mathf.MoveTowards(_now, want, Time.deltaTime * 1.2f);
            Apply();
        }

        private void Apply()
        {
            if (RenderSettings.ambientMode == AmbientMode.Skybox)
            {
                RenderSettings.ambientIntensity = _preset.AmbientIntensity * _now;
                return;
            }
            RenderSettings.ambientSkyColor = _preset.AmbientSky * _now;
            RenderSettings.ambientEquatorColor = _preset.AmbientEquator * _now;
            RenderSettings.ambientGroundColor = _preset.AmbientGround * _now;
            if (RenderSettings.ambientMode == AmbientMode.Flat) RenderSettings.ambientLight = _preset.AmbientSky * _now;
        }
    }
}
