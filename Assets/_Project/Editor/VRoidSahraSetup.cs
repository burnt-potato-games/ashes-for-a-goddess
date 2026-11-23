// AI-assisted: Claude Code, 23.11.2026, trial of Tuana's VRoid Sahra from her VRM 1.0 file (UniVRM v0.131.4 import with URP MToon10 materials, expressions and spring bones): P_Sahra_VRoid built like P_Sahra with Sahra's animator and a blink, and a menu to switch the Palace player between the VRoid and the base Sahra; skirt kept out of the legs (leg colliders, tuned skirt springs) after Merve's playtest. Reviewed by: pending.
using System.Linq;
using System.Text;
using Ashes.Gameplay;
using Ashes.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashes.EditorTools
{
    public static partial class CharacterSetup
    {
        private const string VRoidVrm = "Assets/_Project/Art/Characters/Sahra_VRoid/Sahra_VRoid.vrm";
        private const string VRoidPrefab = "Assets/_Project/Prefabs/Player/P_Sahra_VRoid.prefab";

        /// <summary>
        /// Ashes &gt; Characters &gt; Set Up VRoid Sahra (trial): builds P_Sahra_VRoid as a copy of P_Sahra whose model is
        /// Tuana's VRM (imported by UniVRM: MToon materials, blink and mouth expressions, hair and skirt spring bones).
        /// It keeps her own VRoid height and drives her with Sahra's animator (Quaternius humanoid clips). P_Sahra stays as it is.
        /// </summary>
        [MenuItem("Ashes/Characters/Set Up VRoid Sahra (trial)")]
        public static void SetUpVRoidSahra()
        {
            var log = new StringBuilder("[Ashes VRoid] Set up\n");
            var vrm = AssetDatabase.LoadMainAssetAtPath(VRoidVrm) as GameObject;
            if (vrm == null)
            {
                Debug.LogError("[Ashes VRoid] " + VRoidVrm + " is missing or not imported (UniVRM com.vrmc.vrm must be installed).");
                return;
            }
            Avatar avatar = vrm.GetComponent<Animator>() != null ? vrm.GetComponent<Animator>().avatar : null;
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                Debug.LogError("[Ashes VRoid] The VRM has no valid Humanoid avatar.");
                return;
            }

            CopyPrefabOnce(SahraPrefab, VRoidPrefab);
            AnimatorController ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimFolder + "/AC_Sahra.controller");
            GameObject root = PrefabUtility.LoadPrefabContents(VRoidPrefab);
            try
            {
                foreach (string old in new[] { "Model", "Body_Placeholder", "Facing_Placeholder" })
                {
                    Transform t = root.transform.Find(old);
                    if (t != null) Object.DestroyImmediate(t.gameObject);
                }
                // The VRM stays a nested prefab of the .vrm, so a new export from Tuana only needs a re-import.
                var model = (GameObject)PrefabUtility.InstantiatePrefab(vrm, root.transform);
                model.name = "Model";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // the imported VRM looks along -Z; the prefab walks toward +Z (seen in Play Mode)
                model.transform.localScale = Vector3.one;

                var animator = model.GetComponent<Animator>();
                animator.runtimeAnimatorController = ac;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                // Blinking (Ashes.VRoid assembly, added by type name so the editor code does not need UniVRM).
                System.Type blink = System.Type.GetType("Ashes.Characters.VRoidBlink, Ashes.VRoid");
                if (blink != null && model.GetComponent(blink) == null) model.AddComponent(blink);
                log.AppendLine("Blink component: " + (blink != null ? "added" : "MISSING (Ashes.VRoid not compiled)"));

                // Skirt vs legs (Merve 23.11: "her clothes clip through her legs a bit as she moves"): leg and hip
                // colliders for the spring bones, and stiffer, more damped skirt springs.
                System.Type skirtFix = System.Type.GetType("Ashes.Characters.VRoidSkirtFix, Ashes.VRoid");
                if (skirtFix != null)
                {
                    log.AppendLine("Springs before:\n" + skirtFix.GetMethod("Describe").Invoke(null, new object[] { model }));
                    log.AppendLine("Skirt fix: " + skirtFix.GetMethod("Apply").Invoke(null, new object[] { model, null }));
                    log.AppendLine("Springs after:\n" + skirtFix.GetMethod("Describe").Invoke(null, new object[] { model }));
                }
                else log.AppendLine("Skirt fix: MISSING (Ashes.VRoid not compiled)");

                var talk = root.GetComponent<CharacterTalkAnimation>();
                if (talk == null) talk = root.AddComponent<CharacterTalkAnimation>();
                var tso = new SerializedObject(talk);
                tso.FindProperty("_animator").objectReferenceValue = animator;
                tso.FindProperty("_npc").objectReferenceValue = null;
                tso.ApplyModifiedPropertiesWithoutUndo();

                var movement = root.GetComponent<PlayerMovement>();
                var mso = new SerializedObject(movement);
                mso.FindProperty("_animator").objectReferenceValue = animator;
                mso.ApplyModifiedPropertiesWithoutUndo();
                var feet = model.GetComponent<FootPlacement>() ?? model.AddComponent<FootPlacement>();
                var fso = new SerializedObject(feet);
                fso.FindProperty("_movement").objectReferenceValue = movement;
                fso.ApplyModifiedPropertiesWithoutUndo();
                var smoothing = root.GetComponent<StepSmoothing>();
                if (smoothing != null)
                {
                    var sso = new SerializedObject(smoothing);
                    var list = sso.FindProperty("_smoothed");
                    list.ClearArray();
                    sso.FindProperty("_groundedModel").objectReferenceValue = model.transform;
                    sso.FindProperty("_groundLayers").intValue = 1;
                    Transform camTarget = root.transform.Find("CameraTarget");
                    if (camTarget != null)
                    {
                        list.InsertArrayElementAtIndex(0);
                        list.GetArrayElementAtIndex(0).objectReferenceValue = camTarget;
                    }
                    sso.ApplyModifiedPropertiesWithoutUndo();
                }
                foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = false;
                log.AppendLine("Model: " + vrm.name + ", " + model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length + " skinned meshes, controller " + (ac != null ? ac.name : "MISSING"));
                PrefabUtility.SaveAsPrefabAsset(root, VRoidPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log(log.ToString() + "Built " + VRoidPrefab);
        }

        // ---------------------------------------------------------------- switch the Palace player (trial)
        [MenuItem("Ashes/Debug/Use VRoid Sahra")]
        public static void UseVRoidSahra() => SwapPlayer(VRoidPrefab);

        [MenuItem("Ashes/Debug/Use Base Sahra")]
        public static void UseBaseSahra() => SwapPlayer(SahraPrefab);

        /// <summary>Replaces the open scene's player prefab instance with another Sahra prefab, keeping its place and the scene's references to it.</summary>
        public static bool SwapPlayer(string prefabPath)
        {
            var target = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (target == null)
            {
                Debug.LogError("[Ashes VRoid] Missing " + prefabPath + " (run Ashes > Characters > Set Up VRoid Sahra first).");
                return false;
            }
            PlayerMovement player = Object.FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);
            GameObject instance = player != null ? PrefabUtility.GetOutermostPrefabInstanceRoot(player.gameObject) : null;
            if (instance == null)
            {
                Debug.LogError("[Ashes VRoid] No player prefab instance in the open scene.");
                return false;
            }
            var settings = new PrefabReplacingSettings
            {
                objectMatchMode = ObjectMatchMode.ByHierarchy,
                prefabOverridesOptions = PrefabOverridesOptions.KeepAllPossibleOverrides,
                logInfo = false,
            };
            PrefabUtility.ReplacePrefabAssetOfPrefabInstance(instance, target, settings, InteractionMode.UserAction);
            EditorSceneManager.MarkSceneDirty(instance.scene);
            Debug.Log("[Ashes VRoid] Player in " + instance.scene.name + " is now " + target.name + ". Save the scene to keep it.");
            return true;
        }

        /// <summary>Batch: build P_Sahra_VRoid and set it as the Palace player for the trial.</summary>
        public static void SetUpVRoidSahraInPalace()
        {
            SetUpVRoidSahra();
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Palace.unity", OpenSceneMode.Single);
            if (SwapPlayer(VRoidPrefab)) EditorSceneManager.SaveScene(scene);
        }
    }
}
