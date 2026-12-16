// AI-assisted: Claude Code, 25.11.2026, Tuana's VRoid models in the game (Merve 25.11): Sahra with her two dresses (P_Sahra_VRoid, outfits switched by SahraOutfits), Nura (P_Nura_VRoid), both made the same way as the first VRoid Sahra trial; the Palace player and Nura swapped to them (the Quaternius prefabs stay as fallback); a wardrobe in Sahra's room. Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, how much shin stays under a long dress can be set per dress (the king's gift keeps only the ankles; polish list C1). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, the leg cut can take the feet too (NoFeet), for the king's gift dress (Merve 15.12 22:24). Reviewed by Merve Özal.
using System.Linq;
using System.Text;
using Ashes.Gameplay;
using Ashes.Level;
using Ashes.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Ashes.EditorTools
{
    public static partial class CharacterSetup
    {
        private const string SahraDress1Vrm = "Assets/_Project/Art/Characters/Sahra_VRoid/Sahra_Dress1.vrm";
        private const string SahraDress2Vrm = "Assets/_Project/Art/Characters/Sahra_VRoid/Sahra_Dress2.vrm";
        private const string NuraVrm = "Assets/_Project/Art/Characters/Nura_VRoid/Nura_VRoid.vrm";
        private const string NuraPrefab = "Assets/_Project/Prefabs/Characters/P_Nura.prefab";
        private const string NuraVRoidPrefab = "Assets/_Project/Prefabs/Characters/P_Nura_VRoid.prefab";

        private struct NpcModel { public string Id, Vrm, BasePrefab, VRoidPrefab, LegsHiddenMesh; }

        // The NPCs with a VRoid body; the Quaternius prefab stays as the fallback.
        private static readonly NpcModel[] NpcModels =
        {
            new NpcModel { Id = "Nura", Vrm = NuraVrm, BasePrefab = NuraPrefab, VRoidPrefab = NuraVRoidPrefab },
            new NpcModel { Id = "Aisha", Vrm = "Assets/_Project/Art/Characters/Aisha_VRoid/Aisha_VRoid.vrm", BasePrefab = "Assets/_Project/Prefabs/Characters/P_Aisha.prefab", VRoidPrefab = "Assets/_Project/Prefabs/Characters/P_Aisha_VRoid.prefab",
                            LegsHiddenMesh = "Assets/_Project/Art/Characters/Aisha_VRoid/Aisha_LegsHidden.asset" }, // long dress, same fix as Sahra's
            new NpcModel { Id = "Idris", Vrm = "Assets/_Project/Art/Characters/Idris_VRoid/Idris_VRoid.vrm", BasePrefab = "Assets/_Project/Prefabs/Characters/P_Idris.prefab", VRoidPrefab = "Assets/_Project/Prefabs/Characters/P_Idris_VRoid.prefab" },
            new NpcModel { Id = "Tariq", Vrm = "Assets/_Project/Art/Characters/Tariq_VRoid/Tariq_VRoid.vrm", BasePrefab = "Assets/_Project/Prefabs/Characters/P_Tariq.prefab", VRoidPrefab = "Assets/_Project/Prefabs/Characters/P_Tariq_VRoid.prefab" },
            new NpcModel { Id = "Vashir", Vrm = "Assets/_Project/Art/Characters/Vashir_VRoid/Vashir_VRoid.vrm", BasePrefab = "Assets/_Project/Prefabs/Characters/P_Vashir.prefab", VRoidPrefab = "Assets/_Project/Prefabs/Characters/P_Vashir_VRoid.prefab" },
            new NpcModel { Id = "Ilyas", Vrm = "Assets/_Project/Art/Characters/Ilyas_VRoid/Ilyas_VRoid.vrm", BasePrefab = "Assets/_Project/Prefabs/Characters/P_Ilyas.prefab", VRoidPrefab = "Assets/_Project/Prefabs/Characters/P_Ilyas_VRoid.prefab" },
            new NpcModel { Id = "Omar", Vrm = "Assets/_Project/Art/Characters/Omar_VRoid/Omar_VRoid.vrm", BasePrefab = "Assets/_Project/Prefabs/Characters/P_Omar.prefab", VRoidPrefab = "Assets/_Project/Prefabs/Characters/P_Omar_VRoid.prefab" },
            new NpcModel { Id = "Zafir", Vrm = "Assets/_Project/Art/Characters/Zafir_VRoid/Zafir_VRoid.vrm", BasePrefab = "Assets/_Project/Prefabs/Characters/P_Zafir.prefab", VRoidPrefab = "Assets/_Project/Prefabs/Characters/P_Zafir_VRoid.prefab" },
        };

        private static void BuildNpcVRoid(NpcModel npc, AnimatorController ac, StringBuilder log)
        {
            var vrm = AssetDatabase.LoadMainAssetAtPath(npc.Vrm) as GameObject;
            if (vrm == null) { log.AppendLine(npc.Id + ": no VRM at " + npc.Vrm + ", keeps the Quaternius body"); return; }
            CopyPrefabOnce(npc.BasePrefab, npc.VRoidPrefab);
            GameObject root = PrefabUtility.LoadPrefabContents(npc.VRoidPrefab);
            try
            {
                foreach (Transform child in root.transform)
                    if (child.GetComponent<Animator>() != null || child.name == "Model") { Object.DestroyImmediate(child.gameObject); break; }
                bool longDress = !string.IsNullOrEmpty(npc.LegsHiddenMesh);
                GameObject model = InstallVrm(root, vrm, "Model", ac, log, longDress);
                if (longDress) log.AppendLine(npc.Id + ": " + HideLegsUnderSkirt(model, npc.LegsHiddenMesh));
                if (root.TryGetComponent(out CharacterTalkAnimation talk))
                {
                    var so = new SerializedObject(talk); so.FindProperty("_animator").objectReferenceValue = model.GetComponent<Animator>(); so.ApplyModifiedPropertiesWithoutUndo();
                }
                log.AppendLine(npc.Id + " height " + Height(model).ToString("0.00") + " m");
                PrefabUtility.SaveAsPrefabAsset(root, npc.VRoidPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>
        /// Ashes &gt; Characters &gt; Set Up VRoid Sahra And Nura (Palace): builds P_Sahra_VRoid with both dresses and
        /// P_Nura_VRoid, swaps them into Palace, places the wardrobe in Sahra's room and logs the heights.
        /// </summary>
        [MenuItem("Ashes/Characters/Set Up VRoid Sahra And Nura (Palace)")]
        public static void SetUpVRoidModels()
        {
            var log = new StringBuilder("[Ashes VRoid] Sahra and Nura\n");
            var dress1 = AssetDatabase.LoadMainAssetAtPath(SahraDress1Vrm) as GameObject;
            var dress2 = AssetDatabase.LoadMainAssetAtPath(SahraDress2Vrm) as GameObject;
            var nura = AssetDatabase.LoadMainAssetAtPath(NuraVrm) as GameObject;
            if (dress1 == null || nura == null)
            {
                Debug.LogError("[Ashes VRoid] The VRM files are missing or not imported yet (" + SahraDress1Vrm + ", " + NuraVrm + "). Let Unity finish importing, then run this again.");
                return;
            }

            // Sahra: one model per dress; dress 1 shown first.
            AnimatorController sahraAc = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimFolder + "/AC_Sahra.controller");
            CopyPrefabOnce(SahraPrefab, VRoidPrefab);
            GameObject root = PrefabUtility.LoadPrefabContents(VRoidPrefab);
            try
            {
                foreach (string old in new[] { "Model", "Model_Dress2", "Body_Placeholder", "Facing_Placeholder" })
                {
                    Transform t = root.transform.Find(old);
                    if (t != null) Object.DestroyImmediate(t.gameObject);
                }
                // Dress 1 is the ankle-length dress (seen walking in Play Mode, 25.11); dress 2 is short.
                GameObject m1 = InstallVrm(root, dress1, "Model", sahraAc, log, longDress: true);
                log.AppendLine(HideLegsUnderSkirt(m1, "Assets/_Project/Art/Characters/Sahra_VRoid/Sahra_Dress1_LegsHidden.asset"));
                GameObject m2 = dress2 != null ? InstallVrm(root, dress2, "Model_Dress2", sahraAc, log) : null;
                if (m2 != null)
                {
                    m2.SetActive(false);
                }
                Animator a1 = m1.GetComponent<Animator>();
                var movement = root.GetComponent<PlayerMovement>();
                if (movement != null) { var mso = new SerializedObject(movement); mso.FindProperty("_animator").objectReferenceValue = a1; mso.ApplyModifiedPropertiesWithoutUndo(); }
                foreach (GameObject m in new[] { m1, m2 })
                {
                    if (m == null || movement == null) continue;
                    if (!m.TryGetComponent(out FootPlacement feet)) feet = m.AddComponent<FootPlacement>();
                    var fso = new SerializedObject(feet); fso.FindProperty("_movement").objectReferenceValue = movement; fso.ApplyModifiedPropertiesWithoutUndo();
                }
                if (!root.TryGetComponent(out CharacterTalkAnimation talk)) talk = root.AddComponent<CharacterTalkAnimation>();
                var tso = new SerializedObject(talk); tso.FindProperty("_animator").objectReferenceValue = a1; tso.FindProperty("_npc").objectReferenceValue = null; tso.ApplyModifiedPropertiesWithoutUndo();
                if (root.TryGetComponent(out StepSmoothing steps)) { var sso = new SerializedObject(steps); sso.FindProperty("_groundedModel").objectReferenceValue = m1.transform; sso.ApplyModifiedPropertiesWithoutUndo(); }
                if (!root.TryGetComponent(out SahraOutfits outfits)) outfits = root.AddComponent<SahraOutfits>();
                var oso = new SerializedObject(outfits);
                SerializedProperty list = oso.FindProperty("_outfits");
                list.arraySize = m2 != null ? 2 : 1;
                list.GetArrayElementAtIndex(0).objectReferenceValue = m1;
                if (m2 != null) list.GetArrayElementAtIndex(1).objectReferenceValue = m2;
                oso.ApplyModifiedPropertiesWithoutUndo();
                log.AppendLine("Sahra height " + Height(m1).ToString("0.00") + " m");
                PrefabUtility.SaveAsPrefabAsset(root, VRoidPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }

            // NPCs: a copy of each Quaternius prefab with the VRM body, driven by the NPC animator (Nura; Aisha and Idris, Merve 25.11).
            AnimatorController npcAc = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimFolder + "/AC_NPC.controller");
            foreach (var npcModel in NpcModels) BuildNpcVRoid(npcModel, npcAc, log);
            AssetDatabase.SaveAssets();

            // Palace: the player and Nura use the VRoid prefabs; the wardrobe goes next to Sahra's room spawn.
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Palace.unity", OpenSceneMode.Single);
            SwapPlayer(VRoidPrefab);
            foreach (TalkableNPC npc in Object.FindObjectsByType<TalkableNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var npcModel = System.Array.Find(NpcModels, m => m.Id == npc.CharacterId);
                var target = npcModel.Id != null ? AssetDatabase.LoadAssetAtPath<GameObject>(npcModel.VRoidPrefab) : null;
                GameObject instance = PrefabUtility.GetOutermostPrefabInstanceRoot(npc.gameObject);
                if (target == null || instance == null || PrefabUtility.GetCorrespondingObjectFromSource(instance) == target) continue;
                PrefabUtility.ReplacePrefabAssetOfPrefabInstance(instance, target,
                    new PrefabReplacingSettings { objectMatchMode = ObjectMatchMode.ByHierarchy, prefabOverridesOptions = PrefabOverridesOptions.KeepAllPossibleOverrides }, InteractionMode.AutomatedAction);
                log.AppendLine("Palace " + npc.CharacterId + " → " + target.name);
            }
            DressGuards(npcAc, log);
            PlaceServants(npcAc, log);
            GameObject oldWardrobe = GameObject.Find("P_Wardrobe");
            if (oldWardrobe != null) Object.DestroyImmediate(oldWardrobe);
            PlayerSpawnPoint room = PlayerSpawnPoint.For(1);
            if (room != null)
            {
                Vector3 p = room.transform.position + room.transform.right * 2f;
                if (NavMesh.SamplePosition(p, out NavMeshHit hit, 3f, NavMesh.AllAreas)) p = hit.position;
                var wardrobe = new GameObject("P_Wardrobe");
                wardrobe.transform.SetPositionAndRotation(p, Quaternion.LookRotation(-room.transform.right));
                var box = wardrobe.AddComponent<BoxCollider>();
                box.isTrigger = true; box.center = new Vector3(0f, 1f, 0f); box.size = new Vector3(1.4f, 2f, 1f);
                wardrobe.AddComponent<Wardrobe>();
            }
            EditorSceneManager.SaveScene(scene);
            Debug.Log(log.ToString() + "Done. Quaternius fallback: Ashes > Debug > Use Base Sahra.");
        }

        // ------------------------------------------------------------------ guards and servants (Merve 01.12)
        private const string SoldierFolder = "Assets/_Project/Art/Characters/Soldiers_VRoid";
        private const string ServantFolder = "Assets/_Project/Art/Characters/Servants_VRoid";

        private static GameObject[] LoadVrms(string folder, string prefix) => AssetDatabase.FindAssets("t:GameObject " + prefix, new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".vrm") && System.IO.Path.GetFileName(p).StartsWith(prefix)).OrderBy(p => p)
            .Select(p => AssetDatabase.LoadMainAssetAtPath(p) as GameObject).Where(g => g != null).ToArray();

        /// <summary>Every guard gets one of the soldier models, in turn by name, so guards near each other differ.</summary>
        private static void DressGuards(AnimatorController ac, StringBuilder log)
        {
            GameObject[] soldiers = LoadVrms(SoldierFolder, "Soldier_");
            if (soldiers.Length == 0) { log.AppendLine("Guards: no soldier models in " + SoldierFolder); return; }
            var guards = Object.FindObjectsByType<GuardAI>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(g => g.name).ToList();
            for (int i = 0; i < guards.Count; i++)
            {
                GuardAI guard = guards[i];
                foreach (Animator old in guard.GetComponentsInChildren<Animator>(true).Where(a => a.transform.parent == guard.transform).ToList())
                    Object.DestroyImmediate(old.gameObject);
                GameObject vrm = soldiers[i % soldiers.Length];
                GameObject model = InstallVrm(guard.gameObject, vrm, "Model", ac, log);
                var so = new SerializedObject(guard); so.FindProperty("_animator").objectReferenceValue = model.GetComponent<Animator>(); so.ApplyModifiedPropertiesWithoutUndo();
                log.AppendLine("Guard " + guard.name + " → " + vrm.name);
            }
        }

        /// <summary>Servants stand by the walls near the busy places (men and women in turn); Merve can move them.</summary>
        private static void PlaceServants(AnimatorController ac, StringBuilder log)
        {
            GameObject[] men = LoadVrms(ServantFolder, "Servant_M"), women = LoadVrms(ServantFolder, "Servant_F");
            var all = new System.Collections.Generic.List<GameObject>();
            for (int i = 0; i < Mathf.Max(men.Length, women.Length); i++) { if (i < men.Length) all.Add(men[i]); if (i < women.Length) all.Add(women[i]); }
            if (all.Count == 0) { log.AppendLine("Servants: no models in " + ServantFolder); return; }
            GameObject old = GameObject.Find("Ambient_Servants");
            if (old != null) Object.DestroyImmediate(old);
            var group = new GameObject("Ambient_Servants");
            // Next to the people Sahra visits: the Dancers' Quarters, the garden, the courtyard, the throne hall.
            var anchors = Object.FindObjectsByType<TalkableNPC>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(n => n.CharacterId).Select(n => n.transform.position).ToList();
            if (anchors.Count == 0) anchors.Add(Vector3.zero);
            for (int i = 0; i < all.Count; i++)
            {
                Vector3 near = anchors[i % anchors.Count] + Quaternion.Euler(0f, 137f * i, 0f) * Vector3.forward * 4f;
                Vector3 at = near; Quaternion face = Quaternion.identity;
                if (NavMesh.SamplePosition(near, out NavMeshHit onMesh, 4f, NavMesh.AllAreas))
                {
                    at = onMesh.position;
                    if (NavMesh.FindClosestEdge(onMesh.position, out NavMeshHit edge, NavMesh.AllAreas) && edge.distance < 3f)
                    {
                        at = edge.position + edge.normal * 0.4f;
                        face = Quaternion.LookRotation(new Vector3(edge.normal.x, 0f, edge.normal.z).normalized + Vector3.forward * 0.0001f);
                    }
                }
                // Feet on the floor (the NavMesh sits a little above the stone in places).
                if (Physics.Raycast(at + Vector3.up * 1f, Vector3.down, out RaycastHit floor, 3f, ~0, QueryTriggerInteraction.Ignore)) at.y = floor.point.y;
                var servant = new GameObject("P_Servant_" + all[i].name);
                servant.transform.SetParent(group.transform, false);
                servant.transform.SetPositionAndRotation(at, face);
                var body = servant.AddComponent<CapsuleCollider>(); body.center = new Vector3(0f, 0.9f, 0f); body.height = 1.8f; body.radius = 0.25f;
                GameObject sm = InstallVrm(servant, all[i], "Model", ac, log);
                var sp = sm.GetComponent(System.Type.GetType("Ashes.Characters.VRoidPerformance, Ashes.VRoid"));
                if (sp != null) { var spo = new SerializedObject(sp); spo.FindProperty("StandingOnly").boolValue = true; spo.ApplyModifiedPropertiesWithoutUndo(); }
                log.AppendLine("Servant " + all[i].name + " at " + at.ToString("F1"));
            }
        }

        private static GameObject InstallVrm(GameObject root, GameObject vrm, string name, AnimatorController ac, StringBuilder log, bool longDress = false)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(vrm, root.transform);
            model.name = name;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // VRMs look along -Z
            model.transform.localScale = Vector3.one;
            var animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = ac;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            System.Type blink = System.Type.GetType("Ashes.Characters.VRoidBlink, Ashes.VRoid");
            if (blink != null && model.GetComponent(blink) == null) model.AddComponent(blink);
            // Merve 01.12 "they look too bright all the time": the level's light and shadows darken them.
            System.Type lighting = System.Type.GetType("Ashes.Characters.VRoidLighting, Ashes.VRoid");
            if (lighting != null && model.GetComponent(lighting) == null) model.AddComponent(lighting);
            // Merve 01.12 "the game feels slightly less optimized": far or unseen NPCs pause, near ones cast shadows (Sahra skips this).
            System.Type perf = System.Type.GetType("Ashes.Characters.VRoidPerformance, Ashes.VRoid");
            if (perf != null && model.GetComponent(perf) == null) model.AddComponent(perf);
            System.Type skirtFix = System.Type.GetType("Ashes.Characters.VRoidSkirtFix, Ashes.VRoid");
            // Merve 25.11 'add back skirt animation, we cut the legs anyway': both dresses keep their skirt springs.
            if (skirtFix != null) log.AppendLine(name + " skirt: " + (longDress ? skirtFix.GetMethod("ApplyLong").Invoke(null, new object[] { model }) : skirtFix.GetMethod("Apply").Invoke(null, new object[] { model, null })));
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = false;
            return model;
        }

        /// <summary>
        /// Merve 25.11: the long dress still showed the legs through it. For that model only, the skin triangles of the
        /// legs from the hips down to mid-calf are left out of a copy of the body mesh (saved as an asset); the ankles
        /// and feet below the hem stay. The other dress keeps the original mesh.
        /// </summary>
        private static string HideLegsUnderSkirt(GameObject model, string assetPath, float shinKept = ShinKept)
        {
            bool feetToo = shinKept < 0f; // NoFeet: the whole leg and the foot go (a gown long enough to cover the floor)
            Animator animator = model.GetComponent<Animator>();
            if (animator == null || !animator.isHuman) return "legs: no humanoid animator";
            var legs = new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg };
            int removedTotal = 0;
            var report = new StringBuilder();
            foreach (SkinnedMeshRenderer smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh mesh = smr.sharedMesh;
                if (mesh == null || smr.bones == null) continue;
                // Leg bones (and their twist children) of this renderer, and the cut height: halfway between knee and ankle.
                var legIndex = new System.Collections.Generic.HashSet<int>();
                float kneeY = 0f, ankleY = 0f;
                for (int b = 0; b < smr.bones.Length; b++)
                {
                    Transform bone = smr.bones[b];
                    if (bone == null) continue;
                    foreach (HumanBodyBones leg in legs)
                    {
                        Transform legBone = animator.GetBoneTransform(leg);
                        if (legBone != null && (bone == legBone || bone.IsChildOf(legBone) && (feetToo || !bone.IsChildOf(animator.GetBoneTransform(leg == HumanBodyBones.LeftUpperLeg || leg == HumanBodyBones.LeftLowerLeg ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot)))))
                            legIndex.Add(b);
                    }
                }
                Transform knee = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg), foot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                int kneeI = System.Array.IndexOf(smr.bones, knee), footI = System.Array.IndexOf(smr.bones, foot);
                if (legIndex.Count == 0 || kneeI < 0 || footI < 0) continue;
                kneeY = mesh.bindposes[kneeI].inverse.MultiplyPoint3x4(Vector3.zero).y;
                ankleY = mesh.bindposes[footI].inverse.MultiplyPoint3x4(Vector3.zero).y;
                // Merve 25.11 'her legs look missing now': cut only where the skirt covers them, from the hem (rest pose) + 5 cm up,
                // so the lower shins and ankles under the hem stay.
                float hemY = HemHeight(model);
                // The rest-pose hem sits at the ankles, but a low camera sees up into the wide skirt, so the lower shin stays too.
                float cutY = Mathf.Clamp(Mathf.Max(hemY + HemMargin, ankleY + (kneeY - ankleY) * shinKept), ankleY, kneeY);
                if (feetToo) cutY = float.NegativeInfinity;
                report.Append(" hem " + hemY.ToString("0.000") + " cut " + cutY.ToString("0.000") + " (ankle " + ankleY.ToString("0.000") + ", knee " + kneeY.ToString("0.000") + ")");

                Vector3[] vertices = mesh.vertices;
                BoneWeight[] weights = mesh.boneWeights;
                if (weights == null || weights.Length != vertices.Length) continue;
                // Skin goes if it moves even partly with the legs (upper thighs); legwear (VRoid "Shoes" stockings) and
                // anything else only if it moves mostly with the legs, so the dress cloth (skirt bones) is never cut.
                bool Hidden(int v, float threshold)
                {
                    BoneWeight w = weights[v];
                    float legWeight = (legIndex.Contains(w.boneIndex0) ? w.weight0 : 0f) + (legIndex.Contains(w.boneIndex1) ? w.weight1 : 0f)
                                    + (legIndex.Contains(w.boneIndex2) ? w.weight2 : 0f) + (legIndex.Contains(w.boneIndex3) ? w.weight3 : 0f);
                    return legWeight > threshold && vertices[v].y > cutY;
                }

                Mesh copy = Object.Instantiate(mesh);
                copy.name = mesh.name + "_LegsHidden";
                Material[] materials = smr.sharedMaterials;
                int removed = 0;
                var perPart = new StringBuilder();
                for (int sub = 0; sub < copy.subMeshCount; sub++)
                {
                    string material = sub < materials.Length && materials[sub] != null ? materials[sub].name.ToLowerInvariant() : "";
                    // Merve 25.11: the white stockings (in the Shoes material) still showed: every part is checked now.
                    // Only skin and legwear (VRoid puts stockings in "Shoes"); the dress cloth ("Tops", "Onepiece") is never cut.
                    if (!LegPart(material)) continue;
                    float threshold = material.Contains("skin") ? 0.25f : 0.5f;
                    int[] tris = copy.GetTriangles(sub);
                    int before = removed;
                    var kept = new System.Collections.Generic.List<int>(tris.Length);
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        if (Hidden(tris[t], threshold) && Hidden(tris[t + 1], threshold) && Hidden(tris[t + 2], threshold)) { removed++; continue; }
                        kept.Add(tris[t]); kept.Add(tris[t + 1]); kept.Add(tris[t + 2]);
                    }
                    copy.SetTriangles(kept, sub);
                    if (removed > before) perPart.Append(" " + material.Replace(" (instance)", "") + ":" + (removed - before));
                }
                if (removed == 0) { Object.DestroyImmediate(copy); continue; }
                AssetDatabase.DeleteAsset(assetPath);
                AssetDatabase.CreateAsset(copy, assetPath);
                smr.sharedMesh = copy;
                removedTotal += removed;
                report.Append(" [" + smr.name + perPart + "]");
            }
            return "legs hidden under the long dress: " + removedTotal + " triangles (only where the skirt covers them)" + report;
        }

        public const float HemMargin = 0.05f;
        public const float ShinKept = 0.4f;

        /// <summary>The lowest point of the dress cloth (every part that is not skin, legwear, face or hair) in the rest pose.</summary>
        public static float HemHeight(GameObject model)
        {
            float hem = float.MaxValue;
            foreach (SkinnedMeshRenderer smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh mesh = smr.sharedMesh;
                if (mesh == null) continue;
                Vector3[] v = mesh.vertices;
                Material[] materials = smr.sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    string m = sub < materials.Length && materials[sub] != null ? materials[sub].name.ToLowerInvariant() : "";
                    if (LegPart(m) || m.Contains("face") || m.Contains("eye") || m.Contains("hair") || m.Contains("skin") || !m.Contains("cloth")) continue;
                    foreach (int i in mesh.GetTriangles(sub)) if (v[i].y < hem) hem = v[i].y;
                }
            }
            return hem == float.MaxValue ? 0f : hem;
        }

        /// <summary>Parts that may be cut under the long dress: the body skin and legwear, never the dress cloth.</summary>
        public static bool LegPart(string material)
        {
            material = (material ?? "").ToLowerInvariant();
            if (material.Contains("face") || material.Contains("eye") || material.Contains("hair")) return false;
            return material.Contains("skin") || material.Contains("shoes") || material.Contains("sock") || material.Contains("stocking") || material.Contains("leg");
        }

        private static float Height(GameObject model)
        {
            var bounds = new Bounds(model.transform.position, Vector3.zero);
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true)) bounds.Encapsulate(r.bounds);
            return bounds.size.y;
        }
    }
}
