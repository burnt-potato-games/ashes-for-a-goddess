// AI-assisted: Claude Code, 11.12.2026, hover and click sounds for any button, toggle or slider, added in code to the scene's UI (Phase 19 Audio pass, part 1). Reviewed by: pending.
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ashes.Audio
{
    /// <summary>
    /// Added by GameAudio to every Selectable of a scene (no prefab is changed). Hover plays S_UI_Hover, a button
    /// S_UI_Click (S_UI_Back for Back, Close, Leave and Cancel), a toggle S_UI_Toggle and a slider S_UI_Slider.
    /// A screen with its own sounds sets them with Set (null = silent), e.g. the conversation's Send button.
    /// </summary>
    [DisallowMultipleComponent]
    public class UISoundHook : MonoBehaviour, IPointerEnterHandler
    {
        private const float SliderGapSeconds = 0.08f;

        [SerializeField] private string _hover = SoundIds.UiHover;
        [SerializeField] private string _click = SoundIds.UiClick;

        private Selectable _selectable;
        private float _sliderAt;
        private bool _wired;
        private bool _custom;

        /// <summary>Adds hooks under a root (null = every loaded scene); keeps the ones already there.</summary>
        public static void AttachAll(GameObject root)
        {
            Selectable[] all = root != null
                ? root.GetComponentsInChildren<Selectable>(true)
                : FindObjectsByType<Selectable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Selectable s in all) Attach(s);
        }

        /// <summary>The hook of one control (made when missing).</summary>
        public static UISoundHook Attach(Selectable s)
        {
            if (s == null) return null;
            UISoundHook hook = s.GetComponent<UISoundHook>();
            if (hook == null) hook = s.gameObject.AddComponent<UISoundHook>();
            return hook;
        }

        /// <summary>Own sounds for one control (null = no sound for that part).</summary>
        public static void Set(Selectable s, string hover, string click)
        {
            UISoundHook hook = Attach(s);
            if (hook == null) return;
            hook._custom = true;
            hook._hover = hover;
            hook._click = click;
        }

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
            if (_custom) { Wire(); return; }
            // The crescent menu's items play their own hover (they move the focus on hover).
            if (GetComponent<Ashes.UI.CrescentMenuItem>() != null) { _hover = null; _click = null; } // the pause menu plays its own page sounds
            if (_selectable is Button && IsBackName(name)) _click = SoundIds.UiBack;
            // Text fields: no click sound (the conversation plays typing).
            if (_selectable is TMP_InputField || _selectable is InputField) { _click = null; _hover = null; }
            Wire();
        }

        private void Wire()
        {
            if (_wired || _selectable == null) return;
            _wired = true;
            switch (_selectable)
            {
                case Button b: b.onClick.AddListener(OnClick); break;
                case Toggle t: t.onValueChanged.AddListener(_ => OnToggle()); break;
                case Slider sl: sl.onValueChanged.AddListener(_ => OnSlider()); break;
            }
        }

        public static bool IsBackName(string objectName)
        {
            string n = (objectName ?? "").ToLowerInvariant();
            return n.Contains("back") || n.Contains("close") || n.Contains("leave") || n.Contains("cancel");
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (string.IsNullOrEmpty(_hover) || _selectable == null || !_selectable.IsInteractable()) return;
            Sfx.Ui(_hover, 0.6f);
        }

        private void OnClick()
        {
            if (!string.IsNullOrEmpty(_click)) Sfx.Ui(_click);
        }

        private void OnToggle()
        {
            if (!string.IsNullOrEmpty(_click)) Sfx.Ui(_click == SoundIds.UiClick ? SoundIds.UiToggle : _click);
        }

        private void OnSlider()
        {
            if (string.IsNullOrEmpty(_click) || Time.unscaledTime < _sliderAt) return;
            _sliderAt = Time.unscaledTime + SliderGapSeconds;
            Sfx.Ui(SoundIds.UiSlider, 0.7f);
        }
    }
}
