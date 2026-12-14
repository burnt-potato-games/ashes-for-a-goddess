// AI-assisted: Claude Code, 04.12.2026, plays the Celestial kit's frame-by-frame animations (Opening, Eclipse, Ember Burn, Astrolabe Iris, Loading Ritual) over the game with the kit's scene mattes, and hooks them to the game flow (Phase 15 Celestial motion). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, the Opening loops without falling apart (a still covers the seek), and the frames of its moons and title for the sounds. Reviewed by: pending.
using System;
using System.Collections;
using Ashes.Core;
using Ashes.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Ashes.UI
{
    /// <summary>The kit's eight animations that are played from their rendered frames (11_Motion).</summary>
    public enum CelestialClip
    {
        Opening,
        Eclipse,
        EmberBurn,
        AstrolabeIris,
        LoadingRitual,
    }

    /// <summary>
    /// UI_CelestialMotion (DontDestroyOnLoad, one per game). Tuana's frames are encoded as VP8 WebM with alpha
    /// (Assets/_Project/UI/Celestial/Motion); transitions are stacked videos, the overlay on top and the kit's matte below
    /// (R = outgoing scene A, G = incoming scene B), so the two can never drift apart. Final = A·R + B·G, then the overlay.
    /// Scene A is the last frame of the outgoing scene (a screen capture); scene B is the live game under this canvas.
    /// Where it plays: the Opening on the first title screen; the Loading Ritual for Title → Palace (live destination,
    /// proverb and the real load %, the baked kit text was cut out of the frames); the Eclipse at nightfall; the Ember
    /// Burn when a chapter ends and the next begins (and for Restart Chapter); the Astrolabe Iris for Quit to Title.
    /// Video time is unscaled, so it also plays while the game is paused.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class CelestialMotion : MonoBehaviour
    {
        public const float Fps = 30f;

        // Frame marks from the kit's beat sheets (frame = seconds × 30).
        public const int OpeningPressAnyKeyFrame = 234; // 7.8 s: "Press any key" breathes
        public const int OpeningLoopFrom = 240;         // a keyframe; the loop runs to the last frame
        // After a seek the video's transparency only comes right at its own next keyframe, ten frames later: until then the
        // picture falls apart into blocks (Merve 14.12: "it glitches right before it ends"). A still covers those frames.
        public const int SeekSettleFrames = 12;
        private const float StillFadeSeconds = 0.4f;
        // The eight moons come up one after the other, then the title writes itself (measured from the frames).
        public const int OpeningFirstMoonFrame = 74, OpeningMoonEvery = 4, OpeningMoons = 8, OpeningTitleFrame = 156;
        public const int IrisClosedFrame = 36;          // 1.2 s: closed, scene A released
        public const int LoadingLoopFrom = 60;          // 2.0 s: the dust circles while the scene loads
        public const int LoadingLoopTo = 180;           // 6.0 s
        public const int LoadingBurstFrame = 183;       // 6.1 s: 100 %, the dust bursts

        [Header("Pieces (set by the builder)")]
        [SerializeField] private VideoPlayer _player;
        [SerializeField] private RawImage _hold;
        [SerializeField] private RawImage _blend;
        [SerializeField] private RawImage _overlay;
        [SerializeField] private Image _stage;

        [Header("Loading ritual (live text)")]
        [SerializeField] private CanvasGroup _loadingText;
        [SerializeField] private RingText _ring;
        [SerializeField] private TMP_Text _percent;
        [SerializeField] private TMP_Text _proverb;
        [SerializeField] private string _palaceDestination = "SAMA'ZAR";
        [SerializeField, TextArea] private string[] _proverbs = { "\"By the last light\" is a serious oath. Say it only if you mean to keep it." };

        [Header("Clips")]
        [SerializeField] private VideoClip _opening;
        [SerializeField] private VideoClip _eclipse;
        [SerializeField] private VideoClip _emberBurn;
        [SerializeField] private VideoClip _iris;
        [SerializeField] private VideoClip _loading;

        [Header("Where they play")]
        [SerializeField] private bool _eclipseAtNightfall = true;
        [SerializeField] private bool _burnBetweenChapters = true;

        private RenderTexture _video;
        private RenderTexture _sceneA;
        private Coroutine _running;
        private Coroutine _rolling;
        private bool _rollingOn;
        private bool _haveRollingFrame;
        private GameManager _game;
        private int _lastChapter;
        private bool _firstFrame;
        private RawImage _still;        // the last good frame while the video seeks (Opening loop)
        private RenderTexture _stillFrame;
        private long _stillUntil;
        private bool _flipA;
        private bool _keyPressed;

        public static CelestialMotion Instance { get; private set; }

        /// <summary>True once the Opening has been seen this session (the title shows it only once).</summary>
        public static bool OpeningPlayed { get; private set; }

        /// <summary>The animation on screen, or null.</summary>
        public CelestialClip? Current { get; private set; }

        public bool Busy => _running != null;

        /// <summary>An animation started / ended (tests and other UI listen).</summary>
        public event Action<CelestialClip> Started;
        public event Action<CelestialClip> Finished;

        /// <summary>How many of the Opening's moons have appeared by this frame.</summary>
        public static int MoonsUp(long frame) => frame < OpeningFirstMoonFrame ? 0 : (int)Math.Min(OpeningMoons, (frame - OpeningFirstMoonFrame) / OpeningMoonEvery + 1);

        // ------------------------------------------------------------------ life

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (transform.parent == null) DontDestroyOnLoad(gameObject);
            _flipA = SystemInfo.graphicsUVStartsAtTop;
            // Own copies, so runtime values never write into the material assets.
            if (_overlay != null && _overlay.material != null) _overlay.material = new Material(_overlay.material);
            if (_blend != null && _blend.material != null) _blend.material = new Material(_blend.material);
            if (_player != null)
            {
                _player.playOnAwake = false;
                _player.isLooping = false;
                _player.renderMode = VideoRenderMode.RenderTexture;
                _player.audioOutputMode = VideoAudioOutputMode.None;
                _player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
                _player.waitForFirstFrame = true;
                _player.skipOnDrop = true;
                _player.sendFrameReadyEvents = true;
                _player.frameReady += (_, __) => _firstFrame = true;
            }
            HideAll();
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Bind();
        }

        private void Start() => Bind();

        private void OnDisable()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Unbind();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_video != null) _video.Release();
            if (_sceneA != null) _sceneA.Release();
            if (_stillFrame != null) _stillFrame.Release();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Bind();

        private void Bind()
        {
            GameManager game = GameManager.Instance;
            if (game == _game) return;
            Unbind();
            _game = game;
            if (_game == null || _game.Flow == null) return;
            _game.Flow.PhaseChanged += OnPhaseChanged;
            _game.Flow.ChapterStarted += OnChapterStarted;
            _lastChapter = _game.Flow.IsRunning ? _game.Flow.Chapter : 0;
        }

        private void Unbind()
        {
            if (_game != null && _game.Flow != null)
            {
                _game.Flow.PhaseChanged -= OnPhaseChanged;
                _game.Flow.ChapterStarted -= OnChapterStarted;
            }
            _game = null;
        }

        // ------------------------------------------------------------------ game flow hooks

        private void OnPhaseChanged(DayPhase old, DayPhase phase)
        {
            if (_eclipseAtNightfall && old == DayPhase.Day && phase == DayPhase.Night && !Busy) Play(CelestialClip.Eclipse);
            if (phase == DayPhase.Ending && _burnBetweenChapters) StartRollingCapture();
        }

        private void OnChapterStarted(ChapterInfo info)
        {
            // The ending's last frame was captured every frame until now: it becomes scene A of the burn.
            bool hadFrame = StopRollingCapture();
            bool next = _lastChapter > 0 && info.Number > _lastChapter;
            _lastChapter = info.Number;
            if (_burnBetweenChapters && next && hadFrame && !Busy) Run(PlayRoutine(CelestialClip.EmberBurn, captureA: false));
        }

        private void StartRollingCapture()
        {
            if (_rolling != null) return;
            _rollingOn = true;
            _haveRollingFrame = false;
            _rolling = StartCoroutine(RollingCapture());
        }

        private bool StopRollingCapture()
        {
            _rollingOn = false;
            if (_rolling != null) StopCoroutine(_rolling);
            _rolling = null;
            bool had = _haveRollingFrame;
            _haveRollingFrame = false;
            return had;
        }

        private IEnumerator RollingCapture()
        {
            while (_rollingOn)
            {
                yield return EndOfFrame();
                if (!_rollingOn) break;
                if (ConversationController.AnyOpen) continue; // the ending waits for the talk to close
                CaptureSceneA();
                _haveRollingFrame = true;
            }
            _rolling = null;
        }

        // ------------------------------------------------------------------ public API

        /// <summary>Plays a transition over the live game: scene A = this frame, scene B = the game as it changes.</summary>
        public void Play(CelestialClip clip)
        {
            Run(PlayRoutine(clip, captureA: true));
        }

        /// <summary>Ember Burn around a change (Restart Chapter): scene A is captured first, then the change runs.</summary>
        public Coroutine BurnAround(Action change)
        {
            return Run(BurnRoutine(change));
        }

        /// <summary>
        /// The Opening on the title screen; onReveal runs when the player presses a key at the end.
        /// False when another animation is on screen (the caller shows its menu at once).
        /// </summary>
        public bool PlayOpening(Action onReveal)
        {
            return Run(OpeningRoutine(onReveal)) != null;
        }

        /// <summary>The title was reached another way (Quit to Title): don't play the Opening there any more.</summary>
        public static void MarkOpeningSeen() => OpeningPlayed = true;

        /// <summary>The loading ritual while startLoad loads the palace (GameManager.StartInScene).</summary>
        public void LoadWithRitual(Action startLoad, Func<float> progress, Func<bool> done, string destination = null)
        {
            Run(LoadingRoutine(startLoad, progress, done, string.IsNullOrEmpty(destination) ? _palaceDestination : destination), force: true);
        }

        /// <summary>The astrolabe iris closes, the scene loads behind it, and it opens on the new scene.</summary>
        public void LoadWithIris(string sceneName)
        {
            Run(IrisLoadRoutine(sceneName), force: true);
        }

        /// <summary>The video frame on screen (-1 when nothing plays).</summary>
        public long Frame => Current != null && _player != null ? _player.frame : -1;

        /// <summary>Same as any key on the Opening (tests; a click could call it too).</summary>
        public void PressAnyKey() => _keyPressed = true;

        /// <summary>Tests and previews: plays a transition with this texture as scene A (no screen capture).</summary>
        public void Play(CelestialClip clip, Texture sceneA, bool flipped = false)
        {
            UseSceneA(sceneA, flipped);
            Run(PlayRoutine(clip, captureA: false));
        }

        /// <summary>Tests and previews: use this texture as scene A instead of a screen capture.</summary>
        public void UseSceneA(Texture texture, bool flipped)
        {
            EnsureSceneA();
            Graphics.Blit(texture, _sceneA);
            _flipA = flipped;
        }

        /// <summary>The kit's percent curve for the loading ritual (k = t / 6 s; 100 % at 6.1 s).</summary>
        public static float KitPercent(float seconds)
        {
            if (seconds >= 6.1f) return 100f;
            float k = Mathf.Clamp01(seconds / 6f);
            float p = k < 0.35f ? k / 0.35f * 0.42f
                : k < 0.55f ? 0.42f + (k - 0.35f) / 0.2f * 0.08f
                : k < 0.85f ? 0.5f + (k - 0.55f) / 0.3f * 0.42f
                : 0.92f + (k - 0.85f) / 0.15f * 0.08f;
            return Mathf.Round(p * 100f);
        }

        /// <summary>The live text's opacity in the ritual: in at 0.8 s (0.6 s), out from 6.2 s (0.8 s) with the overlay.</summary>
        public static float LoadingTextAlpha(float seconds)
        {
            if (seconds < 0.8f) return 0f;
            if (seconds < 1.4f) return (seconds - 0.8f) / 0.6f;
            if (seconds < 6.2f) return 1f;
            return Mathf.Clamp01(1f - (seconds - 6.2f) / 0.8f);
        }

        // ------------------------------------------------------------------ routines

        private Coroutine Run(IEnumerator routine, bool force = false)
        {
            if (_running != null)
            {
                if (!force) return null;
                StopCoroutine(_running);
                EndClip();
            }
            _running = StartCoroutine(Wrap(routine));
            return _running;
        }

        private IEnumerator Wrap(IEnumerator routine)
        {
            yield return routine;
            _running = null;
        }

        private IEnumerator PlayRoutine(CelestialClip clip, bool captureA)
        {
            yield return Prepare(clip);
            if (captureA)
            {
                yield return EndOfFrame();
                CaptureSceneA();
            }
            ShowHoldA();
            yield return PlayFrames(clip, null);
        }

        private IEnumerator BurnRoutine(Action change)
        {
            yield return Prepare(CelestialClip.EmberBurn);
            yield return EndOfFrame();
            CaptureSceneA();
            ShowHoldA();
            change?.Invoke();
            yield return PlayFrames(CelestialClip.EmberBurn, null);
        }

        private IEnumerator OpeningRoutine(Action onReveal)
        {
            OpeningPlayed = true;
            yield return Prepare(CelestialClip.Opening);
            SetStage(1f);
            _keyPressed = false;
            IDisposable listener = InputSystem.onAnyButtonPress.Call(_ => _keyPressed = true);
            bool skipRequested = false;
            yield return PlayFrames(CelestialClip.Opening, frame =>
            {
                if (_keyPressed && frame < OpeningPressAnyKeyFrame && !skipRequested)
                {
                    // A key during the build-up skips to the title (the kit's press-any-key part).
                    skipRequested = true;
                    _keyPressed = false;
                    return OpeningLoopFrom;
                }
                if (frame >= OpeningPressAnyKeyFrame && _keyPressed) return -2; // finish: fade out
                if (frame >= ClipFrames(CelestialClip.Opening) - 2) return OpeningLoopFrom; // breathe until a key
                return -1;
            }, fadeOutSeconds: 0.8f, onFadeStart: onReveal);
            listener.Dispose();
            SetStage(0f);
        }

        private IEnumerator LoadingRoutine(Action startLoad, Func<float> progress, Func<bool> done, string destination)
        {
            yield return Prepare(CelestialClip.LoadingRitual);
            ShowHoldBlack();
            if (_ring != null) _ring.SetText(destination.ToUpperInvariant() + "  ·  LOADING  ·");
            if (_proverb != null) _proverb.text = _proverbs != null && _proverbs.Length > 0 ? _proverbs[UnityEngine.Random.Range(0, _proverbs.Length)] : "";
            if (_percent != null) _percent.text = "0%";
            if (_loadingText != null) { _loadingText.alpha = 0f; _loadingText.gameObject.SetActive(true); }
            startLoad?.Invoke();
            float started = -1f;
            yield return PlayFrames(CelestialClip.LoadingRitual, frame =>
            {
                if (started < 0f) started = Time.unscaledTime;
                float elapsed = Time.unscaledTime - started;
                bool finished = done == null || done();
                float t = frame / Fps;
                float shown = KitPercent(elapsed);
                if (!finished) shown = Mathf.Min(shown, Mathf.Floor(Mathf.Clamp01(progress != null ? progress() : 0f) * 99f));
                if (_percent != null) _percent.text = (frame >= LoadingBurstFrame ? 100 : (int)shown) + "%";
                float alpha = LoadingTextAlpha(t);
                if (_loadingText != null) _loadingText.alpha = alpha;
                if (_ring != null) _ring.SetAlpha(1f);
                // While the scene is still loading, the dust keeps circling (the kit's 2–6 s part).
                if (frame >= LoadingLoopTo && !finished) return LoadingLoopFrom;
                return -1;
            });
            if (_loadingText != null) _loadingText.gameObject.SetActive(false);
        }

        private IEnumerator IrisLoadRoutine(string sceneName)
        {
            OpeningPlayed = true; // back at the title, the menu shows straight away
            yield return Prepare(CelestialClip.AstrolabeIris);
            yield return EndOfFrame();
            CaptureSceneA();
            ShowHoldA();
            AsyncOperation load = null;
            yield return PlayFrames(CelestialClip.AstrolabeIris, frame =>
            {
                if (frame < IrisClosedFrame) return -1;
                if (load == null)
                {
                    Time.timeScale = 1f;
                    AudioListener.pause = false;
                    load = SceneManager.LoadSceneAsync(sceneName);
                }
                return load.isDone ? -1 : -3; // -3 = hold this frame
            });
        }

        // ------------------------------------------------------------------ playback

        private VideoClip ClipFor(CelestialClip clip)
        {
            switch (clip)
            {
                case CelestialClip.Opening: return _opening;
                case CelestialClip.Eclipse: return _eclipse;
                case CelestialClip.EmberBurn: return _emberBurn;
                case CelestialClip.AstrolabeIris: return _iris;
                default: return _loading;
            }
        }

        /// <summary>Frame count of each clip (the kit's beat sheets).</summary>
        public static int ClipFrames(CelestialClip clip)
        {
            switch (clip)
            {
                case CelestialClip.Opening: return 286;
                case CelestialClip.Eclipse: return 139;
                case CelestialClip.EmberBurn: return 109;
                case CelestialClip.AstrolabeIris: return 97;
                default: return 217;
            }
        }

        /// <summary>True for the clips with a scene matte under the overlay.</summary>
        public static bool HasMatte(CelestialClip clip) => clip != CelestialClip.Opening;

        private IEnumerator Prepare(CelestialClip clip)
        {
            VideoClip video = ClipFor(clip);
            if (_player == null || video == null) yield break;
            int w = (int)video.width, h = (int)video.height;
            if (_video == null || _video.width != w || _video.height != h)
            {
                if (_video != null) _video.Release();
                _video = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { name = "CelestialVideo" };
                _video.Create();
            }
            _player.clip = video;
            _player.targetTexture = _video;
            _player.Prepare();
            float until = Time.realtimeSinceStartup + 5f;
            while (!_player.isPrepared && Time.realtimeSinceStartup < until) yield return null;
        }

        /// <summary>
        /// Plays the prepared clip. rule(frame) returns -1 to go on, a frame number to jump to, -2 to finish with a fade,
        /// -3 to hold the current frame.
        /// </summary>
        private IEnumerator PlayFrames(CelestialClip clip, Func<long, long> rule, float fadeOutSeconds = 0f, Action onFadeStart = null)
        {
            if (_player == null || ClipFor(clip) == null || !_player.isPrepared)
            {
                HideAll();
                yield break;
            }
            Current = clip;
            Started?.Invoke(clip);
            bool matte = HasMatte(clip);
            SetMaterial(_overlay, stacked: matte);
            SetMaterial(_blend, stacked: true);
            _firstFrame = false;
            _player.frame = 0;
            _player.Play();
            float waitUntil = Time.realtimeSinceStartup + 2f;
            while (!_firstFrame && Time.realtimeSinceStartup < waitUntil) yield return null;

            _overlay.texture = _video;
            _overlay.gameObject.SetActive(true);
            _overlay.color = Color.white;
            if (matte)
            {
                _blend.texture = _video;
                _blend.gameObject.SetActive(true);
                _blend.color = Color.white;
            }
            if (_hold != null) _hold.gameObject.SetActive(false);

            long last = ClipFrames(clip) - 1;
            bool paused = false;
            while (true)
            {
                long frame = _player.frame;
                TickStill(frame);
                long next = rule != null ? rule(frame) : -1;
                if (next == -2) break;
                if (next == -3)
                {
                    if (!paused) { _player.Pause(); paused = true; }
                }
                else
                {
                    if (paused) { _player.Play(); paused = false; }
                    if (next >= 0)
                    {
                        if (!matte) HoldStill(next + SeekSettleFrames);
                        // Seeking is asynchronous: wait until the player is really back before asking the rule again.
                        _player.frame = next;
                        float seekUntil = Time.realtimeSinceStartup + 0.5f;
                        do { yield return null; } while (_player.frame > next + 15 && Time.realtimeSinceStartup < seekUntil);
                        continue;
                    }
                    if (frame >= last || (!_player.isPlaying && frame > 0)) break;
                }
                yield return null;
            }

            if (fadeOutSeconds > 0f)
            {
                onFadeStart?.Invoke();
                Color stage = _stage != null ? _stage.color : Color.clear;
                for (float t = 0f; t < fadeOutSeconds; t += Time.unscaledDeltaTime)
                {
                    float a = 1f - t / fadeOutSeconds;
                    bool stillOnly = StillOn && _stillUntil >= 0; // mid-seek: the live picture stays hidden
                    _overlay.color = new Color(1f, 1f, 1f, stillOnly ? 0f : a);
                    if (StillOn) _still.color = new Color(1f, 1f, 1f, Mathf.Min(_still.color.a, a));
                    if (_stage != null) _stage.color = new Color(stage.r, stage.g, stage.b, a);
                    yield return null;
                }
            }
            EndClip();
            Finished?.Invoke(clip);
        }

        private bool StillOn => _still != null && _still.gameObject.activeSelf;

        // Freezes the picture on screen and hides the video under it until the video has reached this frame.
        private void HoldStill(long untilFrame)
        {
            if (_still == null)
            {
                _still = Instantiate(_overlay, _overlay.transform.parent);
                _still.name = "Still";
                _still.transform.SetSiblingIndex(_overlay.transform.GetSiblingIndex() + 1);
            }
            if (_stillFrame == null || _stillFrame.width != _video.width || _stillFrame.height != _video.height)
            {
                if (_stillFrame != null) _stillFrame.Release();
                _stillFrame = new RenderTexture(_video.width, _video.height, 0, RenderTextureFormat.ARGB32) { name = "CelestialStill" };
            }
            Graphics.CopyTexture(_video, _stillFrame);
            _still.texture = _stillFrame;
            _still.color = Color.white;
            _still.gameObject.SetActive(true);
            _overlay.color = new Color(1f, 1f, 1f, 0f);
            _stillUntil = untilFrame;
        }

        // Once the video is clean again it comes back under the still, which dissolves.
        private void TickStill(long frame)
        {
            if (!StillOn) return;
            if (_stillUntil >= 0)
            {
                if (frame < _stillUntil || frame > _stillUntil + 20) return;
                _stillUntil = -1;
                _overlay.color = Color.white;
            }
            float a = _still.color.a - Time.unscaledDeltaTime / StillFadeSeconds;
            _still.color = new Color(1f, 1f, 1f, a);
            if (a <= 0f) _still.gameObject.SetActive(false);
        }

        private void EndClip()
        {
            if (_player != null) _player.Stop();
            Current = null;
            HideAll();
        }

        // ------------------------------------------------------------------ visuals

        private void HideAll()
        {
            if (_hold != null) _hold.gameObject.SetActive(false);
            if (_blend != null) _blend.gameObject.SetActive(false);
            if (_overlay != null) _overlay.gameObject.SetActive(false);
            if (_still != null) _still.gameObject.SetActive(false);
            if (_loadingText != null) _loadingText.gameObject.SetActive(false);
            SetStage(0f);
        }

        private void SetStage(float alpha)
        {
            if (_stage == null) return;
            Color c = _stage.color;
            _stage.color = new Color(c.r, c.g, c.b, alpha);
            _stage.gameObject.SetActive(alpha > 0f);
        }

        private void SetMaterial(RawImage image, bool stacked)
        {
            if (image == null || image.material == null) return;
            image.material.SetFloat("_Stacked", stacked ? 1f : 0f);
            image.material.SetFloat("_FlipA", _flipA ? 1f : 0f);
            if (_sceneA != null) image.material.SetTexture("_SceneA", _sceneA);
        }

        private void EnsureSceneA()
        {
            int w = Mathf.Max(16, Screen.width), h = Mathf.Max(16, Screen.height);
            if (_sceneA != null && _sceneA.width == w && _sceneA.height == h) return;
            if (_sceneA != null) _sceneA.Release();
            _sceneA = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { name = "CelestialSceneA" };
            _sceneA.Create();
        }

        private static readonly WaitForEndOfFrame EndOfFrameWait = new WaitForEndOfFrame();

        // Headless batch runs (the automated tests) never reach the end of a rendered frame; wait one frame there instead.
        private static object EndOfFrame() => Application.isBatchMode ? null : EndOfFrameWait;

        private void CaptureSceneA()
        {
            EnsureSceneA();
            ScreenCapture.CaptureScreenshotIntoRenderTexture(_sceneA);
            _flipA = SystemInfo.graphicsUVStartsAtTop;
        }

        // Until the first video frame arrives, scene A stays on screen exactly as it was.
        private void ShowHoldA()
        {
            if (_hold == null || _sceneA == null) return;
            _hold.texture = _sceneA;
            _hold.uvRect = _flipA ? new Rect(0f, 1f, 1f, -1f) : new Rect(0f, 0f, 1f, 1f);
            _hold.color = Color.white;
            _hold.gameObject.SetActive(true);
        }

        private void ShowHoldBlack()
        {
            if (_hold == null) return;
            _hold.texture = Texture2D.blackTexture;
            _hold.uvRect = new Rect(0f, 0f, 1f, 1f);
            _hold.color = Color.black;
            _hold.gameObject.SetActive(true);
        }
    }
}
