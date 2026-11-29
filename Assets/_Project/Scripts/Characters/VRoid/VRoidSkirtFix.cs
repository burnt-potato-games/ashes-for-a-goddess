// AI-assisted: Claude Code, 23.11.2026, keeps a VRoid skirt out of the legs: capsule colliders on the thighs, shins and hips for the VRM 1.0 spring bones, and stiffer, more damped skirt springs (Merve's playtest: "her clothes clip through her legs a bit as she moves"). Reviewed by: pending.
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UniVRM10;
using UnityEngine;

namespace Ashes.Characters
{
    /// <summary>
    /// Setup step for a VRM 1.0 character (called by the editor setup, so it survives a re-import of the .vrm):
    /// adds leg and hip capsule colliders in one collider group, gives that group to every skirt / dress spring
    /// (and the hair springs, so long hair stays off the body), and tunes the skirt joints so the cloth follows the legs.
    /// Running it again updates the same objects instead of adding new ones.
    /// </summary>
    public static class VRoidSkirtFix
    {
        public const string GroupName = "Ashes_LegColliders";
        private const string Prefix = "Ashes_Collider_";

        /// <summary>Settings; the defaults suit a VRoid girl about 1.6–1.7 m tall.</summary>
        public sealed class Settings
        {
            public float ThighRadius = 0.075f;
            public float ShinRadius = 0.055f;
            public float HipRadius = 0.12f;
            public float StiffnessScale = 1.6f;
            public float MinDrag = 0.55f;
            public float GravityScale = 0.6f;
            public float MinJointRadius = 0.035f;
            /// <summary>False for the long dress: its legs are cut under the skirt, and the leg colliders threw the cloth up when she runs.</summary>
            public bool SkirtCollidesWithLegs = true;
            public float HairStiffnessScale = 0.25f; // tuned for Sahra ver4's hair bones
            public float HairDragScale = 1.5f;
            /// <summary>The model ships with no gravity on the hair; a little pull down keeps the longer ver5 strands from flying over her head when she runs.</summary>
            public float HairMinGravity = 0f;
        }

        /// <summary>Text report of the springs: name, joints, colliders and the first joint's values.</summary>
        public static string Describe(GameObject model)
        {
            var sb = new StringBuilder();
            var vrm = model.GetComponentInChildren<Vrm10Instance>(true);
            if (vrm == null) return "no Vrm10Instance";
            sb.AppendLine("collider groups: " + string.Join(", ", vrm.SpringBone.ColliderGroups.Where(g => g != null).Select(g => (string.IsNullOrEmpty(g.Name) ? g.name : g.Name) + "(" + g.Colliders.Count + ")")));
            foreach (var spring in vrm.SpringBone.Springs)
            {
                VRM10SpringBoneJoint first = spring.Joints.FirstOrDefault(j => j != null);
                sb.AppendLine("spring '" + spring.Name + "': " + spring.Joints.Count + " joints from " + (first != null ? first.name : "-") +
                              ", groups [" + string.Join(",", spring.ColliderGroups.Where(g => g != null).Select(g => string.IsNullOrEmpty(g.Name) ? g.name : g.Name)) + "]" +
                              (first != null ? " | stiff " + first.m_stiffnessForce.ToString("0.00") + " drag " + first.m_dragForce.ToString("0.00") + " grav " + first.m_gravityPower.ToString("0.00") + " radius " + first.m_jointRadius.ToString("0.000") : ""));
            }
            return sb.ToString();
        }

        /// <summary>True for skirt / dress chains (VRoid names them after the cloth: Skirt, Onepiece, Bust ribbons are left alone).</summary>
        public static bool IsSkirt(Vrm10InstanceSpringBone.Spring spring)
        {
            string n = (spring.Name ?? "") + " " + string.Join(" ", spring.Joints.Where(j => j != null).Take(1).Select(j => j.name));
            n = n.ToLowerInvariant();
            return n.Contains("skirt") || n.Contains("onepiece") || n.Contains("dress") || n.Contains("cloth") || n.Contains("_sec_l_skirt") || n.Contains("_sec_r_skirt");
        }

        public static bool IsHair(Vrm10InstanceSpringBone.Spring spring)
        {
            string n = ((spring.Name ?? "") + " " + string.Join(" ", spring.Joints.Where(j => j != null).Take(1).Select(j => j.name))).ToLowerInvariant();
            return n.Contains("hair");
        }

        /// <summary>
        /// A long dress whose legs are cut under the skirt (CharacterSetup.HideLegsUnderSkirt): heavier, more damped skirt
        /// springs without leg colliders, and a swing limit so the panels sway but never fly up.
        /// </summary>
        public static string ApplyLong(GameObject model)
        {
            // Merve 25.11 'add back skirt animation, we cut the legs anyway': the long skirt swings on its springs again.
            string report = Apply(model, new Settings { StiffnessScale = 4f, MinDrag = 0.85f, GravityScale = 1.3f, SkirtCollidesWithLegs = false });
            var vrm = model.GetComponentInChildren<Vrm10Instance>(true);
            if (vrm == null) return report;
            var limit = model.TryGetComponent(out SkirtSwingLimit l0) ? l0 : model.AddComponent<SkirtSwingLimit>();
            limit.Joints = vrm.SpringBone.Springs.Where(IsSkirt).SelectMany(s => s.Joints).Where(j => j != null).Select(j => j.transform).ToArray();
            limit.MaxDegrees = 12f;
            // A gentler stride under the gown: the front skirt cloth is partly skinned to the thighs and lifted with every big step.
            var animator = model.GetComponentInChildren<Animator>(true);
            if (animator != null && animator.isHuman)
            {
                var gown = model.TryGetComponent(out GownWalk g0) ? g0 : model.AddComponent<GownWalk>();
                gown.LeftThigh = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                gown.RightThigh = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                gown.LeftShin = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                gown.RightShin = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
                gown.LeftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                gown.RightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                gown.MaxThighSwing = 20f;
                gown.MaxKneeBend = 30f;
                gown.MaxLegLean = 12f;
            }
            return report + "; long dress: heavy skirt, swing limit on " + limit.Joints.Length + " joints";
        }

