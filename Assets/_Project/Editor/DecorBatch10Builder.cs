// AI-assisted: Claude Code, 08.12.2026, prefabs + renders for decor batch 10 (fountains with water, rugs, plants). Reviewed by: pending.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Turns Decor_Batch10.fbx (Art/Source/Decor/make_batch10.py) into the P_Decor_* prefabs in Prefabs/Decor.
    /// Fountains get a separate water mesh with the Toon pack water (TFD_Water_Shallow_01A), a small splash and an empty looping AudioSource.
    /// Fronts face +Z; wall pieces have their back at z = 0. Menu: Ashes &gt; Decor &gt; Build Batch 10.
    /// </summary>
    public static class DecorBatch10Builder
    {
        private const string Fbx = "Assets/_Project/Art/Models/Decor/Decor_Batch10.fbx";
        private const string Folder = "Assets/_Project/Prefabs/Decor";
        private const string Renders = "Assets/_Project/Art/Renders/Decor/Decor_10_";
        private const string Atlas = "Assets/Toon Deserted Temples/Models/Materials/TFD_Atlas_1A.mat";
        private const string ToonWater = "Assets/Toon Deserted Temples/Models/Materials/TFD_Water_Shallow_01A.mat";

        [MenuItem("Ashes/Decor/Build Batch 10 (fountains, rugs, plants)")]
        public static void Build()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(Atlas);
            Material water = FountainWater();
            if (atlas == null || water == null)
            {
                Debug.LogError("[Ashes Decor] Missing " + (atlas == null ? Atlas : ToonWater) + ".");
                return;
            }
            Material drops = TransparentMaterial("M_Decor_WaterDrops", "Universal Render Pipeline/Particles/Unlit", new Color(0.82f, 0.95f, 1f, 0.8f));
            drops.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));

            Material fall = TransparentMaterial("M_Decor_WaterFall", "Universal Render Pipeline/Unlit", new Color(0.80f, 0.95f, 1f, 0.55f));

            var importer = (ModelImporter)AssetImporter.GetAtPath(Fbx);
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (var (n, m) in new[] { ("TFD_Atlas_1A", atlas), ("M_Decor_Water", water) })
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), m);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_Decor_WaterFall"), fall);
            foreach (string rug in new[] { "Rug_Rect", "Rug_Round", "Rug_Runner" })
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_Decor_" + rug), RugMaterial(rug, atlas));
            importer.SaveAndReimport();

            Dictionary<string, MeshFilter> parts = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx)
                .GetComponentsInChildren<MeshFilter>().ToDictionary(f => f.sharedMesh.name);
            foreach (var (name, mf) in parts.Where(p => !p.Key.EndsWith("_Water") && !p.Key.EndsWith("_Fall")).Select(p => (p.Key, p.Value)))
            {
                Mesh mesh = mf.sharedMesh;
                var go = new GameObject("P_Decor_" + name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials;
                if (name.StartsWith("Rug_")) r.shadowCastingMode = ShadowCastingMode.Off;
                go.isStatic = true;
                AddCollider(go, name, mesh);
                if (parts.TryGetValue(name + "_Water", out MeshFilter w)) AddWater(go, "Water", w.sharedMesh, water);
                if (parts.TryGetValue(name + "_Fall", out MeshFilter fl)) AddWater(go, "Falling water", fl.sharedMesh, fall);
                AddPlants(go, name);
                // Wall pieces reach out toward their front (+Z), so the jet lands 0.44 m in front of the wall.
                if (name == "Fountain_Tiered") AddSplash(go, drops, new Vector3(0f, 2.15f, 0f), 12f, 1.6f, 0.75f, 18f);
                if (name == "Fountain_Wall") AddSplash(go, drops, new Vector3(0f, 0.51f, 0.47f), 40f, 0.8f, 0.35f, 14f);

                string path = Folder + "/" + go.name + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(go, path);
                Object.DestroyImmediate(go);
                Debug.Log("[Ashes Decor] " + path + "  size " + mesh.bounds.size.ToString("0.00") + ", min " + mesh.bounds.min.ToString("0.00")
                          + ", " + mesh.triangles.Length / 3 + " tris, " + mesh.subMeshCount + " submesh(es)");
            }
            AssetDatabase.SaveAssets();
        }

        private static void AddCollider(GameObject go, string name, Mesh mesh)
        {
            if (name.StartsWith("Rug_")) return;                       // walk over rugs
            if (name.StartsWith("Fountain_"))                          // real shape: hollow basin, water does not block
            {
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
                return;
            }
            var box = go.AddComponent<BoxCollider>();
            box.center = mesh.bounds.center;
            box.size = mesh.bounds.size;
            // Plants: only the pot blocks, not the leaves.
            float pot = name == "Plant_PalmJar" ? 0.72f : name == "Plant_BushPot" ? 0.42f : name == "Plant_HangingPot" ? 0.38f : 0f;
            if (pot <= 0f) return;
            float h = name == "Plant_PalmJar" ? 0.84f : mesh.bounds.size.y;
            box.center = new Vector3(0f, h / 2f, 0f);
            box.size = new Vector3(pot, h, pot);
        }

        /// <summary>The Toon pack's own plants in our pots, and water lilies on the big pool.</summary>
        private static void AddPlants(GameObject go, string name)
        {
            void Plant(string prefab, float x, float y, float z, float yaw, float scale) =>
                DecorBatch12Builder.AddPack(go, "Vegetation/" + prefab, new Vector3(x, y, z), yaw, scale);
            switch (name)
            {
                case "Plant_PalmJar":
                    Plant("Trees/TFD_Palm_Sapling_02A", 0f, 0.76f, 0f, 20f, 0.8f);
                    break;
                case "Plant_BushPot":
                    Plant("Plants/TFD_Plant_05A", 0f, 0.36f, 0f, 0f, 0.36f);
                    break;
                case "Plant_HangingPot":
                    Plant("Plants/TFD_Plant_04A", 0f, 0.42f, 0f, 0f, 0.3f);
                    Plant("Plants/TFD_Plant_04A", 0f, 0.42f, 0f, 130f, 0.28f);
                    break;
                case "Plant_FlowerPlanter":
                    Plant("Plants/TFD_Plant_03A", 0f, 0.36f, 0f, 30f, 0.42f);
                    Plant("Plants/TFD_Plant_05A", -0.3f, 0.4f, 0.0f, 0f, 0.2f);
                    Plant("Plants/TFD_Plant_05A", 0.3f, 0.4f, 0.0f, 140f, 0.2f);
                    string[] flowers = { "A", "C", "B", "D", "A", "C" };
                    for (int i = 0; i < flowers.Length; i++)
                        Plant("Plants/TFD_Flowers_Patch_01" + flowers[i], -0.4f + 0.16f * i, 0.36f, i % 2 == 0 ? 0.05f : -0.05f, i * 67f, 0.5f);
                    break;
                case "Fountain_Basin":
                    for (int k = 0; k < 5; k += 2)
                    {
                        float a = 0.7f + k * 1.9f, r = 0.9f + 0.22f * k;
                        Plant("Water Plants/TFD_Water_Lily_Flower_0" + (k == 2 ? "2B" : "1A"), -Mathf.Cos(a) * r, 0.36f, -Mathf.Sin(a) * r, k * 80f, 0.5f);
                    }
                    break;
            }
        }

        /// <summary>The pack's toon material with our painted carpet (Art/Textures/Decor, made by make_batch10.py).</summary>
        private static Material RugMaterial(string rug, Material atlas)
        {
            string path = Folder + "/M_Decor_" + rug + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(atlas) { name = "M_Decor_" + rug };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetTexture("_TextureSample", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/Decor/T_Decor_" + rug + ".png"));
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void AddWater(GameObject parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>A few drops from the spout (at most 30 alive) and a looping 3D AudioSource with no clip yet.</summary>
        private static void AddSplash(GameObject parent, Material mat, Vector3 pos, float angle, float speed, float life, float rate)
        {
            var go = new GameObject("Splash");
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);   // up
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = life;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.7f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.gravityModifier = 0.6f;
            main.maxParticles = 30;
            var em = ps.emission;
            em.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = 0.02f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;

            var audioGo = new GameObject("Water Sound (add a looping clip)");
            audioGo.transform.SetParent(parent.transform, false);
            audioGo.transform.localPosition = pos;
            var a = audioGo.AddComponent<AudioSource>();
            a.loop = true;
            a.playOnAwake = true;
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 2f;
            a.maxDistance = 14f;
            a.volume = 0.5f;
        }

        /// <summary>
        /// The Toon pack's water for the fountains, as our own copy. The project runs without the URP depth and opaque textures
        /// (cheaper), so the pack's settings give a black surface: here the colour is the pack's teal, opaque, with light swirls.
        /// </summary>
        private static Material FountainWater()
        {
            const string path = Folder + "/M_Decor_ToonWater.mat";
            var pack = AssetDatabase.LoadAssetAtPath<Material>(ToonWater);
            if (pack == null) return null;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(pack) { name = "M_Decor_ToonWater" };
                AssetDatabase.CreateAsset(m, path);
            }
            var teal = new Color(0.03f, 0.52f, 0.70f);
            m.SetColor("_ShallowColor", teal);
            m.SetColor("_DeepColor", teal);
            m.SetFloat("_Opacity", 1f);                     // no see-through: that needs the opaque texture
            m.SetFloat("_EdgeFade", 0.001f);
            m.SetFloat("_RefractionIntensity", 0f);
            m.SetFloat("_EdgeFoamOpacity", 0f);             // edge foam needs the depth texture
            m.SetFloat("_SurfaceFoamIntensity", 0.2f);      // positive = light swirls (negative darkens)
            m.SetFloat("_SurfaceFoamScale", 9f);
            m.SetFloat("_SurfaceFoamScrollSpeed", -0.12f);
            m.SetFloat("_ReflectionsOpacity", 0f);          // its sparkle is tinted by the UVs (pink spots on our meshes)
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material TransparentMaterial(string name, string shader, Color color)
        {
            string path = Folder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find(shader)) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_BlendModePreserveSpecular", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", (float)CullMode.Off);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetShaderPassEnabled("DepthOnly", false);
            m.SetShaderPassEnabled("ShadowCaster", false);
            EditorUtility.SetDirty(m);
            return m;
        }


        /// <summary>Batch mode: prefabs, one render per group.</summary>
        public static void BuildAndRender()
        {
            Build();
            Render("Fountains", 14f, "Fountain_Wall", "Fountain_Tiered", "Fountain_Basin");
            Render("Rugs", 9f, "Rug_Rect", "Rug_Round", "Rug_Runner");
            Render("Plants", 6f, "Plant_FlowerPlanter", "Plant_BushPot", "Plant_HangingPot", "Plant_PalmJar");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        private static void Render(string group, float rowWidth, params string[] names) =>
            DecorSetBuilder.RenderSet(Renders + group + "_unity.jpg", names.Select(n => "P_Decor_" + n), rowWidth, tight: true);
    }
}
