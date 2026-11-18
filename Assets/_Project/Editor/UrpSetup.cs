// AI-assisted: Claude Code, 18.11.2026, switches the project from HDRP to URP (Merve's decision 18.11). Reviewed by: pending.
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Menu Ashes > Setup > Switch to URP. Needs the URP package installed (HDRP may still be installed: then its
    /// materials and components can still be read). Safe to run again: it reuses the URP assets it made before.
    /// </summary>
    public static class UrpSetup
    {
        private const string Folder = "Assets/_Project/Settings/URP";
        private const string RendererPath = Folder + "/PC_Renderer.asset";
        private const string PipelinePath = Folder + "/PC_RPAsset.asset";
        private const string VolumePath = Folder + "/VP_Global.asset";
        private const string ScenesFolder = "Assets/_Project/Scenes";

        [MenuItem("Ashes/Setup/Switch to URP")]
        public static void Run()
        {
            UniversalRenderPipelineAsset pipeline = CreatePipeline();
            ConvertMaterials();
            FixPrefabs();
            VolumeProfile profile = CreateVolumeProfile();
            FixScenes(profile);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes URP] Done: " + PipelinePath + " is the render pipeline; scenes and materials converted.");
        }

        /// <summary>After HDRP is removed: strip the components that became Missing Scripts and replace lost materials.</summary>
        public static void CleanScenesOnly()
        {
            FixPrefabs();
            FixScenes(AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath));
            Debug.Log("[Ashes URP] Scenes cleaned.");
        }

        /// <summary>
        /// Objects made with GameObject.CreatePrimitive under HDRP use HDRP's default material, which is gone with the
        /// package (pink). Give every renderer whose material is missing or not a URP shader URP's default Lit material.
        /// </summary>
        private static int FixRenderers(GameObject root)
        {
            Material fallback = GraphicsSettings.defaultRenderPipeline != null ? GraphicsSettings.defaultRenderPipeline.defaultMaterial : null;
            if (fallback == null) return 0;
            int fixedCount = 0;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (!NeedsUrpMaterial(materials[i])) continue;
                    materials[i] = fallback;
                    changed = true;
                }
                if (changed)
                {
                    renderer.sharedMaterials = materials;
                    fixedCount++;
                }
            }
            return fixedCount;
        }

        private static bool NeedsUrpMaterial(Material material)
        {
            if (material == null || material.shader == null) return true;
            string name = material.shader.name;
            return name == "Hidden/InternalErrorShader" || name.StartsWith("HDRP/") || name == "Standard";
        }

        private static void FixPrefabs()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                int removed = 0;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                }
                int renderers = FixRenderers(root);
                if (removed + renderers > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    Debug.Log("[Ashes URP] Prefab " + path + ": " + renderers + " renderers given the URP Lit material, " + removed + " missing scripts removed.");
                }
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void EnsureFolder(string path)
        {
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static UniversalRenderPipelineAsset CreatePipeline()
        {
            EnsureFolder(Folder);
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.renderingMode = RenderingMode.ForwardPlus;
                // Default post-processing shaders and textures (the same call URP's own "Create > Rendering" menu uses).
                MethodInfo defaults = typeof(PostProcessData).GetMethod("GetDefaultPostProcessData", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (defaults != null) rendererData.postProcessData = (PostProcessData)defaults.Invoke(null, null);
                AssetDatabase.CreateAsset(rendererData, RendererPath);
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                pipeline.supportsHDR = true;
                pipeline.msaaSampleCount = 4;
                pipeline.shadowDistance = 60f;
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }
            AssetDatabase.SaveAssets();
            pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
            Debug.Log("[Ashes URP] Render pipeline: " + PipelinePath + " (Forward+) on Graphics and all " + QualitySettings.names.Length + " quality levels.");
            return pipeline;
        }

        private static void ConvertMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null || material.shader == null || !material.shader.name.StartsWith("HDRP/")) continue;

                bool isUnlit = material.shader.name.Contains("Unlit");
                Color baseColor = Get(material, "_BaseColor", Color.white);
                Texture baseMap = Tex(material, "_BaseColorMap") ?? Tex(material, "_UnlitColorMap");
                Texture normal = Tex(material, "_NormalMap");
                Texture emissionMap = Tex(material, "_EmissiveColorMap");
                Color emission = Get(material, "_EmissiveColor", Color.black);
                float metallic = material.HasProperty("_Metallic") ? material.GetFloat("_Metallic") : 0f;
                float smoothness = material.HasProperty("_Smoothness") ? material.GetFloat("_Smoothness") : 0.5f;
                bool alphaClip = material.HasProperty("_AlphaCutoffEnable") && material.GetFloat("_AlphaCutoffEnable") > 0.5f;
                float cutoff = material.HasProperty("_AlphaCutoff") ? material.GetFloat("_AlphaCutoff") : 0.5f;
                bool transparent = material.HasProperty("_SurfaceType") && material.GetFloat("_SurfaceType") > 0.5f;
                string from = material.shader.name;

                material.shader = isUnlit ? unlit : lit;
                material.SetColor("_BaseColor", baseColor);
                if (baseMap != null) material.SetTexture("_BaseMap", baseMap);
                if (!isUnlit)
                {
                    material.SetFloat("_Metallic", metallic);
                    material.SetFloat("_Smoothness", smoothness);
                    if (normal != null)
                    {
                        material.SetTexture("_BumpMap", normal);
                        material.EnableKeyword("_NORMALMAP");
                    }
                    if (emissionMap != null || emission.maxColorComponent > 0.001f)
                    {
                        material.SetColor("_EmissionColor", emission);
                        if (emissionMap != null) material.SetTexture("_EmissionMap", emissionMap);
                        material.EnableKeyword("_EMISSION");
                        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    }
                }
                if (alphaClip)
                {
                    material.SetFloat("_AlphaClip", 1f);
                    material.SetFloat("_Cutoff", cutoff);
                    material.EnableKeyword("_ALPHATEST_ON");
                }
                if (transparent)
                {
                    material.SetFloat("_Surface", 1f);
                    material.SetFloat("_Blend", 0f);
                    material.SetOverrideTag("RenderType", "Transparent");
                    material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    material.SetFloat("_ZWrite", 0f);
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    material.renderQueue = (int)RenderQueue.Transparent;
                }
                EditorUtility.SetDirty(material);
                count++;
                Debug.Log("[Ashes URP] Material " + path + ": " + from + " -> " + material.shader.name);
            }
            Debug.Log("[Ashes URP] Materials converted: " + count);
        }

        /// <summary>
        /// Converts Built-in "Standard" materials in one folder to URP Lit without scanning the whole project (the
        /// Render Pipeline Converter scans every asset, which takes very long with big art packs). Select a folder in
        /// the Project window, or call ConvertBuiltInFolder("Assets/...") from batch mode.
        /// </summary>
        [MenuItem("Assets/Ashes/Convert Built-in Materials in Folder to URP")]
        public static void ConvertSelectedFolder()
        {
            string path = AssetDatabase.GetAssetPath(Selection.activeObject);
            if (!AssetDatabase.IsValidFolder(path))
            {
                Debug.LogWarning("[Ashes URP] Select a folder in the Project window first.");
                return;
            }
            ConvertBuiltInFolder(path);
        }

        public static void ConvertBuiltInFolder(string folder)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null || m.shader == null || (m.shader.name != "Standard" && m.shader.name != "Standard (Specular setup)")) continue;

                Color color = Get(m, "_Color", Color.white);
                Texture main = Tex(m, "_MainTex");
                Texture bump = Tex(m, "_BumpMap");
                Texture metallicGloss = Tex(m, "_MetallicGlossMap");
                Texture occlusion = Tex(m, "_OcclusionMap");
                Texture emissionMap = Tex(m, "_EmissionMap");
                Color emission = Get(m, "_EmissionColor", Color.black);
                float metallic = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
                float glossiness = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.5f;
                float glossScale = m.HasProperty("_GlossMapScale") ? m.GetFloat("_GlossMapScale") : 1f;
                float mode = m.HasProperty("_Mode") ? m.GetFloat("_Mode") : 0f; // 0 opaque, 1 cutout, 2 fade, 3 transparent
                float cutoff = m.HasProperty("_Cutoff") ? m.GetFloat("_Cutoff") : 0.5f;
                bool emissive = m.IsKeywordEnabled("_EMISSION") || emission.maxColorComponent > 0.001f;
                string from = m.shader.name;

                m.shader = lit;
                m.SetColor("_BaseColor", color);
                m.SetTexture("_BaseMap", main);
                m.SetFloat("_Metallic", metallic);
                // With a metallic/gloss map URP reads _Smoothness as the scale of the map's alpha, like _GlossMapScale.
                m.SetFloat("_Smoothness", metallicGloss != null ? glossScale : glossiness);
                if (metallicGloss != null)
                {
                    m.SetTexture("_MetallicGlossMap", metallicGloss);
                    m.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                if (bump != null)
                {
                    m.SetTexture("_BumpMap", bump);
                    m.EnableKeyword("_NORMALMAP");
                }
                if (occlusion != null)
                {
                    m.SetTexture("_OcclusionMap", occlusion);
                    m.EnableKeyword("_OCCLUSIONMAP");
                }
                if (emissive)
                {
                    m.SetColor("_EmissionColor", emission);
                    if (emissionMap != null) m.SetTexture("_EmissionMap", emissionMap);
                    m.EnableKeyword("_EMISSION");
                }
                if (mode == 1f)
                {
                    m.SetFloat("_AlphaClip", 1f);
                    m.SetFloat("_Cutoff", cutoff);
                    m.EnableKeyword("_ALPHATEST_ON");
                    m.renderQueue = (int)RenderQueue.AlphaTest;
                }
                else if (mode >= 2f)
                {
                    m.SetFloat("_Surface", 1f);
                    m.SetFloat("_Blend", 0f);
                    m.SetOverrideTag("RenderType", "Transparent");
                    m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_ZWrite", 0f);
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.renderQueue = (int)RenderQueue.Transparent;
                }
                EditorUtility.SetDirty(m);
                count++;
                Debug.Log("[Ashes URP] Material " + path + ": " + from + " -> Universal Render Pipeline/Lit");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes URP] " + count + " Built-in materials converted in " + folder + ".");

            // Demo scenes in packs often use Unity's built-in Default-Material (Standard, pink in URP) on planes and cubes.
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { folder }))
            {
                string scenePath = AssetDatabase.GUIDToAssetPath(guid);
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                int renderers = 0;
                foreach (GameObject root in scene.GetRootGameObjects()) renderers += FixRenderers(root);
                if (renderers > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    Debug.Log("[Ashes URP] Scene " + scenePath + ": " + renderers + " renderers given the URP Lit material.");
                }
            }
        }

        private static Color Get(Material m, string name, Color fallback) => m.HasProperty(name) ? m.GetColor(name) : fallback;
        private static Texture Tex(Material m, string name) => m.HasProperty(name) ? m.GetTexture(name) : null;

        private static VolumeProfile CreateVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumePath);

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.3f);
            bloom.threshold.Override(1f);
            foreach (VolumeComponent component in profile.components)
            {
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
        }

        private static void FixScenes(VolumeProfile profile)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { ScenesFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                // Opening a scene unloads unused assets: load the profile again.
                profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
                int removed = 0;

                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        GameObject go = t.gameObject;
                        removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
                        foreach (Component c in go.GetComponents<Component>())
                        {
                            if (c == null) continue;
                            string ns = c.GetType().Namespace ?? "";
                            if (ns.StartsWith("UnityEngine.Rendering.HighDefinition"))
                            {
                                Object.DestroyImmediate(c, true);
                                removed++;
                            }
                            else if (c is Volume volume && volume.sharedProfile != profile)
                            {
                                // HDRP sky/fog volumes: replaced by the one URP global volume below.
                                if (go.GetComponents<Component>().Length <= 2) Object.DestroyImmediate(go);
                                else Object.DestroyImmediate(volume);
                                removed++;
                                break;
                            }
                        }
                    }
                }

                int renderersFixed = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    // Prefab instances get their material from the fixed prefab, so only fix scene-made objects.
                    if (PrefabUtility.IsPartOfPrefabInstance(root)) continue;
                    renderersFixed += FixRenderers(root);
                }
                if (renderersFixed > 0) Debug.Log("[Ashes URP] Scene " + path + ": " + renderersFixed + " renderers given the URP Lit material.");

                foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (cam.gameObject.scene != scene) continue;
                    cam.clearFlags = CameraClearFlags.Skybox;
                    var data = cam.GetComponent<UniversalAdditionalCameraData>();
                    if (data == null) data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                    data.renderPostProcessing = true;
                    data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                }
                foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (light.gameObject.scene != scene) continue;
                    if (light.GetComponent<UniversalAdditionalLightData>() == null) light.gameObject.AddComponent<UniversalAdditionalLightData>();
                    if (light.type == LightType.Directional)
                    {
                        light.useColorTemperature = false;
                        light.color = new Color(1f, 0.956f, 0.84f);
                        light.intensity = 1.5f;
                        light.shadows = LightShadows.Soft;
                    }
                }

                GameObject globalVolume = GameObject.Find("Global Volume");
                if (globalVolume == null || globalVolume.scene != scene)
                {
                    globalVolume = new GameObject("Global Volume");
                    SceneManager.MoveGameObjectToScene(globalVolume, scene);
                }
                Volume v = globalVolume.GetComponent<Volume>();
                if (v == null) v = globalVolume.AddComponent<Volume>();
                v.isGlobal = true;
                v.sharedProfile = profile;

                RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.55f, 0.6f, 0.7f);
                RenderSettings.ambientEquatorColor = new Color(0.45f, 0.42f, 0.38f);
                RenderSettings.ambientGroundColor = new Color(0.2f, 0.18f, 0.16f);
                RenderSettings.fog = false;

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[Ashes URP] Scene " + path + ": removed " + removed + " HDRP/missing components, URP camera/light data, Global Volume, trilight ambient.");
            }
        }

        /// <summary>Batch entry: Unity.exe -batchmode -quit -projectPath . -executeMethod Ashes.EditorTools.UrpSetup.RunBatch</summary>
        public static void RunBatch()
        {
            Run();
        }
    }
}
