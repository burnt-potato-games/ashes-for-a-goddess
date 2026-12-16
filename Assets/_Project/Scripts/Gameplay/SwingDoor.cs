// AI-assisted: Claude Code, 08.12.2026, the door of Vashir's room (Merve's Vashir_Room_Door): swings open on its edge for whoever comes to it and shuts behind them. Reviewed by: pending.
// AI-assisted: Claude Code, 14.12.2026, stays shut for Sahra until the king sends for her. Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, Phase 19 Audio pass: sound cues here (murmur under NPC lines, click to go on, door creak and shut, lock turning). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, opens on every Chapter 3 and 6 night and never shuts Sahra in (Merve 14.12: "in chapter 3 the door did not open"). Reviewed by: pending.
// AI-assisted: Claude Code, 16.12.2026, on the Chapter 3 night the door opens once Nura has brought the king's summons (Merve 16.12). Reviewed by Merve Özal.
// AI-assisted: Claude Code, 16.12.2026, on the Chapter 3 night the door stays shut until the king sits in his chamber (Merve 16.12). Reviewed by Merve Özal.
using System.Linq;
using Ashes.Core;
using Ashes.Player;
using Ashes.UI;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>Added in code by PalaceLife. The walk-through stays free while it is open.</summary>
    public class SwingDoor : MonoBehaviour
    {
        /// <summary>Shown when Sahra tries the door on a night or day that is not hers.</summary>
        public const string SealedLine = "The King's Chamber is sealed. No dancer enters unless the king sends for her.";

        private Ashes.Level.RestrictedZone _zone;
        private ClueTrigger _passage;
        private bool _refused;
        private const float Near = 5f, OpenAngle = 95f;

        private Collider[] _colliders;
        private Vector3 _middle;
        private Transform _sahra, _king;
        private float _open, _checkAt;
        private bool _wanted;

        private void Start()
        {
            _colliders = GetComponentsInChildren<Collider>();
            Bounds b = new Bounds(transform.position, Vector3.zero);
            bool first = true;
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (first) b = r.bounds; else b.Encapsulate(r.bounds);
                first = false;
            }
            bool wide = b.extents.x >= b.extents.z;
            _middle = new Vector3(b.center.x, b.min.y + 1f, b.center.z);
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                Bounds leaf = r.bounds;
                Vector3 along = wide ? Vector3.right : Vector3.forward;
                float side = Vector3.Dot(leaf.center - b.center, along) >= 0f ? 1f : -1f;
                Vector3 hinge = leaf.center + along * (side * Vector3.Dot(leaf.extents, along));
                _leaves.Add(new Leaf { T = r.transform, At = r.transform.position, Turn = r.transform.rotation, Hinge = hinge, Way = -side });
            }
            foreach (Ashes.Level.RestrictedZone z in FindObjectsByType<Ashes.Level.RestrictedZone>(FindObjectsSortMode.None)) if (z.Room == Ashes.Core.RoomId.KingsChamber) _zone = z;
            foreach (ClueTrigger t in FindObjectsByType<ClueTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t.name.Contains("Passage")) _passage = t;
            StoryPoint handle = StoryPoint.Make("Sealed", _middle, null, _ =>
            {
                Ashes.Audio.Sfx.At(Ashes.Audio.SoundIds.DoorLocked, _middle, 0.8f);
                ToastView.Show(SealedLine);
            });
            handle.Height = 0.6f;
            handle.When = () => !_wanted && _open <= 0f && !Allowed();
        }

        private void Update()
        {
            if (Time.time >= _checkAt)
            {
                _checkAt = Time.time + 0.2f;
                if (_sahra == null)
                {
                    PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
                    if (player != null) _sahra = player.transform;
                }
                if (_king == null)
                    foreach (TalkableNPC npc in FindObjectsByType<TalkableNPC>(FindObjectsSortMode.None)) if (npc.CharacterId == "Vashir") _king = npc.transform;
                _wanted = (Close(_sahra) && Allowed()) || Close(_king);
                foreach (Collider c in _colliders) if (c != null) c.enabled = !_wanted && _open < 0.05f;
            }
            float next = Mathf.MoveTowards(_open, _wanted ? 1f : 0f, Time.deltaTime / 1.1f);
            if (Mathf.Approximately(next, _open)) return;
            // Phase 19: the door creaks as it starts to open and thuds when it is shut again.
            if (_open <= 0f && next > 0f) Ashes.Audio.Sfx.At(Ashes.Audio.SoundIds.DoorOpen, transform.position + Vector3.up, 0.8f);
            else if (next <= 0f && _open > 0f) Ashes.Audio.Sfx.At(Ashes.Audio.SoundIds.DoorClose, transform.position + Vector3.up, 0.7f);
            _open = next;
            float angle = Mathf.SmoothStep(0f, OpenAngle, _open);
            foreach (Leaf leaf in _leaves)
            {
                Quaternion swing = Quaternion.AngleAxis(angle * leaf.Way, Vector3.up);
                leaf.T.SetPositionAndRotation(leaf.Hinge + swing * (leaf.At - leaf.Hinge), swing * leaf.Turn);
            }
        }

        // A panel with the edge it hangs on; a double door opens like one, left and right (Merve 14.12).
        private struct Leaf
        {
            public Transform T;
            public Vector3 At, Hinge;
            public Quaternion Turn;
            public float Way;
        }

        private readonly System.Collections.Generic.List<Leaf> _leaves = new System.Collections.Generic.List<Leaf>();

        // Merve 14.12: nobody walks in on the king. Open while she is sent for (the zone's rule), to let her out again, and in
        // Chapter 6 by day as long as the servants' passage clue still lies inside the room.
        private bool Allowed()
        {
            if (_zone == null || _zone.SahraInside) return true;
            GameManager game = GameManager.Instance;
            // Chapter 3 night (Merve 16.12): shut until Nura has brought the summons and the king waits on his couch, even where
            // the zone's own rule opens the chamber for the whole night.
            bool chapter3Night = game != null && game.Flow.IsRunning && game.Flow.Chapter == 3 && game.Flow.Phase == DayPhase.Night;
            bool onChamberSide = _sahra != null && _sahra.position.z < _middle.z - 0.5f && Mathf.Abs(_sahra.position.x - _middle.x) < 3f;
            if (chapter3Night && !onChamberSide && !(game.HasFlag(QuestRules.KingSummons) && PalaceLife.KingInHisChamber)) return false;
            if (_zone.IsOpen) return true;
            if (game == null || !game.Flow.IsRunning) return true;
            // The king sends for her on the Chapter 3 and 6 nights, also when the zone missed the change (Merve 14.12: "the door did not open").
            // Chapter 3: only once Nura has brought the summons after the audience (Merve 16.12).
            bool sentFor = game.Flow.Chapter == 6 || game.Flow.Phase == DayPhase.KeyScene || (game.HasFlag(QuestRules.KingSummons) && PalaceLife.KingInHisChamber); // and he waits inside already (Merve 16.12)
            if ((game.Flow.Chapter == 3 || game.Flow.Chapter == 6) && (game.Flow.Phase == DayPhase.Night || game.Flow.Phase == DayPhase.KeyScene) && sentFor) return true;
            // Already on the chamber side: never shut in.
            if (_sahra != null && _sahra.position.z < _middle.z - 0.5f && Mathf.Abs(_sahra.position.x - _middle.x) < 3f) return true;
            if (game.Flow.Chapter == StealthRules.GhostChapter) return true; // the dead need no leave
            return _passage != null && game.Flow.Chapter == 6 && !game.Journal.FoundIds.Contains("ch6_passage_unlocked")
                   && _zone.GetComponent<Collider>().bounds.Contains(_passage.GetComponent<Collider>().bounds.center);
        }

        private bool Close(Transform who)
        {
            if (who == null || !who.gameObject.activeInHierarchy) return false;
            Vector3 d = who.position - _middle;
            if (Mathf.Abs(d.y) > 4f) return false;
            d.y = 0f;
            return d.magnitude < Near;
        }
    }
}
