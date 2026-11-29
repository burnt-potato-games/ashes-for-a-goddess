// AI-assisted: Claude Code, 22.11.2026, Quaternius characters for Sahra and Zafir: pack import, humanoid/animation settings, URP materials, head-only body mesh, outfit and hair rebinding, animator controllers, prefab swap. Reviewed by: pending.
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using Ashes.Gameplay;
using Ashes.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; Characters &gt; Import Quaternius Packs: extracts the Unity parts of the 4 free Quaternius packs
    /// (Universal Base Characters, Modular Character Outfits - Fantasy, Universal Animation Library 1 and 2) from your
    /// Downloads folder into Assets/ThirdParty/Quaternius (the files are not in git; their .meta files are).
    /// Ashes &gt; Characters &gt; Set Up Sahra and Zafir: humanoid import settings, URP materials, the characters
    /// (base head + outfit + hair on one skeleton), Animator Controllers, and the swap into P_Sahra / P_Zafir.
    /// Safe to run again.
    /// </summary>
    public static partial class CharacterSetup
    {
        private const string Q = "Assets/ThirdParty/Quaternius";
        private const string BaseChars = Q + "/UniversalBaseCharacters/Base Characters";
        private const string HairDir = Q + "/UniversalBaseCharacters/Hairstyles/Rigged to Head Bone/FBX (Unity)";
        private const string HairTex = Q + "/UniversalBaseCharacters/Hairstyles/Textures";
        private const string Outfits = Q + "/ModularOutfitsFantasy/Exports/FBX (Unity)/Outfits";
        private const string OutfitTex = Q + "/ModularOutfitsFantasy/Textures";
        private const string UAL1 = Q + "/UniversalAnimationLibrary1/Unity/UAL1_Standard.fbx";
        private const string UAL1RM = Q + "/UniversalAnimationLibrary1/Unity/UAL1_Standard_RM.fbx";
        private const string UAL2 = Q + "/UniversalAnimationLibrary2/Unity/UAL2_Standard.fbx";
        private const string MatFolder = "Assets/_Project/Art/Materials/Characters";
        private const string MeshFolder = "Assets/_Project/Art/Meshes/Characters";
        private const string AnimFolder = "Assets/_Project/Art/Animation";
        private const string SahraPrefab = "Assets/_Project/Prefabs/Player/P_Sahra.prefab";
        private const string ZafirPrefab = "Assets/_Project/Prefabs/Characters/P_Zafir.prefab";
        private const string ImportMark = "ashes-character-import-v2";

        // ---------------------------------------------------------------- 1. packs
        private static readonly (string zip, string dest, string include)[] Packs =
        {
            ("Universal Base Characters[Standard].zip", "UniversalBaseCharacters", @"^[^/]+/(Base Characters/Unity/|Base Characters/Textures/|Hairstyles/Rigged to Head Bone/FBX \(Unity\)/|Hairstyles/Textures/|License_Standard\.txt|Preview\.png)"),
            ("Modular Character Outfits - Fantasy[Standard].zip", "ModularOutfitsFantasy", @"^[^/]+/(Exports/FBX \(Unity\)/|Textures/|License_Standard\.txt|Readme\.txt|Preview\.jpg)"),
            ("Universal Animation Library[Standard].zip", "UniversalAnimationLibrary1", @"^[^/]+/(Unity/|License\.txt|README\.txt)"),
            ("Universal Animation Library 2[Standard].zip", "UniversalAnimationLibrary2", @"^[^/]+/(Unity/|Female Mannequin/Unity/|Female Mannequin/README\.txt|License\.txt|README\.txt)"),
        };

        [MenuItem("Ashes/Characters/Import Quaternius Packs")]
        public static void ImportPacks()
        {
            string folder = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), "Downloads");
            if (!File.Exists(Path.Combine(folder, Packs[0].zip)))
            {
                folder = EditorUtility.OpenFolderPanel("Folder with the 4 Quaternius zips (from quaternius.com)", folder, "");
                if (string.IsNullOrEmpty(folder)) return;
            }
            int files = 0;
            foreach (var (zip, dest, include) in Packs)
            {
                string zipPath = Path.Combine(folder, zip);
                if (!File.Exists(zipPath)) { Debug.LogError("[Ashes Characters] Missing " + zipPath + " (download it from quaternius.com)."); continue; }
                using (ZipArchive archive = ZipFile.OpenRead(zipPath))
                {
                    foreach (ZipArchiveEntry e in archive.Entries)
                    {
                        if (string.IsNullOrEmpty(e.Name) || !Regex.IsMatch(e.FullName, include) || e.FullName.Contains("Unreal")) continue;
                        string rel = e.FullName.Substring(e.FullName.IndexOf('/') + 1);
                        string outPath = Path.Combine(Q, dest, rel);
                        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
                        e.ExtractToFile(outPath, true);
                        files++;
                    }
                }
            }
            AssetDatabase.Refresh();
            ConfigureImports();
            Debug.Log("[Ashes Characters] Extracted " + files + " files into " + Q + ".");
        }

        // ---------------------------------------------------------------- 2. import settings
        /// <summary>All models humanoid; UAL clips looping where their name ends in _Loop, root motion baked into pose (non-RM file).</summary>
        public static void ConfigureImports()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Q }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                if (imp.userData == ImportMark) continue;
                bool anim = path.Contains("UniversalAnimationLibrary") && !path.Contains("Mannequin");
                // Bodies and animations are humanoid; outfit pieces and hair are rebound onto the body's skeleton, so plain rigs.
                bool human = anim || path.Contains("/Base Characters/") || path.Contains("Mannequin");
                imp.animationType = human ? ModelImporterAnimationType.Human : ModelImporterAnimationType.Generic;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.importAnimation = anim;
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                if (anim)
                {
                    bool rootMotion = path.EndsWith("_RM.fbx");
                    var clips = imp.defaultClipAnimations;
                    foreach (var c in clips)
                    {
                        bool loop = c.name.EndsWith("_Loop");
                        c.loopTime = loop;
                        c.loopPose = loop;
                        c.lockRootRotation = !rootMotion;
                        c.lockRootHeightY = !rootMotion;
                        c.lockRootPositionXZ = !rootMotion;
                        c.keepOriginalOrientation = true;
                        c.keepOriginalPositionY = true;
                        c.keepOriginalPositionXZ = true;
                    }
                    imp.clipAnimations = clips;
                }
                imp.userData = ImportMark;
                imp.SaveAndReimport();
            }
            // Normal maps must be imported as normal maps.
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Q }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.Contains("_Normal")) continue;
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                if (ti.textureType == TextureImporterType.NormalMap) continue;
                ti.textureType = TextureImporterType.NormalMap;
                ti.SaveAndReimport();
            }
        }

        // ---------------------------------------------------------------- 3. materials
        private static Material Lit(string name, string baseTex, string normalTex, Color tint, float smoothness = 0.2f)
        {
            Directory.CreateDirectory(MatFolder);
            string path = MatFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(baseTex);
            var nrm = normalTex != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(normalTex) : null;
            if (tex == null) Debug.LogWarning("[Ashes Characters] Missing texture " + baseTex);
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            if (nrm != null)
            {
                m.SetTexture("_BumpMap", nrm);
                m.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>A plain-colour URP Lit material (our own Blender outfits use flat colours, no textures).</summary>
        private static Material Flat(string name, Color colour, float smoothness, bool sheer = false, bool twoSided = false)
        {
            Directory.CreateDirectory(MatFolder);
            string path = MatFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", colour);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Cull", twoSided || sheer ? 0f : 2f);   // thin panels (veil, sash ends) are seen from both sides
            if (sheer)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                m.SetOverrideTag("RenderType", "Transparent");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private class Look
        {
            public string Name, BodyFbx, OutfitFbx, HairFbx, ExcludeOutfitPart;
            public Dictionary<string, Material> Materials;   // source material name -> ours
            public float Height;
            public string IdleClip;
            public bool OutfitHasBody;   // our Blender outfits carry their own (trimmed) body, eyes and eyebrows
        }

        private static Look SahraLook() => new Look
        {
            Name = "Sahra",
            BodyFbx = BaseChars + "/Unity/Superhero_Female_FullBody.fbx",
            OutfitFbx = Outfits + "/Female_Peasant.fbx",
            HairFbx = HairDir + "/Hair_Buns.fbx",
            Height = 1.68f,
            IdleClip = "Idle_Loop",
            Materials = new Dictionary<string, Material>
            {
                { "MI_Superhero_Female", Lit("M_Sahra_Skin", BaseChars + "/Textures/T_Superhero_Female_Dark_BaseColor.png", BaseChars + "/Textures/Normals Unity - Godot/T_Superhero_Female_Normal.png", new Color(1f, 0.93f, 0.88f), 0.3f) },
                { "MI_Regular_Female", Lit("M_Sahra_Skin_Body", OutfitTex + "/Base/T_Regular_Female_Dark_BaseColor.png", OutfitTex + "/Base/T_Regular_Female_Normal.png", new Color(1f, 0.93f, 0.88f), 0.3f) },
                // Warm dancer colours: the peasant outfit's ochre and gold variant, slightly warmed.
                { "MI_Peasant", Lit("M_Sahra_Outfit", OutfitTex + "/Peasant/T_Peasant_BaseColor.png", OutfitTex + "/Peasant/T_Peasant_Normal.png", new Color(1f, 0.95f, 0.9f), 0.15f) },
                { "MI_Hair_2", Lit("M_Sahra_Hair", HairTex + "/T_Hair_2_BaseColor.png", HairTex + "/Normals Unity - Godot/T_Hair_2_Normal.png", new Color(0.55f, 0.38f, 0.3f), 0.35f) },
                { "MI_Eyes", Lit("M_Character_Eyes", BaseChars + "/Textures/T_Eye_Brown.png", BaseChars + "/Textures/Normals Unity - Godot/T_Eye_Normal.png", Color.white, 0.8f) },
            },
        };

        private static Look ZafirLook() => new Look
        {
            Name = "Zafir",
            BodyFbx = BaseChars + "/Unity/Superhero_Male_FullBody.fbx",
            OutfitFbx = Outfits + "/Male_Ranger.fbx",
            ExcludeOutfitPart = "Hood",
            HairFbx = HairDir + "/Hair_SimpleParted.fbx",
            Height = 1.8f,
            IdleClip = "Idle_FoldArms_Loop",
            Materials = new Dictionary<string, Material>
            {
                { "MI_Superhero_Male", Lit("M_Zafir_Skin", BaseChars + "/Textures/T_Superhero_Male_Dark.png", BaseChars + "/Textures/Normals Unity - Godot/T_Superhero_Male_Normal.png", new Color(1f, 0.95f, 0.9f), 0.3f) },
                { "MI_Regular_Male", Lit("M_Zafir_Skin_Body", OutfitTex + "/Ranger/Base Chars/T_Regular_Male_Dark_BaseColor.png", OutfitTex + "/Ranger/Base Chars/T_Regular_Male_Normal.png", new Color(1f, 0.95f, 0.9f), 0.3f) },
                { "MI_Ranger", Lit("M_Zafir_Outfit", OutfitTex + "/Ranger/T_Ranger_3_BaseColor.png", OutfitTex + "/Ranger/T_Ranger_Normal.png", Color.white, 0.15f) },
                { "MI_Hair_1", Lit("M_Zafir_Hair", HairTex + "/T_Hair_1_BaseColor.png", HairTex + "/Normals Unity - Godot/T_Hair_1_Normal.png", new Color(0.35f, 0.27f, 0.22f), 0.35f) },
                { "MI_Eyes", Lit("M_Character_Eyes", BaseChars + "/Textures/T_Eye_Brown.png", BaseChars + "/Textures/Normals Unity - Godot/T_Eye_Normal.png", Color.white, 0.8f) },
            },
        };

        // ---------------------------------------------------------------- dancer outfits (our own, from Blender)
        private const string DancerModels = "Assets/_Project/Art/Models/Characters";
        private const string SahraDancerPrefab = "Assets/_Project/Prefabs/Player/P_Sahra_Dancer.prefab";
        private const string ZafirDancerPrefab = "Assets/_Project/Prefabs/Characters/P_Zafir_Dancer.prefab";
        private const string ZafirNoKnifePrefab = "Assets/_Project/Prefabs/Characters/P_Zafir_Dancer_NoKnife.prefab";

        private static Dictionary<string, Material> DancerMaterials(Look baseLook) => new Dictionary<string, Material>(baseLook.Materials)
        {
            { "M_Dancer_Ember", Flat("M_Dancer_Ember", new Color(0.78f, 0.2f, 0.09f), 0.35f) },
            { "M_Dancer_EmberDark", Flat("M_Dancer_EmberDark", new Color(0.5f, 0.1f, 0.06f), 0.3f) },
            { "M_Dancer_Gold", Flat("M_Dancer_Gold", new Color(0.85f, 0.62f, 0.22f), 0.55f, twoSided: true) },
            { "M_Dancer_Veil", Flat("M_Dancer_Veil", new Color(0.92f, 0.36f, 0.22f, 0.55f), 0.3f, sheer: true) },
            { "M_Dancer_Cream", Flat("M_Dancer_Cream", new Color(0.88f, 0.8f, 0.66f), 0.2f) },
            { "M_Dancer_Indigo", Flat("M_Dancer_Indigo", new Color(0.14f, 0.15f, 0.38f), 0.3f) },
            { "M_Dancer_IndigoDark", Flat("M_Dancer_IndigoDark", new Color(0.08f, 0.08f, 0.2f), 0.25f) },
            { "M_Dancer_Leather", Flat("M_Dancer_Leather", new Color(0.32f, 0.2f, 0.12f), 0.25f) },
        };

        private static Look Dancer(Look baseLook, string hairKey)
        {
            var mats = DancerMaterials(baseLook);
            mats["MI_Hair_2"] = mats[hairKey];   // the eyebrows use the pack's hair material
            return new Look
            {
                Name = baseLook.Name + "_Dancer",
                BodyFbx = baseLook.BodyFbx,
                OutfitFbx = DancerModels + "/Outfit_" + baseLook.Name + "_Dancer.fbx",
                HairFbx = baseLook.HairFbx,
                Height = baseLook.Height,
                IdleClip = baseLook.IdleClip,
                Materials = mats,
                OutfitHasBody = true,
            };
        }

        /// <summary>
        /// Ashes &gt; Characters &gt; Set Up Dancer Outfits: Sahra's ember dancer silks and Zafir's indigo dancer clothes
        /// (made in Blender, Art/Source/Characters/make_outfits.py) as NEW prefabs next to the current ones:
        /// P_Sahra_Dancer, P_Zafir_Dancer, and P_Zafir_Dancer_NoKnife (Chapter 2: the sheath is empty). The current
        /// P_Sahra / P_Zafir stay as they are, as the fallback.
        /// </summary>
        [MenuItem("Ashes/Characters/Set Up Dancer Outfits")]
        public static void SetUpDancers()
        {
            if (!File.Exists(BaseChars + "/Unity/Superhero_Female_FullBody.fbx"))
            {
                EditorUtility.DisplayDialog("Characters", "The Quaternius packs are not in the project yet. Run Ashes > Characters > Import Quaternius Packs first.", "OK");
                return;
            }
            ConfigureImports();
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { DancerModels }))
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (imp.userData == ImportMark) continue;
                imp.animationType = ModelImporterAnimationType.Generic;   // rebound onto the base skeleton, like the pack's outfits
                imp.importAnimation = false;
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                imp.userData = ImportMark;
                imp.SaveAndReimport();
            }
            var sahra = Dancer(SahraLook(), "MI_Hair_2");
            var zafir = Dancer(ZafirLook(), "MI_Hair_1");
            var acSahra = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimFolder + "/AC_Sahra.controller") ?? BuildController("AC_Sahra", sahra.IdleClip);
            var acZafir = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimFolder + "/AC_Zafir.controller") ?? BuildController("AC_Zafir", zafir.IdleClip);
            CopyPrefabOnce(SahraPrefab, SahraDancerPrefab);
            CopyPrefabOnce(ZafirPrefab, ZafirDancerPrefab);
            InstallInPrefab(SahraDancerPrefab, sahra, acSahra, isPlayer: true);
            InstallInPrefab(ZafirDancerPrefab, zafir, acZafir, isPlayer: false);
            // Chapter 2 Zafir: the same clothes, the knife gone from its sheath.
            AssetDatabase.DeleteAsset(ZafirNoKnifePrefab);
            AssetDatabase.CopyAsset(ZafirDancerPrefab, ZafirNoKnifePrefab);
            GameObject root = PrefabUtility.LoadPrefabContents(ZafirNoKnifePrefab);
            try
            {
                Transform hilt = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Zafir_KnifeHilt");
                if (hilt != null) hilt.gameObject.SetActive(false);
                else Debug.LogWarning("[Ashes Characters] Zafir_KnifeHilt not found in " + ZafirNoKnifePrefab);
                PrefabUtility.SaveAsPrefabAsset(root, ZafirNoKnifePrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes Characters] Dancer outfits set up: " + SahraDancerPrefab + ", " + ZafirDancerPrefab + ", " + ZafirNoKnifePrefab);
        }

        /// <summary>Starts a new prefab as a copy of an existing one (keeps its scripts and settings); later runs only rebuild its model.</summary>
        private static void CopyPrefabOnce(string from, string to)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(to) == null) AssetDatabase.CopyAsset(from, to);
        }

        // ---------------------------------------------------------------- 4. the whole setup
        [MenuItem("Ashes/Characters/Set Up Sahra and Zafir")]
        public static void SetUpAll()
        {
            if (!File.Exists(BaseChars + "/Unity/Superhero_Female_FullBody.fbx"))
            {
                EditorUtility.DisplayDialog("Characters", "The Quaternius packs are not in the project yet. Run Ashes > Characters > Import Quaternius Packs first.", "OK");
                return;
            }
            ConfigureImports();
            Directory.CreateDirectory(MeshFolder);
            Directory.CreateDirectory(AnimFolder);
            var sahra = SahraLook();
            var zafir = ZafirLook();
            var acSahra = BuildController("AC_Sahra", sahra.IdleClip);
            var acZafir = BuildController("AC_Zafir", zafir.IdleClip);
            InstallInPrefab(SahraPrefab, sahra, acSahra, isPlayer: true);
            InstallInPrefab(ZafirPrefab, zafir, acZafir, isPlayer: false);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ashes Characters] Sahra and Zafir set up.");
        }

        // ---------------------------------------------------------------- animator controllers
        private static AnimationClip Clip(string fbx, string name)
        {
            return AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>()
                .FirstOrDefault(c => c.name == name || c.name == "Armature|" + name);
        }

        private static float ClipSpeed(string name)
        {
            // Forward speed of a locomotion clip, read from the root-motion version of the library.
            var rm = Clip(UAL1RM, name);
            return rm != null && rm.averageSpeed.magnitude > 0.1f ? rm.averageSpeed.magnitude : 0f;
        }

        /// <summary>
        /// Locomotion blend tree on "Speed" with each clip at its own natural speed (idle 0, walk ~1 m/s, jog ~4.8 m/s),
        /// so Sahra's 2.2 m/s walk blends walk and jog without fast-forwarding, and a "Talking" idle.
        /// </summary>
        private static AnimatorController BuildController(string name, string idleName)
        {
            string path = AnimFolder + "/" + name + ".controller";
            AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Talking", AnimatorControllerParameterType.Bool);
            var layers = ac.layers;
            layers[0].iKPass = true;                       // FootPlacement needs the IK pass
            ac.layers = layers;
            var sm = ac.layers[0].stateMachine;

            AnimationClip idle = Clip(UAL2, idleName) ?? Clip(UAL1, idleName) ?? Clip(UAL1, "Idle_Loop");
            AnimationClip walk = Clip(UAL1, "Walk_Loop");
            AnimationClip run = Clip(UAL1, "Jog_Fwd_Loop");
            AnimationClip talk = Clip(UAL1, "Idle_Talking_Loop");

            var loco = sm.AddState("Locomotion");
            var tree = new BlendTree { name = "Locomotion", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, ac);
            float walkSpeed = ClipSpeed("Walk_Loop"), runSpeed = ClipSpeed("Jog_Fwd_Loop");
            tree.children = new[]
            {
                new ChildMotion { motion = idle, threshold = 0f, timeScale = 1f },
                new ChildMotion { motion = walk, threshold = walkSpeed > 0 ? walkSpeed : 1.2f, timeScale = 1f },
                new ChildMotion { motion = run, threshold = runSpeed > 0 ? runSpeed : 4.5f, timeScale = 1f },
            };
            loco.motion = tree;
            sm.defaultState = loco;
            var talkState = sm.AddState("Talk");
            talkState.motion = talk;
            var toTalk = loco.AddTransition(talkState);
            toTalk.AddCondition(AnimatorConditionMode.If, 0, "Talking");
            toTalk.hasExitTime = false; toTalk.duration = 0.25f;
            var back = talkState.AddTransition(loco);
            back.AddCondition(AnimatorConditionMode.IfNot, 0, "Talking");
            back.hasExitTime = false; back.duration = 0.25f;
            EditorUtility.SetDirty(ac);
            Debug.Log("[Ashes Characters] " + path + ": idle " + (idle ? idle.name : "-") + ", walk at " + walkSpeed.ToString("0.00") + " m/s, jog at " + runSpeed.ToString("0.00") + " m/s, talk " + (talk ? talk.name : "-"));
            return ac;
        }

        // ---------------------------------------------------------------- building a character
        /// <summary>
        /// The base character with its body cut down to the head and neck (the outfit covers the rest, as the pack's
        /// readme advises), the outfit and hair rebound onto the base skeleton, our URP materials, scaled to Height.
        /// </summary>
        private static GameObject BuildModel(Look look, AnimatorController ac)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(look.BodyFbx));
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Model";
            var bones = model.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());

            // Height of the full body (bind pose) before it is cut down, then the head-only body mesh.
            var body = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(s => s.sharedMesh.vertexCount > 3000);
            float fullHeight = body.bounds.size.y;
            if (look.OutfitHasBody)
            {
                // Our outfit file brings the body (minus the skin under the clothes), the eyes and the eyebrows itself.
                foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Object.DestroyImmediate(smr.gameObject);
            }
            else body.sharedMesh = HeadOnly(body, look.Name);

            Attach(model, look.OutfitFbx, bones, look.ExcludeOutfitPart);
            Attach(model, look.HairFbx, bones, null);

            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.sharedMaterials = smr.sharedMaterials.Select(m =>
                {
                    string key = m == null ? "" : m.name.Replace(" (Instance)", "");
                    return look.Materials.TryGetValue(key, out Material ours) ? ours : m;
                }).ToArray();
                smr.updateWhenOffscreen = false;
            }

            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.avatar = AssetDatabase.LoadAllAssetsAtPath(look.BodyFbx).OfType<Avatar>().First();
            animator.runtimeAnimatorController = ac;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            // Scale to the character's height (feet stay at the pivot).
            if (fullHeight > 0.5f) model.transform.localScale = Vector3.one * (look.Height / fullHeight);
            return model;
        }

        /// <summary>A copy of the body mesh with only the triangles mostly weighted to the head and neck.</summary>
        private static Mesh HeadOnly(SkinnedMeshRenderer smr, string charName)
        {
            Mesh src = smr.sharedMesh;
            string[] keep = { "Head", "neck_01" };
            var keepIdx = new HashSet<int>(Enumerable.Range(0, smr.bones.Length).Where(i => keep.Contains(smr.bones[i].name)));
            BoneWeight[] w = src.boneWeights;
            bool HeadVert(int v)
            {
                var b = w[v];
                float s = (keepIdx.Contains(b.boneIndex0) ? b.weight0 : 0) + (keepIdx.Contains(b.boneIndex1) ? b.weight1 : 0) +
                          (keepIdx.Contains(b.boneIndex2) ? b.weight2 : 0) + (keepIdx.Contains(b.boneIndex3) ? b.weight3 : 0);
                return s >= 0.5f;
            }
            var mesh = Object.Instantiate(src);
            mesh.name = charName + "_Head";
            for (int sub = 0; sub < src.subMeshCount; sub++)
            {
                int[] tris = src.GetTriangles(sub);
                var kept = new List<int>();
                for (int t = 0; t < tris.Length; t += 3)
                    if (HeadVert(tris[t]) && HeadVert(tris[t + 1]) && HeadVert(tris[t + 2])) kept.AddRange(new[] { tris[t], tris[t + 1], tris[t + 2] });
                mesh.SetTriangles(kept, sub);
            }
            string path = MeshFolder + "/" + mesh.name + ".asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Moves every skinned mesh of another rigged FBX onto the base model's skeleton (same bone names).</summary>
        private static void Attach(GameObject model, string fbx, Dictionary<string, Transform> bones, string excludePart)
        {
            var src = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            PrefabUtility.UnpackPrefabInstance(src, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var smr in src.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (excludePart != null && smr.name.Contains(excludePart)) continue;
                smr.bones = smr.bones.Select(b => b != null && bones.TryGetValue(b.name, out Transform t) ? t : null).ToArray();
                if (smr.rootBone != null && bones.TryGetValue(smr.rootBone.name, out Transform root)) smr.rootBone = root;
                smr.transform.SetParent(model.transform, false);
                smr.transform.localPosition = Vector3.zero;
                smr.transform.localRotation = Quaternion.identity;
                smr.transform.localScale = Vector3.one;
            }
            Object.DestroyImmediate(src);
        }

        /// <summary>Replaces the capsule placeholder in a character prefab with the built model.</summary>
        private static void InstallInPrefab(string prefabPath, Look look, AnimatorController ac, bool isPlayer)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                foreach (string old in new[] { "Model", "Body_Placeholder", "Facing_Placeholder" })
                {
                    Transform t = root.transform.Find(old);
                    if (t != null) Object.DestroyImmediate(t.gameObject);
                }
                GameObject model = BuildModel(look, ac);
                model.transform.SetParent(root.transform, false);
                // The model's feet are at its pivot; on the player, StepSmoothing stands it on the real ground every frame.
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // the pack's models face -Z; the prefabs walk toward +Z
                var animator = model.GetComponent<Animator>();

                var talk = root.GetComponent<CharacterTalkAnimation>();
                if (talk == null) talk = root.AddComponent<CharacterTalkAnimation>();
                var tso = new SerializedObject(talk);
                tso.FindProperty("_animator").objectReferenceValue = animator;
                tso.FindProperty("_npc").objectReferenceValue = isPlayer ? null : root.GetComponent<TalkableNPC>();
                tso.ApplyModifiedPropertiesWithoutUndo();

                if (isPlayer)
                {
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;   // the player is always shown; never freeze her pose or foot IK
                    var movement = root.GetComponent<PlayerMovement>();
                    var mso = new SerializedObject(movement);
                    mso.FindProperty("_animator").objectReferenceValue = animator;
                    mso.ApplyModifiedPropertiesWithoutUndo();
                    var feet = model.AddComponent<FootPlacement>();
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
                        sso.FindProperty("_groundLayers").intValue = 1;   // Default: the real ground, not WalkSurface
                        foreach (Transform t in new[] { root.transform.Find("CameraTarget") })
                        {
                            if (t == null) continue;
                            list.InsertArrayElementAtIndex(list.arraySize);
                            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = t;
                        }
                        sso.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log("[Ashes Characters] " + prefabPath + ": model with " + model.GetComponentsInChildren<SkinnedMeshRenderer>().Length + " skinned meshes.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
