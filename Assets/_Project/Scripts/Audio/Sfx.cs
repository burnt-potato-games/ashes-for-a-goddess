// AI-assisted: Claude Code, 11.12.2026, one-line calls for game code to play Tuana's sounds (UI, 2D effect, 3D at a spot, loops) (Phase 19 Audio pass, part 1). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Audio
{
    /// <summary>
    /// The way game code plays a sound: Sfx.Ui(SoundIds.UiClick), Sfx.Play(SoundIds.ClueNew), Sfx.At(SoundIds.DoorOpen, pos).
    /// Every call is safe when no clip exists (it logs once and does nothing). UI sounds keep playing while the game is
    /// paused (the pause menu pauses the AudioListener); effects and loops pause with the game.
    /// </summary>
    public static class Sfx
    {
        /// <summary>A UI sound (2D, plays while paused).</summary>
        public static void Ui(string id, float volume = 1f) => GameAudio.Get()?.PlayUi(id, volume);

        /// <summary>A game sound with no place (2D).</summary>
        public static void Play(string id, float volume = 1f) => GameAudio.Get()?.Play2D(id, volume);

        /// <summary>A game sound at a world position (3D, fades with distance).</summary>
        public static void At(string id, Vector3 position, float volume = 1f) => GameAudio.Get()?.PlayAt(id, position, volume);

        /// <summary>
        /// Plays on an AudioSource placed in a scene (a bell in the Throne Hall): gives it the sound when it has no clip
        /// of its own, then plays it. Without a source it plays the sound in 2D.
        /// </summary>
        public static void PlayOn(AudioSource source, string id, float volume = 1f)
        {
            if (source == null) { Play(id, volume); return; }
            if (source.clip == null)
            {
                AudioClip clip = SoundBank.Pick(id);
                if (clip == null) return;
                source.clip = clip;
            }
            source.volume = Mathf.Clamp01(volume * GameAudio.SfxVolume);
            source.Play();
        }

        /// <summary>Starts a named loop (e.g. "thinking"); a second start with the same key keeps the one playing.</summary>
        public static void StartLoop(string key, string id, bool ui, float volume = 1f) => GameAudio.Get()?.StartLoop(key, id, ui, volume);

        /// <summary>Stops a named loop (fades out quickly).</summary>
        public static void StopLoop(string key) => GameAudio.Find()?.StopLoop(key);

        /// <summary>A person murmurs (one fixed take of their voice, their own pitch) for at least this many more seconds.</summary>
        public static void Murmur(string voiceId, string person, float seconds) => GameAudio.Get()?.Murmur(voiceId, person, seconds);

        public static void StopMurmur() => GameAudio.Find()?.StopMurmur();

        /// <summary>A sound through a low-pass filter (carpet steps); 2D when no position is given.</summary>
        public static void Muffled(string id, Vector3? position, float volume = 1f) => GameAudio.Get()?.PlayMuffled(id, position, volume);

        /// <summary>Gives the buttons, toggles and sliders under a root their hover and click sounds (UI built at runtime).</summary>
        public static void HookUi(GameObject root) => UISoundHook.AttachAll(root);
    }
}
