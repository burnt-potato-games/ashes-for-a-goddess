// AI-assisted: Claude Code, 08.12.2026, the door of Vashir's room (Merve's Vashir_Room_Door): swings open on its edge for whoever comes to it and shuts behind them. Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, Phase 19 Audio pass: sound cues here (murmur under NPC lines, click to go on, door creak and shut, lock turning). Reviewed by: pending.
using Ashes.Player;
using UnityEngine;

namespace Ashes.Gameplay
{
    /// <summary>Added in code by PalaceLife. The walk-through stays free while it is open.</summary>
    public class SwingDoor : MonoBehaviour
    {
        private const float Near = 4f, OpenAngle = 95f;

        private Collider[] _colliders;
        private Vector3 _edge, _middle, _shutAt;
        private Quaternion _shut;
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
            _edge = b.center - (wide ? new Vector3(b.extents.x, 0f, 0f) : new Vector3(0f, 0f, b.extents.z));
            _middle = new Vector3(b.center.x, b.min.y + 1f, b.center.z);
            _shutAt = transform.position;
            _shut = transform.rotation;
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
                _wanted = Close(_sahra) || Close(_king);
                foreach (Collider c in _colliders) if (c != null) c.enabled = !_wanted && _open < 0.05f;
            }
            float next = Mathf.MoveTowards(_open, _wanted ? 1f : 0f, Time.deltaTime / 1.1f);
            if (Mathf.Approximately(next, _open)) return;
            // Phase 19: the door creaks as it starts to open and thuds when it is shut again.
            if (_open <= 0f && next > 0f) Ashes.Audio.Sfx.At(Ashes.Audio.SoundIds.DoorOpen, transform.position + Vector3.up, 0.8f);
            else if (next <= 0f && _open > 0f) Ashes.Audio.Sfx.At(Ashes.Audio.SoundIds.DoorClose, transform.position + Vector3.up, 0.7f);
            _open = next;
            Quaternion swing = Quaternion.AngleAxis(Mathf.SmoothStep(0f, OpenAngle, _open), Vector3.up);
            transform.SetPositionAndRotation(_edge + swing * (_shutAt - _edge), swing * _shut);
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
