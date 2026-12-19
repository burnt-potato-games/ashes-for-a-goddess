// AI-assisted: Claude Code, 15.12.2026, while a VRoid character sits, the bench's top holds up its skirt (spring-bone colliders) and a skirt that follows the legs follows them more, so a long dress rests on the seat and falls over its front instead of through it (Merve 15.12 23:02). Reviewed by Merve Özal.
// AI-assisted: Claude Code, 16.12.2026, the seat colliders are off (they threw the gown up); seated the skirt is softer and heavier, the gown walk limits rest, the knees come together (SeatedKnees), a long gown hides the shins, and the skirt length per look is measured from the mesh. Reviewed by Merve Özal.
using System.Collections.Generic;
using UniVRM10;
using UnityEngine;

namespace Ashes.Characters
{
    /// <summary>Called by BenchSeat when someone sits down (On) and gets up (Off).</summary>
    public static class VRoidSeatSkirt
    {
        public const string Name = "Ashes_SeatForSkirt";
        /// <summary>How much a sitter's skirt follows the thighs (SkirtFollowLegs; standing it is 0.45 at the sides).</summary>
        public const float SeatedFollow = 0.5f, SeatedFrontBack = 0.45f;

        private static readonly Dictionary<SkirtFollowLegs, Vector2> Standing = new Dictionary<SkirtFollowLegs, Vector2>();
        private static readonly List<Behaviour> Paused = new List<Behaviour>();
        private static readonly Dictionary<SkirtSwingLimit, float> Limits = new Dictionary<SkirtSwingLimit, float>();
        private static readonly Dictionary<VRM10SpringBoneJoint, Vector2> Joints = new Dictionary<VRM10SpringBoneJoint, Vector2>();
        /// <summary>While seated the skirt is softer and heavier, so it lies over the thighs and falls down past the knees.</summary>
        public const float SeatedStiffness = 0.15f, SeatedGravity = 0.8f;
        /// <summary>How far the skirt may swing from its rest while she sits (standing 12°), to lie over the thighs.</summary>
        public const float SeatedSwing = 70f;
        /// <summary>The bench as a spring-bone collider for the skirt: off, it threw the gown up over her (15.12 pictures).</summary>
        public static bool SeatColliders = false;

