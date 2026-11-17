// AI-assisted: Claude Code, 17.11.2026, one-click Phase 0 setup for the Unity remake: folders, packages, scenes, build list, editor settings (batch mode exits after packages). Reviewed by: pending.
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

        // Folders from Docs/design.md section 10.
        private static readonly string[] Folders =
        {
            "Scripts/Core", "Scripts/Player", "Scripts/Dialogue", "Scripts/Gameplay", "Scripts/AI", "Scripts/UI", "Scripts/Data",
            "Tests/EditMode", "Tests/PlayMode",
            "Prefabs/Player", "Prefabs/Characters", "Prefabs/Gameplay", "Prefabs/Rooms",
            "UI", "Data/CSV", "Input", "Scenes", "Cinematics",
            "Animation", "Art/Meshes", "Art/Materials", "Art/Shaders", "Art/Textures", "Art/Portraits", "Art/VFX",
            "Audio/Music", "Audio/SFX",
        };

        // Packages from SKILL.md section 3 (the HDRP template already has HDRP, Timeline, uGUI and the Test Framework;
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
            CreateSceneIfMissing("Test", BuildTestScene);

            EditorSceneManager.OpenScene(ScenePath("Test"), OpenSceneMode.Single);
            Debug.Log("[Ashes Setup] Scenes Title, Palace and Test are ready; Test is open.");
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

        /// <summary>Test scene from production_pipeline.md Phase 0: floor, walls, a ramp. Sizes in metres.</summary>
        private static void BuildTestScene(Scene scene)
        {
            GameObject root = new GameObject("TestLevel");

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(root.transform);
            floor.transform.localScale = new Vector3(30f, 0.2f, 30f);
            floor.transform.position = new Vector3(0f, -0.1f, 0f);

            AddWall(root, "Wall_North", new Vector3(0f, 1.5f, 15f), new Vector3(30f, 3f, 0.3f));
            AddWall(root, "Wall_South", new Vector3(0f, 1.5f, -15f), new Vector3(30f, 3f, 0.3f));
            AddWall(root, "Wall_East", new Vector3(15f, 1.5f, 0f), new Vector3(0.3f, 3f, 30f));
            AddWall(root, "Wall_West", new Vector3(-15f, 1.5f, 0f), new Vector3(0.3f, 3f, 30f));

            GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = "Ramp";
            ramp.transform.SetParent(root.transform);
            ramp.transform.localScale = new Vector3(3f, 0.2f, 6f);
            ramp.transform.position = new Vector3(8f, 1f, 5f);
            ramp.transform.rotation = Quaternion.Euler(-20f, 0f, 0f);

            GameObject spawn = new GameObject("PlayerSpawn");
            spawn.transform.position = new Vector3(0f, 0f, -8f);

            Camera cam = Object.FindFirstObjectByType<Camera>();
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 6f, -18f);
                cam.transform.rotation = Quaternion.Euler(15f, 0f, 0f);
            }
        }

        private static void AddWall(GameObject parent, string name, Vector3 position, Vector3 size)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent.transform);
            wall.transform.position = position;
            wall.transform.localScale = size;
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
