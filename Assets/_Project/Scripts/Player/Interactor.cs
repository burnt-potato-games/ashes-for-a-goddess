// AI-assisted: Claude Code, 17.11.2026, finds the interactable in front of Sahra on a 0.1 s coroutine and uses it on E (Phase 2; no rescan while off during a conversation, Phase 5 fix). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, room for 128 colliders round Sahra (the Zenith's pews had more than 32, so a bench's [E] could be missed). Reviewed by Merve Özal.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ashes.Player
{
    /// <summary>
    /// On P_Sahra. Scans every 0.1 s (not every frame) for IInteractable objects within 2 m in front of her;
    /// the nearest is the focus. E (PlayerInputRouter.InteractPressed) calls Interact on the focus.
    /// </summary>
    public class Interactor : MonoBehaviour
    {
        [SerializeField] private PlayerInputRouter _input;
        [SerializeField] private float _radius = InteractionRules.Radius;
        [SerializeField] private LayerMask _layers = ~0;

        private readonly Collider[] _hits = new Collider[128]; // 32 was full in the Zenith's pews: the bench's [E] was cut off (15.12)
        private readonly List<IInteractable> _candidates = new List<IInteractable>();
        private readonly List<Vector3> _positions = new List<Vector3>();
        private WaitForSeconds _wait;
        private Coroutine _scan;

        /// <summary>The current target, or null.</summary>
        public IInteractable Focus { get; private set; }

        /// <summary>The focus changed (null = nothing in reach).</summary>
        public event Action<IInteractable> FocusChanged;

        /// <summary>E was used on this target.</summary>
        public event Action<IInteractable> Interacted;

        private void Awake()
        {
            _wait = new WaitForSeconds(InteractionRules.ScanInterval);
        }

        private void OnEnable()
        {
            if (_input != null)
            {
                _input.InteractPressed += TryInteract;
            }
            _scan = StartCoroutine(ScanLoop());
        }

        private void OnDisable()
        {
            if (_input != null)
            {
                _input.InteractPressed -= TryInteract;
            }
            if (_scan != null)
            {
                StopCoroutine(_scan);
            }
            SetFocus(null);
        }

        /// <summary>Uses the current focus, if any.</summary>
        public void TryInteract()
        {
            if (Focus == null || !Focus.CanInteract(gameObject))
            {
                return;
            }
            IInteractable target = Focus;
            target.Interact(gameObject);
            Interacted?.Invoke(target);
            if (isActiveAndEnabled)
            {
                Rescan(); // the prompt text may change (e.g. Talk -> Leave); skipped when the conversation turned the Interactor off
            }
        }

        /// <summary>Looks for targets right now instead of waiting for the next 0.1 s tick.</summary>
        public void Rescan()
        {
            IInteractable best = FindBest();
            if (!ReferenceEquals(best, Focus))
            {
                SetFocus(best);
            }
            else if (best != null)
            {
                FocusChanged?.Invoke(best); // same target, refresh its prompt
            }
        }

        private IEnumerator ScanLoop()
        {
            while (true)
            {
                IInteractable best = FindBest();
                if (!ReferenceEquals(best, Focus))
                {
                    SetFocus(best);
                }
                yield return _wait;
            }
        }

        private IInteractable FindBest()
        {
            _candidates.Clear();
            _positions.Clear();
            int count = Physics.OverlapSphereNonAlloc(transform.position, _radius, _hits, _layers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                IInteractable interactable = _hits[i].GetComponentInParent<IInteractable>();
                if (interactable == null || _candidates.Contains(interactable) || !interactable.CanInteract(gameObject))
                {
                    continue;
                }
                _candidates.Add(interactable);
                _positions.Add(((Component)interactable).transform.position);
            }
            int index = InteractionRules.PickTarget(transform.position, transform.forward, _positions, _radius);
            return index >= 0 ? _candidates[index] : null;
        }

        private void SetFocus(IInteractable target)
        {
            Focus?.SetInteractionFocus(false);
            Focus = target;
            Focus?.SetInteractionFocus(true);
            FocusChanged?.Invoke(Focus);
        }
    }
}
