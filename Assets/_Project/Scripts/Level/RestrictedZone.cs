// AI-assisted: Claude Code, 22.11.2026, restricted room trigger (the King's Chamber) for the guards' Suspicion (Phase 8; used by SuspicionMeter in Phase 10). Reviewed by: pending.
using System;
using Ashes.Core;
using Ashes.Player;
using UnityEngine;

namespace Ashes.Level
{
    /// <summary>
    /// P_RestrictedZone: a trigger box over a room Sahra may not be in (the King's Chamber, Rose red in the
    /// editor). While she is inside and the zone is closed, guards who see her add +20 Suspicion per second
    /// (Phase 10). The zone is open in the chapters and phases where Sahra is invited (Chapter 3 private
    /// dance, Chapter 6) or when the game opens it (Favor 60).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class RestrictedZone : MonoBehaviour
    {
        [SerializeField] private RoomId _room = RoomId.KingsChamber;

        [Tooltip("Chapters in which Sahra is invited, e.g. 3 and 6 (only in the phases below).")]
        [SerializeField] private int[] _openInChapters = { 3, 6 };

        [SerializeField] private DayPhaseMask _openInPhases = DayPhaseMask.Night | DayPhaseMask.KeyScene;

        private int _inside;

        public RoomId Room => _room;

        /// <summary>True while the zone does not count (Sahra is invited).</summary>
        public bool IsOpen { get; private set; }

        /// <summary>True while Sahra is in the zone.</summary>
        public bool SahraInside => _inside > 0;

        /// <summary>True while Sahra is inside and not allowed to be: guards treat her as trespassing.</summary>
        public bool SahraTrespassing => SahraInside && !IsOpen;

        /// <summary>Sahra entered or left a closed zone (zone, inside).</summary>
        public static event Action<RestrictedZone, bool> TrespassChanged;

        /// <summary>DayNightManager sets this at each chapter start and phase change.</summary>
        public void Apply(int chapter, DayPhase phase)
        {
            bool open = Array.IndexOf(_openInChapters ?? new int[0], chapter) >= 0 && _openInPhases.Includes(phase);
            SetOpen(open);
        }

        /// <summary>Opens or closes the zone from code (e.g. Favor 60 reached).</summary>
        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            bool wasTrespassing = SahraTrespassing;
            IsOpen = open;
            if (wasTrespassing != SahraTrespassing) TrespassChanged?.Invoke(this, SahraTrespassing);
        }

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerMovement>() == null) return;
            _inside++;
            if (_inside == 1 && !IsOpen) TrespassChanged?.Invoke(this, true);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<PlayerMovement>() == null || _inside == 0) return;
            _inside--;
            if (_inside == 0 && !IsOpen) TrespassChanged?.Invoke(this, false);
        }

        private void OnDisable()
        {
            if (SahraTrespassing) TrespassChanged?.Invoke(this, false);
            _inside = 0;
        }

        private void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.78f, 0.25f, 0.33f, 0.25f); // Rose red
            Gizmos.DrawCube(box.center, box.size);
        }
    }
}
