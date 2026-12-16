// AI-assisted: Claude Code, 17.11.2026, starts and stops the bundled llama-server (hidden, free port, killed on quit) and reports when it is ready (Phase 3; editor auto-fill and a clear error for a missing Settings reference, Phase 5 fix; picks the strongest GPU, Phase 6). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, only as many layers on an NVIDIA card as fit beside the game (the rest on the processor). Reviewed by: pending.
using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using UnityEngine;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;

namespace Ashes.Dialogue
{
    /// <summary>State of the built-in model.</summary>
    public enum LocalModelState
    {
        Stopped,
        Starting,
        Ready,
        Failed,
    }

    /// <summary>
    /// Lives for the whole game (DontDestroyOnLoad). Starts llama-server as a hidden child process,
    /// polls /health every 0.5 s until it answers, and kills the process when the game quits.
    /// </summary>
    public class LocalModelService : MonoBehaviour
    {
        [SerializeField] private AISettings _settings;

        private Process _process;
        private Coroutine _healthCheck;

        public static LocalModelService Instance { get; private set; }

        public LocalModelState State { get; private set; } = LocalModelState.Stopped;
        public int Port { get; private set; }
        public string LastError { get; private set; } = "";

        /// <summary>http://127.0.0.1:&lt;port&gt;/v1 while running, else empty.</summary>
        public string BaseUrl => Port > 0 ? "http://127.0.0.1:" + Port + "/v1" : "";

        public AISettings Settings => _settings;

        /// <summary>State changed (UI status line, provider readiness).</summary>
        public event Action<LocalModelState> StateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

#if UNITY_EDITOR
        // The Test scene once lost its Settings reference, so the model never started and no message said why.
        // In the editor an empty field is filled with the project's SO_AISettings.
        private void OnValidate()
        {
            if (_settings == null)
            {
                string[] guids = UnityEditor.AssetDatabase.FindAssets("t:" + nameof(AISettings));
                if (guids.Length > 0)
                {
                    _settings = UnityEditor.AssetDatabase.LoadAssetAtPath<AISettings>(UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]));
                }
            }
        }