        /// <summary>
        /// The seat's front edge as a capsule along the bench, its top at <paramref name="top"/>; x of
        /// <paramref name="axes"/> runs along the bench, z front to back. Returns the collider object (null when the model
        /// has no VRoid skirt).
        /// </summary>
        public static GameObject On(GameObject sitter, Vector3 top, Quaternion axes, float halfLength, float halfDepth)
        {
            // The gown's walk limits (thighs at most 18° forward, the skirt 12°) would pull the legs straight down inside
            // the dress and keep the skirt hanging through the seat: they rest while she sits.
            foreach (Behaviour b in sitter.GetComponentsInChildren<GownWalk>()) Pause(b);
            foreach (SkirtSwingLimit limit in sitter.GetComponentsInChildren<SkirtSwingLimit>())
            {
                if (!Limits.ContainsKey(limit)) Limits[limit] = limit.MaxDegrees;
                limit.MaxDegrees = Mathf.Max(limit.MaxDegrees, SeatedSwing);
            }
            foreach (SkirtFollowLegs follow in sitter.GetComponentsInChildren<SkirtFollowLegs>())
            {
                if (!Standing.ContainsKey(follow)) Standing[follow] = new Vector2(follow.Follow, follow.FrontBackFollow);
                follow.Follow = SeatedFollow;
                follow.FrontBackFollow = SeatedFrontBack;
            }
            Vrm10Instance vrm = sitter.GetComponentInChildren<Vrm10Instance>();
            if (vrm == null) return null;
            float skirt = SkirtLength(vrm);
            // AI-assisted: Codex, 19.12.2026, keep Sahra's full legs while the fitted cloth covers her lap. Reviewer: pending.
            var gown = sitter.GetComponentInChildren<GownWalk>();
            if (skirt > 0f) SeatedKnees.On(BodyOf(vrm), skirt >= LongGown && (gown == null || !gown.FittedSkirt));
            foreach (var spring in vrm.SpringBone.Springs)
            {
                if (!VRoidSkirtFix.IsSkirt(spring)) continue;
                foreach (VRM10SpringBoneJoint j in spring.Joints)
                {
                    if (j == null) continue;
                    if (!Joints.ContainsKey(j)) Joints[j] = new Vector2(j.m_stiffnessForce, j.m_gravityPower);
                    j.m_stiffnessForce = Mathf.Min(j.m_stiffnessForce, SeatedStiffness);
                    j.m_gravityPower = Mathf.Max(j.m_gravityPower, SeatedGravity);
                }
            }
            if (!SeatColliders) { Rebuild(vrm); return null; }
            float r = Mathf.Clamp(halfDepth * 0.4f, 0.06f, 0.14f);
            var guard = new GameObject(Name);
            guard.transform.SetPositionAndRotation(top, axes);
            var colliders = new List<VRM10SpringBoneCollider>();
            foreach (float z in new[] { halfDepth - r }) // the front edge: the skirt falls over it
            {
                var c = guard.AddComponent<VRM10SpringBoneCollider>();
                c.ColliderType = VRM10SpringBoneColliderTypes.Capsule;
                c.Radius = r;
                c.Offset = new Vector3(-halfLength + r, 0.02f - r, z);
                c.Tail = new Vector3(halfLength - r, 0.02f - r, z);
                colliders.Add(c);
            }
            var group = guard.AddComponent<VRM10SpringBoneColliderGroup>();
            group.Name = Name;
            group.Colliders = colliders;
            vrm.SpringBone.ColliderGroups.Add(group);
            int skirts = 0;
            foreach (var spring in vrm.SpringBone.Springs)
                if (VRoidSkirtFix.IsSkirt(spring)) { spring.ColliderGroups.Add(group); skirts++; }
            Rebuild(vrm);
            return guard;
        }

        public static void Off(GameObject sitter, GameObject guard)
        {
            if (sitter == null) return;
            foreach (SkirtSwingLimit limit in sitter.GetComponentsInChildren<SkirtSwingLimit>())
                if (Limits.TryGetValue(limit, out float was)) { limit.MaxDegrees = was; Limits.Remove(limit); }
            for (int i = Paused.Count - 1; i >= 0; i--)
                if (Paused[i] == null) Paused.RemoveAt(i);
                else if (Paused[i].transform.IsChildOf(sitter.transform)) { Paused[i].enabled = true; Paused.RemoveAt(i); }
            foreach (SkirtFollowLegs follow in sitter.GetComponentsInChildren<SkirtFollowLegs>())
                if (Standing.TryGetValue(follow, out Vector2 was)) { follow.Follow = was.x; follow.FrontBackFollow = was.y; Standing.Remove(follow); }
            foreach (Animator body in sitter.GetComponentsInChildren<Animator>(true)) SeatedKnees.Off(body);
            Vrm10Instance vrm = sitter.GetComponentInChildren<Vrm10Instance>();
            bool changed = false;
            if (vrm != null)
                foreach (var spring in vrm.SpringBone.Springs)
                    foreach (VRM10SpringBoneJoint j in spring.Joints)
                        if (j != null && Joints.TryGetValue(j, out Vector2 was)) { j.m_stiffnessForce = was.x; j.m_gravityPower = was.y; Joints.Remove(j); changed = true; }
            if (guard == null) { if (changed) Rebuild(vrm); return; }
            var group = guard.GetComponent<VRM10SpringBoneColliderGroup>();
            if (vrm != null && group != null)
            {
                vrm.SpringBone.ColliderGroups.Remove(group);
                foreach (var spring in vrm.SpringBone.Springs) spring.ColliderGroups.Remove(group);
            }
            Object.Destroy(guard);
            if (vrm != null) Rebuild(vrm);
        }

        private static void Pause(Behaviour b)
        {
            if (!b.enabled) return;
            b.enabled = false;
            Paused.Add(b);
        }

