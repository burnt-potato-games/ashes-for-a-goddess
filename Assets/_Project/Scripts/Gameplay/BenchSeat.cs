// AI-assisted: Claude Code, 15.12.2026, Sahra and NPCs sit on the benches (Merve 14.12: "sahra and npcs can sit if they interact"; polish list D1). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, sitters sit near the bench's front edge (shins hang in front of it) and a long skirt rests on the seat (spring-bone colliders) instead of going through it (Merve 15.12 23:02). Reviewed by Merve Özal.
// AI-assisted: Claude Code, 16.12.2026, NPCs whose skirt ends at or above the knee no longer sit on benches (they stand); seated skirt wearers keep their knees together (VRoidSeatSkirt). Reviewed by Merve Özal.
// AI-assisted: Claude Code, 16.12.2026, a couch with a back is sat on at its cushion, half way up, not on top of its back (Merve 16.12: Vashir floated). Reviewed by Merve Özal.
using System.Collections.Generic;
using System.Linq;
using Ashes.Level;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>
    /// The benches of the level (PF_Bench_Stone, PF_Bench_Wood, P_Decor_Seat_Palace: in the Throne Hall, the halls, the
    /// Crimson Zenith) get an [E] "Sit". Sahra sits on the side she stands on and gets up with E or by walking. NPCs are
    /// seated in code (PalaceLife: two nobles in the Throne Hall, two in the Crimson Zenith). On the sitter while seated.
    /// </summary>
    public class BenchSeat : MonoBehaviour
    {
        public const string Prompt = "Sit";
        /// <summary>The sitting clip is made for a low seat: the hips this far above the bench top (like KingSeat).</summary>
        public const float HipsAbove = 0.06f;
        /// <summary>The hips sit this far in from the bench's front edge (Merve 15.12 23:02 "legs clip over benches"): the
        /// thighs reach past the edge and the shins hang down in front of it, not into it.</summary>
        public const float EdgeIn = 0.17f;
        /// <summary>Where the hips go, metres in front of the bench's middle line, for a bench this deep (half depth).</summary>
        public static float Forward(float halfDepth) => Mathf.Max(0f, halfDepth - EdgeIn);
        /// <summary>Two sitters on one bench keep this far apart.</summary>
        public const float Apart = 0.75f;

        private static readonly string[] Names = { "PF_Bench_", "P_Decor_Seat_Palace" };
        private static readonly List<Transform> Benches = new List<Transform>();
        private static readonly List<BenchSeat> Sitting = new List<BenchSeat>();

        /// <summary>A bench by its object's name (an instance keeps its prefab's name).</summary>
        public static bool IsBench(string objectName) => objectName != null && Names.Any(objectName.StartsWith);

        /// <summary>The side a sitter faces: +1 = the bench's forward, -1 = its back (Sahra: the side she stands on).</summary>
        public static int SideToward(Vector3 benchForward, Vector3 fromBench) => Vector3.Dot(benchForward, fromBench) >= 0f ? 1 : -1;

        /// <summary>Where along the bench (metres from its middle) someone sits, kept on the seat.</summary>
        public static float Along(float wanted, float halfLength) => Mathf.Clamp(wanted, -Mathf.Max(0f, halfLength - 0.35f), Mathf.Max(0f, halfLength - 0.35f));

        public Transform Bench { get; private set; }
        public bool IsSahra { get; private set; }

        private Vector3 _seat;
        private Quaternion _facing;
        private CharacterActs _acts;
        private Transform _hips;
        private Animator _body;
        private Vector3 _offset;
        private float _settledAt, _standAt;
        private Vector3 _last;
        private bool _placed;
        private PlayerMovement _move;
        private CharacterController _controller;
        private StepSmoothing _smoothing;
        private PlayerInputRouter _input;

        /// <summary>Puts a [E] "Sit" on every bench of the level (once; PalaceLife).</summary>
        public static void Build()
        {
            Benches.Clear();
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!IsBench(t.name) || t.GetComponentInChildren<Renderer>() == null || (t.parent != null && IsBench(t.parent.name))) continue;
                Benches.Add(t);
                Transform bench = t;
                StoryPoint point = StoryPoint.Make(Prompt, Top(bench), bench, who => SahraSits(bench));
                point.Height = 0.9f;
                point.When = () => Free(bench, SahraNear(bench));
            }
            Debug.Log("[Ashes Bench] " + Benches.Count + " benches to sit on");
        }

        /// <summary>The bench nearest to a point, or null.</summary>
        public static Transform Nearest(Vector3 at, float within)
        {
            Transform best = null;
            float bestDistance = within;
            foreach (Transform b in Benches)
            {
                if (b == null) continue;
                float d = Vector3.Distance(b.position, at);
                if (d < bestDistance) { best = b; bestDistance = d; }
            }
            return best;
        }

        /// <summary>Seats someone (an NPC) on a bench, facing a point (the fire) or the open side.</summary>
        public static BenchSeat Seat(GameObject who, Transform bench, Vector3? lookAt, float along = 0f)
        {
            if (who == null || bench == null) return null;
            if (Ashes.Characters.VRoidSeatSkirt.IsShortSkirt(who)) return null; // a skirt above the knee: stands instead (Merve 15.12)
            int side = lookAt.HasValue ? SideToward(bench.forward, lookAt.Value - bench.position) : OpenSide(bench);
            return Put(who, bench, side, along, false);
        }

        public static bool SahraSeated => Sitting.Any(s => s != null && s.IsSahra);

        private static void SahraSits(Transform bench)
        {
            PlayerMovement sahra = FindAnyObjectByType<PlayerMovement>();
            if (sahra == null || SahraSeated) return;
            Vector3 from = sahra.transform.position - bench.position;
            Put(sahra.gameObject, bench, SideToward(bench.forward, from), Vector3.Dot(from, bench.right), true);
        }

        private static BenchSeat Put(GameObject who, Transform bench, int side, float along, bool sahra)
        {
            BenchSeat seat = who.GetComponent<BenchSeat>();
            if (seat == null) seat = who.AddComponent<BenchSeat>();
            seat.Take(bench, side, along, sahra);
            return seat;
        }

        private void Take(Transform bench, int side, float along, bool sahra)
        {
            Bench = bench;
            IsSahra = sahra;
            Bounds b = Size(bench);
            float half = Mathf.Max(b.extents.x, b.extents.z);
            along = Along(along, half);
            // Not on someone else's lap: the free place on the bench nearest to the one wanted.
            foreach (BenchSeat other in Sitting)
                if (other != null && other != this && other.Bench == bench && Mathf.Abs(Vector3.Dot(other._seat - Top(bench), bench.right) - along) < Apart)
                    along = Along(Vector3.Dot(other._seat - Top(bench), bench.right) + (along >= Vector3.Dot(other._seat - Top(bench), bench.right) ? Apart : -Apart), half);
            Vector3 front = bench.forward * side;
            front.y = 0f;
            front.Normalize();
            _seat = Top(bench) + bench.right * along + front * Forward(HalfDepth(bench));
            _facing = Quaternion.LookRotation(front, Vector3.up);
            _settledAt = Time.time + 0.8f;
            _standAt = Time.time + 0.4f; // the E that sat her down is not the one that stands her up
            _placed = false;
            _hips = null;
            _acts = CharacterActs.On(gameObject);
            _acts.Seated = true;
            SkirtGuard(bench, true);
            if (!Sitting.Contains(this)) Sitting.Add(this);
            if (!sahra) { enabled = true; return; }
            _move = GetComponent<PlayerMovement>();
            _controller = GetComponent<CharacterController>();
            _smoothing = GetComponent<StepSmoothing>();
            _input = FindAnyObjectByType<PlayerInputRouter>();
            if (_move != null) _move.enabled = false;
            if (_controller != null) _controller.enabled = false;
            if (_smoothing != null) _smoothing.enabled = false;
            Animator body = GetComponentInChildren<Animator>();
            if (body != null) body.SetFloat("Speed", 0f);
            if (_input != null) _input.InteractPressed += OnInteract;
            enabled = true;
            ToastView.Show("E or walk to stand up.");
        }

        private void OnInteract()
        {
            if (Time.time >= _standAt) StandUp();
        }

        /// <summary>Gets up and steps out in front of the bench.</summary>
        public void StandUp() => Leave(true);

        // move = false: someone else just put her somewhere (a story step, nightfall): she stays where they put her.
        private void Leave(bool move)
        {
            if (Bench == null) return;
            Vector3 front = _facing * Vector3.forward;
            Vector3 stand = NPCSpawnPoint.FloorBelow(new Vector3(_seat.x, Bench.position.y + 0.5f, _seat.z) + front * 0.75f, transform);
            SkirtGuard(Bench, false);
            Bench = null;
            Sitting.Remove(this);
            if (_acts != null) _acts.Seated = false;
            if (_input != null) _input.InteractPressed -= OnInteract;
            if (IsSahra)
            {
                if (_smoothing != null) _smoothing.enabled = true;
                if (_move != null) _move.enabled = true;
                if (move) Teleport.To(transform, stand, _facing); // turns the controller back on
                if (_controller != null) _controller.enabled = true;
            }
            else if (move) transform.SetPositionAndRotation(stand, _facing);
            enabled = false;
        }

        private void OnDisable()
        {
            if (Bench != null) StandUp();
        }

        private void OnDestroy()
        {
            Sitting.Remove(this);
            if (_guard != null) Destroy(_guard);
            if (_input != null) _input.InteractPressed -= OnInteract;
        }

        private void LateUpdate()
        {
            if (Bench == null) { enabled = false; return; }
            // Moved by the story while seated (a teleport): she gets up there.
            if (_placed && Time.time > _settledAt && (transform.position - _last).sqrMagnitude > 0.25f) { Leave(false); return; }
            if (IsSahra)
            {
                bool free = _input != null && _input.Mode == InputMode.Exploration;
                if (free && Time.time >= _standAt && _input.Move.sqrMagnitude > 0.25f) { StandUp(); return; }
            }
            transform.rotation = _facing;
            if (_hips == null || !_hips.gameObject.activeInHierarchy)
            {
                Animator body = GetComponentInChildren<Animator>();
                if (body != null && body.isHuman) { body.cullingMode = AnimatorCullingMode.AlwaysAnimate; _body = body; _hips = body.GetBoneTransform(HumanBodyBones.Hips); }
            }
            // Follows the pose: at once while sitting down, slowly after (or the sitter would breathe up and down with it).
            if (_hips != null)
            {
                Vector3 now = _hips.position - transform.position;
                _offset = Time.time < _settledAt || (now - _offset).sqrMagnitude > 0.01f ? now : Vector3.Lerp(_offset, now, Time.deltaTime);
            }
            transform.position = _seat + Vector3.up * HipsAbove - _offset;
            _last = transform.position;
            _placed = true;
            if (_body == null) return;
            // The same corrections as the king on his throne (KingSeat): thighs along the seat, shins down, sitting up.
            Leg(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, -1f);
            Leg(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 1f);
            if (Time.time > _settledAt) Upright();
        }

        private void Leg(HumanBodyBones thigh, HumanBodyBones shin, HumanBodyBones ankle, float side)
        {
            Transform hip = _body.GetBoneTransform(thigh), knee = _body.GetBoneTransform(shin), foot = _body.GetBoneTransform(ankle);
            if (hip == null || knee == null || foot == null) return;
            Quaternion flat = foot.rotation;
            hip.rotation = Quaternion.FromToRotation(knee.position - hip.position, transform.forward + transform.right * (side * 0.2f) - Vector3.up * 0.1f) * hip.rotation;
            knee.rotation = Quaternion.FromToRotation(foot.position - knee.position, transform.forward * 0.1f - Vector3.up) * knee.rotation;
            foot.rotation = flat;
        }

        private void Upright()
        {
            Transform spine = _body.GetBoneTransform(HumanBodyBones.Spine), neck = _body.GetBoneTransform(HumanBodyBones.Neck), head = _body.GetBoneTransform(HumanBodyBones.Head);
            if (spine == null || neck == null || head == null) return;
            spine.rotation = Quaternion.FromToRotation(neck.position - spine.position, Vector3.up - transform.forward * 0.05f) * spine.rotation;
            neck.rotation = Quaternion.Slerp(neck.rotation, transform.rotation, 0.9f);
            head.rotation = Quaternion.Slerp(head.rotation, transform.rotation, 0.9f);
        }

        // ------------------------------------------------------------------ the bench's shape
        private static Bounds Size(Transform bench)
        {
            Renderer[] parts = bench.GetComponentsInChildren<Renderer>();
            Bounds b = parts[0].bounds;
            foreach (Renderer r in parts) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>The middle of the bench's top (its own shape, not the world box, which is wider on a turned bench).</summary>
        private static Vector3 Top(Transform bench)
        {
            Bounds b = Size(bench);
            Vector3 middle = bench.TransformPoint(Local(bench).center);
            // A couch with a back (P_Decor_Seat_Palace, one box to the top of its back): the cushion is about half way up,
            // not on top of the back (Merve 16.12: "vashir floats").
            float height = b.size.y;
            float top = height > WithBack ? b.min.y + height * CushionOfBack : b.max.y;
            return new Vector3(middle.x, top, middle.z);
        }

        /// <summary>A seat taller than this has a back; its cushion is this share of the way up.</summary>
        public const float WithBack = 0.75f, CushionOfBack = 0.5f;

        // The bench's shape in its own axes (x along, z front to back). From its colliders and unbatched meshes: a mesh
        // that is part of the static batch only knows the whole batch's box.
        private static Bounds Local(Transform bench)
        {
            bool any = false;
            var local = new Bounds();
            void Add(Transform part, Bounds m)
            {
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = m.center + Vector3.Scale(m.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = bench.InverseTransformPoint(part.TransformPoint(corner));
                    if (!any) { local = new Bounds(p, Vector3.zero); any = true; } else local.Encapsulate(p);
                }
            }
            foreach (Collider c in bench.GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger) continue;
                if (c is BoxCollider box) Add(c.transform, new Bounds(box.center, box.size));
                else if (c is MeshCollider mc && mc.sharedMesh != null) Add(c.transform, mc.sharedMesh.bounds);
            }
            if (!any)
                foreach (MeshFilter f in bench.GetComponentsInChildren<MeshFilter>())
                {
                    MeshRenderer r = f.GetComponent<MeshRenderer>();
                    if (f.sharedMesh != null && (r == null || !r.isPartOfStaticBatch)) Add(f.transform, f.sharedMesh.bounds);
                }
            if (!any)
            {
                Bounds w = Size(bench);
                local = new Bounds(bench.InverseTransformPoint(w.center), new Vector3(w.size.x, w.size.y, Mathf.Min(w.size.x, w.size.z)));
            }
            return local;
        }

        // Half the bench's depth (front to back) in metres.
        private static float HalfDepth(Transform bench) => Local(bench).extents.z * Mathf.Abs(bench.lossyScale.z);

        // A long skirt rests on the seat and falls over its front edge instead of through it (VRoidSeatSkirt).
        private GameObject _guard;

        private void SkirtGuard(Transform bench, bool on)
        {
            Ashes.Characters.VRoidSeatSkirt.Off(gameObject, _guard);
            _guard = null;
            if (!on || bench == null) return;
            Bounds local = Local(bench);
            _guard = Ashes.Characters.VRoidSeatSkirt.On(gameObject, Top(bench), Quaternion.LookRotation(bench.forward, Vector3.up), local.extents.x * Mathf.Abs(bench.lossyScale.x), HalfDepth(bench));
        }

        // The side with room in front of it (a wall or a table on the other).
        private static int OpenSide(Transform bench)
        {
            Vector3 from = Top(bench) + Vector3.up * 0.3f;
            bool forward = !Physics.Raycast(from + bench.forward * 0.4f, bench.forward, 1.2f, ~0, QueryTriggerInteraction.Ignore);
            bool back = !Physics.Raycast(from - bench.forward * 0.4f, -bench.forward, 1.2f, ~0, QueryTriggerInteraction.Ignore);
            return forward || !back ? 1 : -1;
        }

        private static float SahraNear(Transform bench)
        {
            PlayerMovement sahra = FindAnyObjectByType<PlayerMovement>();
            return sahra != null ? Vector3.Dot(sahra.transform.position - bench.position, bench.right) : 0f;
        }

        // Room for Sahra on this bench (nobody already sits where she would).
        private static bool Free(Transform bench, float along)
        {
            if (SahraSeated) return false;
            Bounds b = Size(bench);
            float half = Mathf.Max(b.extents.x, b.extents.z);
            int taken = Sitting.Count(s => s != null && s.Bench == bench);
            return taken == 0 || half * 2f >= (taken + 1) * Apart;
        }
    }
}
