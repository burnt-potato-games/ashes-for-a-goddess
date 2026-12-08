// AI-assisted: Claude Code, 08.12.2026, prefabs of the carriage Sahra arrives in and its two camels (decor batch 15). Reviewed by: pending.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Decor_Batch15.fbx (Art/Source/Decor/make_batch15.py) -> P_Decor_Carriage: drives toward +Z, pivot on the ground.
    /// The four wheels are children with the pivot in the hub, so they can be turned round their X axis.
    /// Two harnessed camels are hitched in front; P_Decor_Camel_A and _B also work on their own.
    /// </summary>
    public static class DecorBatch15Builder
    {
        private const string Folder = "Assets/_Project/Prefabs/Decor/";
        private const float WheelRadius = 0.62f;
        private const float FrontScale = 0.78f;
        private const float CamelSide = 0.56f;
        private const float CamelAhead = 3f;

        [MenuItem("Ashes/Decor/Build Batch 15 (carriage)")]
        public static void Build()
        {
            var glow = AssetDatabase.LoadAssetAtPath<Material>(Folder + "M_Decor_LanternGlow.mat");
            var made = DecorSetBuilder.BuildSet("Decor_Batch15.fbx", new Dictionary<string, Material> { { "M_Decor_LanternGlow", glow } }, "P_Decor_");
            if (made.Count == 0) return;

            const string wheelPath = Folder + "P_Decor_Carriage_Wheel.prefab";
            GameObject wheel = PrefabUtility.LoadPrefabContents(wheelPath);
            Object.DestroyImmediate(wheel.GetComponent<BoxCollider>());
            wheel.isStatic = false;
            PrefabUtility.SaveAsPrefabAsset(wheel, wheelPath);
            PrefabUtility.UnloadPrefabContents(wheel);

            foreach (string camel in new[] { "A", "B" })
            {
                string camelPath = Folder + "P_Decor_Camel_" + camel + ".prefab";
                GameObject go = PrefabUtility.LoadPrefabContents(camelPath);
                var box = go.GetComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.95f, 0.1f);
                box.size = new Vector3(0.7f, 1.9f, 2.2f);
                go.isStatic = false;
                PrefabUtility.SaveAsPrefabAsset(go, camelPath);
                PrefabUtility.UnloadPrefabContents(go);
            }

            const string path = Folder + "P_Decor_Carriage.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            var wheelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(wheelPath);
            foreach (float side in new[] { -1f, 1f })
            {
                string lr = side < 0f ? "Left" : "Right";
                Wheel(root, wheelAsset, "Wheel Front " + lr, side, 1f, FrontScale);
                Wheel(root, wheelAsset, "Wheel Back " + lr, side, -1.12f, 1f);

                var light = new GameObject("Lantern Light " + lr).AddComponent<Light>();
                light.transform.SetParent(root.transform, false);
                light.transform.localPosition = new Vector3(side * 0.86f, 1.62f, 0.96f);
                light.type = LightType.Point;
                light.color = new Color(1f, 0.72f, 0.42f);
                light.range = 4f;
                light.intensity = 0.6f;
                light.shadows = LightShadows.None;
            }
            var body = root.GetComponent<BoxCollider>();
            body.center = new Vector3(0f, 1.45f, -0.13f);
            body.size = new Vector3(1.9f, 2.9f, 3.1f);
            var pole = root.AddComponent<BoxCollider>();
            pole.center = new Vector3(0f, 0.6f, 1.7f);
            pole.size = new Vector3(2f, 1.2f, 0.7f);
            // Their straps end on the bar of the pole at this distance.
            Camel(root, "A", -CamelSide);
            Camel(root, "B", CamelSide);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        /// <summary>Puts the carriage into the open scene, 3 m beside Carriage_Stop (or in front of the Scene view), and shows it.</summary>
        [MenuItem("Ashes/Decor/Put the carriage in the scene")]
        public static void Place()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Carriage", "Stop Play mode first, then try again.", "OK");
                return;
            }
            const string path = Folder + "P_Decor_Carriage.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) Build();
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                EditorUtility.DisplayDialog("Carriage", "The carriage could not be built. Please send the red lines from the Console.", "OK");
                return;
            }

            GameObject stop = GameObject.Find("Carriage_Stop");
            SceneView view = SceneView.lastActiveSceneView;
            Vector3 pos = stop != null ? stop.transform.position + stop.transform.right * 3f : view != null ? view.pivot : Vector3.zero;
            if (Physics.Raycast(pos + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore)) pos = hit.point;

            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, stop != null ? stop.transform.eulerAngles.y : 0f, 0f));
            Undo.RegisterCreatedObjectUndo(go, "Put the carriage in the scene");
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
            Selection.activeGameObject = go;
            if (view != null) view.FrameSelected();
            Debug.Log("[Ashes Decor] Carriage placed at " + pos + (stop != null ? ", beside Carriage_Stop." : "."));
        }

        public static void BuildAndRender()
        {
            Build();
            DecorSetBuilder.RenderSet("Assets/_Project/Art/Renders/Decor/Decor_16_Carriage_unity.jpg", new[] { "P_Decor_Carriage" });
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        private static void Camel(GameObject root, string which, float x)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "P_Decor_Camel_" + which + ".prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
            go.name = "Camel " + which;
            go.transform.localPosition = new Vector3(x, 0f, CamelAhead);
            go.transform.localRotation = Quaternion.identity;
        }

        // The wheel's gold cap is on its -X side.
        private static void Wheel(GameObject root, GameObject asset, string name, float side, float z, float scale)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
            go.name = name;
            go.transform.localPosition = new Vector3(side * 0.86f, WheelRadius * scale, z);
            go.transform.localRotation = Quaternion.Euler(0f, side < 0f ? 0f : 180f, 0f);
            go.transform.localScale = Vector3.one * scale;
        }
    }
}
