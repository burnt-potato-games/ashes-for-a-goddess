// AI-assisted: Claude Code, 09.12.2026, full-screen story videos: the Prologue "Ash" after New Game, the Epilogue "The Long Flame" (romance or comrade route) when Chapter 7 ends, then back to the Title (Phase 14 stand-in until the visual-novel cutscene player exists). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, tells how far the video is, for its sound cues (polish list B2). Reviewed by: pending.
// AI-assisted: Codex, 19.12.2026, play the embedded cutscene mix through Voice. Review pending.
using System;
using Ashes.Audio;
using System.Collections;
using Ashes.Core;
using Ashes.Dialogue;
using Ashes.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Ashes.UI
{
    /// <summary>
    /// Plays Tuana's captioned story videos full screen over everything (canvas order 600, above the Celestial motion).
    /// Builds itself from code and survives scene loads, so no scene or prefab holds it. The clips are loaded from
    /// Assets/_Project/Cinematics/Resources/StoryVideos. Space, Enter or Esc skips (after half a second).
    /// The Prologue is started by TitleMenu.NewGame; the Epilogue starts on its own when the chapter flow finishes.
    /// </summary>
    public sealed class StoryVideo : MonoBehaviour
    {
        public const string Prologue = "StoryVideos/V_Prologue_Ash";
        public const string EpilogueRomance = "StoryVideos/V_Epilogue_LongFlame_Romance";
        public const string EpilogueComrade = "StoryVideos/V_Epilogue_LongFlame_Comrade";

        /// <summary>The scene loaded after the Epilogue (Credits do not exist yet, Phase 21).</summary>
        public const string TitleScene = "Title";

        /// <summary>A skip key pressed sooner than this after the start is ignored (the New Game key press).</summary>
        public const float SkipDelay = 0.5f;

        /// <summary>The longest wait for a clip to prepare before the video is given up.</summary>
        public const float PrepareTimeout = 10f;

        public const int SortingOrder = 600;

        private static StoryVideo _instance;
        private static GameManager _hookedGame;

        private Canvas _canvas;
        private RawImage _screen;
        private VideoPlayer _player;
        private AudioSource _soundtrack;
        public static bool HasSoundtrack => _instance != null && _instance._player != null &&
            _instance._player.clip != null && _instance._player.clip.audioTrackCount > 0;
        private RenderTexture _texture;
        private Coroutine _running;
        private bool _reachedEnd;
        private bool _holdingBlack;

        /// <summary>True while a story video is on screen.</summary>
        public static bool Playing => _instance != null && _instance._running != null;

        /// <summary>Seconds into the video on show, or -1 when none plays (GameAudio times its sounds by it).</summary>
        public static double Seconds => _instance != null && _instance._player != null && _instance._running != null ? _instance._player.time : -1d;

        /// <summary>The video that just started (its Resources path).</summary>
        public static event Action<string> Started;

        /// <summary>The video ended or was skipped (its Resources path).</summary>
        public static event Action<string> Ended;

        /// <summary>
        /// The Epilogue for this run: Romance when Zafir's saved Affection is 60 or more, else Comrade
        /// (the same rule as NPCBrain.GetRoute). No saved Affection = Comrade.
        /// </summary>
        public static string EpilogueFor(AshesSaveData state)
        {
            if (state?.Values != null
                && state.Values.TryGetValue("Zafir", out var zafir)
                && zafir != null
                && zafir.TryGetValue(NPCBrain.Affection, out int affection)
                && affection >= NPCBrain.RomanceAffection)
            {
                return EpilogueRomance;
            }
            return EpilogueComrade;
        }

        /// <summary>
        /// Plays the clip at this Resources path, then calls onDone. Returns false (and calls nothing) when the clip
        /// is missing or a video is already playing, so the caller can go on without it.
        /// holdBlack: the screen stays black after the video until the next scene has loaded (for a scene change in onDone).
        /// </summary>
        public static bool Play(string resourcePath, Action onDone, bool holdBlack = false)
        {
            if (Playing) return false;
            VideoClip clip = Resources.Load<VideoClip>(resourcePath);
            if (clip == null)
            {
                Debug.LogWarning("[Ashes Story] No video at Resources/" + resourcePath + "; going on without it.");
                return false;
            }
            StoryVideo video = GetOrCreate();
            video._running = video.StartCoroutine(video.PlayRoutine(resourcePath, clip, onDone, holdBlack));
            return true;
        }

        // ------------------------------------------------------------------ the Epilogue hook

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            _hookedGame = null;
            Started = null;
            Ended = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void HookFlow()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TryHookGame();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TryHookGame();
            if (_instance != null && _instance._holdingBlack && _instance._running == null) _instance.Hide();
        }

        // The GameManager lives across scenes; listen to its flow once (a new one after a domain reload or a test).
        private static void TryHookGame()
        {
            GameManager game = GameManager.Instance;
            if (game == null || game == _hookedGame || game.Flow == null) return;
            if (_hookedGame != null && _hookedGame.Flow != null) _hookedGame.Flow.Finished -= OnStoryFinished;
            _hookedGame = game;
            game.Flow.Finished += OnStoryFinished;
        }

        // Chapter 7 ended (GameManager has already saved "Epilogue"): the Epilogue, then the Title.
        private static void OnStoryFinished()
        {
            GameManager game = GameManager.Instance;
            string epilogue = EpilogueFor(game != null ? game.State : null);
            Debug.Log("[Ashes Story] The story is finished: " + epilogue);
            PlayerInputRouter router = FindFirstObjectByType<PlayerInputRouter>();
            if (router != null) router.SetMode(InputMode.None);
            if (!Play(epilogue, () => SceneManager.LoadScene(TitleScene), holdBlack: true))
                SceneManager.LoadScene(TitleScene);
        }

        // ------------------------------------------------------------------ playback

        private static StoryVideo GetOrCreate()
        {
            if (_instance != null) return _instance;
            var root = new GameObject("UI_StoryVideo", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(VideoPlayer));
            DontDestroyOnLoad(root);
            _instance = root.AddComponent<StoryVideo>();
            _instance.Build();
            return _instance;
        }

        private void Build()
        {
            _canvas = GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = SortingOrder;

            // Black behind the video (bars on screens that are not 16:9); it also stops clicks on the menu behind.
            var backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(transform, false);
            Stretch((RectTransform)backdrop.transform);
            Image black = backdrop.GetComponent<Image>();
            black.color = Color.black;
            black.raycastTarget = true;

            // Fit, not fill: the captions at the bottom of the video are never cut off.
            var screen = new GameObject("Screen", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            screen.transform.SetParent(transform, false);
            Stretch((RectTransform)screen.transform);
            _screen = screen.GetComponent<RawImage>();
            _screen.raycastTarget = false;
            screen.GetComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;

            _player = GetComponent<VideoPlayer>();
            _player.playOnAwake = false;
            _player.isLooping = false;
            _player.skipOnDrop = true;
            _player.waitForFirstFrame = true;
            _soundtrack = gameObject.AddComponent<AudioSource>();
            _soundtrack.playOnAwake = false;
            _soundtrack.spatialBlend = 0f;
            _soundtrack.priority = 16;
            AudioMixing.Route(_soundtrack, MixGroup.Voice);
            _player.renderMode = VideoRenderMode.RenderTexture;
            _player.loopPointReached += _ => _reachedEnd = true;

            _canvas.enabled = false;
        }

        private IEnumerator PlayRoutine(string path, VideoClip clip, Action onDone, bool holdBlack)
        {
            int width = Mathf.Max(1, (int)clip.width), height = Mathf.Max(1, (int)clip.height);
            if (_texture == null || _texture.width != width || _texture.height != height)
            {
                if (_texture != null) _texture.Release();
                _texture = new RenderTexture(width, height, 0) { name = "RT_StoryVideo" };
            }
            _screen.GetComponent<AspectRatioFitter>().aspectRatio = (float)width / height;

            _holdingBlack = false;
            _reachedEnd = false;
            _screen.texture = null;
            _screen.color = Color.black;
            _canvas.enabled = true;

            _player.clip = clip;
            _player.audioOutputMode = HasSoundtrack ? VideoAudioOutputMode.AudioSource : VideoAudioOutputMode.None;
            if (HasSoundtrack)
            {
                _soundtrack.volume = GameAudio.VoiceVolume;
                _player.controlledAudioTrackCount = 1;
                _player.EnableAudioTrack(0, true);
                _player.SetTargetAudioSource(0, _soundtrack);
            }
            _player.targetTexture = _texture;
            _player.Prepare();
            for (float t = 0f; !_player.isPrepared && t < PrepareTimeout; t += Time.unscaledDeltaTime) yield return null;

            if (_player.isPrepared)
            {
                Started?.Invoke(path);
                _player.Play();
                _screen.texture = _texture;
                _screen.color = Color.white;
                float shown = 0f;
                while (!_reachedEnd)
                {
                    shown += Time.unscaledDeltaTime;
                    if (shown >= SkipDelay && SkipPressed()) break;
                    yield return null;
                }
            }
            else
            {
                Debug.LogWarning("[Ashes Story] " + path + " did not prepare in " + PrepareTimeout + " s; going on without it.");
            }

            _player.Stop();
            _soundtrack.Stop();
            _screen.texture = null;
            _screen.color = Color.black;
            _holdingBlack = holdBlack;
            _running = null;
            Ended?.Invoke(path);
            onDone?.Invoke();

            if (holdBlack) yield break; // hidden in OnSceneLoaded once the next scene is in
            // Two frames of black, so the next screen (the loading ritual) is up before the video's canvas goes.
            yield return null;
            yield return null;
            if (_running == null) Hide();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void Hide()
        {
            _holdingBlack = false;
            _player.clip = null;
            _canvas.enabled = false;
        }

        private static bool SkipPressed()
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null
                && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame);
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            if (_texture != null) _texture.Release();
        }
    }
}
