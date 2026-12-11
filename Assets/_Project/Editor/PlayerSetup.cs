// AI-assisted: Claude Code, 17.11.2026, one-click Phase 1 setup: builds the P_Sahra placeholder prefab and the Cinemachine camera in the Test scene. Reviewed by: pending.
// 11.12.2026: repo cleanup, the Test scene was removed; the Test scene step now logs a warning and skips.
using Ashes.Player;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Menu Ashes > Setup > Phase 1 Player. Safe to run again: it rebuilds the prefab and
    /// replaces the player and camera objects it made before in the Test scene.
    /// </summary>
    public static class PlayerSetup
    {
        private const string InputPath = "Assets/_Project/Input/IA_Ashes.inputactions";
        private const string PrefabPath = "Assets/_Project/Prefabs/Player/P_Sahra.prefab";
        private const string TestScenePath = "Assets/_Project/Scenes/Test.unity";
        private const string PlayerCameraName = "CM_PlayerCamera";

        [MenuItem("Ashes/Setup/Phase 1 Player")]
        public static void Run()
        {
            InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (actions == null)
            {
                Debug.LogError("[Ashes Setup] Missing " + InputPath + ".");
                return;
            }

            GameObject prefab = BuildPrefab(actions);
            SetUpTestScene(prefab);
            Debug.Log("[Ashes Setup] Phase 1 player ready: " + PrefabPath + " in the Test scene.");
        }

        private static GameObject BuildPrefab(InputActionAsset actions)
        {
            GameObject root = new GameObject("P_Sahra");
            root.tag = "Player";

            CharacterController controller = root.AddComponent<CharacterController>();
            controller.height = 1.7f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.85f, 0f);
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.3f;

            // Placeholder body until Tuana's model: a capsule with a nose so the facing is visible.
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body_Placeholder";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            body.transform.localScale = new Vector3(0.6f, 0.85f, 0.6f);

            GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nose.name = "Facing_Placeholder";
            Object.DestroyImmediate(nose.GetComponent<Collider>());
            nose.transform.SetParent(root.transform, false);
            nose.transform.localPosition = new Vector3(0f, 1.45f, 0.3f);
            nose.transform.localScale = new Vector3(0.12f, 0.12f, 0.2f);

            GameObject target = new GameObject("CameraTarget");
            target.transform.SetParent(root.transform, false);
            target.transform.localPosition = new Vector3(0f, 1.5f, 0f);

            PlayerInputRouter router = root.AddComponent<PlayerInputRouter>();
            CameraRig rig = root.AddComponent<CameraRig>();
            PlayerMovement movement = root.AddComponent<PlayerMovement>();

            SetReference(router, "_actions", actions);
            SetReference(rig, "_input", router);
            SetReference(rig, "_cameraTarget", target.transform);
            SetReference(movement, "_input", router);
            SetReference(movement, "_cameraRig", rig);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void SetUpTestScene(GameObject prefab)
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
                if (old.name == "P_Sahra" || old.name == PlayerCameraName)
                {
                    Object.DestroyImmediate(old);
                }
            }

            GameObject spawn = GameObject.Find("PlayerSpawn");
            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            player.transform.position = spawn != null ? spawn.transform.position : Vector3.zero;
            Transform target = player.transform.Find("CameraTarget");

            Camera main = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
            if (main != null && main.GetComponent<CinemachineBrain>() == null)
            {
                main.gameObject.AddComponent<CinemachineBrain>();
            }

            GameObject camObject = new GameObject(PlayerCameraName);
            SceneManager.MoveGameObjectToScene(camObject, scene);
            CinemachineCamera cam = camObject.AddComponent<CinemachineCamera>();
            cam.Follow = target;
            LensSettings lens = cam.Lens;
            lens.FieldOfView = 80f;
            cam.Lens = lens;

            // Values from technical_design.md section 3.
            CinemachineThirdPersonFollow follow = camObject.AddComponent<CinemachineThirdPersonFollow>();
            follow.CameraDistance = 3.5f;
            follow.ShoulderOffset = new Vector3(0.5f, 0.6f, 0f);
            follow.VerticalArmLength = 0f;
            follow.CameraSide = 1f;
            follow.Damping = new Vector3(0.1f, 0.1f, 0.1f);
            follow.AvoidObstacles.Enabled = true;
            follow.AvoidObstacles.CameraRadius = 0.12f;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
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
