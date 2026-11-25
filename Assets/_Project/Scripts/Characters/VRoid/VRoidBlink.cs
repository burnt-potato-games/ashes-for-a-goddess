// AI-assisted: Claude Code, 23.11.2026, natural blinking for VRoid characters (VRM 1.0 "blink" expression via UniVRM), trial of Tuana's Sahra. Reviewed by: pending.
using System.Collections;
using UniVRM10;
using UnityEngine;

namespace Ashes.Characters
{
    /// <summary>
    /// Blinks a VRM 1.0 character every few seconds with the model's own "blink" expression (a coroutine, no Update).
    /// Put it on the object with the Vrm10Instance (the VRoid model inside P_Sahra_VRoid).
    /// </summary>
    [RequireComponent(typeof(Vrm10Instance))]
    public class VRoidBlink : MonoBehaviour
    {
        [Tooltip("Seconds between blinks (random in this range).")]
        [SerializeField] private Vector2 _interval = new Vector2(2.5f, 5.5f);

        [SerializeField, Min(0.01f)] private float _closeSeconds = 0.06f;
        [SerializeField, Min(0.01f)] private float _openSeconds = 0.09f;

        [Tooltip("Chance of a quick double blink.")]
        [SerializeField, Range(0f, 1f)] private float _doubleBlinkChance = 0.15f;

        private Vrm10Instance _vrm;
        private Coroutine _loop;

        private void OnEnable()
        {
            _vrm = GetComponent<Vrm10Instance>();
            _loop = StartCoroutine(BlinkLoop());
        }

        private void OnDisable()
        {
            if (_loop != null) StopCoroutine(_loop);
            _loop = null;
            SetBlink(0f);
        }

        private IEnumerator BlinkLoop()
        {
            // The runtime is built on the first frame; wait for it.
            while (_vrm == null || _vrm.Runtime == null) yield return null;
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(_interval.x, _interval.y));
                yield return Blink();
                if (Random.value < _doubleBlinkChance)
                {
                    yield return new WaitForSeconds(0.12f);
                    yield return Blink();
                }
            }
        }

        private IEnumerator Blink()
        {
            for (float t = 0f; t < _closeSeconds; t += Time.deltaTime)
            {
                SetBlink(t / _closeSeconds);
                yield return null;
            }
            SetBlink(1f);
            for (float t = 0f; t < _openSeconds; t += Time.deltaTime)
            {
                SetBlink(1f - t / _openSeconds);
                yield return null;
            }
            SetBlink(0f);
        }

        private void SetBlink(float weight)
        {
            if (_vrm != null && _vrm.Runtime != null) _vrm.Runtime.Expression.SetWeight(ExpressionKey.Blink, weight);
        }
    }
}
