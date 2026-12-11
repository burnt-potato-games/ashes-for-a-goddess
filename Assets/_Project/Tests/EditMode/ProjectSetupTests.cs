// AI-assisted: Claude Code, 17.11.2026, first Edit Mode tests for the Unity project setup (Phase 0). Reviewed by: pending.
using System.IO;
using Ashes.Core;
using NUnit.Framework;
using UnityEngine;

namespace Ashes.Tests
{
    public class ProjectSetupTests
    {
        [Test]
        public void EditorVersion_MatchesTheTeamVersion()
        {
            // Both PCs must open the project with the same editor (.claude/SKILL.md 4.1).
            Assert.AreEqual(ProjectInfo.EditorVersion, Application.unityVersion);
        }

        [Test]
        public void Scenes_ExistInTheProjectFolder()
        {
            foreach (string scene in ProjectInfo.SceneNames)
            {
                string path = Path.Combine(Application.dataPath, "_Project", "Scenes", scene + ".unity");
                Assert.IsTrue(File.Exists(path), "Missing scene: " + path + " (run Ashes > Setup > Phase 0 Project Setup)");
            }
        }
    }
}
