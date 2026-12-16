// AI-assisted: Claude Code, 17.11.2026, plain C# rules for the built-in model's folder and server arguments (Phase 3). Best GPU pick from --list-devices: Phase 6, 18.11.2026. Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, how many layers fit on the graphics card (a full card wrote 3 words a second instead of 17). Reviewed by: pending.
using System.Globalization;
using System.IO;

using System;

namespace Ashes.Dialogue
{
    /// <summary>Testable path and command-line rules for llama-server.</summary>
    public static class LocalModelPaths
    {
        /// <summary>ASHES_LLM_DIR if set, otherwise &lt;StreamingAssets&gt;/&lt;folder&gt;.</summary>
        public static string ResolveDirectory(string environmentDirectory, string streamingAssetsPath, string folder)
        {
            if (!string.IsNullOrWhiteSpace(environmentDirectory))
            {
                return environmentDirectory.Trim();
            }
            return Path.Combine(streamingAssetsPath, folder);
        }

        /// <summary>
        /// Arguments for llama-server: one request at a time, no web UI, no reasoning, an alias so requests can
        /// name the model. Same flags as the Unreal version (11.11.2026).
        /// </summary>
        public static string BuildServerArguments(string modelPath, int port, int contextSize, string alias, string device, int gpuLayers, int threads = 0)
        {
            string args = string.Format(CultureInfo.InvariantCulture,
                "-m \"{0}\" --host 127.0.0.1 --port {1} -c {2} -np 1 --no-webui --reasoning off -a {3}",
                modelPath, port, contextSize, alias);
            if (!string.IsNullOrWhiteSpace(device))
            {
                args += " --device " + device.Trim();
            }
            if (gpuLayers >= 0)
            {
                args += " -ngl " + gpuLayers.ToString(CultureInfo.InvariantCulture);
            }
            if (threads > 0) args += " -t " + threads.ToString(CultureInfo.InvariantCulture);
            return args;
        }

        /// <summary>
        /// Layers of the 4B model for the card (-ngl), from its free memory in MiB; the rest runs on the processor. An over-full card
        /// swaps. Never under 14: the card reads the long prompt in 7 s, the processor alone needs 48 s, and Windows moves the memory of
        /// idle programs away for it (measured with the palace running and Unreal open, 14.12.2026). -1 = all fits, let llama.cpp decide.
        /// </summary>
        public static int LayersFor(int freeMiB)
        {
            const int keepFree = 700, least = 14, perLayer = 80, all = 33;
            int layers = (freeMiB - keepFree) / perLayer;
            return layers >= all ? -1 : Math.Max(least, layers);
        }

        /// <summary>Threads for the model: the real cores less one for the game.</summary>
        public static int ThreadsFor(int logicalProcessors) => Math.Max(2, logicalProcessors / 2 - 1);

        /// <summary>"2489" (nvidia-smi --query-gpu=memory.free) -> free MiB; -1 when it is not there or not readable.</summary>
        public static int FreeFromNvidiaSmi(string output)
        {
            string line = (output ?? "").Trim().Split('\n')[0];
            return int.TryParse(line.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int free) ? free : -1;
        }

        /// <summary>
        /// Picks the GPU with the most memory from "llama-server --list-devices" output, e.g.
        /// "  Vulkan0: Intel(R) UHD Graphics (8079 MiB, 7000 MiB free)" / "  Vulkan1: NVIDIA GeForce RTX 3050 Ti Laptop GPU (4096 MiB, 3910 MiB free)".
        /// With no device named, llama.cpp splits the model over every GPU, and on a laptop with Intel + NVIDIA
        /// that halved the speed (benchmark 18.11.2026). Integrated GPUs report shared RAM as memory, so names with
        /// "Intel", "UHD", "Iris" or "Radeon(TM) Graphics" are skipped when another GPU exists. Returns "" when nothing fits.
        /// </summary>
        public static string PickBestGpu(string listDevicesOutput)
        {
            string best = "";
            long bestMemory = -1;
            string fallback = "";
            foreach (string raw in (listDevicesOutput ?? "").Split('\n'))
            {
                System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(
                    raw, @"^\s*([A-Za-z]+\d+):\s*(.+?)\s*\((\d+)\s*MiB");
                if (!match.Success)
                {
                    continue;
                }
                string device = match.Groups[1].Value;
                string name = match.Groups[2].Value;
                long memory = long.Parse(match.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture);
                if (device.StartsWith("CPU", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                bool integrated = name.IndexOf("Intel", StringComparison.OrdinalIgnoreCase) >= 0
                                  || name.IndexOf("UHD", StringComparison.OrdinalIgnoreCase) >= 0
                                  || name.IndexOf("Iris", StringComparison.OrdinalIgnoreCase) >= 0
                                  || name.IndexOf("Radeon(TM) Graphics", StringComparison.OrdinalIgnoreCase) >= 0;
                if (integrated)
                {
                    if (fallback.Length == 0) fallback = device;
                    continue;
                }
                if (memory > bestMemory)
                {
                    bestMemory = memory;
                    best = device;
                }
            }
            return best.Length > 0 ? best : fallback;
        }
    }
}
