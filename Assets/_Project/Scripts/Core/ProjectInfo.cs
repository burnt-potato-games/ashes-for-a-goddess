// AI-assisted: Claude Code, 17.11.2026, project constants for the Unity remake (Phase 0). Reviewed by: pending.
namespace Ashes.Core
{
    /// <summary>
    /// Fixed facts about the project that code and tests can check.
    /// Plain C#: no MonoBehaviour, no Unity state.
    /// </summary>
    public static class ProjectInfo
    {
        /// <summary>Editor version both team PCs must use (ProjectSettings/ProjectVersion.txt).</summary>
        public const string EditorVersion = "6000.3.27f2";

        /// <summary>Scene names in build order.</summary>
        public static readonly string[] SceneNames = { "Title", "Palace", "Test" };

        /// <summary>Folder under Assets that holds the built-in AI (git-ignored).</summary>
        public const string LocalModelFolder = "StreamingAssets/LLM";
    }
}
