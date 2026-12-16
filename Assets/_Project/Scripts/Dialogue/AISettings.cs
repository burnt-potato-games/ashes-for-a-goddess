// AI-assisted: Claude Code, 17.11.2026, settings for the built-in AI and timeouts as a ScriptableObject (SO_AISettings) (Phase 3). Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, a reply may take 25 s after its first words, not 120. Reviewed by: pending.
// AI-assisted: Claude Code, 16.12.2026, the rest of a reply may take as long as the hard limit (Merve 16.12: replies cut at 25 s). Reviewed by Merve Özal.
using System;
using UnityEngine;

namespace Ashes.Dialogue
{
    /// <summary>
    /// SO_AISettings. Never holds an API key (CLAUDE.md): an optional external endpoint key comes from the
    /// environment variable ASHES_LLM_API_KEY or Secrets/llm_key.txt at run time.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_AISettings", menuName = "Ashes/AI Settings")]
    public class AISettings : ScriptableObject
    {
        [Header("Built-in model (llama.cpp llama-server + Qwen3.5-4B)")]
        public bool AutoStartLocalModel = true;
        [Tooltip("Folder under StreamingAssets; the environment variable ASHES_LLM_DIR overrides it.")]
        public string LocalModelFolder = "LLM";
        public string ServerExecutable = "llama-server/llama-server.exe";
        public string ModelFile = "models/Qwen3.5-4B-Q4_K_M.gguf";
        public string ModelAlias = "ashes-local";
        public int PreferredPort = 8731;
        public int ContextSize = 4096;
        [Tooltip("llama.cpp --device. Empty = default GPU. 'none' = CPU only. The environment variable ASHES_LLM_DEVICE overrides it per PC.")]
        public string Device = "";
        [Tooltip("When Device and ASHES_LLM_DEVICE are empty, ask llama-server for its GPUs and use the strongest one instead of splitting the model over all of them (benchmark 18.11.2026: 47 vs 25 tokens/s).")]
        public bool AutoPickGpu = true;
        [Tooltip("-ngl; -1 = let llama.cpp decide.")]
        public int GpuLayers = -1;
        [Tooltip("-t; 0 = chosen from the processor (the game itself needs some of it).")]
        public int Threads = 0;
        public float StartupTimeoutSeconds = 90f;

        [Header("Timeouts (decided 12.11.2026)")]
        [Tooltip("After this many seconds without words the character 'hesitates'; the game keeps waiting.")]
        public float SoftLimitSeconds = 6f;
        [Tooltip("Hard limit in the built game.")]
        public float HardLimitSeconds = 45f;
        [Tooltip("Hard limit in the editor (slow development PCs).")]
        public float EditorHardLimitSeconds = 60f;
        [Tooltip("Once the first words are on screen, the rest of the reply may take this long (13.11 playtest fix 8).")]
        public float WordsLimitSeconds = 25f;

        [Header("Optional external endpoint (Ollama or cloud); empty = built-in model")]
        public string ExternalBaseUrl = "";
        public string ExternalModel = "";

        /// <summary>Hard limit for this run: the editor gets more time than a build.</summary>
        public float HardLimitFor(bool isEditor)
        {
            return isEditor ? EditorHardLimitSeconds : HardLimitSeconds;
        }

        /// <summary>
        /// How long the rest of a reply may take once its first words are on screen. Merve 16.12: Vashir's audience replies
        /// were cut at 25 s on a slow run (most of the model on the processor), so it is never shorter than the hard limit.
        /// </summary>
        public float WordsLimitFor(bool isEditor) => Math.Max(WordsLimitSeconds, HardLimitFor(isEditor));

        /// <summary>Device for llama.cpp: ASHES_LLM_DEVICE wins over the asset value.</summary>
        public string ResolveDevice()
        {
            string fromEnvironment = Environment.GetEnvironmentVariable("ASHES_LLM_DEVICE");
            return string.IsNullOrWhiteSpace(fromEnvironment) ? Device : fromEnvironment.Trim();
        }

        /// <summary>Model folder: ASHES_LLM_DIR wins, else StreamingAssets/&lt;LocalModelFolder&gt;.</summary>
        public string ResolveModelDirectory()
        {
            string fromEnvironment = Environment.GetEnvironmentVariable("ASHES_LLM_DIR");
            return LocalModelPaths.ResolveDirectory(fromEnvironment, Application.streamingAssetsPath, LocalModelFolder);
        }
    }
}
