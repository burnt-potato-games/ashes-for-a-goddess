// AI-assisted: Claude Code, 04.12.2026, one item of the Celestial crescent menu: label, gem on the rim, sparkle on hover / keyboard focus (Phase 15 Pause). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>
    /// A crescent menu entry (Celestial kit, 05_CrescentPauseMenu). Sits on a Button. Hover or keyboard focus selects it:
    /// the label turns Star Gold, the gem lights up (GemSelected) and the sparkle scales 0 → 1 while turning 90°
    /// (0.4 s, Ember ease), then keeps turning slowly (one turn per 6 s) while selected. Danger items are Rose Dawn;
    /// a disabled item is Ash grey and does not light up. Uses unscaled time, so it works while the game is paused.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class CrescentMenuItem : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        // Celestial kit colours (00_Foundations/tokens and the kit page).
        public static readonly Color Pale = new Color32(0xF6, 0xED, 0xD2, 0xFF);     // --pale
        public static readonly Color GoldHi = new Color32(0xFB, 0xE6, 0xA8, 0xFF);   // --gold-hi
        public static readonly Color DangerColor = new Color32(0xFF, 0x9E, 0xAA, 0xFF);   // .arc-item.danger
        public static readonly Color DangerHiColor = new Color32(0xFF, 0xC4, 0xCC, 0xFF);
        public static readonly Color Ash = new Color32(0x8A, 0x84, 0x96, 0xFF);      // --ash (.arc-item.dim)

        private const float SparkleInSeconds = 0.4f;
        private const float SparkleTurnSeconds = 6f;

        [SerializeField] private TMP_Text _label;
        [SerializeField] private Image _gem;
        [SerializeField] private Image _sparkle;
        [SerializeField] private Sprite _gemNormal;
        [SerializeField] private Sprite _gemSelected;
        [SerializeField] private bool _danger;

        private Button _button;
        private Coroutine _sparkleRoutine;
        private bool _selected;

        public Button Button => _button != null ? _button : (_button = GetComponent<Button>());

        public string Text
        {
            get => _label != null ? _label.text : "";
            set { if (_label != null) _label.text = value; }
        }

        public bool Danger
        {
            get => _danger;
            set { _danger = value; Refresh(); }
        }

        /// <summary>Enabled or dimmed (e.g. Restart Chapter during a conversation).</summary>
        public bool Interactable
        {
            get => Button.interactable;
            set { Button.interactable = value; if (!value) SetSelected(false); Refresh(); }
        }

        private void OnEnable()
        {
            _selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            Refresh();
            if (_sparkle != null) _sparkle.rectTransform.localScale = _selected ? Vector3.one : Vector3.zero;
        }

        private void OnDisable()
        {
            _sparkleRoutine = null;
            _selected = false;
        }

        public void OnSelect(BaseEventData eventData) => SetSelected(true);

        public void OnDeselect(BaseEventData eventData) => SetSelected(false);

        // The mouse moves the focus, so hover and the keyboard never show two lit items.
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Button.interactable && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        private void SetSelected(bool selected)
        {
            selected &= Button.interactable;
            if (_selected == selected) return;
            _selected = selected;
            if (selected) Ashes.Audio.Sfx.Ui(_danger ? Ashes.Audio.SoundIds.CrescentHoverDanger : Ashes.Audio.SoundIds.CrescentHover, 0.6f);
            Refresh();
            if (_sparkle == null || !isActiveAndEnabled) return;
            if (_sparkleRoutine != null) StopCoroutine(_sparkleRoutine);
            _sparkleRoutine = StartCoroutine(selected ? SparkleIn() : SparkleOut());
        }

        private void Refresh()
        {
            bool on = _selected && Button.interactable;
            if (_label != null)
            {
                _label.color = !Button.interactable ? Ash : _danger ? (on ? DangerHiColor : DangerColor) : (on ? GoldHi : Pale);
            }
            if (_gem != null)
            {
                _gem.sprite = on && _gemSelected != null ? _gemSelected : _gemNormal;
                _gem.color = Button.interactable ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            }
        }

        private IEnumerator SparkleIn()
        {
            RectTransform rect = _sparkle.rectTransform;
            float startAngle = rect.localEulerAngles.z;
            for (float t = 0f; t < SparkleInSeconds; t += Time.unscaledDeltaTime)
            {
                float k = CelestialEase.Ember.Evaluate(t / SparkleInSeconds);
                rect.localScale = Vector3.one * k;
                rect.localEulerAngles = new Vector3(0f, 0f, startAngle - 90f * k);
                yield return null;
            }
            rect.localScale = Vector3.one;
            while (true)
            {
                rect.Rotate(0f, 0f, -360f / SparkleTurnSeconds * Time.unscaledDeltaTime);
                yield return null;
            }
        }

        private IEnumerator SparkleOut()
        {
            RectTransform rect = _sparkle.rectTransform;
            float from = rect.localScale.x;
            const float seconds = 0.2f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                rect.localScale = Vector3.one * Mathf.Lerp(from, 0f, t / seconds);
                yield return null;
            }
            rect.localScale = Vector3.zero;
            _sparkleRoutine = null;
        }
    }
}
