// AI-assisted: Claude Code, 17.11.2026, one-click Phase 2 setup: Interactor on P_Sahra, placeholder P_Zafir, UI_InteractPrompt, Test scene placement. Reviewed by: pending.
// 11.12.2026: repo cleanup, the Test scene was removed; the Test scene step now logs a warning and skips.
using Ashes.Gameplay;
using Ashes.Player;
using Ashes.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ashes.EditorTools
{
    /// <summary>Menu Ashes > Setup > Phase 2 Interaction. Run Phase 1 Player first. Safe to run again.</summary>
    public static class InteractionSetup
    {
        private const string SahraPath = "Assets/_Project/Prefabs/Player/P_Sahra.prefab";
        private const string ZafirPath = "Assets/_Project/Prefabs/Characters/P_Zafir.prefab";
        private const string PromptPath = "Assets/_Project/UI/UI_InteractPrompt.prefab";
        private const string ZafirMaterialPath = "Assets/_Project/Art/Materials/M_Placeholder_Zafir.mat";
        private const string TestScenePath = "Assets/_Project/Scenes/Test.unity";

        // Tokens from Docs/Design/design.md 1.1.
        private static readonly Color CorePrimary = new Color32(0xC9, 0xA2, 0x5B, 0xFF);    // Token: Core_Primary (Old gold)
        private static readonly Color CoreBackground = new Color32(0x2A, 0x14, 0x26, 0xE6); // Token: Core_Background (Night plum)
        private static readonly Color CoreText = new Color32(0xF1, 0xE3, 0xC8, 0xFF);       // Token: Core_Text (Moon cream)

        [MenuItem("Ashes/Setup/Phase 2 Interaction")]
        public static void Run()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SahraPath) == null)
            {
                Debug.LogError("[Ashes Setup] Run Ashes > Setup > Phase 1 Player first.");
                return;
            }
            AddInteractorToSahra();
            GameObject zafir = BuildZafir();
            GameObject prompt = BuildPrompt();
            SetUpTestScene(zafir, prompt);
            Debug.Log("[Ashes Setup] Phase 2 interaction ready: P_Zafir and UI_InteractPrompt in the Test scene.");
        }

        private static void AddInteractorToSahra()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SahraPath);
            Interactor interactor = root.GetComponent<Interactor>();
            if (interactor == null)
            {
                interactor = root.AddComponent<Interactor>();
            }
            SetReference(interactor, "_input", root.GetComponent<PlayerInputRouter>());
            PrefabUtility.SaveAsPrefabAsset(root, SahraPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static GameObject BuildZafir()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(ZafirMaterialPath);
            if (material == null)
            {
                Shader lit = Shader.Find("Universal Render Pipeline/Lit");
                material = new Material(lit != null ? lit : Shader.Find("Standard"));
                material.SetColor("_BaseColor", CorePrimary); // Zafir's accent is Old gold (design.md 1.1)
                AssetDatabase.CreateAsset(material, ZafirMaterialPath);
            }

            GameObject root = new GameObject("P_Zafir");
            CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
            collider.height = 1.8f;
            collider.radius = 0.3f;
            collider.center = new Vector3(0f, 0.9f, 0f);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body_Placeholder";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
            body.GetComponent<MeshRenderer>().sharedMaterial = material;

            root.AddComponent<TalkableNPC>(); // defaults: Zafir, Ch1_ZafirKeyScene

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, ZafirPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildPrompt()
        {
            GameObject root = new GameObject("UI_InteractPrompt", typeof(RectTransform));
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform rootRect = (RectTransform)root.transform;
            rootRect.sizeDelta = new Vector2(220f, 64f);
            root.transform.localScale = Vector3.one * 0.005f; // 220 px = 1.1 m wide

            GameObject panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            Image background = panel.AddComponent<Image>();
            background.color = CoreBackground;
            Outline frame = panel.AddComponent<Outline>();
            frame.effectColor = CorePrimary;
            frame.effectDistance = new Vector2(3f, 3f);
            Stretch((RectTransform)panel.transform);

            GameObject labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(panel.transform, false);
            TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
            label.text = "E: Talk";
            label.color = CoreText;
            label.fontSize = 36f;
            label.alignment = TextAlignmentOptions.Center;
            Stretch((RectTransform)labelObject.transform);

            InteractPromptView view = root.AddComponent<InteractPromptView>();
            SetReference(view, "_panel", panel);
            SetReference(view, "_label", label);
            panel.SetActive(false);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PromptPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void SetUpTestScene(GameObject zafirPrefab, GameObject promptPrefab)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("[Ashes Setup] Test scene not changed: the open scene was not saved.");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TestScenePath) == null)
            {
                Debug.LogWarning("[Ashes Setup] Test scene step skipped: " + TestScenePath + " was removed (11.12.2026).");
                return;
            }
            Scene scene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
            foreach (GameObject old in scene.GetRootGameObjects())
            {
                if (old.name == "P_Zafir" || old.name == "UI_InteractPrompt")
                {
                    Object.DestroyImmediate(old);
                }
            }

            GameObject zafir = (GameObject)PrefabUtility.InstantiatePrefab(zafirPrefab, scene);
            zafir.transform.position = new Vector3(0f, 0f, -4f);
            zafir.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // faces the spawn

            GameObject prompt = (GameObject)PrefabUtility.InstantiatePrefab(promptPrefab, scene);
            Interactor interactor = Object.FindFirstObjectByType<Interactor>();
            if (interactor == null)
            {
                Debug.LogError("[Ashes Setup] No P_Sahra with an Interactor in the Test scene; run Phase 1 Player again.");
            }
            else
            {
                SetReference(prompt.GetComponent<InteractPromptView>(), "_interactor", interactor);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetReference(Object component, string field, Object value)
        {
            SerializedObject so = new SerializedObject(component);
            SerializedProperty property = so.FindProperty(field);
            if (property == null)
            {
                Debug.LogError("[Ashes Setup] Field " + field + " not found on " + component.GetType().Name + ".");
                return;
            }
            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
