// AI-assisted: Claude Code, 17.11.2026, world-space "E: Talk" prompt that follows the Interactor's focus (Phase 2). Reviewed by: pending.
using Ashes.Player;
using TMPro;
using UnityEngine;

namespace Ashes.UI
{
    /// <summary>
    /// UI_InteractPrompt: a small world-space canvas. Shows "E: &lt;prompt&gt;" above the focused target and
    /// hides when nothing is in reach. Driven by Interactor.FocusChanged, not by polling.
    /// </summary>
    public class InteractPromptView : MonoBehaviour
    {
        [SerializeField] private Interactor _interactor;
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _label;

        private IInteractable _target;
        private Camera _camera;

        private void OnEnable()
        {
            if (_interactor != null)
            {
                _interactor.FocusChanged += Show;
                Show(_interactor.Focus);
            }
        }

        private void OnDisable()
        {
            if (_interactor != null)
            {
                _interactor.FocusChanged -= Show;
            }
        }

        /// <summary>Lets the scene hand over the player's Interactor after spawning.</summary>
        public void Bind(Interactor interactor)
        {
            if (_interactor != null)
            {
                _interactor.FocusChanged -= Show;
            }
            _interactor = interactor;
            if (isActiveAndEnabled && _interactor != null)
            {
                _interactor.FocusChanged += Show;
                Show(_interactor.Focus);
            }
        }

        private void Show(IInteractable target)
        {
            _target = target;
            bool visible = target != null;
            if (_panel != null)
            {
                _panel.SetActive(visible);
            }
            if (visible && _label != null)
            {
                _label.text = "E: " + target.GetInteractPrompt();
            }
        }

        // Only follows and faces the camera while a target is shown.
        private void LateUpdate()
        {
            if (_target == null)
            {
                return;
            }
            if (_camera == null)
            {
                _camera = Camera.main;
            }
            transform.position = _target.PromptPosition;
            if (_camera != null)
            {
                transform.rotation = Quaternion.LookRotation(transform.position - _camera.transform.position, Vector3.up);
            }
        }
    }
}
