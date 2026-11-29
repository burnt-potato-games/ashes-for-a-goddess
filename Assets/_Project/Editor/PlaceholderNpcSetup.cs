// AI-assisted: Claude Code, 23.11.2026, placeholder NPCs for the Chapter 1 character cards (Nura, Omar, Tariq, Idris, Ilyas, Aisha): Quaternius bodies with their own outfit and colours, TalkableNPC wired to their card and day scene, one spawn point each in Palace at placeholder spots Merve moves later (Phase 9; King Vashir on the throne, only present in Chapter 1: 23.–24.11.2026). Reviewed by: pending.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Ashes.Core;
using Ashes.Gameplay;
using Ashes.Level;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Ashes.EditorTools
{
    /// <summary>
    /// Ashes &gt; Level &gt; Add Placeholder NPCs To Palace. Builds P_Nura, P_Omar, P_Tariq, P_Idris, P_Ilyas and P_Aisha
    /// from the Quaternius base bodies the same way P_Zafir is built (a copy of P_Zafir with its model swapped), each
    /// in its own outfit and colours, with TalkableNPC set to the card id and the Chapter 1 day scene. Then places
    /// them in Palace with one NPCSpawnPoint each (Chapter 1, every phase). The positions are placeholders.
    /// Run it again to rebuild the models; existing NPCs and spawn points are moved, not duplicated.
    /// </summary>
    public static partial class CharacterSetup
    {
        private const string PalacePath = "Assets/_Project/Scenes/Palace.unity";
        private const string NpcPrefabFolder = "Assets/_Project/Prefabs/Characters";
        private const string NpcIdleController = "AC_NPC";

        private class NpcSpec
        {
            public string Id, DisplayName;
            public Look Look;
            public Vector3 Spot;      // placeholder position (snapped to the NavMesh or the floor)
            public Vector3 FaceTo;    // the point the character looks at
            public string SceneId;    // empty = Ch1_<Id>Day
            public string UnavailableLine = "";   // said instead of a conversation while there is no scene
            public bool PresentOnly;              // only stands there: no TalkableNPC, no E prompt (Vashir in Chapter 1, Merve 24.11)
        }

        // Shared texture paths.
        private static string PeasantTex(bool second) => OutfitTex + "/Peasant/" + (second ? "T_Peasant_2_BaseColor.png" : "T_Peasant_BaseColor.png");
        private static string RangerTex(bool third) => OutfitTex + "/Ranger/" + (third ? "T_Ranger_3_BaseColor.png" : "T_Ranger_BaseColor.png");

        /// <summary>One NPC look: body, outfit, hair and the URP materials for every material name the pack uses.</summary>
        private static Look NpcLook(string name, bool female, bool lightSkin, string outfit, bool peasant, bool texVariant, Color outfitTint,
                                    string hair, Color hairTint, float height, string excludePart = "Hood")
        {
            string skinTex = female
                ? BaseChars + "/Textures/" + (lightSkin ? "T_Superhero_Female_Light_BaseColor.png" : "T_Superhero_Female_Dark_BaseColor.png")
                : BaseChars + "/Textures/" + (lightSkin ? "T_Superhero_Male_Ligh.png" : "T_Superhero_Male_Dark.png");
            string skinNrm = BaseChars + "/Textures/Normals Unity - Godot/" + (female ? "T_Superhero_Female_Normal.png" : "T_Superhero_Male_Normal.png");
            Color skinTint = lightSkin ? new Color(1f, 0.96f, 0.92f) : new Color(1f, 0.93f, 0.88f);
            Material skin = Lit("M_" + name + "_Skin", skinTex, skinNrm, skinTint, 0.3f);
            Material bodySkin = Lit("M_" + name + "_Skin_Body",
                OutfitTex + "/Base/" + (female ? "T_Regular_Female_Dark_BaseColor.png" : "T_Regular_Male_Dark_BaseColor.png"),
                OutfitTex + "/Base/" + (female ? "T_Regular_Female_Normal.png" : "T_Regular_Male_Normal.png"), skinTint, 0.3f);
            Material cloth = peasant
                ? Lit("M_" + name + "_Outfit", PeasantTex(texVariant), OutfitTex + "/Peasant/T_Peasant_Normal.png", outfitTint, 0.15f)
                : Lit("M_" + name + "_Outfit", RangerTex(texVariant), OutfitTex + "/Ranger/T_Ranger_Normal.png", outfitTint, 0.15f);
            Material hairMat = Lit("M_" + name + "_Hair", HairTex + "/T_Hair_1_BaseColor.png", HairTex + "/Normals Unity - Godot/T_Hair_1_Normal.png", hairTint, 0.35f);
            return new Look
            {
                Name = name,
                BodyFbx = BaseChars + "/Unity/" + (female ? "Superhero_Female_FullBody.fbx" : "Superhero_Male_FullBody.fbx"),
                OutfitFbx = Outfits + "/" + outfit + ".fbx",
                ExcludeOutfitPart = excludePart,
                HairFbx = HairDir + "/" + hair + ".fbx",
                Height = height,
                IdleClip = "Idle_Loop",
                Materials = new Dictionary<string, Material>
                {
                    { "MI_Superhero_Female", skin }, { "MI_Superhero_Male", skin },
                    { "MI_Regular_Female", bodySkin }, { "MI_Regular_Male", bodySkin },
                    { "MI_Peasant", cloth }, { "MI_Ranger", cloth },
                    { "MI_Hair_1", hairMat }, { "MI_Hair_2", hairMat },
                    { "MI_Eyes", Lit("M_Character_Eyes", BaseChars + "/Textures/T_Eye_Brown.png", BaseChars + "/Textures/Normals Unity - Godot/T_Eye_Normal.png", Color.white, 0.8f) },
                },
            };
        }

        private static List<NpcSpec> NpcSpecs()
        {
            // Courtyard (Throne Hall): dance floor centre (0, 2.1, 102), throne spot (0, 3.1, 112.5). Start plaza around z 60–90 at y −4.
            Vector3 danceFloor = new Vector3(0f, 2.1f, 102f), start = new Vector3(0f, -3.9f, 72f);
            return new List<NpcSpec>
            {
                new NpcSpec { Id = "Nura", DisplayName = "Nura", Spot = new Vector3(-4f, 2.1f, 103f), FaceTo = danceFloor,
                    Look = NpcLook("Nura", true, false, "Female_Ranger", false, true, new Color(1f, 0.55f, 0.62f), "Hair_Long", new Color(0.16f, 0.11f, 0.1f), 1.66f) },
                new NpcSpec { Id = "Aisha", DisplayName = "Aisha", Spot = new Vector3(4f, 2.1f, 101f), FaceTo = danceFloor,
                    Look = NpcLook("Aisha", true, true, "Female_Peasant", true, false, new Color(0.55f, 0.68f, 1f), "Hair_Buns", new Color(0.42f, 0.26f, 0.18f), 1.6f) },
                new NpcSpec { Id = "Omar", DisplayName = "Omar", Spot = new Vector3(3f, 3.1f, 112.5f), FaceTo = danceFloor,
                    Look = NpcLook("Omar", false, false, "Male_Peasant", true, false, new Color(0.86f, 0.78f, 0.64f), "Hair_SimpleParted", new Color(0.12f, 0.1f, 0.09f), 1.72f) },
                new NpcSpec { Id = "Ilyas", DisplayName = "Ilyas", Spot = new Vector3(-2.5f, -3.9f, 84f), FaceTo = start,
                    Look = NpcLook("Ilyas", false, true, "Male_Ranger", false, false, new Color(1f, 0.96f, 0.86f), "Hair_Beard", new Color(0.55f, 0.52f, 0.5f), 1.76f, excludePart: null) },
                new NpcSpec { Id = "Tariq", DisplayName = "Tariq", Spot = new Vector3(2f, -3.9f, 63f), FaceTo = start,
                    Look = NpcLook("Tariq", false, true, "Male_Ranger", false, false, new Color(0.9f, 0.55f, 0.5f), "Hair_Buzzed", new Color(0.2f, 0.15f, 0.12f), 1.8f) },
                new NpcSpec { Id = "Idris", DisplayName = "Captain Idris", Spot = new Vector3(-2f, -3.9f, 62f), FaceTo = start,
                    Look = NpcLook("Idris", false, false, "Male_Ranger", false, true, new Color(0.62f, 0.66f, 0.78f), "Hair_Buzzed", new Color(0.1f, 0.08f, 0.07f), 1.86f) },
                VashirSpec(),
            };
        }

        // King Vashir on the throne spot (top of the courtyard steps): deep red and gold robes, long fair hair, tall.
        // Chapter 1: only present (Merve 24.11: "I just want him present in the scene"); his conversations start in Chapter 3.
        private static NpcSpec VashirSpec()
        {
            return new NpcSpec { Id = "Vashir", DisplayName = "King Vashir", Spot = new Vector3(0f, 3.1f, 112.5f), FaceTo = new Vector3(0f, 2.1f, 102f),
                SceneId = "Ch3_VashirAudience", PresentOnly = true,
                Look = NpcLook("Vashir", false, false, "Male_Peasant", true, true, new Color(0.62f, 0.12f, 0.16f), "Hair_Long", new Color(0.86f, 0.68f, 0.42f), 1.9f) };
        }

        [MenuItem("Ashes/Level/Add Placeholder NPCs To Palace")]
        public static void AddPlaceholderNpcsMenu()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            AddPlaceholderNpcs();
        }

        /// <summary>Batch entry: -executeMethod Ashes.EditorTools.CharacterSetup.AddPlaceholderNpcs</summary>
        public static void AddPlaceholderNpcs() => AddNpcs(NpcSpecs());

        /// <summary>Ashes &gt; Level &gt; Add Vashir To Palace: only King Vashir, so the others keep the spots Merve gave them.</summary>
        [MenuItem("Ashes/Level/Add Vashir To Palace")]
        public static void AddVashir()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            AddNpcs(new List<NpcSpec> { VashirSpec() });
        }

        private static void AddNpcs(List<NpcSpec> specs)
        {
            if (!File.Exists(BaseChars + "/Unity/Superhero_Female_FullBody.fbx"))
            {
                Debug.LogError("[Ashes NPCs] The Quaternius packs are not in the project yet. Run Ashes > Characters > Import Quaternius Packs first.");
                return;
            }
            ConfigureImports();
            Directory.CreateDirectory(MeshFolder);
            Directory.CreateDirectory(AnimFolder);
            AnimatorController ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimFolder + "/" + NpcIdleController + ".controller")
                                    ?? BuildController(NpcIdleController, "Idle_Loop");
            var log = new StringBuilder("[Ashes NPCs] Placeholder NPCs\n");

            foreach (NpcSpec spec in specs)
            {
                string path = NpcPrefabFolder + "/P_" + spec.Id + ".prefab";
                CopyPrefabOnce(ZafirPrefab, path);
                InstallInPrefab(path, spec.Look, ac, isPlayer: false);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    root.name = "P_" + spec.Id;
                    var npc = (root.TryGetComponent(out TalkableNPC existingTalkableNPC) ? existingTalkableNPC : root.AddComponent<TalkableNPC>());   // present-only runs removed it
                    var so = new SerializedObject(npc);
                    so.FindProperty("_displayName").stringValue = spec.DisplayName;
                    so.FindProperty("_characterId").stringValue = spec.Id;
                    so.FindProperty("_sceneId").stringValue = string.IsNullOrEmpty(spec.SceneId) ? "Ch1_" + spec.Id + "Day" : spec.SceneId;
                    so.FindProperty("_unavailableLine").stringValue = spec.UnavailableLine ?? "";
                    so.FindProperty("_usesLLM").boolValue = true;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    if (spec.PresentOnly)
                    {
                        // No interaction: without TalkableNPC the Interactor finds nothing, so no "E" prompt.
                        var talkAnim = root.GetComponent<CharacterTalkAnimation>();
                        if (talkAnim != null) Object.DestroyImmediate(talkAnim, true);
                        Object.DestroyImmediate(npc, true);
                    }
                    foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        foreach (Material m in smr.sharedMaterials)
                            if (m != null && !m.name.StartsWith("M_")) log.AppendLine("  " + spec.Id + ": pack material kept: " + m.name + " on " + smr.name);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();

            Scene palace = EditorSceneManager.OpenScene(PalacePath, OpenSceneMode.Single);
            Transform spawns = GameObject.Find("SpawnPoints")?.transform;
            if (spawns == null)
            {
                Debug.LogError("[Ashes NPCs] Palace has no SpawnPoints object (run Ashes > Setup > Phase 8 Day Night Flow / Add Day Night Flow To Open Scene first).");
                return;
            }
            Transform group = GameObject.Find("NPCs")?.transform;
            if (group == null)
            {
                var g = new GameObject("NPCs");
                SceneManager.MoveGameObjectToScene(g, palace);
                group = g.transform;
            }
            GameObject spawnPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DayNightSetup.NpcSpawnPath);
            Physics.SyncTransforms();

            foreach (NpcSpec spec in specs)
            {
                Vector3 pos = Snap(spec.Spot, out string how);
                Vector3 look = spec.FaceTo - pos; look.y = 0f;
                Quaternion rot = look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity;

                // The character in the scene (one instance, moved on later runs).
                GameObject npcGo = palace.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                    .Select(t => t.gameObject).FirstOrDefault(g => g.name == "P_" + spec.Id && PrefabUtility.IsOutermostPrefabInstanceRoot(g))
                    ?? palace.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TalkableNPC>(true))
                    .Select(n => n.gameObject).FirstOrDefault(n => n.GetComponent<TalkableNPC>().CharacterId == spec.Id);
                if (npcGo == null)
                {
                    npcGo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(NpcPrefabFolder + "/P_" + spec.Id + ".prefab"), palace);
                    npcGo.transform.SetParent(group, false);
                }
                npcGo.transform.SetPositionAndRotation(pos, rot);

                // Its Chapter 1 spawn point, every phase.
                string spawnName = "Spawn_" + spec.Id + "_Ch1";
                Transform spawnT = spawns.Find(spawnName);
                GameObject spawnGo = spawnT != null ? spawnT.gameObject : (GameObject)PrefabUtility.InstantiatePrefab(spawnPrefab, palace);
                spawnGo.name = spawnName;
                spawnGo.transform.SetParent(spawns, false);
                spawnGo.transform.SetPositionAndRotation(pos, rot);
                var sso = new SerializedObject(spawnGo.GetComponent<NPCSpawnPoint>());
                sso.FindProperty("_character").objectReferenceValue = npcGo;
                sso.FindProperty("_fromChapter").intValue = 1;
                sso.FindProperty("_toChapter").intValue = 1;
                sso.FindProperty("_phases").intValue = (int)DayPhaseMask.All;
                sso.ApplyModifiedPropertiesWithoutUndo();
                log.AppendLine("  " + spec.Id + " (" + spec.DisplayName + ") at " + pos + " [" + how + "], scene Ch1_" + spec.Id + "Day");
            }
            EditorSceneManager.MarkSceneDirty(palace);
            EditorSceneManager.SaveScene(palace);
            Debug.Log(log.ToString());
        }

        /// <summary>The nearest walkable point: the NavMesh within 3 m, else the floor under the spot.</summary>
        private static Vector3 Snap(Vector3 spot, out string how)
        {
            if (NavMesh.SamplePosition(spot, out NavMeshHit nav, 3f, NavMesh.AllAreas)) { how = "NavMesh"; return nav.position; }
            if (Physics.Raycast(spot + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 10f)) { how = "floor (no NavMesh)"; return hit.point; }
            how = "unsnapped";
            return spot;
        }
    }
}
