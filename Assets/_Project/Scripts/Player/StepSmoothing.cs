// AI-assisted: Claude Code, 19.11.2026, smooths the visible body and camera target height on stairs so the view does not bob. Reviewed by: pending.
using UnityEngine;

namespace Ashes.Player
{
    /// <summary>
    /// Sits on P_Sahra next to PlayerMovement. The CharacterController may still step up and down on stairs,
    /// but the visible body and the camera target follow its height smoothly (about 0.1 s), so neither Sahra's
    /// model nor the camera bobs. Horizontal movement is untouched. Runs before Cinemachine reads the target.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class StepSmoothing : MonoBehaviour
    {
        [Tooltip("Children whose height is smoothed: the visible body (model) and the CameraTarget.")]
        [SerializeField] private Transform[] _smoothed = new Transform[0];
        [SerializeField] private float _smoothTime = GroundingRules.VisualSmoothTime;

        private float[] _baseHeights;
        private float _smoothedY;
        private float _velocity;

        /// <summary>Current visual offset (smoothed minus real height) in metres; for debugging and tests.</summary>
        public float CurrentOffset { get; private set; }

        private void Awake()
        {
            _baseHeights = new float[_smoothed.Length];
            for (int i = 0; i < _smoothed.Length; i++)
            {
                if (_smoothed[i] != null) _baseHeights[i] = _smoothed[i].localPosition.y;
            }
            _smoothedY = transform.position.y;
        }

        /// <summary>Jumps the smoothing to the current height (after a teleport or a cutscene cut).</summary>
        public void ResetSmoothing()
        {
            _smoothedY = transform.position.y;
            _velocity = 0f;
            Apply(0f);
        }

        // The visible height has to follow the capsule every frame, after it moved.
        private void LateUpdate()
        {
            float y = transform.position.y;
            _smoothedY = Mathf.SmoothDamp(_smoothedY, y, ref _velocity, _smoothTime);
            float offset = GroundingRules.VisualOffset(_smoothedY, y);
            if (offset == 0f && Mathf.Abs(_smoothedY - y) > GroundingRules.TeleportHeight)
            {
                _smoothedY = y;
                _velocity = 0f;
            }
            else
            {
                _smoothedY = y + offset; // keep the lag inside the clamp
            }
            Apply(offset);
        }

        private void Apply(float offset)
        {
            CurrentOffset = offset;
            for (int i = 0; i < _smoothed.Length; i++)
            {
                Transform t = _smoothed[i];
                if (t == null) continue;
                Vector3 p = t.localPosition;
                p.y = _baseHeights[i] + offset;
                t.localPosition = p;
            }
        }
    }
}
