// AI-assisted: Claude Code, 15.12.2026, a pair of tall doors seals the Crimson Zenith at the top of its stairs: open by day for prayer, shut at night, open for the festival (polish list C4). Reviewed by: pending.
using System.Collections;
using System.Collections.Generic;
using Ashes.Core;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>
    /// Merve 14.12 "crimson zenith was not actually sealed though... should we seal it? add some doors to the entrance?".
    /// Built in code by PalaceLife from Resources/Decor/PF_Zenith_Doors (a copy of the gate doors), so the scene stays as
    /// Merve left it. The leaves stand where the stair corridor goes under the cliff and swing inward on their outer edges.
    /// They never shut while Sahra is inside.
    /// </summary>
    public class ZenithDoors : MonoBehaviour
    {
        public const string PrefabPath = "Decor/PF_Zenith_Doors";
        /// <summary>Metres along the aisle from OutsideNobles' Zenith point: where the corridor goes under the cliff.</summary>
        public const float Along = -9.2f;
        /// <summary>The corridor's middle is this far to the right of the aisle line (walls at 6.82 m and 6.68 m).</summary>
        public const float Right = -0.07f;
        public const float Width = 13.5f, Height = 16.5f;
        public const float OpenAngle = 82f, SwingSeconds = 2.4f;

        private struct Leaf
        {
            public Transform T;
            public Vector3 At, Hinge;
            public Quaternion Turn;
            public float Way;
        }

        private readonly List<Leaf> _leaves = new List<Leaf>();
        private Collider[] _colliders;
        private Transform _sahra;
        private float _open;
        private bool _wanted;

        /// <summary>The doors, or null when the prefab is missing.</summary>
        public static ZenithDoors Build()
        {
            GameObject prefab = Resources.Load<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[Ashes Zenith] Resources/" + PrefabPath + " is missing: the Crimson Zenith has no doors.");
                return null;
            }
            Quaternion facing = Quaternion.Euler(0f, OutsideNobles.AisleYaw, 0f);
            Vector3 at = OutsideNobles.InZenith(Along, Right);
            if (Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out RaycastHit floor, 6f, ~0, QueryTriggerInteraction.Ignore)) at.y = floor.point.y;
            GameObject doors = Instantiate(prefab, at, facing);
            doors.name = "P_Zenith_Doors";
            Bounds b = LocalBounds(doors.transform);
            doors.transform.localScale = new Vector3(Width / Mathf.Max(0.01f, b.size.x), Height / Mathf.Max(0.01f, b.size.y), 2f);
            return doors.AddComponent<ZenithDoors>();
        }

        /// <summary>Open by day for prayer, shut at night, open for the festival (Chapter 7).</summary>
        public static bool OpenNow(int chapter, DayPhase phase) => PalaceMapView.ZenithOpenByRule(chapter, phase);

        /// <summary>True when the doors may shut: Sahra is not between them and the fire.</summary>
        public static bool MayShut(float sahraAlong) => sahraAlong < Along + 0.6f;

        // The renderers' bounds in the doors' own space, before any scaling.
        private static Bounds LocalBounds(Transform root)
        {
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            bool first = true;
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>())
            {
                if (f.sharedMesh == null) continue;
                Bounds m = f.sharedMesh.bounds;
                foreach (Vector3 corner in Corners(m))
                {
                    Vector3 p = root.InverseTransformPoint(f.transform.TransformPoint(corner));
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }

        private static IEnumerable<Vector3> Corners(Bounds m)
        {
            for (int i = 0; i < 8; i++)
                yield return new Vector3((i & 1) == 0 ? m.min.x : m.max.x, (i & 2) == 0 ? m.min.y : m.max.y, (i & 4) == 0 ? m.min.z : m.max.z);
        }

        private IEnumerator Start()
        {
            _colliders = GetComponentsInChildren<Collider>();
            foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>())
            {
                // Each leaf turns on its outer edge, inward (toward the fire).
                Vector3 local = transform.InverseTransformPoint(r.bounds.center);
                float side = local.x >= 0f ? 1f : -1f;
                Vector3 hinge = transform.TransformPoint(new Vector3(side * LocalBounds(transform).extents.x, 0f, 0f));
                hinge.y = transform.position.y;
                _leaves.Add(new Leaf { T = r.transform, At = r.transform.position, Turn = r.transform.rotation, Hinge = hinge, Way = side });
            }
            Vector3 middle = transform.position + Vector3.up * 1.2f - transform.forward * 0.6f;
            StoryPoint handle = StoryPoint.Make("Sealed", middle, null, _ =>
            {
                Ashes.Audio.Sfx.At(Ashes.Audio.SoundIds.DoorLocked, middle, 0.8f);
                ToastView.Show(PalaceMapView.ZenithShutLine);
            });
            handle.Height = 0.6f;
            handle.When = () => !_wanted && _open <= 0f;

            while (GameManager.Instance == null) yield return null;
            GameManager game = GameManager.Instance;
            _open = Wanted(game) ? 1f : 0f; // the first look: no swing, no sound
            _wanted = _open > 0f;
            Pose(_open);
            var wait = new WaitForSeconds(0.5f);
            while (true)
            {
                bool wanted = Wanted(game);
                if (wanted != _wanted)
                {
                    _wanted = wanted;
                    yield return Swing(wanted ? 1f : 0f);
                }
                yield return wait;
            }
        }

        private bool Wanted(GameManager game)
        {
            if (game == null || game.Flow == null || !game.Flow.IsRunning) return true;
            if (OpenNow(game.Flow.Chapter, game.Flow.Phase)) return true;
            if (_sahra == null)
            {
                PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
                if (player != null) _sahra = player.transform;
            }
            // Never shut her in: they wait until she has walked out.
            return _sahra != null && !MayShut(AlongOf(_sahra.position));
        }

        private float AlongOf(Vector3 p) => Vector3.Dot(p - OutsideNobles.InZenith(0f, 0f), transform.forward);

        private IEnumerator Swing(float to)
        {
            if (to > _open) Ashes.Audio.Sfx.At(Ashes.Audio.SoundIds.DoorOpen, transform.position + Vector3.up * 1.5f, 1f);
            foreach (Collider c in _colliders) if (c != null) c.enabled = false;
            while (!Mathf.Approximately(_open, to))
            {
                _open = Mathf.MoveTowards(_open, to, Time.deltaTime / SwingSeconds);
                Pose(_open);
                yield return null;
            }
            if (to <= 0f) Ashes.Audio.Sfx.At(Ashes.Audio.SoundIds.DoorClose, transform.position + Vector3.up * 1.5f, 1f);
            foreach (Collider c in _colliders) if (c != null) c.enabled = to <= 0f;
        }

        private void Pose(float open)
        {
            float eased = Mathf.SmoothStep(0f, 1f, open);
            foreach (Leaf leaf in _leaves)
            {
                if (leaf.T == null) continue;
                Quaternion turn = Quaternion.AngleAxis(leaf.Way * OpenAngle * eased, Vector3.up);
                leaf.T.SetPositionAndRotation(leaf.Hinge + turn * (leaf.At - leaf.Hinge), turn * leaf.Turn);
            }
            if (Mathf.Approximately(open, 1f) || open <= 0f)
                foreach (Collider c in _colliders) if (c != null) c.enabled = open <= 0f;
        }
    }
}
