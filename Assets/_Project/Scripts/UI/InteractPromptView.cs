// AI-assisted: Claude Code, 17.11.2026, world-space "E: Talk" prompt that follows the Interactor's focus (Phase 2; Celestial look: a diamond keycap with the key, the verb on a veil tag, popping in on the Ember ease with a turning sparkle and fading out, Phase 15 step 8, 04.12.2026). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, bigger prompts that keep their size with distance, and "Dance" / "Rise Again" larger in gold (polish list B7). Reviewed by: pending.
// AI-assisted: Claude Code, 16.12.2026, the prompt draws over the world, so Sahra's head or a wall never hides it (Merve 16.12). Reviewed by Merve Özal.
using System.Collections;
using Ashes.Player;
using TMPro;
using UnityEngine;

namespace Ashes.UI
{
    /// <summary>
    /// UI_InteractPrompt: a small world-space canvas. Shows "E: &lt;prompt&gt;" above the focused target and
    /// hides when nothing is in reach. Driven by Interactor.FocusChanged, not by polling. With the Celestial parts set
    /// (key text, group) the key sits in its own keycap and the prompt pops in and fades out.
    /// </summary>
    public class InteractPromptView : MonoBehaviour
    {
        public const string Key = "E";
        public const float PopSeconds = 0.38f;
        public const float FadeSeconds = 0.16f;
        /// <summary>How much bigger than the built prefab the prompt shows (Merve 14.12: "bigger interact prompts").</summary>
        public const float Grow = 1.5f;
        /// <summary>Beyond this distance the prompt grows with it, so it reads the same from further away.</summary>
        public const float SteadyFrom = 3.5f;
        /// <summary>The highlighted verbs grow this much more, in gold (the dance, the last flame).</summary>
        public const float AccentGrow = 1.25f;
        private static readonly Color Gold = new Color32(0xFB, 0xE6, 0xA8, 0xFF);

        [SerializeField] private Interactor _interactor;
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _label;
        [Header("Celestial (optional)")]
        [SerializeField] private TMP_Text _keyText;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _keycap;
        [SerializeField] private RectTransform _sparkle;

        private IInteractable _target;
        private Camera _camera;
        private Coroutine _motion;
        private Vector3 _baseScale;
        private float _accent = 1f;
        private Color _labelColour;
        private FontStyles _labelStyle;

        /// <summary>True for the verbs that matter most: they show larger and in gold ("Dance", "Rise Again").</summary>
        public static bool IsAccent(string verb) => !string.IsNullOrEmpty(verb) && (verb == "Dance" || verb.StartsWith("Rise Again"));

        /// <summary>The prompt's scale factor at this distance from the camera.</summary>
        public static float ScaleAt(float distance, bool accent) => Grow * Mathf.Max(1f, distance / SteadyFrom) * (accent ? AccentGrow : 1f);

        private void Awake()
        {
            _baseScale = transform.localScale;
            DrawOnTop();
            if (_label != null) { _labelColour = _label.color; _labelStyle = _label.fontStyle; }
        }

        /// <summary>The text the prompt shows for this verb ("E: Talk" in the plain look, "Talk" next to the keycap).</summary>
        public static string LabelFor(string verb, bool keycap) => keycap ? verb : Key + ": " + verb;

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
            _motion = null;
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
            IInteractable previous = _target;
            _target = target;
            bool visible = target != null;
            bool celestial = _keyText != null && _group != null;
            if (visible && _label != null)
            {
                string verb = target.GetInteractPrompt();
                _label.text = LabelFor(verb, celestial);
                bool accent = IsAccent(verb);
                _accent = accent ? AccentGrow : 1f;
                _label.color = accent ? Gold : _labelColour;
                _label.fontStyle = accent ? _labelStyle | FontStyles.Bold : _labelStyle;
            }
            if (celestial && _keyText != null) _keyText.text = Key;
            if (_panel == null) return;
            if (!celestial || !isActiveAndEnabled)
            {
                _panel.SetActive(visible);
                return;
            }
            if (_motion != null) StopCoroutine(_motion);
            if (visible)
            {
                _panel.SetActive(true);
                if (previous == null || previous != target) _motion = StartCoroutine(PopIn());
            }
            else if (_panel.activeSelf)
            {
                _motion = StartCoroutine(FadeOut());
            }
        }

        // The keycap pops in on the Ember ease (a little overshoot), the tag fades in beside it, a sparkle turns on the key.
        private IEnumerator PopIn()
        {
            for (float t = 0f; t < PopSeconds; t += Time.unscaledDeltaTime)
            {
                float k = t / PopSeconds;
                _group.alpha = CelestialEase.Celestial.Evaluate(k);
                if (_keycap != null) _keycap.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, CelestialEase.Ember.Evaluate(k));
                if (_sparkle != null)
                {
                    _sparkle.localScale = Vector3.one * Mathf.Sin(k * Mathf.PI) * 1.1f;
                    _sparkle.localEulerAngles = new Vector3(0f, 0f, -120f * k);
                }
                yield return null;
            }
            _group.alpha = 1f;
            if (_keycap != null) _keycap.localScale = Vector3.one;
            if (_sparkle != null) _sparkle.localScale = Vector3.zero;
            _motion = null;
        }

        private IEnumerator FadeOut()
        {
            float from = _group.alpha;
            for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime)
            {
                _group.alpha = Mathf.Lerp(from, 0f, t / FadeSeconds);
                yield return null;
            }
            _group.alpha = 0f;
            _panel.SetActive(false);
            _motion = null;
        }

        // Merve 16.12: the prompt was hidden behind Sahra's head. It is drawn over the world (no depth test, after
        // everything else), so a character or a wall in front never covers it.
        private void DrawOnTop()
        {
            const int always = (int)UnityEngine.Rendering.CompareFunction.Always;
            foreach (UnityEngine.UI.Graphic g in GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
            {
                if (g is TMP_Text text)
                {
                    Material m = text.fontMaterial; // its own copy
                    m.SetFloat("unity_GUIZTestMode", always);
                    m.renderQueue = OnTopQueue;
                    continue;
                }
                var copy = new Material(g.materialForRendering != null ? g.materialForRendering : g.defaultMaterial);
                copy.SetFloat("unity_GUIZTestMode", always);
                copy.renderQueue = OnTopQueue;
                g.material = copy;
            }
        }

        private const int OnTopQueue = 4000; // Overlay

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
                float distance = Vector3.Distance(transform.position, _camera.transform.position);
                transform.localScale = _baseScale * ScaleAt(distance, _accent > 1f);
                transform.rotation = Quaternion.LookRotation(transform.position - _camera.transform.position, Vector3.up);
            }
        }
    }
}