        /// <summary>Skirt length over thigh length at or above which the skirt is a long gown (shins hidden while seated): the Last Ember 2.31, the King's Favor 2.84, robes 2.05-2.16.</summary>
        public const float LongGown = 2.25f;
        /// <summary>Below this the hem is at or above the knee (the noble ladies' dresses measure 1.2-1.3, robes and gowns over 2): such an NPC does not sit (Merve 15.12).</summary>
        public const float ShortSkirt = 1.6f;
        private static readonly Dictionary<Vrm10Instance, float> Lengths = new Dictionary<Vrm10Instance, float>();

        /// <summary>
        /// How far the skirt's hem hangs below the hips, over the hip-to-knee height (in the model's bind pose, so the same
        /// in any pose): under 1 the hem is above the knee; 0 when there is no skirt or the mesh cannot be read.
        /// </summary>
        public static float SkirtLength(Vrm10Instance vrm)
        {
            if (vrm == null) return 0f;
            if (Lengths.TryGetValue(vrm, out float known)) return known;
            var skirtBones = new HashSet<Transform>();
            foreach (var spring in vrm.SpringBone.Springs)
                if (VRoidSkirtFix.IsSkirt(spring))
                    foreach (VRM10SpringBoneJoint j in spring.Joints)
                        if (j != null) skirtBones.Add(j.transform);
            Animator body = BodyOf(vrm);
            Transform hip = body != null && body.isHuman ? body.GetBoneTransform(HumanBodyBones.LeftUpperLeg) : null;
            Transform knee = body != null && body.isHuman ? body.GetBoneTransform(HumanBodyBones.LeftLowerLeg) : null;
            float ratio = 0f;
            if (skirtBones.Count > 0 && hip != null && knee != null)
                foreach (SkinnedMeshRenderer smr in vrm.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    Mesh mesh = smr.sharedMesh;
                    if (mesh == null || !mesh.isReadable) continue;
                    Transform[] bones = smr.bones;
                    Matrix4x4[] binds = mesh.bindposes;
                    int hipI = System.Array.IndexOf(bones, hip), kneeI = System.Array.IndexOf(bones, knee);
                    if (hipI < 0 || kneeI < 0) continue;
                    float hipY = binds[hipI].inverse.GetColumn(3).y, kneeY = binds[kneeI].inverse.GetColumn(3).y;
                    if (hipY - kneeY < 0.01f) continue;
                    var isSkirt = new bool[bones.Length];
                    for (int b = 0; b < bones.Length; b++) isSkirt[b] = bones[b] != null && skirtBones.Contains(bones[b]);
                    Vector3[] vertices = mesh.vertices;
                    BoneWeight[] weights = mesh.boneWeights;
                    if (weights.Length != vertices.Length) continue;
                    float hem = float.PositiveInfinity;
                    for (int v = 0; v < vertices.Length; v++)
                        if (isSkirt[weights[v].boneIndex0] && weights[v].weight0 > 0.3f) hem = Mathf.Min(hem, vertices[v].y);
                    if (!float.IsInfinity(hem)) ratio = Mathf.Max(ratio, (hipY - hem) / (hipY - kneeY));
                }
            Lengths[vrm] = ratio;
            return ratio;
        }

        /// <summary>True when the model wears a skirt that ends above the knee.</summary>
        public static bool IsShortSkirt(GameObject who)
        {
            if (who == null) return false;
            float r = SkirtLength(who.GetComponentInChildren<Vrm10Instance>(true));
            return r > 0f && r < ShortSkirt;
        }

        private static Animator BodyOf(Vrm10Instance vrm)
        {
            Animator a = vrm.GetComponent<Animator>();
            return a != null && a.isHuman ? a : vrm.GetComponentInParent<Animator>();
        }

        private static void Rebuild(Vrm10Instance vrm)
        {
            try { vrm.Runtime.SpringBone.ReconstructSpringBone(); }
            catch (System.Exception e) { Debug.LogWarning("[Ashes Bench] skirt colliders: " + e.Message); }
        }
    }
}
