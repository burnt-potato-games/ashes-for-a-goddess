// AI-assisted: Claude Code, 16.12.2026, a modest sit for skirt wearers (Merve 16.12): knees together and ankles close after the sit animation, and the shins hidden under a long gown while seated. Reviewed by Merve Özal.
using UnityEngine;

namespace Ashes.Characters
{
    /// <summary>Added by VRoidSeatSkirt while a skirt wearer sits; removed when she stands.</summary>
    [DefaultExecutionOrder(450)]
    public class SeatedKnees : MonoBehaviour
    {
        /// <summary>Distance kept between the knees and between the ankles (metres, centre to centre).</summary>
        public float KneeGap = 0.11f, AnkleGap = 0.09f;
        /// <summary>A long gown hides the shins and feet while seated (they would poke through its front).</summary>
        public bool HideShins;
        public const float Hidden = 0.001f;

        private Transform _hips, _lThigh, _rThigh, _lShin, _rShin, _lFoot, _rFoot;
        private Vector3 _lShinScale, _rShinScale;

        public static SeatedKnees On(Animator body, bool hideShins)
        {
            if (body == null || !body.isHuman) return null;
            SeatedKnees k = body.GetComponent<SeatedKnees>();
            if (k == null) k = body.gameObject.AddComponent<SeatedKnees>();
            k._hips = body.GetBoneTransform(HumanBodyBones.Hips);
            k._lThigh = body.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            k._rThigh = body.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            k._lShin = body.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            k._rShin = body.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            k._lFoot = body.GetBoneTransform(HumanBodyBones.LeftFoot);
            k._rFoot = body.GetBoneTransform(HumanBodyBones.RightFoot);
            if (k._hips == null || k._lThigh == null || k._rThigh == null || k._lShin == null || k._rShin == null) { Destroy(k); return null; }
            k.HideShins = hideShins;
            if (hideShins)
            {
                k._lShinScale = k._lShin.localScale;
                k._rShinScale = k._rShin.localScale;
                k._lShin.localScale = Vector3.one * Hidden;
                k._rShin.localScale = Vector3.one * Hidden;
            }
            return k;
        }

        public static void Off(Animator body)
        {
            if (body == null) return;
            SeatedKnees k = body.GetComponent<SeatedKnees>();
            if (k == null) return;
            if (k.HideShins)
            {
                k._lShin.localScale = k._lShinScale;
                k._rShin.localScale = k._rShinScale;
            }
            Destroy(k);
        }

        private void LateUpdate()
        {
            Vector3 side = _hips.right; // her left to right
            Vector3 mid = (_lThigh.position + _rThigh.position) * 0.5f;
            Together(_lThigh, _lShin, mid, side, -KneeGap * 0.5f);
            Together(_rThigh, _rShin, mid, side, KneeGap * 0.5f);
            if (HideShins || _lFoot == null || _rFoot == null) return;
            Together(_lShin, _lFoot, mid, side, -AnkleGap * 0.5f);
            Together(_rShin, _rFoot, mid, side, AnkleGap * 0.5f);
        }

        // Turns the bone so its child sits at `offset` from the body's middle along `side` (the length stays).
        private static void Together(Transform bone, Transform child, Vector3 mid, Vector3 side, float offset)
        {
            Vector3 to = child.position;
            float now = Vector3.Dot(to - mid, side);
            if (Mathf.Abs(now) <= Mathf.Abs(offset)) return; // already close enough
            Vector3 want = to + side * (offset - now);
            Vector3 a = to - bone.position, b = want - bone.position;
            b = b.normalized * a.magnitude;
            bone.rotation = Quaternion.FromToRotation(a, b) * bone.rotation;
        }
    }
}
