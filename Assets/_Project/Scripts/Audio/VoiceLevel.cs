// AI-assisted: Claude Code, 14.12.2026, brings every character's recordings to the same loudness while they play (Merve: "Vashir's voice is almost non hearable"). Reviewed by: pending.
using System;
using UnityEngine;

namespace Ashes.Audio
{
    /// <summary>On the voice source: louder than full volume allows, with a soft ceiling so nothing crackles.</summary>
    public class VoiceLevel : MonoBehaviour
    {
        private volatile float _gain = 1f;

        public float Gain { get => _gain; set => _gain = value; }

        // Runs on the audio thread for every block of the voice.
        private void OnAudioFilterRead(float[] data, int channels)
        {
            float gain = _gain;
            if (gain > 0.999f && gain < 1.001f) return;
            for (int i = 0; i < data.Length; i++) data[i] = Soft(data[i] * gain);
        }

        /// <summary>Unchanged up to 0.7, then bends toward 1.</summary>
        public static float Soft(float x)
        {
            float a = Math.Abs(x);
            if (a <= 0.7f) return x;
            float bent = 0.7f + 0.3f * (float)Math.Tanh((a - 0.7f) / 0.3f);
            return x < 0f ? -bent : bent;
        }
    }
}
