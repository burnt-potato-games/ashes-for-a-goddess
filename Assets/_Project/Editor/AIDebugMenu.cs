// AI-assisted: Claude Code, 17.11.2026, Ashes > Debug menu for the built-in AI (start, stop, status, test reply) and the Phase 3 setup (Phase 3). Reviewed by: pending.
// 11.12.2026: repo cleanup, the Test scene was removed; the Test scene step now logs a warning and skips.
using System.Threading;
using Ashes.Dialogue;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Debug items work in Play Mode (the model service lives in the running scene).
    /// Ashes > Setup > Phase 3 AI creates SO_AISettings and the AI object in the Test scene.
    /// </summary>
    public static class AIDebugMenu
    {
        private const string SettingsPath = "Assets/_Project/Data/SO_AISettings.asset";
        private const string TestScenePath = "Assets/_Project/Scenes/Test.unity";

        // Zafir's test prompt until the PromptBuilder exists (Phase 4).
        private const string TestSystemPrompt =
            "You are Zafir (he/him), a dancer in the royal troupe of the palace Sama'zar, secretly a blade for hire. " +
            "You speak in short, teasing sentences and call the new dancer 'Little Ember'. Stay in the world; never mention AI. " +
            "Answer ONLY with a JSON object: {\"reply\": string (1-3 sentences), \"emotion\": one of neutral|teasing|tender|jealous|cold|angry, " +
            "\"gesture\": string, \"trust_delta\": int, \"affection_delta\": int, \"beats\": [], \"suggestions\": [3 short replies Sahra could say], " +
            "\"off_topic\": bool, \"clues\": []}.";
        private const string TestPlayerLine = "Why were you watching me after the dance?";

        [MenuItem("Ashes/Setup/Phase 3 AI")]
        public static void Setup()
        {
            AISettings settings = AssetDatabase.LoadAssetAtPath<AISettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<AISettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
                AssetDatabase.SaveAssets();
            }

            // In batch mode there is nobody to answer the save dialog (it returns false), so skip it there.
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("[Ashes Setup] Test scene not changed: the open scene was not saved.");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TestScenePath) == null)
            {
                Debug.LogWarning("[Ashes Setup] Test scene step skipped: " + TestScenePath + " was removed (11.12.2026). The AISettings asset is ready.");
                return;
            }
            Scene scene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
            // Opening a scene unloads unused assets, which kills the reference loaded above: load it again.
            settings = AssetDatabase.LoadAssetAtPath<AISettings>(SettingsPath);
            foreach (GameObject old in scene.GetRootGameObjects())
            {
                if (old.name == "AI")
                {
                    Object.DestroyImmediate(old);
                }
            }
            GameObject ai = new GameObject("AI");
            SceneManager.MoveGameObjectToScene(ai, scene);
            LocalModelService service = ai.AddComponent<LocalModelService>();
            SerializedObject so = new SerializedObject(service);
            so.FindProperty("_settings").objectReferenceValue = settings;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Ashes Setup] Phase 3 AI ready: " + SettingsPath + " and the AI object in the Test scene.");
        }

        [MenuItem("Ashes/Debug/AI Status")]
        public static void Status()
        {
            LocalModelService service = Service();
            if (service != null)
            {
                Debug.Log("[Ashes AI] " + service.StatusLine());
            }
        }

        [MenuItem("Ashes/Debug/Start AI")]
        public static void StartModel()
        {
            Service()?.StartModel();
        }

        [MenuItem("Ashes/Debug/Stop AI")]
        public static void StopModel()
        {
            Service()?.StopModel();
        }

        [MenuItem("Ashes/Debug/Test LLM (Zafir)")]
        public static async void TestLLM()
        {
            LocalModelService service = Service();
            if (service == null)
            {
                return;
            }
            LLMClient client = LLMClientFactory.Create(service);
            client.Hesitating += () => Debug.Log("[Ashes AI] Zafir hesitates...");
            var request = new LLMRequest { CharacterId = "Zafir", SceneId = "Ch1_ZafirKeyScene" };
            request.Messages.Add(new LLMMessage("system", TestSystemPrompt));
            request.Messages.Add(new LLMMessage("user", TestPlayerLine));
            Debug.Log("[Ashes AI] Test LLM via " + (client.WillUseModel ? "built-in model" : "offline provider") + ": \"" + TestPlayerLine + "\"");
            LLMResult result = await client.RequestReplyAsync(request, null, CancellationToken.None);
            Debug.Log("[Ashes AI] " + (result.FromOffline ? "Offline" : "Model") + " reply in " + result.TotalSeconds.ToString("0.0") +
                      " s (first words " + result.FirstTokenSeconds.ToString("0.0") + " s): " + result.Text);
        }

        private static LocalModelService Service()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[Ashes AI] Enter Play Mode in the Test scene first.");
                return null;
            }
            LocalModelService service = LocalModelService.Instance;
            if (service == null)
            {
                Debug.LogWarning("[Ashes AI] No LocalModelService in the scene; run Ashes > Setup > Phase 3 AI.");
            }
            return service;
        }
    }
}
