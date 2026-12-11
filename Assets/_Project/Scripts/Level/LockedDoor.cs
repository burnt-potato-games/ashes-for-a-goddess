// AI-assisted: Claude Code, 22.11.2026, a door that stays shut until its chapter (the City Gate) (Phase 8). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, Phase 19 Audio pass: sound cues here (murmur under NPC lines, click to go on, door creak and shut, lock turning). Reviewed by: pending.
using System;
using Ashes.Core;
using Ashes.Player;
using UnityEngine;

namespace Ashes.Level
{
    /// <summary>
    /// A shut door Sahra cannot pass (the City Gate; the King's Chamber's main doors). The blocker collider
    /// stops her; E shows "Locked". It opens from a chapter on (0 = never by itself) or when Unlock is called;
    /// opening turns the hinged leaves (the decor doors have them) and turns the blocker off.
    /// </summary>
    public class LockedDoor : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _lockedText = "Locked";

        [Tooltip("Chapter from which the door is open (0 = stays locked until Unlock is called).")]
        [SerializeField, Range(0, 7)] private int _openFromChapter;

        [Tooltip("Collider that blocks the doorway while locked.")]
        [SerializeField] private Collider _blocker;

        [Tooltip("Door leaves that swing open (around their own pivot).")]
        [SerializeField] private Transform[] _leaves = new Transform[0];

        [SerializeField] private float _openAngle = 95f;
        [SerializeField] private float _promptHeight = 2f;

        private Quaternion[] _closedRotations;
        private bool _unlockedByCode;

        public bool IsLocked { get; private set; } = true;

        /// <summary>Sahra tried the locked door (for a toast or a sound).</summary>
        public event Action<LockedDoor> TriedLocked;

        public Vector3 PromptPosition => transform.position + Vector3.up * _promptHeight;

        private void Awake()
        {
            _closedRotations = new Quaternion[_leaves.Length];
            for (int i = 0; i < _leaves.Length; i++)
            {
                if (_leaves[i] != null) _closedRotations[i] = _leaves[i].localRotation;
            }
        }

        public void Apply(int chapter)
        {
            SetLocked(!_unlockedByCode && !(_openFromChapter > 0 && chapter >= _openFromChapter));
        }

        public void Unlock()
        {
            bool wasLocked = IsLocked;
            _unlockedByCode = true;
            SetLocked(false);
            // Phase 19: the lock turns (a gate gets the gate's own sound).
            if (wasLocked && Application.isPlaying)
                Ashes.Audio.Sfx.At(name.ToLowerInvariant().Contains("gate") ? Ashes.Audio.SoundIds.GateUnlockOpen : Ashes.Audio.SoundIds.DoorUnlockOpen,
                    transform.position + Vector3.up, 0.9f);
        }

        public void Lock()
        {
            _unlockedByCode = false;
            SetLocked(true);
        }

        private void SetLocked(bool locked)
        {
            IsLocked = locked;
            if (_blocker != null) _blocker.enabled = locked;
            if (_closedRotations == null) return;
            for (int i = 0; i < _leaves.Length; i++)
            {
                if (_leaves[i] == null) continue;
                float side = i % 2 == 0 ? 1f : -1f;
                _leaves[i].localRotation = locked ? _closedRotations[i] : _closedRotations[i] * Quaternion.Euler(0f, side * _openAngle, 0f);
            }
        }

        public string GetInteractPrompt() => _lockedText;

        public bool CanInteract(GameObject interactor) => isActiveAndEnabled && IsLocked;

        public void Interact(GameObject interactor)
        {
            Debug.Log("[Ashes Level] " + name + " is locked.");
            TriedLocked?.Invoke(this);
        }

        public void SetInteractionFocus(bool focused)
        {
        }
    }
}