        /// <summary>Adds or updates the leg colliders and tunes the skirt springs. Returns a short report.</summary>
        public static string Apply(GameObject model, Settings settings = null)
        {
            settings ??= new Settings();
            var vrm = model.GetComponentInChildren<Vrm10Instance>(true);
            var animator = model.GetComponentInChildren<Animator>(true);
            if (vrm == null || animator == null || !animator.isHuman) return "skipped: no Vrm10Instance or humanoid Animator";

            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var colliders = new List<VRM10SpringBoneCollider>
            {
                Capsule(hips, "Hips", hips, animator.GetBoneTransform(HumanBodyBones.Spine), settings.HipRadius, 0.6f),
            };
            foreach (var side in new[] { (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, "L"),
                                         (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, "R") })
            {
                Transform upper = animator.GetBoneTransform(side.Item1), lower = animator.GetBoneTransform(side.Item2), foot = animator.GetBoneTransform(side.Item3);
                colliders.Add(Capsule(upper, side.Item4 + "_Thigh", upper, lower, settings.ThighRadius, 1f));
                colliders.Add(Capsule(lower, side.Item4 + "_Shin", lower, foot, settings.ShinRadius, 1f));
            }

            // One collider group on the hips, listed on the instance.
            Transform groupHolder = hips.Find(Prefix + "Group") ?? new GameObject(Prefix + "Group").transform;
            groupHolder.SetParent(hips, false);
            var group = groupHolder.TryGetComponent(out VRM10SpringBoneColliderGroup g0) ? g0 : groupHolder.gameObject.AddComponent<VRM10SpringBoneColliderGroup>();
            group.Name = GroupName;
            group.Colliders = colliders;
            vrm.SpringBone.ColliderGroups.RemoveAll(g => g == null);
            if (!vrm.SpringBone.ColliderGroups.Contains(group)) vrm.SpringBone.ColliderGroups.Add(group);

            int skirts = 0, hair = 0, joints = 0;
            foreach (var spring in vrm.SpringBone.Springs)
            {
                bool skirt = IsSkirt(spring), isHair = IsHair(spring);
                if (!skirt && !isHair) continue;
                spring.ColliderGroups.RemoveAll(g => g == null);
                // Hair keeps only the model's own body colliders: the extra hips/leg capsules held the long hair on her back.
                if (isHair || !settings.SkirtCollidesWithLegs) spring.ColliderGroups.Remove(group);
                else if (!spring.ColliderGroups.Contains(group)) spring.ColliderGroups.Add(group);
                if (isHair)
                {
                    hair++;
                    // Merve 25.11 'move Sahra's hair more, it's a bit too stiff' and 'it almost does not move from the neck':
                    // much softer and less damped, the two joints nearest the head softest; same gravity.
                    int index = 0;
                    foreach (var j in spring.Joints.Where(j => j != null))
                    {
                        var marker = j.TryGetComponent(out VRoidSkirtJointOriginal h0) ? h0 : j.gameObject.AddComponent<VRoidSkirtJointOriginal>();
                        if (!marker.Saved) marker.Save(j);
                        float nearHead = index++ < 2 ? 0.6f : 1f;
                        j.m_stiffnessForce = marker.Stiffness * settings.HairStiffnessScale * nearHead;
                        j.m_dragForce = marker.Drag * settings.HairDragScale;
                        j.m_gravityPower = Mathf.Max(marker.Gravity, settings.HairMinGravity);
                        j.m_gravityDir = Vector3.down;
                    }
                    continue;
                }
                skirts++;
                foreach (var j in spring.Joints.Where(j => j != null))
                {
                    // Tuned from the imported values each time (stored on a marker so a second run does not stack).
                    var marker = j.TryGetComponent(out VRoidSkirtJointOriginal m0) ? m0 : j.gameObject.AddComponent<VRoidSkirtJointOriginal>();
                    if (!marker.Saved) marker.Save(j);
                    j.m_stiffnessForce = marker.Stiffness * settings.StiffnessScale;
                    j.m_dragForce = Mathf.Max(marker.Drag, settings.MinDrag);
                    j.m_gravityPower = marker.Gravity * settings.GravityScale;
                    j.m_jointRadius = Mathf.Max(marker.Radius, settings.MinJointRadius);
                    joints++;
                }
            }
            return "leg colliders " + colliders.Count + " in group " + GroupName + "; skirt springs " + skirts + " (" + joints + " joints tuned), hair springs " + hair + " softened";
        }

        // A capsule from one bone to the next, a bit shorter than the bone so it does not poke past the joints.
        private static VRM10SpringBoneCollider Capsule(Transform bone, string name, Transform from, Transform to, float radius, float length)
        {
            Transform t = bone.Find(Prefix + name) ?? new GameObject(Prefix + name).transform;
            t.SetParent(bone, false);
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            var c = t.TryGetComponent(out VRM10SpringBoneCollider c0) ? c0 : t.gameObject.AddComponent<VRM10SpringBoneCollider>();
            c.ColliderType = VRM10SpringBoneColliderTypes.Capsule;
            c.Radius = radius;
            Vector3 tail = to != null ? bone.InverseTransformPoint(to.position) : Vector3.down * 0.4f;
            c.Offset = tail * 0.04f;
            c.Tail = tail * (length * 0.96f);
            return c;
        }
    }
}
