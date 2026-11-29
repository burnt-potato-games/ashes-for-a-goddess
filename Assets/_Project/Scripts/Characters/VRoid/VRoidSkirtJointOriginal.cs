// AI-assisted: Claude Code, 23.11.2026, remembers a VRoid skirt joint's imported spring values so VRoidSkirtFix can be run again without stacking its tuning. Reviewed by: pending.
using UniVRM10;
using UnityEngine;

namespace Ashes.Characters
{
    /// <summary>The skirt joint's imported values, so the setup can be run again without stacking the tuning.</summary>
    [AddComponentMenu("")]
    public sealed class VRoidSkirtJointOriginal : MonoBehaviour
    {
        public bool Saved;
        public float Stiffness, Drag, Gravity, Radius;

        public void Save(VRM10SpringBoneJoint j)
        {
            Stiffness = j.m_stiffnessForce;
            Drag = j.m_dragForce;
            Gravity = j.m_gravityPower;
            Radius = j.m_jointRadius;
            Saved = true;
        }
    }
}
