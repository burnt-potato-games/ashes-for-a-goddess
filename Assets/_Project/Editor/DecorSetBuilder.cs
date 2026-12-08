// AI-assisted: Claude Code, 22.11.2026, prefabs + renders for the decor batches 6+ (one generic builder for every set) and the all-decor contact sheet. Reviewed by: pending.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Turns a decor FBX made by Art/Source/Decor/make_batchN.py into one prefab per mesh (PF_&lt;mesh name&gt;) in
    /// Prefabs/Decor, with the pack's TFD_Atlas_1A material and a box collider. Fronts face +Z; wall pieces have their
    /// back at z = 0. Menus: Ashes &gt; Decor &gt; Build Batch 6..9 and Render All Decor (contact sheet).
    /// </summary>
    public static class DecorSetBuilder
    {
        private const string ToonRoot = "Assets/Toon Deserted Temples";
        private const string AtlasMaterial = ToonRoot + "/Models/Materials/TFD_Atlas_1A.mat";
        private const string PrefabFolder = "Assets/_Project/Prefabs/Decor";
        private const string ModelFolder = "Assets/_Project/Art/Models/Decor";
        private const string RenderFolder = "Assets/_Project/Art/Renders/Decor";

        // ---------------------------------------------------------------- generic set import
        /// <summary>Imports the FBX with the pack material (and optional extra materials by name) and makes the prefabs.</summary>
        public static List<string> BuildSet(string fbxName, Dictionary<string, Material> extra = null, string prefix = "PF_")
        {
            var made = new List<string>();
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(AtlasMaterial);
            if (atlas == null)
            {
                Debug.LogError("[Ashes Decor] Toon Deserted Temples material not found at " + AtlasMaterial + ". Import the pack first.");
                return made;
            }
            string fbx = ModelFolder + "/" + fbxName;
            var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "TFD_Atlas_1A"), atlas);
            if (extra != null)
                foreach (var kv in extra) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            importer.SaveAndReimport();
            if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "Decor");

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = mf.sharedMesh;
                if (mesh == null) continue;
                var go = new GameObject(prefix + mesh.name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials;
                go.isStatic = true;
                var box = go.AddComponent<BoxCollider>();
                box.center = mesh.bounds.center;
                box.size = Vector3.Max(mesh.bounds.size, new Vector3(0.02f, 0.02f, 0.02f));
                string path = PrefabFolder + "/" + go.name + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(go, path);
                Object.DestroyImmediate(go);
                Debug.Log("[Ashes Decor] " + path + "  size " + mesh.bounds.size.ToString("0.00") + ", " + mesh.triangles.Length / 3 + " tris");
                made.Add(path);
            }
            AssetDatabase.SaveAssets();
            return made;
        }

        /// <summary>A prefab made of other prefabs (e.g. a shelf with pack plates and lamps on it).</summary>
        private static string Compose(string name, string basePrefab, params (string prefab, Vector3 pos, float yaw, float fit)[] items)
        {
            var root = new GameObject(name);
            var b = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(basePrefab), root.transform);
            foreach (var it in items)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(it.prefab);
                if (p == null) { Debug.LogWarning("[Ashes Decor] Missing " + it.prefab); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(p, root.transform);
                go.transform.localRotation = Quaternion.Euler(0f, it.yaw, 0f);
                // Fit: scale so the item is at most 'fit' metres in its largest dimension, then stand it on 'pos'.
                Bounds bb = Bounds(go);
                float max = Mathf.Max(bb.size.x, bb.size.y, bb.size.z);
                if (it.fit > 0f && max > it.fit) go.transform.localScale *= it.fit / max;
                bb = Bounds(go);
                go.transform.localPosition += it.pos - new Vector3(bb.center.x, bb.min.y, bb.center.z);
            }
            string path = PrefabFolder + "/" + name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            Debug.Log("[Ashes Decor] " + path);
            return path;
        }

        private static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        private static string Toon(string folder, string name) => ToonRoot + "/Prefabs/" + folder + "/" + name + ".prefab";

        // ---------------------------------------------------------------- batch 6
        [MenuItem("Ashes/Decor/Build Batch 6 (benches, shelves, weapons)")]
        public static void BuildBatch6()
        {
            BuildSet("Decor_Batch6.fbx");
            // Shelves dressed with the pack's own small props (boards at 0.10 m and 0.52 m, front at +Z).
            Compose("PF_Shelf_Wall_S_Dressed", PrefabFolder + "/PF_Shelf_Wall_S.prefab",
                    (Toon("Props", "TFD_Plate_01A"), new Vector3(-0.2f, 0.1f, 0.12f), 0f, 0.22f),
                    (Toon("Props", "TFD_Mortar_01A"), new Vector3(0.18f, 0.1f, 0.12f), 0f, 0.18f),
                    (Toon("Props", "TFD_Lamp_01A"), new Vector3(0.0f, 0.52f, 0.12f), 0f, 0.22f));
            Compose("PF_Shelf_Wall_L_Dressed", PrefabFolder + "/PF_Shelf_Wall_L.prefab",
                    (Toon("Props", "TFD_Papyrus_Stack_01A"), new Vector3(-0.45f, 0.1f, 0.12f), 0f, 0.3f),
                    (Toon("Props", "TFD_Plate_01B"), new Vector3(-0.05f, 0.1f, 0.12f), 0f, 0.22f),
                    (Toon("Props", "TFD_Mortar_02A"), new Vector3(0.4f, 0.1f, 0.12f), 0f, 0.18f),
                    (Toon("Props", "TFD_Incense_01A"), new Vector3(-0.35f, 0.52f, 0.12f), 0f, 0.22f),
                    (Toon("Props", "TFD_Lamp_02A"), new Vector3(0.05f, 0.52f, 0.12f), 0f, 0.22f),
                    (Toon("Props", "TFD_Coins_01A"), new Vector3(0.42f, 0.52f, 0.12f), 0f, 0.16f));
        }

        public static void BuildAndRenderBatch6()
        {
            BuildBatch6();
            RenderSet(RenderFolder + "/Decor_06_Benches_Shelves_Weapons_unity.jpg",
                      new[] { "PF_Bench_Wood", "PF_Bench_Stone", "PF_Shelf_Wall_S_Dressed", "PF_Shelf_Wall_L_Dressed", "PF_WeaponRack_Wall_Dressed",
                              "PF_WeaponRack_Standing_Dressed", "PF_Spear", "PF_Scimitar", "PF_Shield_Round", "PF_WeaponRack_Wall", "PF_WeaponRack_Standing" });
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        // ---------------------------------------------------------------- batch 7
        [MenuItem("Ashes/Decor/Build Batch 7 (instruments, dining)")]
        public static void BuildBatch7() => BuildSet("Decor_Batch7.fbx");

        public static void BuildAndRenderBatch7()
        {
            BuildBatch7();
            RenderSet(RenderFolder + "/Decor_07_Music_Dining_unity.jpg",
                      new[] { "PF_Daf", "PF_Darbuka", "PF_Oud", "PF_Oud_On_Stand", "PF_Musician_Seat", "PF_DiningTable_Low", "PF_TeaSet", "PF_DiningTable_Low_Dressed" },
                      rowWidth: 6f);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        // ---------------------------------------------------------------- batch 8
        [MenuItem("Ashes/Decor/Build Batch 8 (gates, doors, barrels, crates)")]
        public static void BuildBatch8()
        {
            BuildSet("Decor_Batch8.fbx");
            ComposeDoors("PF_Gate_Doors", "PF_Gate_Leaf_L", "PF_Gate_Leaf_R");
            ComposeDoors("PF_GateNarrow_Doors", "PF_GateNarrow_Leaf_L", "PF_GateNarrow_Leaf_R");
            ComposeDoors("PF_Door_Interior_Hinged", "PF_Door_Interior", null);
        }

        /// <summary>
        /// A door prefab whose root sits at the bottom centre of the opening; each leaf is a child whose pivot is its
        /// hinge at the outer edge, so rotating a leaf about its Y axis swings it open (e.g. -90 / +90 degrees).
        /// </summary>
        private static void ComposeDoors(string name, string leafA, string leafB)
        {
            var root = new GameObject(name);
            float total = 0f;
            var leaves = new List<(GameObject go, Bounds mb)>();
            foreach (string leafName in new[] { leafA, leafB })
            {
                if (leafName == null) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/" + leafName + ".prefab");
                if (prefab == null) { Debug.LogWarning("[Ashes Decor] Missing " + leafName); continue; }
                Bounds mb = prefab.GetComponent<MeshFilter>().sharedMesh.bounds;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                go.name = leafName.Replace("PF_", "") + (leafB == null ? "" : (mb.center.x > 0 ? " (left hinge)" : " (right hinge)"));
                leaves.Add((go, mb));
                total += mb.center.x > 0 ? mb.max.x : -mb.min.x;   // hinge-to-meeting-edge width
            }
            foreach (var (go, mb) in leaves)
            {
                // A leaf that extends toward +X from its hinge has its hinge on the left of the opening and its meeting
                // edge at the centre (or at the right edge for a single door), and the other way round.
                bool towardPlusX = mb.center.x > 0;
                float meetX = leaves.Count == 1 ? (towardPlusX ? total / 2f : -total / 2f) : 0f;
                float pivot = towardPlusX ? meetX - mb.max.x : meetX - mb.min.x;
                go.transform.localPosition = new Vector3(pivot, 0f, 0f);
            }
            string path = PrefabFolder + "/" + name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            Debug.Log("[Ashes Decor] " + path + " (" + total.ToString("0.00") + " m wide)");
        }

        public static void BuildAndRenderBatch8()
        {
            BuildBatch8();
            RenderSet(RenderFolder + "/Decor_08_Doors_Barrels_Crates_unity.jpg",
                      new[] { "PF_Gate_Doors", "PF_GateNarrow_Doors", "PF_Door_Interior_Hinged", "PF_Barrel_Large", "PF_Barrel_Small", "PF_Crate_Large", "PF_Crate_Small", "PF_Crate_Stack" },
                      rowWidth: 10f);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        // ---------------------------------------------------------------- batch 9
        private const string LanternGlowPath = PrefabFolder + "/M_Decor_LanternGlow.mat";

        [MenuItem("Ashes/Decor/Build Batch 9 (wardrobe, desk, clothes, lanterns)")]
        public static void BuildBatch9()
        {
            // Warm glowing lantern glass (URP Lit with emission); the lanterns also get a small point light each.
            var glow = AssetDatabase.LoadAssetAtPath<Material>(LanternGlowPath);
            if (glow == null)
            {
                glow = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_Decor_LanternGlow" };
                AssetDatabase.CreateAsset(glow, LanternGlowPath);
            }
            var warm = new Color(1f, 0.72f, 0.36f);
            glow.SetColor("_BaseColor", warm);
            glow.SetColor("_EmissionColor", warm * 2.2f);
            glow.EnableKeyword("_EMISSION");
            glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(glow);

            BuildSet("Decor_Batch9.fbx", new Dictionary<string, Material> { { "M_Decor_LanternGlow", glow } });
            AddLight("PF_Lantern_Hanging", 0.22f, 4.5f, 1.3f);
            AddLight("PF_Lantern_Standing", 1.18f, 5f, 1.5f);
            AddLight("PF_Lantern_Table", 0.14f, 3f, 0.9f);
        }

        /// <summary>Puts a warm point light inside a lantern prefab (no shadows, cheap).</summary>
        private static void AddLight(string prefab, float height, float range, float intensity)
        {
            string path = PrefabFolder + "/" + prefab + ".prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var old = root.transform.Find("Lantern Light");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var go = new GameObject("Lantern Light");
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(0f, height, 0f);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.72f, 0.42f);
                l.range = range;
                l.intensity = intensity;
                l.shadows = LightShadows.None;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void BuildAndRenderBatch9()
        {
            BuildBatch9();
            RenderSet(RenderFolder + "/Decor_09_Wardrobe_Desk_Lanterns_unity.jpg",
                      new[] { "PF_Wardrobe", "PF_ChestOfDrawers", "PF_ClothesRack_Dressed", "PF_ClothesRack", "PF_WritingDesk_Dressed", "PF_WritingDesk",
                              "PF_Lantern_Standing", "PF_Lantern_Hanging", "PF_Lantern_Table", "PF_IncenseBurner" },
                      rowWidth: 8f);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        // ---------------------------------------------------------------- batch 11
        [MenuItem("Ashes/Decor/Build Batch 11 (statues)")]
        public static void BuildBatch11()
        {
            // Block only the plinth's footprint, so nobody bumps into open wings or veils in the air.
            foreach (string path in BuildSet("Decor_Batch11.fbx", prefix: "P_Decor_"))
            {
                float w = path.Contains("Phoenix_Small") ? 0.8f : path.Contains("Flame") || path.Contains("Dancer") ? 1.15f : path.Contains("Rising") ? 1.2f : 1.3f;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                var box = root.GetComponent<BoxCollider>();
                box.center = new Vector3(0f, box.center.y, 0f);
                box.size = new Vector3(w, box.size.y, w);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void BuildAndRenderBatch11()
        {
            BuildBatch11();
            RenderSet(RenderFolder + "/Decor_11_Statues_Women_unity.jpg", new[] { "P_Decor_Statue_SunGoddess", "P_Decor_Statue_SunGoddess_Flame", "P_Decor_Statue_Dancer" }, rowWidth: 20f);
            RenderSet(RenderFolder + "/Decor_11_Statues_Animals_unity.jpg", new[] { "P_Decor_Statue_Lion", "P_Decor_Statue_Phoenix_Rising", "P_Decor_Statue_Phoenix_Small" }, rowWidth: 20f);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        // ---------------------------------------------------------------- rendering
        /// <summary>Lays prefabs out in rows (fronts toward the camera), adds the 1.7 m capsule and a Toon chest, renders.</summary>
        private static float Height(string prefabName)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/" + prefabName + ".prefab");
            if (p == null) return 0f;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p);
            float h = Bounds(go).size.y;
            Object.DestroyImmediate(go);
            return h;
        }

        public static void RenderSet(string file, IEnumerable<string> prefabNames, float rowWidth = 9f, int width = 1920, int height = 1080, bool tight = false)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var placed = new List<GameObject>();
            float x = 0f, z = 0f, rowDepth = 0f;
            foreach (string n in prefabNames)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(n.StartsWith("Assets/") ? n : PrefabFolder + "/" + n + ".prefab");
                if (p == null) { Debug.LogWarning("[Ashes Decor] Missing prefab " + n); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(p);
                go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);   // fronts (+Z) toward the camera at -Z
                Bounds b = Bounds(go);
                if (x > 0f && x + b.size.x > rowWidth) { z += rowDepth + 0.8f; x = 0f; rowDepth = 0f; }
                go.transform.position += new Vector3(x - b.min.x, -b.min.y, z - b.min.z);
                x += b.size.x + 0.45f;
                rowDepth = Mathf.Max(rowDepth, b.size.z);
                placed.Add(go);
            }
            // Centre the layout, add scale references.
            Bounds all = placed.Select(Bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; });
            foreach (var go in placed) go.transform.position -= new Vector3(all.center.x, 0f, 0f);
            all = placed.Select(Bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; });
            var cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            cap.name = "Sahra size (1.7 m)";
            cap.transform.localScale = new Vector3(0.6f, 0.85f, 0.6f);
            cap.transform.position = new Vector3(all.max.x + 0.7f, 0.85f, all.min.z + 0.3f);
            cap.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.35f, 0.55f, 0.75f) };
            var chest = AssetDatabase.LoadAssetAtPath<GameObject>(Toon("Props", "TFD_Chest_01A"));
            if (chest != null)
            {
                var c = (GameObject)PrefabUtility.InstantiatePrefab(chest);
                c.transform.SetPositionAndRotation(new Vector3(all.min.x - 1.0f, 0f, all.min.z + 0.4f), Quaternion.Euler(0f, 180f, 0f));
            }
            all.Encapsulate(new Vector3(all.max.x + 1.2f, 0f, all.min.z));
            all.Encapsulate(new Vector3(all.min.x - 1.6f, 0f, all.min.z));

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.localScale = new Vector3(all.size.x + 8f, 0.2f, all.size.z + 8f);
            floor.transform.position = new Vector3(all.center.x, -0.1f, all.center.z);
            floor.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.62f, 0.50f, 0.38f) };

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
            cam.aspect = (float)width / height;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.30f, 0.26f, 0.32f);
            float span = Mathf.Max(all.size.x / cam.aspect, all.size.z * 1.4f, all.size.y);
            float dist = span / (2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)) + all.size.z * 0.5f + 1.0f;
            if (tight) dist *= 0.78f;
            Vector3 look = new Vector3(all.center.x, all.size.y * 0.3f, all.center.z + (tight ? all.size.z * 0.05f : 0f));
            camGo.transform.position = look + new Vector3(0f, dist * (tight ? 0.75f : 0.55f), -dist);
            camGo.transform.LookAt(look);

            // Fountain splashes: run them a little so the drops show in the still picture.
            foreach (var ps in placed.SelectMany(g => g.GetComponentsInChildren<ParticleSystem>())) ps.Simulate(2f, true, true);

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            File.WriteAllBytes(file, tex.EncodeToJPG(90));
            Debug.Log("[Ashes Decor] Render " + file);
        }

        /// <summary>Contact sheet of every decor prefab (dressed versions instead of their bare bases where both exist).</summary>
        [MenuItem("Ashes/Decor/Render All Decor (contact sheet)")]
        public static void RenderAll()
        {
            var names = Directory.GetFiles(PrefabFolder, "P*_*.prefab").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n).ToList();
            foreach (string dressed in names.Where(n => n.EndsWith("_Dressed")).ToList())
                names.Remove(dressed.Substring(0, dressed.Length - "_Dressed".Length));
            // Single gate leaves and the bare interior door are shown by the hinged door prefabs.
            names.RemoveAll(n => n.Contains("_Leaf_") || n == "PF_Door_Interior");
            // Low pieces in the front rows, tall ones at the back, so nothing hides anything.
            names = names.OrderBy(n => Height(n)).ThenBy(n => n).ToList();
            RenderSet(RenderFolder + "/Decor_All_unity.jpg", names, rowWidth: 14f, width: 2560, height: 1440, tight: true);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }
}
