// AI-assisted: Claude Code, 17.11.2026, plain C# rules for the built-in model's folder and server arguments (Phase 3). Reviewed by: pending.
using System.Globalization;
using System.IO;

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
        public static string BuildServerArguments(string modelPath, int port, int contextSize, string alias, string device, int gpuLayers)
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
            return args;
        }
    }
}
