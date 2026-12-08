// AI-assisted: Claude Code, 08.12.2026, the king's gift as Sahra's third outfit (Merve 08.12: "this is the gift dress Tuana made for Vashir's gift, please add this to the wardrobe after Omar's talk"): Tuana's VRM set up like the other dresses, in the place of the dyed silks. Reviewed by: pending.
using System.Linq;
using System.Text;
using Ashes.Gameplay;
using Ashes.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ashes.EditorTools
{
    public static partial class CharacterSetup
    {
        private const string GiftVrm = "Assets/_Project/Art/Characters/Sahra_VRoid/Sahra_GiftDress.vrm";
        private const string GiftLegs = "Assets/_Project/Art/Characters/Sahra_VRoid/Sahra_GiftDress_LegsHidden.asset";
        private const string GiftModel = "Model_GiftDress";

        /// <summary>Ashes &gt; Characters &gt; Add Sahra's Gift Dress. Run it again after Set Up VRoid Sahra And Nura.</summary>
        [MenuItem("Ashes/Characters/Add Sahra's Gift Dress (third outfit)")]
        public static void AddSahraGiftDress()
        {
            var log = new StringBuilder("[Ashes Gift Dress] ");
            var vrm = AssetDatabase.LoadMainAssetAtPath(GiftVrm) as GameObject;
            Animator rig = vrm != null ? vrm.GetComponent<Animator>() : null;
            if (rig == null || rig.avatar == null || !rig.avatar.isHuman) { Debug.LogError("[Ashes Gift Dress] " + GiftVrm + " is missing or not imported."); return; }
            GameObject root = PrefabUtility.LoadPrefabContents(VRoidPrefab);
            try
            {
                foreach (string old in new[] { GiftModel, SilksModel })
                {
                    Transform t = root.transform.Find(old);
                    if (t != null) Object.DestroyImmediate(t.gameObject);
                }
                var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimFolder + "/AC_Sahra.controller");
                // Below the knees it is a long dress: the long dresses' skirt and the legs hidden under it.
                SkinnedMeshRenderer skin = vrm.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name.StartsWith("Body"));
                int kneeBone = System.Array.IndexOf(skin.bones, rig.GetBoneTransform(HumanBodyBones.LeftLowerLeg));
                float knee = skin.sharedMesh.bindposes[kneeBone].inverse.MultiplyPoint3x4(Vector3.zero).y, hem = HemHeight(vrm);
                bool isLong = hem < knee - 0.1f;
                GameObject model = InstallVrm(root, vrm, GiftModel, ac, log, longDress: isLong);
                log.AppendLine("hem " + hem.ToString("0.00") + " knee " + knee.ToString("0.00") + (isLong ? " long; " + HideLegsUnderSkirt(model, GiftLegs) : " short"));

                var movement = root.GetComponent<PlayerMovement>();
                if (!model.TryGetComponent(out FootPlacement feet)) feet = model.AddComponent<FootPlacement>();
                var fso = new SerializedObject(feet); fso.FindProperty("_movement").objectReferenceValue = movement; fso.ApplyModifiedPropertiesWithoutUndo();
                model.SetActive(false);

                var oso = new SerializedObject(root.GetComponent<SahraOutfits>());
                SerializedProperty list = oso.FindProperty("_outfits"), names = oso.FindProperty("_names");
                list.arraySize = 3;
                list.GetArrayElementAtIndex(2).objectReferenceValue = model;
                names.arraySize = 3;
                string[] called = { "Gown of the Last Ember", "Silks of the Dancing Flame", "The King's Favor" };
                for (int i = 0; i < 3; i++) names.GetArrayElementAtIndex(i).stringValue = called[i];
                oso.ApplyModifiedPropertiesWithoutUndo();
                log.AppendLine("height " + Height(model).ToString("0.00"));
                PrefabUtility.SaveAsPrefabAsset(root, VRoidPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log(log.ToString());
        }
    }
}