#endif

        private void Start()
        {
            if (_settings == null)
            {
                Debug.LogError("[Ashes AI] LocalModelService has no Settings: drag Assets/_Project/Data/SO_AISettings into the AI object's Settings field and save the scene.");
                return;
            }
            if (_settings.AutoStartLocalModel && string.IsNullOrWhiteSpace(_settings.ExternalBaseUrl))
            {
                StartModel();
            }
        }

        private void OnApplicationQuit()
        {
            StopModel();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                StopModel();
                Instance = null;
            }
        }

        /// <summary>Starts llama-server if it is not running. Never blocks the main thread.</summary>
        public void StartModel()
        {
            if (State == LocalModelState.Starting || State == LocalModelState.Ready)
            {
                return;
            }
            if (_settings == null)
            {
                Fail("No SO_AISettings assigned.");
                return;
            }
            string directory = _settings.ResolveModelDirectory();
            string exe = Path.Combine(directory, _settings.ServerExecutable);
            string model = Path.Combine(directory, _settings.ModelFile);
            if (!File.Exists(exe) || !File.Exists(model))
            {
                Fail("Built-in AI not found in " + directory + " (run Tools/GetLocalLLM.ps1). The game uses offline mode.");
                return;
            }

            SetState(LocalModelState.Starting);
            StartCoroutine(Launch(exe, model));
        }

        private IEnumerator Launch(string exe, string model)
        {
            string device = _settings.ResolveDevice();
            if (string.IsNullOrEmpty(device) && _settings.AutoPickGpu)
            {
                // Ask llama-server which GPUs it sees (off the main thread) and use the strongest one.
                System.Threading.Tasks.Task<string> list = System.Threading.Tasks.Task.Run(() => ListDevices(exe));
                while (!list.IsCompleted)
                {
                    yield return null;
                }
                device = list.Status == System.Threading.Tasks.TaskStatus.RanToCompletion ? LocalModelPaths.PickBestGpu(list.Result) : "";
                if (device.Length > 0)
                {
                    Debug.Log("[Ashes AI] Picked GPU " + device + " (set ASHES_LLM_DEVICE to override, e.g. none = CPU).");
                }
            }
            if (State != LocalModelState.Starting)
            {
                yield break; // stopped while we were looking
            }

            Port = FindFreePort(_settings.PreferredPort);
            int layers = _settings.GpuLayers;
            if (layers < 0 && device != "none")
            {
                // Measured when the game starts, with everything else that is open (Unreal, Blender, a browser).
                System.Threading.Tasks.Task<int> free = System.Threading.Tasks.Task.Run(FreeCardMemory);
                while (!free.IsCompleted) yield return null;
                if (State != LocalModelState.Starting) yield break;
                int mib = free.Status == System.Threading.Tasks.TaskStatus.RanToCompletion ? free.Result : -1;
                if (mib >= 0)
                {
                    layers = LocalModelPaths.LayersFor(mib);
                    Debug.Log("[Ashes AI] " + mib + " MiB free on the graphics card: " + (layers < 0 ? "the whole model fits." : layers + " of 33 layers go there, the rest on the processor."));
                }
            }

            int threads = _settings.Threads > 0 ? _settings.Threads : LocalModelPaths.ThreadsFor(SystemInfo.processorCount);
            string args = LocalModelPaths.BuildServerArguments(model, Port, _settings.ContextSize, _settings.ModelAlias, device, layers, threads);
            try
            {
                var info = new ProcessStartInfo(exe, args)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.GetDirectoryName(exe),
                    RedirectStandardOutput = false,
                    RedirectStandardError = false,
                };
                _process = Process.Start(info);
            }
            catch (Exception exception)
            {
                Fail("Could not start llama-server: " + exception.Message);
                yield break;
            }
            Debug.Log("[Ashes AI] Built-in AI starting on port " + Port + ": " + Path.GetFileName(model) + " (device: " +
                      (string.IsNullOrEmpty(device) ? "default" : device) + ", " + threads + " threads)");
            _healthCheck = StartCoroutine(PollHealth());
        }

        // -1 without an NVIDIA card (llama.cpp then decides by itself).
        private static int FreeCardMemory()
        {
            try
            {
                using (Process process = Process.Start(new ProcessStartInfo("nvidia-smi", "--query-gpu=memory.free --format=csv,noheader,nounits")
                       { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true }))
                {
                    System.Threading.Tasks.Task<string> output = process.StandardOutput.ReadToEndAsync();
                    if (!process.WaitForExit(5000)) { KillProcess(process); return -1; }
                    return LocalModelPaths.FreeFromNvidiaSmi(output.Result);
                }
            }
            catch (Exception)
            {
                return -1;
            }
        }

        private static string ListDevices(string exe)
        {
            var info = new ProcessStartInfo(exe, "--list-devices")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetDirectoryName(exe),
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            using (Process process = Process.Start(info))
            {
                System.Threading.Tasks.Task<string> output = process.StandardOutput.ReadToEndAsync();
                System.Threading.Tasks.Task<string> errors = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(10000))
                {
                    KillProcess(process);
                    return "";
                }
                return output.Result + "\n" + errors.Result;
            }
        }

        /// <summary>Stops llama-server and forgets the port.</summary>
        public void StopModel()
        {
            if (_healthCheck != null)
            {
                StopCoroutine(_healthCheck);
                _healthCheck = null;
            }
            KillProcess(_process);
            _process = null;
            Port = 0;
            if (State != LocalModelState.Stopped)
            {
                SetState(LocalModelState.Stopped);
                Debug.Log("[Ashes AI] Built-in AI stopped.");
            }
        }

        /// <summary>One line for the debug menu and the settings screen.</summary>
        public string StatusLine()
        {
            switch (State)
            {
                case LocalModelState.Ready: return "Built-in AI ready on port " + Port;
                case LocalModelState.Starting: return "Built-in AI starting...";
                case LocalModelState.Failed: return "Built-in AI failed: " + LastError;
                default: return "Built-in AI stopped (offline mode)";
            }
        }

        private IEnumerator PollHealth()
        {
            float started = Time.realtimeSinceStartup;
            var wait = new WaitForSecondsRealtime(0.5f);
            while (Time.realtimeSinceStartup - started < _settings.StartupTimeoutSeconds)
            {
                if (_process == null || _process.HasExited)
                {
                    Fail("llama-server exited during startup (check the model files and ASHES_LLM_DEVICE).");
                    yield break;
                }
                using (UnityWebRequest request = UnityWebRequest.Get("http://127.0.0.1:" + Port + "/health"))
                {
                    request.timeout = 2;
                    yield return request.SendWebRequest();
                    if (request.result == UnityWebRequest.Result.Success)
                    {
                        _healthCheck = null;
                        SetState(LocalModelState.Ready);
                        Debug.Log("[Ashes AI] Built-in AI ready after " + (Time.realtimeSinceStartup - started).ToString("0.0") + " s.");
                        yield break;
                    }
                }
                yield return wait;
            }
            Fail("Built-in AI did not answer within " + _settings.StartupTimeoutSeconds + " s.");
            KillProcess(_process);
            _process = null;
        }

        private void Fail(string message)
        {
            LastError = message;
            SetState(LocalModelState.Failed);
            Debug.LogWarning("[Ashes AI] " + message);
        }

        private void SetState(LocalModelState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }

        private static void KillProcess(Process process)
        {
            if (process == null)
            {
                return;
            }
            try
            {
                if (!process.HasExited)
                {
                    process.Kill();
                    process.WaitForExit(2000);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Ashes AI] Could not stop llama-server: " + exception.Message);
            }
            finally
            {
                process.Dispose();
            }
        }

        /// <summary>The preferred port if it is free, else one the system picks.</summary>
        private static int FindFreePort(int preferred)
        {
            try
            {
                var listener = new TcpListener(IPAddress.Loopback, preferred);
                listener.Start();
                listener.Stop();
                return preferred;
            }
            catch (SocketException)
            {
                var listener = new TcpListener(IPAddress.Loopback, 0);
                listener.Start();
                int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                listener.Stop();
                return port;
            }
        }
    }
}
