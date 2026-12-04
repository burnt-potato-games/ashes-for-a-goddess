// AI-assisted: Claude Code, 04.12.2026, one-key gameplay recording in the editor with Unity Recorder: F9 starts and stops an MP4 of the Game view (every UI canvas, its animations and the game audio), saved in Recordings/. Reviewed by: pending.
#if ASHES_RECORDER
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; Record. Press Play, then F9 (or the menu) to start recording the Game view; F9 again stops and saves
    /// Recordings/Ashes_Gameplay_&lt;date&gt;_&lt;time&gt;.mp4 in the project folder (ignored by git). Records 1920×1080 at a
    /// steady 30 fps with sound, so the Celestial animations keep their true speed in the video. "Record When Play Starts"
    /// starts it by itself on every Play; leaving Play Mode always stops and saves.
    /// </summary>
    [InitializeOnLoad]
    public static class GameplayRecorder
    {
        private const string MenuToggle = "Ashes/Record/Start or Stop Gameplay Recording _F9";
        private const string MenuAuto = "Ashes/Record/Record When Play Starts";
        private const string MenuFolder = "Ashes/Record/Open Recordings Folder";
        private const string AutoKey = "Ashes.Record.AutoStart";
        public const int Width = 1920;
        public const int Height = 1080;
        public const float FrameRate = 30f;

        private static RecorderController _controller;
        private static string _file;

        public static bool IsRecording => _controller != null && _controller.IsRecording();
        public static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings"));

        static GameplayRecorder()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        private static void OnPlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode && EditorPrefs.GetBool(AutoKey, false)) Start();
            else if (change == PlayModeStateChange.ExitingPlayMode && IsRecording) Stop();
        }

        [MenuItem(MenuToggle, false, 0)]
        private static void Toggle()
        {
            if (IsRecording) Stop();
            else Start();
        }

        [MenuItem(MenuToggle, true)]
        private static bool ToggleValid()
        {
            Menu.SetChecked(MenuToggle, IsRecording);
            return EditorApplication.isPlaying;
        }

        [MenuItem(MenuAuto, false, 20)]
        private static void ToggleAuto() => EditorPrefs.SetBool(AutoKey, !EditorPrefs.GetBool(AutoKey, false));

        [MenuItem(MenuAuto, true)]
        private static bool ToggleAutoValid()
        {
            Menu.SetChecked(MenuAuto, EditorPrefs.GetBool(AutoKey, false));
            return true;
        }

        [MenuItem(MenuFolder, false, 40)]
        private static void OpenFolder()
        {
            Directory.CreateDirectory(Folder);
            EditorUtility.RevealInFinder(Folder);
        }

        /// <summary>The file name (without .mp4) for a recording started at this time.</summary>
        public static string FileNameAt(DateTime time) => "Ashes_Gameplay_" + time.ToString("yyyyMMdd_HHmmss");

        public static void Start()
        {
            if (IsRecording || !EditorApplication.isPlaying) return;
            Directory.CreateDirectory(Folder);
            _file = Path.Combine(Folder, FileNameAt(DateTime.Now));

            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = "Ashes Gameplay";
            movie.Enabled = true;
            movie.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.MP4,
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High,
            };
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = Width, OutputHeight = Height };
            movie.AudioInputSettings.PreserveAudio = true;
            movie.OutputFile = _file;

            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToManual();
            settings.FrameRatePlayback = FrameRatePlayback.Constant;
            settings.FrameRate = FrameRate;
            settings.CapFrameRate = true;

            _controller = new RecorderController(settings);
            _controller.PrepareRecording();
            if (!_controller.StartRecording())
            {
                Debug.LogWarning("[Ashes Record] Unity Recorder could not start.");
                _controller = null;
                return;
            }
            Debug.Log("[Ashes Record] Recording the Game view (F9 to stop) → " + _file + ".mp4");
        }

        public static void Stop()
        {
            if (_controller == null) return;
            _controller.StopRecording();
            _controller = null;
            Debug.Log("[Ashes Record] Saved " + _file + ".mp4");
        }
    }
}
#endif
