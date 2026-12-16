// AI-assisted: Claude Code, 15.12.2026, the Brightness setting: adds its exposure to every post-processing volume of the scene at run time, the assets stay as they are (polish list B8, Merve 14.12 "the night is hard to see"). Reviewed by: pending.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Ashes.Core
{
    /// <summary>
    /// GameSettings.Brightness in exposure stops. Each scene load it takes the run-time copies of the scene's volume
    /// profiles and adds the brightness to their Color Adjustments exposure (blended volumes stay blended: every one
    /// moves by the same amount). A scene with no exposure of its own gets one global volume for it.
    /// </summary>
    public class BrightnessControl : MonoBehaviour
    {
        private readonly Dictionary<ColorAdjustments, float> _base = new Dictionary<ColorAdjustments, float>();
        private static BrightnessControl _instance;

        /// <summary>The exposure for a volume whose own exposure is baseStops.</summary>
        public static float Exposure(float baseStops, float brightness) => baseStops + GameSettings.SnapBrightness(brightness);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (_instance != null) return;
            var go = new GameObject("BrightnessControl");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<BrightnessControl>();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            GameSettings.Changed += Apply;
            Collect();
            Apply();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            GameSettings.Changed -= Apply;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Collect();
            Apply();
        }

        private void Collect()
        {
            _base.Clear();
            foreach (Volume v in FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (v == null || (!v.HasInstantiatedProfile() && v.sharedProfile == null)) continue;
                VolumeProfile profile = v.profile; // a run-time copy: the asset is not touched
                if (profile.TryGet(out ColorAdjustments ca) && ca.postExposure.overrideState && !_base.ContainsKey(ca)) _base[ca] = ca.postExposure.value;
            }
            if (_base.Count > 0) return;
            // Nothing sets the exposure: one global volume of our own carries it.
            var go = new GameObject("Brightness Volume");
            go.transform.SetParent(transform, false);
            Volume own = go.AddComponent<Volume>();
            own.isGlobal = true;
            own.priority = -50f;
            ColorAdjustments mine = own.profile.Add<ColorAdjustments>(true);
            mine.postExposure.overrideState = true;
            _base[mine] = 0f;
        }

        private void Apply()
        {
            float b = GameSettings.Brightness;
            foreach (KeyValuePair<ColorAdjustments, float> pair in _base)
                if (pair.Key != null) pair.Key.postExposure.value = Exposure(pair.Value, b);
        }
    }
}
