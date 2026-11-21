// AI-assisted: Claude Code, 18.11.2026 (19.11.2026: stack prefab, piece 2 lattice screens; 20.11.2026: piece 3 throne; 21.11.2026: piece 4 mirrors, piece 5 beds), palace decor prefabs from the Blender-made models (piece 1: floor cushions). Reviewed by: pending.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Turns the decor FBX files from Art/Models/Decor into prefabs in Prefabs/Decor. The meshes are UV-mapped onto
    /// the Toon Deserted Temples atlas, so they use the pack's own TFD_Atlas_1A material (toon ramp shader) as is.
    /// Menus: Ashes > Decor > Build Cushion / Lattice Screen / Throne / Mirror / Bed Prefabs (safe to run again; they overwrite the prefabs).
    /// </summary>
    public static class DecorBuilder
    {
        private const string ModelPath = "Assets/_Project/Art/Models/Decor/Decor_Cushions.fbx";
        private const string PrefabFolder = "Assets/_Project/Prefabs/Decor";
        private const string ToonRoot = "Assets/Toon Deserted Temples";
        private const string AtlasMaterial = ToonRoot + "/Models/Materials/TFD_Atlas_1A.mat";
        private const string RenderFile = "Assets/_Project/Art/Renders/Decor/Decor_01_Cushions_unity.jpg";

        [MenuItem("Ashes/Decor/Build Cushion Prefabs")]
        public static void BuildCushions()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(AtlasMaterial);
            if (atlas == null)
            {
                Debug.LogError("[Ashes Decor] Toon Deserted Temples material not found at " + AtlasMaterial + ". Import the pack first.");
                return;
            }

            // Model import: metres, no cameras/lights, the Blender material slot points at the pack material.
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "TFD_Atlas_1A"), atlas);
            importer.SaveAndReimport();

            if (!AssetDatabase.IsValidFolder(PrefabFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "Decor");

            Mesh[] meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToArray();
            int made = 0;
            foreach (Mesh mesh in meshes)
            {
                if (!mesh.name.StartsWith("Cushion_")) continue;
                string prefabName = "PF_" + mesh.name;   // PF_Cushion_Square_A ... PF_Cushion_Bolster_C
                var go = new GameObject(prefabName);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = atlas;
                mr.shadowCastingMode = ShadowCastingMode.On;

                Bounds b = mesh.bounds;
                if (mesh.name.Contains("Bolster"))
                {
                    // Long axis is X; a lying capsule without the end tassels.
                    var cap = go.AddComponent<CapsuleCollider>();
                    cap.direction = 0;
                    cap.radius = 0.11f;
                    cap.height = 0.70f;
                    cap.center = new Vector3(0f, 0.11f, 0f);
                }
                else
                {
                    var box = go.AddComponent<BoxCollider>();
                    box.size = new Vector3(0.60f, b.size.y, 0.60f);   // body only, tassels left out
                    box.center = new Vector3(0f, b.size.y * 0.5f, 0f);
                }
                go.isStatic = true;

                string path = PrefabFolder + "/" + prefabName + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(go, path);
                Object.DestroyImmediate(go);
                Debug.Log("[Ashes Decor] " + path + "  mesh " + mesh.name + " size " + b.size.ToString("0.00") + ", " + mesh.triangles.Length / 3 + " tris");
                made++;
            }
            AssetDatabase.SaveAssets();
            if (BuildStack("A")) made++;
            Debug.Log("[Ashes Decor] Cushion prefabs built: " + made);
        }

        /// <summary>Ready-made seating spot: two square cushions stacked (the top one turned a little) and a bolster behind.</summary>
        private static bool BuildStack(string variant)
        {
            var square = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/PF_Cushion_Square_" + variant + ".prefab");
            var bolster = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/PF_Cushion_Bolster_" + variant + ".prefab");
            if (square == null || bolster == null) return false;
            var root = new GameObject("PF_Cushion_Stack_" + variant);
            void Add(GameObject prefab, Vector3 pos, float yaw)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                go.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            }
            Add(square, Vector3.zero, 0f);
            Add(square, new Vector3(0.02f, 0.13f, -0.01f), 11f);   // rests in the lower cushion's puff
            Add(bolster, new Vector3(0f, 0.075f, 0.33f), 0f);       // back rest on the rear seam
            string path = PrefabFolder + "/PF_Cushion_Stack_" + variant + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            Debug.Log("[Ashes Decor] " + path);
            return true;
        }

        /// <summary>Batch: build the prefabs, then render them beside TFD_Chest_01A and TFD_Table_01A for comparison.</summary>
        public static void BuildAndRenderCushions()
        {
            BuildCushions();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var floorGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floorGo.transform.localScale = new Vector3(12f, 0.2f, 8f);
            floorGo.transform.position = new Vector3(0f, -0.1f, 0f);
            var floorMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.62f, 0.50f, 0.38f) };
            floorGo.GetComponent<Renderer>().sharedMaterial = floorMat;

            Place(ToonRoot + "/Prefabs/Props/TFD_Table_01A.prefab", new Vector3(-0.2f, 0f, 1.1f), 0f);
            Place(ToonRoot + "/Prefabs/Props/TFD_Chest_01A.prefab", new Vector3(1.9f, 0f, 1.2f), -20f);
            string[] v = { "A", "B", "C" };
            for (int i = 0; i < 3; i++)
            {
                float x = -1.6f + i * 1.15f;
                Place(PrefabFolder + "/PF_Cushion_Square_" + v[i] + ".prefab", new Vector3(x, 0f, -0.1f), 8f * (i - 1));
                Place(PrefabFolder + "/PF_Cushion_Bolster_" + v[i] + ".prefab", new Vector3(x, 0f, 0.45f), 0f);
            }

            Place(PrefabFolder + "/PF_Cushion_Stack_A.prefab", new Vector3(2.0f, 0f, -0.35f), -25f);

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.color = new Color(1f, 0.9f, 0.78f);
            sun.intensity = 1.4f;
            sunGo.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.58f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.45f, 0.40f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.18f, 0.15f);

            var camGo = new GameObject("PreviewCamera");
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            cam.fieldOfView = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.30f, 0.26f, 0.32f);
            camGo.transform.position = new Vector3(0f, 2.3f, -3.6f);
            camGo.transform.LookAt(new Vector3(0f, 0.25f, 0.45f));

            const int w = 1920, h = 1080;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            File.WriteAllBytes(RenderFile, tex.EncodeToJPG(90));
            Debug.Log("[Ashes Decor] Render " + RenderFile);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        // ---------------------------------------------------------------- piece 2: lattice screens (mashrabiya)
        private const string LatticeModel = "Assets/_Project/Art/Models/Decor/Decor_LatticeScreens.fbx";
        private const string LatticeRender = "Assets/_Project/Art/Renders/Decor/Decor_02_LatticeScreen_unity.jpg";

        /// <summary>PF_LatticeScreen_Full/Half/Arched/Corner_A (dark wood) and _B (sandstone), each with a box collider.</summary>
        [MenuItem("Ashes/Decor/Build Lattice Screen Prefabs")]
        public static void BuildLattice()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(AtlasMaterial);
            if (atlas == null)
            {
                Debug.LogError("[Ashes Decor] Toon Deserted Temples material not found at " + AtlasMaterial + ". Import the pack first.");
                return;
            }
            var importer = (ModelImporter)AssetImporter.GetAtPath(LatticeModel);
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "TFD_Atlas_1A"), atlas);
            importer.SaveAndReimport();
            if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "Decor");

            int made = 0;
            foreach (Mesh mesh in AssetDatabase.LoadAllAssetsAtPath(LatticeModel).OfType<Mesh>())
            {
                if (!mesh.name.StartsWith("LatticeScreen_")) continue;
                var go = new GameObject("PF_" + mesh.name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = atlas;
                Bounds b = mesh.bounds;
                var box = go.AddComponent<BoxCollider>();
                // The panel itself is thin; the feet stick out a little and are left out of the collider.
                float depth = mesh.name.Contains("Corner") ? b.size.z : 0.10f;
                box.size = new Vector3(b.size.x, b.size.y, depth);
                box.center = new Vector3(b.center.x, b.center.y, 0f);
                go.isStatic = true;
                string path = PrefabFolder + "/" + go.name + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(go, path);
                Object.DestroyImmediate(go);
                Debug.Log("[Ashes Decor] " + path + "  size " + b.size.ToString("0.00") + ", " + mesh.triangles.Length / 3 + " tris");
                made++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes Decor] Lattice screen prefabs built: " + made);
        }

        /// <summary>Batch: build the lattice prefabs and render them beside a Toon wall and a Sahra-sized capsule.</summary>
        public static void BuildAndRenderLattice()
        {
            BuildLattice();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var floorGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floorGo.transform.localScale = new Vector3(14f, 0.2f, 10f);
            floorGo.transform.position = new Vector3(0f, -0.1f, 1f);
            floorGo.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.62f, 0.50f, 0.38f) };

            Place(ToonRoot + "/Prefabs/Buildings/Building Kit/TFD_Wall_01A.prefab", new Vector3(-3.2f, 0f, 1.6f), 0f);
            Place(PrefabFolder + "/PF_LatticeScreen_Full_A.prefab", new Vector3(-1.6f, 0f, 0f), 0f);
            Place(PrefabFolder + "/PF_LatticeScreen_Arched_A.prefab", new Vector3(-0.5f, 0f, 0f), 0f);
            Place(PrefabFolder + "/PF_LatticeScreen_Corner_A.prefab", new Vector3(0.1f, 0f, 0f), 0f);
            Place(PrefabFolder + "/PF_LatticeScreen_Half_A.prefab", new Vector3(0.7f, 0f, 0f), 0f);
            Place(PrefabFolder + "/PF_LatticeScreen_Full_B.prefab", new Vector3(1.9f, 0f, 0.4f), -15f);
            Place(PrefabFolder + "/PF_LatticeScreen_Arched_B.prefab", new Vector3(2.9f, 0f, 0.7f), -30f);

            // Sahra-sized stand-in (1.7 m) hiding behind the full screen, so the see-through holes show.
            var sahra = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            sahra.name = "Sahra size (1.7 m)";
            sahra.transform.localScale = new Vector3(0.6f, 0.85f, 0.6f);
            sahra.transform.position = new Vector3(-1.6f, 0.85f, 0.55f);
            sahra.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.35f, 0.55f, 0.75f) };

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.color = new Color(1f, 0.9f, 0.78f);
            sun.intensity = 1.4f;
            sunGo.transform.rotation = Quaternion.Euler(40f, -25f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.58f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.45f, 0.40f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.18f, 0.15f);

            var camGo = new GameObject("PreviewCamera");
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            cam.fieldOfView = 45f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.30f, 0.26f, 0.32f);
            camGo.transform.position = new Vector3(0.2f, 1.6f, -5.2f);
            camGo.transform.LookAt(new Vector3(0.2f, 1.1f, 0.3f));
            RenderTo(cam, LatticeRender);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        // ---------------------------------------------------------------- piece 3: throne + footstool
        private const string ThroneModel = "Assets/_Project/Art/Models/Decor/Decor_Throne.fbx";
        private const string ThroneRender = "Assets/_Project/Art/Renders/Decor/Decor_03_Throne_unity.jpg";

        /// <summary>
        /// PF_Throne_A (gold and red, king), PF_Throne_B (sandstone) and PF_Footstool_A, with box colliders. Each throne
        /// gets an empty child "SitPoint" on the seat cushion, facing out of the throne (for sitting later).
        /// </summary>
        [MenuItem("Ashes/Decor/Build Throne Prefabs")]
        public static void BuildThrone()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(AtlasMaterial);
            if (atlas == null)
            {
                Debug.LogError("[Ashes Decor] Toon Deserted Temples material not found at " + AtlasMaterial + ". Import the pack first.");
                return;
            }
            var importer = (ModelImporter)AssetImporter.GetAtPath(ThroneModel);
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "TFD_Atlas_1A"), atlas);
            importer.SaveAndReimport();
            if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "Decor");

            int made = 0;
            foreach (Mesh mesh in AssetDatabase.LoadAllAssetsAtPath(ThroneModel).OfType<Mesh>())
            {
                if (!mesh.name.StartsWith("Throne_") && !mesh.name.StartsWith("Footstool_")) continue;
                var go = new GameObject("PF_" + mesh.name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = atlas;
                go.isStatic = true;
                Bounds b = mesh.bounds;
                if (mesh.name.StartsWith("Footstool_"))
                {
                    var box = go.AddComponent<BoxCollider>();
                    box.center = b.center;
                    box.size = b.size;
                }
                else
                {
                    // Which way does the seat face? The tall back sits on the opposite side.
                    Vector3[] v = mesh.vertices;
                    float backZ = v.Where(p => p.y > 1.6f).Select(p => p.z).DefaultIfEmpty(0f).Average();
                    float front = backZ > 0f ? -1f : 1f;
                    AddBox(go, new Vector3(0f, 0.15f, b.center.z), new Vector3(b.size.x, 0.3f, b.size.z));                // plinth
                    AddBox(go, new Vector3(0f, 0.55f, 0.02f * -front), new Vector3(1.32f, 0.5f, 0.82f));                  // seat and arms
                    AddBox(go, new Vector3(0f, 1.45f, backZ), new Vector3(1.2f, 1.9f, 0.2f));                               // high back
                    var sit = new GameObject("SitPoint");
                    sit.transform.SetParent(go.transform, false);
                    sit.transform.localPosition = new Vector3(0f, 0.85f, 0.05f * front);   // on the seat cushion
                    sit.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 0f, front));
                }
                string path = PrefabFolder + "/" + go.name + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(go, path);
                Object.DestroyImmediate(go);
                Debug.Log("[Ashes Decor] " + path + "  size " + b.size.ToString("0.00") + ", " + mesh.triangles.Length / 3 + " tris");
                made++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes Decor] Throne prefabs built: " + made);
        }

        private static void AddBox(GameObject go, Vector3 center, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        /// <summary>Batch: build the throne prefabs and render them beside a Toon column, TFD_Altar_01A and a 1.7 m capsule.</summary>
        public static void BuildAndRenderThrone()
        {
            BuildThrone();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var floorGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floorGo.transform.localScale = new Vector3(16f, 0.2f, 12f);
            floorGo.transform.position = new Vector3(0f, -0.1f, 1f);
            floorGo.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.62f, 0.50f, 0.38f) };

            // Face the seats toward the camera (at -Z): read which way the SitPoint looks.
            var throneA = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/PF_Throne_A.prefab");
            float yaw = throneA != null && throneA.transform.Find("SitPoint").forward.z > 0f ? 180f : 0f;
            Place(PrefabFolder + "/PF_Throne_A.prefab", new Vector3(-0.6f, 0f, 0.6f), yaw);
            Place(PrefabFolder + "/PF_Throne_B.prefab", new Vector3(2.0f, 0f, 1.2f), yaw - 20f);
            Place(PrefabFolder + "/PF_Footstool_A.prefab", new Vector3(-0.6f, 0.3f, -0.15f), yaw);
            Place(ToonRoot + "/Prefabs/Buildings/Building Kit/TFD_Altar_01A.prefab", new Vector3(-3.4f, 0f, 1.5f), 20f);
            string column = AssetDatabase.FindAssets("TFD_Column_01A_Module_01 t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
            if (column != null) Place(column, new Vector3(3.9f, 0f, 2.6f), 0f);

            var sahra = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            sahra.name = "Sahra size (1.7 m)";
            sahra.transform.localScale = new Vector3(0.6f, 0.85f, 0.6f);
            sahra.transform.position = new Vector3(0.75f, 0.85f, -0.6f);
            sahra.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.35f, 0.55f, 0.75f) };

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.color = new Color(1f, 0.9f, 0.78f);
            sun.intensity = 1.4f;
            sunGo.transform.rotation = Quaternion.Euler(42f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.58f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.45f, 0.40f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.18f, 0.15f);

            var camGo = new GameObject("PreviewCamera");
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            cam.fieldOfView = 45f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.30f, 0.26f, 0.32f);
            camGo.transform.position = new Vector3(0.2f, 2.0f, -6.4f);
            camGo.transform.LookAt(new Vector3(0.2f, 1.25f, 0.8f));
            RenderTo(cam, ThroneRender);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        // ---------------------------------------------------------------- piece 4: mirrors
        private const string MirrorModel = "Assets/_Project/Art/Models/Decor/Decor_Mirrors.fbx";
        private const string MirrorGlassPath = "Assets/_Project/Prefabs/Decor/M_Decor_MirrorGlass.mat";
        private const string MirrorRender = "Assets/_Project/Art/Renders/Decor/Decor_04_Mirror_unity.jpg";

        /// <summary>
        /// PF_Mirror_Tall (0.8 x 2 m, tiles side by side), PF_Mirror_Wall and PF_Mirror_Hand. Frames use the pack's
        /// TFD_Atlas_1A; the glass uses M_Decor_MirrorGlass (URP Lit, metallic, very smooth, slight blue tint), which
        /// reflects whatever Reflection Probe covers it. Without a probe in the room it only reflects the sky.
        /// </summary>
        [MenuItem("Ashes/Decor/Build Mirror Prefabs")]
        public static void BuildMirrors()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(AtlasMaterial);
            if (atlas == null)
            {
                Debug.LogError("[Ashes Decor] Toon Deserted Temples material not found at " + AtlasMaterial + ". Import the pack first.");
                return;
            }
            if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "Decor");
            var glass = AssetDatabase.LoadAssetAtPath<Material>(MirrorGlassPath);
            if (glass == null)
            {
                glass = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_Decor_MirrorGlass" };
                AssetDatabase.CreateAsset(glass, MirrorGlassPath);
            }
            glass.SetColor("_BaseColor", new Color(0.80f, 0.87f, 0.92f));
            glass.SetFloat("_Metallic", 1f);
            glass.SetFloat("_Smoothness", 0.96f);
            glass.SetFloat("_EnvironmentReflections", 1f);
            glass.SetFloat("_SpecularHighlights", 1f);
            EditorUtility.SetDirty(glass);

            var importer = (ModelImporter)AssetImporter.GetAtPath(MirrorModel);
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "TFD_Atlas_1A"), atlas);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_Decor_MirrorGlass"), glass);
            importer.SaveAndReimport();

            // The imported model knows which submesh is frame and which is glass: copy its renderer's material list.
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MirrorModel);
            int made = 0;
            foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = mf.sharedMesh;
                if (mesh == null || !mesh.name.StartsWith("Mirror_")) continue;
                var go = new GameObject("PF_" + mesh.name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials;
                go.isStatic = true;
                var box = go.AddComponent<BoxCollider>();
                box.center = mesh.bounds.center;
                box.size = mesh.bounds.size;
                string path = PrefabFolder + "/" + go.name + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(go, path);
                Object.DestroyImmediate(go);
                Debug.Log("[Ashes Decor] " + path + "  size " + mesh.bounds.size.ToString("0.00") + ", " + mesh.triangles.Length / 3 + " tris, " + mesh.subMeshCount + " submeshes");
                made++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes Decor] Mirror prefabs built: " + made);
        }

        /// <summary>Batch: build the mirrors and render them in front of a Toon wall with a reflection probe.</summary>
        public static void BuildAndRenderMirrors()
        {
            BuildMirrors();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var floorGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floorGo.transform.localScale = new Vector3(16f, 0.2f, 12f);
            floorGo.transform.position = new Vector3(0f, -0.1f, 0f);
            floorGo.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.62f, 0.50f, 0.38f) };

            // A plain back wall to hang them on and a Toon wall piece beside. The glass faces +Z in the prefabs,
            // so the mirrors are turned 180 degrees to face the camera at -Z.
            var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
            back.name = "Back wall";
            back.transform.localScale = new Vector3(10f, 4f, 0.3f);
            back.transform.position = new Vector3(0f, 2f, 2.4f);
            back.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.78f, 0.62f, 0.48f) };
            float wallFront = 2.25f;
            var toonWall = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ToonRoot + "/Prefabs/Buildings/Building Kit/TFD_Wall_01A.prefab"));
            toonWall.transform.position = new Vector3(-3.6f, 0f, 1.6f);
            const float yaw = 180f;
            for (int i = 0; i < 3; i++) Place(PrefabFolder + "/PF_Mirror_Tall.prefab", new Vector3(-1.9f + i * 0.8f, 0f, wallFront - 0.09f), yaw);
            Place(PrefabFolder + "/PF_Mirror_Wall.prefab", new Vector3(1.0f, 1.05f, wallFront - 0.03f), yaw);            string table = ToonRoot + "/Prefabs/Props/TFD_Table_01A.prefab";
            var t = AssetDatabase.LoadAssetAtPath<GameObject>(table);
            float tableTop = 0.75f;
            if (t != null)
            {
                var tg = (GameObject)PrefabUtility.InstantiatePrefab(t);
                tg.transform.position = new Vector3(2.2f, 0f, 0.4f);
                tableTop = tg.GetComponentsInChildren<Renderer>().Max(r => r.bounds.max.y);
            }
            Place(PrefabFolder + "/PF_Mirror_Hand.prefab", new Vector3(2.2f, tableTop, 0.4f), 30f);

            var sahra = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            sahra.name = "Sahra size (1.7 m)";
            sahra.transform.localScale = new Vector3(0.6f, 0.85f, 0.6f);
            sahra.transform.position = new Vector3(-1.3f, 0.85f, -1.1f);
            sahra.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.35f, 0.55f, 0.75f) };

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.color = new Color(1f, 0.9f, 0.78f);
            sun.intensity = 1.4f;
            sunGo.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.58f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.45f, 0.40f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.18f, 0.15f);

            // The mirrors reflect what a Reflection Probe sees: one in front of them, rendered now.
            var probeGo = new GameObject("Reflection Probe");
            probeGo.transform.position = new Vector3(-0.8f, 1.2f, -1.5f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.size = new Vector3(10f, 4f, 8f);
            probe.boxProjection = true;
            probe.resolution = 256;
            probe.RenderProbe();

            var camGo = new GameObject("PreviewCamera");
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            cam.fieldOfView = 45f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.30f, 0.26f, 0.32f);
            camGo.transform.position = new Vector3(0.4f, 1.7f, -5.6f);
            camGo.transform.LookAt(new Vector3(0.2f, 1.05f, 1.0f));
            probe.RenderProbe();
            RenderTo(cam, MirrorRender);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        // ---------------------------------------------------------------- piece 5: beds
        private const string BedModel = "Assets/_Project/Art/Models/Decor/Decor_Beds.fbx";
        private const string BedRender = "Assets/_Project/Art/Renders/Decor/Decor_05_Beds_unity.jpg";

        /// <summary>
        /// PF_Bed_King (canopy bed on a stone step), PF_Bed_Dancer_A/B/C and PF_Bed_Mat. The head is at -Z, the foot at +Z.
        /// Box colliders and an empty "LiePoint" in the middle of each mattress (for lying down later).
        /// </summary>
        [MenuItem("Ashes/Decor/Build Bed Prefabs")]
        public static void BuildBeds()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(AtlasMaterial);
            if (atlas == null)
            {
                Debug.LogError("[Ashes Decor] Toon Deserted Temples material not found at " + AtlasMaterial + ". Import the pack first.");
                return;
            }
            var importer = (ModelImporter)AssetImporter.GetAtPath(BedModel);
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "TFD_Atlas_1A"), atlas);
            importer.SaveAndReimport();
            if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "Decor");

            int made = 0;
            foreach (Mesh mesh in AssetDatabase.LoadAllAssetsAtPath(BedModel).OfType<Mesh>())
            {
                if (!mesh.name.StartsWith("Bed_")) continue;
                var go = new GameObject("PF_" + mesh.name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = atlas;
                go.isStatic = true;
                Bounds b = mesh.bounds;
                float lieY;
                if (mesh.name == "Bed_King")
                {
                    AddBox(go, new Vector3(0f, 0.07f, b.center.z), new Vector3(b.size.x, 0.14f, b.size.z));        // stone step
                    AddBox(go, new Vector3(0f, 0.48f, 0f), new Vector3(2.3f, 0.68f, 2.56f));                     // frame + mattress
                    AddBox(go, new Vector3(0f, 1.45f, -1.26f), new Vector3(2.2f, 2.2f, 0.12f));                  // headboard
                    foreach (float sx in new[] { -1.12f, 1.12f })
                        foreach (float sz in new[] { -1.27f, 1.27f })
                            AddBox(go, new Vector3(sx, 1.55f, sz), new Vector3(0.16f, 2.85f, 0.16f));           // posts
                    lieY = 0.83f;
                }
                else if (mesh.name == "Bed_Mat")
                {
                    AddBox(go, new Vector3(b.center.x, 0.06f, b.center.z), new Vector3(b.size.x, 0.12f, b.size.z));
                    lieY = 0.12f;
                }
                else
                {
                    AddBox(go, new Vector3(0f, 0.22f, 0f), new Vector3(b.size.x, 0.44f, 2.06f));                 // frame + mattress
                    AddBox(go, new Vector3(0f, 0.55f, -1.03f), new Vector3(b.size.x, 0.9f, 0.08f));              // headboard
                    lieY = 0.44f;
                }
                var lie = new GameObject("LiePoint");
                lie.transform.SetParent(go.transform, false);
                lie.transform.localPosition = new Vector3(0f, lieY, mesh.name == "Bed_King" ? 0.1f : 0.05f);
                lie.transform.localRotation = Quaternion.LookRotation(Vector3.forward);   // looking toward the foot (+Z)
                string path = PrefabFolder + "/" + go.name + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(go, path);
                Object.DestroyImmediate(go);
                Debug.Log("[Ashes Decor] " + path + "  size " + b.size.ToString("0.00") + ", " + mesh.triangles.Length / 3 + " tris");
                made++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes Decor] Bed prefabs built: " + made);
        }

        /// <summary>Batch: build the beds and render them with a Toon chest and a 1.7 m capsule.</summary>
        public static void BuildAndRenderBeds()
        {
            BuildBeds();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var floorGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floorGo.transform.localScale = new Vector3(18f, 0.2f, 14f);
            floorGo.transform.position = new Vector3(0f, -0.1f, 1f);
            floorGo.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.62f, 0.50f, 0.38f) };

            // Foot of the beds toward the camera at -Z (the prefabs have the foot at +Z).
            Place(PrefabFolder + "/PF_Bed_King.prefab", new Vector3(-2.3f, 0f, 1.2f), 180f);
            for (int i = 0; i < 3; i++)
                Place(PrefabFolder + "/PF_Bed_Dancer_" + (char)('A' + i) + ".prefab", new Vector3(0.6f + i * 1.3f, 0f, 1.4f), 180f);
            Place(PrefabFolder + "/PF_Bed_Mat.prefab", new Vector3(2.4f, 0f, -1.1f), 90f);
            Place(ToonRoot + "/Prefabs/Props/TFD_Chest_01A.prefab", new Vector3(-2.3f, 0f, -0.95f), 180f);

            var sahra = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            sahra.name = "Sahra size (1.7 m)";
            sahra.transform.localScale = new Vector3(0.6f, 0.85f, 0.6f);
            sahra.transform.position = new Vector3(-0.35f, 0.85f, -0.6f);
            sahra.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.35f, 0.55f, 0.75f) };

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.color = new Color(1f, 0.9f, 0.78f);
            sun.intensity = 1.4f;
            sunGo.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.58f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.45f, 0.40f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.18f, 0.15f);

            var camGo = new GameObject("PreviewCamera");
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            cam.fieldOfView = 45f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.30f, 0.26f, 0.32f);
            camGo.transform.position = new Vector3(0.2f, 3.4f, -6.6f);
            camGo.transform.LookAt(new Vector3(0.1f, 0.9f, 0.9f));
            RenderTo(cam, BedRender);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        private static void RenderTo(Camera cam, string file)
        {
            const int w = 1920, h = 1080;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            File.WriteAllBytes(file, tex.EncodeToJPG(90));
            Debug.Log("[Ashes Decor] Render " + file);
        }

        private static void Place(string prefabPath, Vector3 pos, float yaw)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) { Debug.LogWarning("[Ashes Decor] Missing " + prefabPath); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        }
    }
}
