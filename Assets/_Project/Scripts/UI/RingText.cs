// AI-assisted: Claude Code, 04.12.2026, live text set around a circle that turns slowly, like the Celestial loading ritual's destination ring (Phase 15 Celestial motion). Reviewed by: pending.
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Ashes.UI
{
    /// <summary>
    /// Writes a line around a circle (one TMP letter per character, upright and facing out, clockwise from the top),
    /// repeated to fill the whole ring, and turns it at a fixed speed in unscaled time (the kit: 24 s per turn).
    /// </summary>
    public class RingText : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset _font;
        [SerializeField] private float _radius = 254f;
        [SerializeField] private float _fontSize = 22f;
        [SerializeField] private Color _color = new Color32(0xF2, 0xCF, 0x86, 0xE0);
        [Tooltip("Extra gap between letters, in pixels along the ring.")]
        [SerializeField] private float _letterGap = 9f;
        [SerializeField] private int _repeat = 2;
        [Tooltip("Seconds per turn; negative turns counter-clockwise.")]
        [SerializeField] private float _secondsPerTurn = 24f;

        private readonly List<TMP_Text> _letters = new List<TMP_Text>();
        private Coroutine _spin;

        /// <summary>Lays the text around the ring (e.g. "SAMA'ZAR · LOADING ·").</summary>
        public void SetText(string text)
        {
            foreach (TMP_Text old in _letters) if (old != null) Destroy(old.gameObject);
            _letters.Clear();
            if (string.IsNullOrEmpty(text)) return;
            string line = "";
            for (int i = 0; i < Mathf.Max(1, _repeat); i++) line += text + "  ";

            var widths = new List<float>();
            float total = 0f;
            foreach (char ch in line)
            {
                TMP_Text letter = MakeLetter(ch);
                float w = ch == ' ' ? _fontSize * 0.35f : letter.GetPreferredValues(ch.ToString()).x;
                widths.Add(w + _letterGap);
                total += w + _letterGap;
                _letters.Add(letter);
            }
            float degreesPerPixel = 360f / total; // the line fills the ring exactly
            float angle = 0f;
            for (int i = 0; i < _letters.Count; i++)
            {
                float centre = angle + widths[i] * 0.5f * degreesPerPixel;
                float rad = centre * Mathf.Deg2Rad;
                var rect = _letters[i].rectTransform;
                rect.anchoredPosition = new Vector2(Mathf.Sin(rad) * _radius, Mathf.Cos(rad) * _radius);
                rect.localEulerAngles = new Vector3(0f, 0f, -centre);
                angle += widths[i] * degreesPerPixel;
            }
        }

        public void SetAlpha(float alpha)
        {
            foreach (TMP_Text letter in _letters) if (letter != null) letter.alpha = _color.a * alpha;
        }

        private TMP_Text MakeLetter(char ch)
        {
            var go = new GameObject("L", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            if (_font != null) text.font = _font;
            text.fontSize = _fontSize;
            text.color = _color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.text = ch.ToString();
            text.rectTransform.sizeDelta = new Vector2(_fontSize * 1.4f, _fontSize * 1.6f);
            return text;
        }

        private void OnEnable()
        {
            if (_secondsPerTurn != 0f) _spin = StartCoroutine(Spin());
        }

        private void OnDisable()
        {
            if (_spin != null) StopCoroutine(_spin);
            _spin = null;
        }

        private IEnumerator Spin()
        {
            while (true)
            {
                transform.Rotate(0f, 0f, -360f / _secondsPerTurn * Time.unscaledDeltaTime);
                yield return null;
            }
        }
    }
}
