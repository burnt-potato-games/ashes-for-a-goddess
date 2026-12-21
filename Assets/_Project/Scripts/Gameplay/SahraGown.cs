// AI-assisted: Codex, 19.12.2026, support the intact leg mesh with pose-aware skirt skinning. Reviewer: pending.
// AI-assisted: Codex, 20.12.2026, restore stride-driven hem motion. Reviewer pending.
using System;
using Ashes.Player;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>Only the lower cloth gets new weights. The original leg, shoe and upper body triangles stay intact.</summary>
    [DefaultExecutionOrder(11200)]
    public sealed class SahraGown : MonoBehaviour
    {
        private const int Rows = 12;
        private readonly Transform[] _rings = new Transform[Rows + 1];
        private Transform _hips, _left, _right, _facing;
        private Mesh _copy;
        private float _length, _scale, _seat;
        private Quaternion _hipBind;
        private Characters.GownWalk _walk;
        private PlayerMovement _movement;
        private Vector3 _hem;
        private const float Swing = 0.095f;
        private const float Trail = 0.075f;

        private void OnEnable() => _hem = Vector3.zero;

        public static Vector3 HemOffset(float speed, float stride)
        {
            float run = Mathf.Clamp01(speed / MovementRules.RunSpeed);
            float step = Mathf.Clamp(stride / 0.26f, -1f, 1f);
            return run * new Vector3(Swing * step, 0.065f * step * step, -Trail);
        }

        private void Start()
        {
            var animator = GetComponent<Animator>();
            _walk = GetComponent<Characters.GownWalk>();
            _hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            _left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            _right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            _facing = GetComponentInParent<SahraOutfits>().transform;
            _movement = _facing.GetComponent<PlayerMovement>();
            foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>())
                if (skin.name.StartsWith("Body") && skin.sharedMesh != null && Fit(skin)) break;
        }

        private bool Fit(SkinnedMeshRenderer skin)
        {
            Mesh mesh = skin.sharedMesh;
            var bones = skin.bones;
            int hip = Array.IndexOf(bones, _hips);
            if (hip < 0) return false;
            var binds = mesh.bindposes;
            var vertices = mesh.vertices;
            var weights = mesh.boneWeights;
            var materials = skin.sharedMaterials;
            Vector3 waist = binds[hip].inverse.MultiplyPoint3x4(Vector3.zero) + Vector3.up * 0.045f;
            var cloth = new bool[vertices.Length];
            float bottom = waist.y;
            for (int s = 0; s < mesh.subMeshCount && s < materials.Length; s++)
            {
                if (materials[s] == null) continue;
                string name = materials[s].name.ToLowerInvariant();
                if (!name.Contains("tops") && !name.Contains("onepiece")) continue;
                foreach (int i in mesh.GetTriangles(s))
                {
                    if (vertices[i].y >= waist.y) continue;
                    var bone = bones[weights[i].boneIndex0];
                    if (bone == null || !(bone.name.Contains("Skirt") || bone.name.Contains("Leg") || bone == _hips)) continue;
                    cloth[i] = true;
                    bottom = Mathf.Min(bottom, vertices[i].y);
                }
            }
            _length = waist.y - bottom;
            if (_length < 0.6f) return false;
            int first = bones.Length;
            Array.Resize(ref bones, first + _rings.Length);
            Array.Resize(ref binds, bones.Length);
            _scale = skin.transform.lossyScale.y;
            _hipBind = binds[hip].rotation;
            for (int i = 0; i <= Rows; i++)
            {
                Transform ring = new GameObject("GownRow" + i).transform;
                ring.SetParent(transform, false);
                _rings[i] = bones[first + i] = ring;
                binds[first + i] = Matrix4x4.Translate(-waist + Vector3.up * (_length * i / Rows));
            }
            for (int i = 0; i < vertices.Length; i++)
            {
                if (!cloth[i]) continue;
                float row = Mathf.Clamp((waist.y - vertices[i].y) * Rows / _length, 0f, Rows);
                int j = Mathf.Min(Rows - 1, Mathf.FloorToInt(row));
                float blend = row - j;
                weights[i] = new BoneWeight { boneIndex0 = first + j, boneIndex1 = first + j + 1,
                    weight0 = 1f - blend, weight1 = blend };
            }
            _copy = Instantiate(mesh);
            _copy.bindposes = binds;
            _copy.boneWeights = weights;
            skin.bones = bones;
            skin.sharedMesh = _copy;
            _walk.FittedSkirt = true;
            return true;
        }

        private void LateUpdate()
        {
            if (_copy == null) return;
            _seat = Mathf.MoveTowards(_seat, _walk.enabled ? 0f : 1f, Time.deltaTime * 5f);
            Quaternion hips = _hips.rotation * _hipBind;
            Vector3 top = _hips.position + hips * Vector3.up * (0.045f * _scale);
            Quaternion axis = Quaternion.LookRotation(Vector3.ProjectOnPlane(hips * Vector3.forward, Vector3.up));
            Vector3 feet = (_left.position + _right.position) * 0.5f;
            float drop = Mathf.Clamp(top.y - Mathf.Min(_left.position.y, _right.position.y) + 0.145f, 0.55f, 1.18f * _scale);
            Vector3 sway = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(feet - top, Vector3.up), 0.18f);
            Vector3 knees = (_walk.LeftShin.position + _walk.RightShin.position) * 0.5f;
            Vector3 reach = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(knees - top, Vector3.up), 0.32f);
            // Opposite foot swings cancel in the midpoint. Keep their difference and let the hem lag.
            float stride = Vector3.Dot(_right.position - _left.position, _facing.forward);
            Vector3 target = HemOffset(_movement != null ? _movement.CurrentSpeed : 0f, stride);
            _hem = Vector3.Lerp(_hem, target, 1f - Mathf.Exp(-19f * Time.deltaTime));
            Vector3 motion = _facing.rotation * _hem;
            float run = Mathf.Clamp01(-_hem.z / Trail);
            for (int i = 0; i <= Rows; i++)
            {
                float t = (float)i / Rows;
                float lap = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.57f));
                float arc = Mathf.Sin(Mathf.PI * t);
                Vector3 standing = top - Vector3.up * (drop * t) + sway * (t * t * 0.7f) + reach * (arc * 0.68f);
                standing += motion * (t * t);
                Vector3 seated = top + _facing.forward * (0.37f * lap) -
                    Vector3.up * (0.08f * lap + Mathf.Max(0f, t - 0.47f) * 1.19f);
                Quaternion fold = Quaternion.AngleAxis(-24f * arc * _seat, _facing.right);
                Quaternion turn = Quaternion.Slerp(hips, axis, Mathf.Clamp01(t * 4f));
                // The upper cloth leads the hem. Lift the trailing side and turn the advancing panel forward.
                float free = t * t * (1f - _seat);
                float swing = Mathf.Lerp(target.x, _hem.x, t) / Swing * free;
                Quaternion ripple = Quaternion.AngleAxis(-21f * swing, Vector3.up)
                    * Quaternion.AngleAxis(-11f * swing, _facing.forward);
                _rings[i].SetPositionAndRotation(Vector3.Lerp(standing, seated, _seat), ripple * fold * turn);
                float width = 1f + (0.08f + 0.27f * _walk.PoseWeight) * arc - _seat * t * 0.43f;
                width += (0.22f * run + 0.12f * Mathf.Abs(swing)) * free;
                _rings[i].localScale = new Vector3(width, 1f, width);
            }
        }

        private void OnDestroy()
        {
            if (_copy != null) Destroy(_copy);
        }
    }
}
