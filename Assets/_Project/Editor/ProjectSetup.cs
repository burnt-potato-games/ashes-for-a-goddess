// AI-assisted: Claude Code, 17.11.2026, one-click Phase 0 setup for the Unity remake: folders, packages, scenes, build list, editor settings (batch mode exits after packages). Reviewed by: pending.
// 11.12.2026: repo cleanup, the Test scene is no longer created (it was removed).
using System.Collections.Generic;
using System.IO;
using Ashes.Core;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Menu Ashes > Setup. Safe to run more than once: it only creates what is missing
    /// and never overwrites an existing scene.
    /// </summary>
    public static class ProjectSetup
    {
        private const string Root = "Assets/_Project";

        // Folders from Docs/Design/design.md section 10.
        private static readonly string[] Folders =
        {
            "Scripts/Core", "Scripts/Player", "Scripts/Dialogue", "Scripts/Gameplay", "Scripts/AI", "Scripts/UI", "Scripts/Data",
            "Tests/EditMode", "Tests/PlayMode",
            "Prefabs/Player", "Prefabs/Characters", "Prefabs/Gameplay", "Prefabs/Rooms",
            "UI", "Data/CSV", "Input", "Scenes", "Cinematics",
            "Animation", "Art/Meshes", "Art/Materials", "Art/Shaders", "Art/Textures", "Art/Portraits", "Art/VFX",
            "Audio/Music", "Audio/SFX",
        };

        // Packages from .claude/SKILL.md section 3 (the HDRP template already has HDRP, Timeline, uGUI and the Test Framework;
        // adding a package that is already there does nothing). No version = the version this editor recommends.
        private static readonly string[] Packages =
        {
            "com.unity.inputsystem",
            "com.unity.cinemachine",
            "com.unity.ai.navigation",
            "com.unity.timeline",
            "com.unity.ugui",
            "com.unity.nuget.newtonsoft-json",
            "com.unity.visualeffectgraph",
            "com.unity.test-framework",
            "com.unity.probuilder",
        };

        private static AddAndRemoveRequest _packageRequest;

        [MenuItem("Ashes/Setup/Phase 0 Project Setup")]
        public static void RunAll()
        {
            ApplyEditorSettings();
            CreateFolders();
            CreateScenes();
            SetBuildScenes();
            AddPackages();
        }

        [MenuItem("Ashes/Setup/Editor Settings Only")]
        public static void ApplyEditorSettings()
        {
            // Text scenes and prefabs so Git can diff and Smart Merge them; visible .meta files.
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";
            Debug.Log("[Ashes Setup] Asset Serialization = Force Text, Version Control = Visible Meta Files.");
        }

        private static void CreateFolders()
        {
            foreach (string folder in Folders)
            {
                string path = Root;
                foreach (string part in folder.Split('/'))
                {
                    string next = path + "/" + part;
                    if (!AssetDatabase.IsValidFolder(next))
                    {
                        AssetDatabase.CreateFolder(path, part);
                    }
                    path = next;
                }
            }
            if (!AssetDatabase.IsValidFolder("Assets/StreamingAssets"))
            {
                AssetDatabase.CreateFolder("Assets", "StreamingAssets");
            }
            AssetDatabase.Refresh();
            Debug.Log("[Ashes Setup] Folders under " + Root + " are ready.");
        }

        private static void CreateScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("[Ashes Setup] Scene creation skipped: the open scene was not saved.");
                return;
            }

            CreateSceneIfMissing("Title", scene => { });
            CreateSceneIfMissing("Palace", scene => { });

            // 11.12.2026: the Test scene is no longer made (removed in the repo cleanup); Palace opens instead.
            EditorSceneManager.OpenScene(ScenePath("Palace"), OpenSceneMode.Single);
            Debug.Log("[Ashes Setup] Scenes Title and Palace are ready; Palace is open.");
        }

        private static void CreateSceneIfMissing(string name, System.Action<Scene> build)
        {
            string path = ScenePath(name);
            if (File.Exists(path))
            {
                return;
            }
            // Default objects = a camera and a sun light; the HDRP template's default volume gives the sky.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            build(scene);
            EditorSceneManager.SaveScene(scene, path);
        }

        private static void SetBuildScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string name in ProjectInfo.SceneNames)
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath(name), true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Ashes Setup] Build scene list: " + string.Join(", ", ProjectInfo.SceneNames) + ".");
        }

        private static void AddPackages()
        {
            _packageRequest = Client.AddAndRemove(Packages, null);
            EditorApplication.update += WaitForPackages;
            Debug.Log("[Ashes Setup] Adding packages... (the editor may ask to restart for the Input System: answer Yes).");
        }

        // Editor-only polling of the Package Manager request; it unsubscribes as soon as the request finishes.
        private static void WaitForPackages()
        {
            if (_packageRequest == null || !_packageRequest.IsCompleted)
            {
                return;
            }
            EditorApplication.update -= WaitForPackages;
            if (_packageRequest.Status == StatusCode.Success)
            {
                Debug.Log("[Ashes Setup] Packages ready: " + string.Join(", ", Packages) + ".");
            }
            else
            {
                Debug.LogError("[Ashes Setup] Package install failed: " + _packageRequest.Error.message);
            }
            _packageRequest = null;
            if (Application.isBatchMode)
            {
                // Command-line runs end here, after the packages are in (no -quit needed).
                EditorApplication.Exit(0);
            }
        }

        private static string ScenePath(string name)
        {
            return Root + "/Scenes/" + name + ".unity";
        }
    }
}
