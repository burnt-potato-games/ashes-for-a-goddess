// AI-assisted: Claude Code, 14.12.2026, Merve's noble models (Merve 14.12: "update noble looks in the game"): seven prefabs in Resources/Nobles for PalaceLife, and the two gossiping nobles of Chapter 5 in Palace get them. Reviewed by: pending.
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashes.EditorTools
{
    public static partial class CharacterSetup
    {
        private const string NobleFolder = "Assets/_Project/Art/Characters/Nobles_VRoid";

        // Women and men in turn, so neighbours differ.
        private static readonly (string Model, float Hue)[] NobleCast =
        {
            ("Noble_F1", OwnColours), ("Noble_M1", OwnColours), ("Noble_F4", OwnColours), ("Noble_F2", OwnColours),
            ("Noble_M2", OwnColours), ("Noble_F5", OwnColours), ("Noble_F3", OwnColours),
        };

        [MenuItem("Ashes/Characters/Add Noble Looks")]
        public static void AddNobleLooks()
        {
            var log = new StringBuilder("[Ashes Nobles] ");
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimFolder + "/AC_NPC.controller");
            if (ac == null) { Debug.LogError("[Ashes Nobles] No animator controller."); return; }
            MakeCast("Nobles", NobleCast, ac, log);
            AssetDatabase.SaveAssets();
            Debug.Log(log.ToString());
        }

        /// <summary>The two nobles of Chapter 5 (Do 2) wear Merve's noble models; their places and the eavesdrop stay.</summary>
        [MenuItem("Ashes/Characters/Dress Chapter 5 Nobles (Palace)")]
        public static void DressChapter5Nobles()
        {
            var log = new StringBuilder("[Ashes Nobles] Chapter 5\n");
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimFolder + "/AC_NPC.controller");
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/_Project/Scenes/Palace.unity") scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Palace.unity", OpenSceneMode.Single);
            string[] models = { "Noble_F4", "Noble_M2" };
            for (int i = 0; i < models.Length; i++)
            {
                Transform noble = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == "P_Noble_Ch5_" + (i + 1));
                var vrm = AssetDatabase.LoadMainAssetAtPath(NobleFolder + "/" + models[i] + ".vrm") as GameObject;
                if (noble == null || vrm == null) { Debug.LogError("[Ashes Nobles] Missing P_Noble_Ch5_" + (i + 1) + " or " + models[i]); return; }
                Transform old = noble.Find("Model");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                InstallVrm(noble.gameObject, vrm, "Model", ac, log);
                log.AppendLine(noble.name + " -> " + models[i]);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log(log.ToString());
        }
    }
}
