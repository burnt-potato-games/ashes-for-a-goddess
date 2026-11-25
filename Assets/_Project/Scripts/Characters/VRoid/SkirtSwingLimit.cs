// AI-assisted: Claude Code, 25.11.2026, keeps the long dress swinging on its springs but stops it flying up (Merve 25.11: "add back skirt animation, we cut the legs anyway"; at run speed the springs threw the panels up to her hips). Reviewed by: pending.
using UnityEngine;

namespace Ashes.Characters
{
    /// <summary>
    /// Runs after the VRM spring bones (they run at 11000): each skirt joint may turn at most MaxDegrees away from its
    /// rest pose relative to its parent, so the cloth still sways but never flares out.
    /// </summary>
    [DefaultExecutionOrder(11100)]
    public class SkirtSwingLimit : MonoBehaviour
    {
        public Transform[] Joints = new Transform[0];
        [Range(0f, 90f)] public float MaxDegrees = 12f;

        private Quaternion[] _rest;

        private void Start()
        {
            _rest = new Quaternion[Joints.Length];
            for (int i = 0; i < Joints.Length; i++) if (Joints[i] != null) _rest[i] = Joints[i].localRotation;
        }

        private void LateUpdate()
        {
            for (int i = 0; i < Joints.Length; i++)
            {
                Transform joint = Joints[i];
                if (joint == null) continue;
                Quaternion delta = Quaternion.Inverse(_rest[i]) * joint.localRotation;
                joint.localRotation = _rest[i] * GownRules.Limit(delta, MaxDegrees);
            }
        }
    }
}
