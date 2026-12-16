// AI-assisted: Claude Code, 04.12.2026, the Celestial kit's astrolabe as the Long Count in the pause menu: lit cells for the nights passed, tonight in ember, the chapter's moon, the needle and the turning rings (Phase 15 Celestial step 6a). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
using System.Collections;
using System.Collections.Generic;
using Ashes.Audio;
using Ashes.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>
    /// The Long Count (Celestial kit 10_Components/01_Astrolabe, panel "The Long Count"). The outer ring has 30 night
    /// cells: nights passed are lit gold, tonight is ember (each cell is the kit's single cell turned 12° per night).
    /// The middle ring shows the eight moons dim, the chapter's moon lit. The needle swings to tonight
    /// ((night − 0.5) × 12°, Celestial, 1.2 s); the glyph ring turns clockwise (220 s per turn), the word ring
    /// counter-clockwise (140 s). Unscaled time: it moves while the game is paused.
    /// </summary>
    public class AstrolabeView : MonoBehaviour
    {
        [SerializeField] private RectTransform _cells;
        [SerializeField] private Sprite _cellPast;
        [SerializeField] private Sprite _cellTonight;
        [SerializeField] private Vector4 _cellRect;      // x, y, w, h of night I's cell on the 2x canvas (y down)
        [SerializeField] private Vector4 _tonightRect;
        [SerializeField] private float _canvasScale = 0.5625f; // display px per 2x canvas px
        [SerializeField] private Image[] _moonsLit = new Image[8];
        [SerializeField] private RectTransform _glyphRing;
        [SerializeField] private RectTransform _wordRing;
        [SerializeField] private RectTransform _needle;
        [SerializeField] private TMP_Text _count;
        [SerializeField] private TMP_Text _line;
        [SerializeField] private Material _material;

        private readonly List<Image> _cellImages = new List<Image>();
        private Coroutine _motion;
        private float _needleFrom;

        public int Night { get; private set; }

        /// <summary>The needle's angle for a night (degrees clockwise from the top, like the kit).</summary>
        public static float NeedleAngle(int night) => (night - 0.5f) * 12f;

        /// <summary>A cell's turn for a night (degrees clockwise): night I is where the kit's cell is drawn.</summary>
        public static float CellAngle(int night) => (night - 1) * 12f;

        /// <summary>"NIGHT IX OF XXX".</summary>
        public static string CountLine(int night) => "NIGHT " + CrescentLayout.Roman(night) + " OF " + CrescentLayout.Roman(LongCount.Nights);

        /// <summary>Shows the chapter's night and moon and plays the needle swing.</summary>
        public void Show(int chapter, DayPhase phase)
        {
            Night = LongCount.NightOf(chapter);
            int moon = LongCount.MoonOf(chapter);
            BuildCells(Night);
            _needleFrom = 0f; // every pause: the needle swings from the top to tonight
            for (int i = 0; i < _moonsLit.Length; i++) if (_moonsLit[i] != null) _moonsLit[i].gameObject.SetActive(i == moon);
            if (_count != null) _count.text = CountLine(Night);
            if (_line != null) _line.text = LongCount.MoonName(moon) + " · " + LongCount.WatchOf(phase) + "\n<size=80%>" + LongCount.Remaining(chapter) + "</size>";
            if (_motion != null) StopCoroutine(_motion);
            if (isActiveAndEnabled) _motion = StartCoroutine(Move());
            Sfx.Ui(SoundIds.AstrolabeRings, 0.6f);
            Sfx.Ui(SoundIds.AstrolabeNeedle, 0.7f);
        }

        private void BuildCells(int night)
        {
            foreach (Image old in _cellImages) if (old != null) Destroy(old.gameObject);
            _cellImages.Clear();
            if (_cells == null) return;
            for (int n = 1; n <= night; n++)
            {
                bool tonight = n == night;
                Vector4 r = tonight ? _tonightRect : _cellRect;
                var go = new GameObject(tonight ? "Tonight" : "Night" + n, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_cells, false);
                var rect = (RectTransform)go.transform;
                // Place the cell where the kit draws night I, with its pivot on the astrolabe's centre, then turn it.
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(r.z, r.w) * _canvasScale;
                rect.pivot = new Vector2((640f - r.x) / r.z, 1f - (640f - r.y) / r.w);
                rect.anchoredPosition = Vector2.zero;
                rect.localEulerAngles = new Vector3(0f, 0f, -CellAngle(n));
                var image = go.GetComponent<Image>();
                image.sprite = tonight ? _cellTonight : _cellPast;
                image.material = _material;
                image.raycastTarget = false;
                _cellImages.Add(image);
            }
        }

        private void OnEnable()
        {
            if (Night > 0) _motion = StartCoroutine(Move());
        }

        private void OnDisable() => _motion = null;

        private IEnumerator Move()
        {
            float target = NeedleAngle(Night);
            float from = _needleFrom;
            for (float t = 0f; ; t += Time.unscaledDeltaTime)
            {
                float k = CelestialEase.Celestial.Evaluate(Mathf.Clamp01(t / 1.2f));
                float angle = Mathf.Lerp(from, target, k);
                if (_needle != null) _needle.localEulerAngles = new Vector3(0f, 0f, -angle);
                if (k >= 1f) _needleFrom = target;
                if (_glyphRing != null) _glyphRing.Rotate(0f, 0f, -360f / 220f * Time.unscaledDeltaTime);
                if (_wordRing != null) _wordRing.Rotate(0f, 0f, 360f / 140f * Time.unscaledDeltaTime);
                yield return null;
            }
        }
    }
}
