// AI-assisted: Claude Code, 04.12.2026, the kit's "drift": a halo or ring that turns slowly and endlessly while shown (90 s to 260 s per turn in the kit), unscaled time (Phase 15 Celestial step 8). Reviewed by: pending.
using System.Collections;
using UnityEngine;

namespace Ashes.UI
{
    /// <summary>Turns this piece once per <c>secondsPerTurn</c> while it is enabled (negative turns the other way).</summary>
    public class CelestialSpin : MonoBehaviour
    {
        [SerializeField] private float _secondsPerTurn = 160f;

        public float SecondsPerTurn => _secondsPerTurn;

        /// <summary>Degrees turned in this many seconds.</summary>
        public static float AngleAfter(float seconds, float secondsPerTurn) => Mathf.Approximately(secondsPerTurn, 0f) ? 0f : -360f * seconds / secondsPerTurn;

        private void OnEnable() => StartCoroutine(Turn());

        private IEnumerator Turn()
        {
            while (true)
            {
                transform.Rotate(0f, 0f, AngleAfter(Time.unscaledDeltaTime, _secondsPerTurn));
                yield return null;
            }
        }
    }
}
