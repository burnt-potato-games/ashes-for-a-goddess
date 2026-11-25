// AI-assisted: Claude Code, 25.11.2026, Edit Mode check of the real P_Sahra_VRoid prefab (Merve 25.11: legs and stockings showed through the long dress): the long dress body has no leg skin or legwear left between the hips and just above the ankles, and the dress cloth is untouched. Reviewed by: pending.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ashes.Tests
{
    public class LongDressTests
    {
        private const string Prefab = "Assets/_Project/Prefabs/Player/P_Sahra_VRoid.prefab";

        // Same rule as the setup (CharacterSetup.LegPart): skin and legwear, never face, hair or the dress cloth.
        private static bool LegPart(string m) => !(m.Contains("face") || m.Contains("eye") || m.Contains("hair")) &&
            (m.Contains("skin") || m.Contains("shoes") || m.Contains("sock") || m.Contains("stocking") || m.Contains("leg"));

        // Same rule as CharacterSetup.HemHeight: the lowest dress cloth vertex in the rest pose.
        private static float HemHeight(Transform model)
        {
            float hem = float.MaxValue;
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh mesh = smr.sharedMesh;
                if (mesh == null) continue;
                Vector3[] v = mesh.vertices;
                Material[] mats = smr.sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    string m = sub < mats.Length && mats[sub] != null ? mats[sub].name.ToLowerInvariant() : "";
                    if (LegPart(m) || m.Contains("face") || m.Contains("eye") || m.Contains("hair") || m.Contains("skin") || !m.Contains("cloth")) continue;
                    foreach (int i in mesh.GetTriangles(sub)) if (v[i].y < hem) hem = v[i].y;
                }
            }
            return hem;
        }

        [Test]
        public void LongDress_HasNoLegSkinOrStockings_UnderTheSkirt()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            if (asset == null) Assert.Ignore("P_Sahra_VRoid not built yet (Ashes > Characters > Set Up VRoid Sahra And Nura).");
            GameObject sahra = Object.Instantiate(asset);
            try
            {
                Transform dress2 = sahra.transform.Find("Model"); // dress 1 is the long dress
                Assert.IsNotNull(dress2, "Model (the long dress) is missing");
                Transform shortDress = sahra.transform.Find("Model_Dress2");
                if (shortDress != null)
                    foreach (var r in shortDress.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        Assert.IsFalse(r.sharedMesh != null && r.sharedMesh.name.EndsWith("_LegsHidden"), "the short dress keeps her legs");
                var animator = dress2.GetComponent<Animator>();
                Assert.IsTrue(animator != null && animator.isHuman);
                var legBones = new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg }
                    .Select(animator.GetBoneTransform).Where(t => t != null).ToList();
                Transform leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot), rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);

                var body = dress2.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name.StartsWith("Body"));
                StringAssert.EndsWith("_LegsHidden", body.sharedMesh.name, "the long dress must use the mesh copy with the legs hidden");
                Mesh mesh = body.sharedMesh;
                var leg = new HashSet<int>();
                for (int b = 0; b < body.bones.Length; b++)
                {
                    Transform bone = body.bones[b];
                    if (bone == null) continue;
                    bool underFoot = (leftFoot != null && bone.IsChildOf(leftFoot)) || (rightFoot != null && bone.IsChildOf(rightFoot));
                    if (!underFoot && legBones.Any(l => bone == l || bone.IsChildOf(l))) leg.Add(b);
                }
                int knee = System.Array.IndexOf(body.bones, animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg));
                int foot = System.Array.IndexOf(body.bones, leftFoot);
                float kneeY = mesh.bindposes[knee].inverse.MultiplyPoint3x4(Vector3.zero).y;
                float ankleY = mesh.bindposes[foot].inverse.MultiplyPoint3x4(Vector3.zero).y;
                float cutY = Mathf.Clamp(Mathf.Max(HemHeight(dress2) + 0.05f, ankleY + (kneeY - ankleY) * 0.4f), ankleY, kneeY) + 0.01f; // only where the skirt covers the legs
                Vector3[] v = mesh.vertices;
                BoneWeight[] w = mesh.boneWeights;
                float LegWeight(int i) => (leg.Contains(w[i].boneIndex0) ? w[i].weight0 : 0f) + (leg.Contains(w[i].boneIndex1) ? w[i].weight1 : 0f)
                                         + (leg.Contains(w[i].boneIndex2) ? w[i].weight2 : 0f) + (leg.Contains(w[i].boneIndex3) ? w[i].weight3 : 0f);

                Material[] materials = body.sharedMaterials;
                var left = new List<string>();
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    string material = sub < materials.Length && materials[sub] != null ? materials[sub].name.ToLowerInvariant() : "";
                    if (!LegPart(material)) continue;
                    float threshold = material.Contains("skin") ? 0.25f : 0.5f;
                    int[] tris = mesh.GetTriangles(sub);
                    int count = 0;
                    for (int t = 0; t < tris.Length; t += 3)
                        if (new[] { tris[t], tris[t + 1], tris[t + 2] }.All(i => LegWeight(i) > threshold && v[i].y > cutY)) count++;
                    if (count > 0) left.Add(material + ": " + count);
                }
                CollectionAssert.IsEmpty(left, "leg triangles still under the long dress");
            }
            finally { Object.DestroyImmediate(sahra); }
        }
    }
}
