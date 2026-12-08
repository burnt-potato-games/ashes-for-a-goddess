// AI-assisted: Claude Code, 08.12.2026, Vashir sits on his throne (Merve 08.12), also while he talks. Reviewed by: pending.
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>Added in code to Vashir. Whenever he is put by the Throne Hall's throne he sits down on it; anywhere else he stands.</summary>
    [DefaultExecutionOrder(200)]
    public class KingSeat : MonoBehaviour
    {
        // The top of PF_Throne's seat cushion, from the model (make_throne.py): 0.8 m up, the sitter a little forward of the middle.
        private const float SeatHeight = 0.8f, SeatForward = 0.16f;
        // Merve 08.12 "king looks inside the throne": his hips this far above the cushion, and a little bigger while he sits (the throne is made for a giant).
        private const float HipsAbove = 0.15f, SeatedSize = 1.12f;
        private const float Near = 3f;

        /// <summary>He is on his feet (his walk through the balcony and his room).</summary>
        public bool Away;

        public Transform Throne => _throne;

        private Transform _throne;
        private CharacterActs _acts;
        private Transform _hips;
        private Animator _body;
        private Vector3 _offset;
        private float _settledAt;
        private bool _sitting;
        private Vector3 _size;

        public static void On(GameObject king)
        {
            if (king.GetComponent<KingSeat>() == null) king.AddComponent<KingSeat>();
        }

        private void Start() => _acts = CharacterActs.On(gameObject);

        private void OnDisable() => Sit(false);

        private void Sit(bool sit)
        {
            if (_sitting == sit) return;
            _sitting = sit;
            if (_size == Vector3.zero) _size = transform.localScale;
            transform.localScale = sit ? _size * SeatedSize : _size;
            if (_acts != null) _acts.Seated = sit;
            _settledAt = Time.time + 0.8f;
            _offset = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (_throne == null) _throne = Find();
            Sit(_throne != null && !Away && !NpcWalk.Walking.Contains(gameObject) && Vector3.Distance(Flat(transform.position), Flat(_throne.position)) < Near && Mathf.Abs(transform.position.y - _throne.position.y) < 3f);
            if (!_sitting) return;
            Vector3 seat = _throne.position + Vector3.up * (SeatHeight * _throne.lossyScale.y) + _throne.forward * (SeatForward * _throne.lossyScale.z);
            transform.rotation = Quaternion.Euler(0f, _throne.eulerAngles.y, 0f);
            if (_hips == null)
            {
                Animator body = GetComponentInChildren<Animator>();
                if (body != null) body.cullingMode = AnimatorCullingMode.AlwaysAnimate; // already seated when he comes into view
                if (body != null && body.isHuman) { _body = body; _hips = body.GetBoneTransform(HumanBodyBones.Hips); }
            }
            // Follows the pose: at once while he sits down, slowly after (or he would breathe up and down with it).
            if (_hips != null)
            {
                Vector3 now = _hips.position - transform.position;
                _offset = Time.time < _settledAt || (now - _offset).sqrMagnitude > 0.01f ? now : Vector3.Lerp(_offset, now, Time.deltaTime);
            }
            transform.position = seat + Vector3.up * HipsAbove - _offset;
            if (_body == null) return;
            Leg(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, -1f);
            Leg(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 1f);
            if (Time.time > _settledAt) Upright();
        }

        // The pose is for a low bench: its thighs slope down into the cushion. Thighs along the cushion, shins down in front of it.
        private void Leg(HumanBodyBones thigh, HumanBodyBones shin, HumanBodyBones ankle, float side)
        {
            Transform hip = _body.GetBoneTransform(thigh), knee = _body.GetBoneTransform(shin), foot = _body.GetBoneTransform(ankle);
            if (hip == null || knee == null || foot == null) return;
            Quaternion flat = foot.rotation;
            hip.rotation = Quaternion.FromToRotation(knee.position - hip.position, transform.forward + transform.right * (side * 0.2f) - Vector3.up * 0.1f) * hip.rotation;
            knee.rotation = Quaternion.FromToRotation(foot.position - knee.position, transform.forward * 0.1f - Vector3.up) * knee.rotation;
            foot.rotation = flat;
        }

        // The pack's sitting pose hangs forward; a king sits up and looks down the hall.
        private void Upright()
        {
            Transform spine = _body.GetBoneTransform(HumanBodyBones.Spine), neck = _body.GetBoneTransform(HumanBodyBones.Neck), head = _body.GetBoneTransform(HumanBodyBones.Head);
            if (spine == null || neck == null || head == null) return;
            spine.rotation = Quaternion.FromToRotation(neck.position - spine.position, Vector3.up - transform.forward * 0.12f) * spine.rotation;
            neck.rotation = Quaternion.Slerp(neck.rotation, transform.rotation, 0.9f); // VRM bones rest unturned
            head.rotation = Quaternion.Slerp(head.rotation, transform.rotation * Quaternion.Euler(4f, 0f, 0f), 0.9f);
        }

        private Transform Find()
        {
            Transform best = null;
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name.StartsWith("PF_Throne_A") && (t.parent == null || !t.parent.name.StartsWith("PF_Throne_A"))
                    && (best == null || t.lossyScale.y > best.lossyScale.y)) best = t; // the hall's is the big one
            if (best == null) enabled = false;
            return best;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
