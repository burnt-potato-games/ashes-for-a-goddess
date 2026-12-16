// AI-assisted: Claude Code, 04.12.2026, Celestial crescent pause menu (Resume, Settings, Restart Chapter, Quit) and the Settings page (volume, AI mode and status) (Phase 15 Pause and Settings; Ember Burn on Restart and Astrolabe Iris on Quit: Phase 15 Celestial motion; the Long Count astrolabe: Phase 15 step 6a). Reviewed by: pending.
// AI-assisted: Claude Code, 15.12.2026, the Settings page in tabs (Audio, Graphics, AI) with Music, Sound effects, Voices, quality and brightness (SettingsTabs; polish list B8). Reviewed by: pending.
// AI-assisted: Claude Code, 11.12.2026, plays Tuana's sounds here (Phase 19 Audio pass, part 1). Reviewed by: pending.
using System.Collections;
using Ashes.Audio;
using Ashes.Core;
using Ashes.Dialogue;
using Ashes.Gameplay;
using Ashes.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>
    /// UI_PauseMenu (GDD S3 and S6, Celestial kit 05_CrescentPauseMenu). Esc in exploration or a conversation opens it:
    /// the game freezes (time scale 0, audio paused), the scene dims and the crescent slides in from the right with
    /// the items on its gold rim. Settings, Restart Chapter and Quit open their page inside the same crescent; Esc
    /// goes back one page, or resumes. In the Title scene the same prefab runs in Settings-only mode (no pause).
    /// Built by Ashes &gt; UI &gt; Build Celestial Pause Menu.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        private enum Page { Main, Settings, ConfirmRestart, ConfirmQuit }

        private const float DimAlpha = 0.72f;
        private const float SlideSeconds = 0.5f;
        private const float SlideDistance = 260f;

        [Header("Pieces (set by the builder)")]
        [SerializeField] private GameObject _root;
        [SerializeField] private Image _dim;
        [SerializeField] private RectTransform _crescent;
        [SerializeField] private CanvasGroup _crescentGroup;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _subtitle;
        [SerializeField] private CrescentMenuItem[] _items = new CrescentMenuItem[5];

        [Tooltip("The rim ellipse in the crescent's 1920×1080 space (x right, y down from the top).")]
        [SerializeField] private Vector2 _arcCentre = new Vector2(846f, 540f);
        [SerializeField] private Vector2 _arcRadii = new Vector2(621f, 748f);
        [Tooltip("How far right of the gem centre an item's box ends (the gem is drawn at -this).")]
        [SerializeField] private float _gemInset = 40f;

        [Header("Settings page")]
        [SerializeField] private GameObject _settingsPage;
        [SerializeField] private Slider _volumeSlider;
        [SerializeField] private Image _volumeFill;
        [SerializeField] private TMP_Text _volumeValue;
        [Tooltip("Transparent padding of the track texture on each side, as a fraction of its width.")]
        [SerializeField] private float _trackPad = 80f / 1066f;
        [SerializeField] private Button _onlineButton;
        [SerializeField] private Image _onlineRadio;
        [SerializeField] private Button _offlineButton;
        [SerializeField] private Image _offlineRadio;
        [SerializeField] private Sprite _radioOn;
        [SerializeField] private Sprite _radioOff;
        [SerializeField] private TMP_Text _statusText;

        [Header("Confirm page")]
        [SerializeField] private GameObject _confirmPage;
        [SerializeField] private TMP_Text _confirmText;

        [Header("Long Count (Celestial astrolabe, left of the crescent)")]
        [SerializeField] private AstrolabeView _astrolabe;
        [SerializeField] private CanvasGroup _astrolabeGroup;

        [Header("Behaviour")]
        [Tooltip("Title scene: only the Settings page, no pause, Back closes it.")]
        [SerializeField] private bool _settingsOnly;
        [SerializeField] private string _titleScene = "Title";

        private PlayerInputRouter _router;
        private InputMode _resumeMode = InputMode.Exploration;
        private float _resumeTimeScale = 1f;
        private InputAction _back;
        private Page _page;
        private Coroutine _motion;
        private LocalModelService _model;
        private bool _leaving;

        /// <summary>True while the pause menu (or the Title's Settings) is on screen.</summary>
        public bool IsOpen => _root != null && _root.activeSelf;

        /// <summary>True while the game is frozen by this menu (any instance).</summary>
        public static bool GamePaused { get; private set; }

        private SettingsTabs _tabs;

        private void Awake()
        {
            _back = new InputAction("PauseMenuBack", InputActionType.Button, "<Keyboard>/escape");
            _back.performed += _ => Back();
            if (_root != null) _root.SetActive(false);
            if (_volumeSlider != null)
            {
                _volumeSlider.minValue = 0f;
                _volumeSlider.maxValue = 1f;
                _volumeSlider.onValueChanged.AddListener(OnVolumeSlider);
            }
            if (_onlineButton != null) _onlineButton.onClick.AddListener(() => GameSettings.AIMode = AIMode.Online);
            if (_offlineButton != null) _offlineButton.onClick.AddListener(() => GameSettings.AIMode = AIMode.Offline);
            if (_settingsPage != null)
            {
                _tabs = _settingsPage.AddComponent<SettingsTabs>();
                _tabs.Build(_volumeSlider, _volumeValue, _onlineButton, _offlineButton, _radioOn, _radioOff, _trackPad);
                _tabs.AddMaster(_volumeSlider, _volumeValue);
                _tabs.TabChanged += LinkNavigation;
            }
        }

        private void OnEnable()
        {
            if (_settingsOnly) return;
            _router = FindFirstObjectByType<PlayerInputRouter>();
            if (_router != null) _router.PausePressed += OnPausePressed;
        }

        private void OnDisable()
        {
            if (_router != null) _router.PausePressed -= OnPausePressed;
            if (IsOpen && !_leaving) CloseNow();
        }

        private void OnDestroy()
        {
            _back?.Dispose();
            if (GamePaused && !_settingsOnly) Unfreeze();
        }

        private void OnPausePressed()
        {
            if (!IsOpen) Open();
        }

        /// <summary>Opens the pause menu (or, in Settings-only mode, the Settings page).</summary>
        public void Open()
        {
            if (IsOpen || _leaving || _root == null) return;
            if (!_settingsOnly)
            {
                if (_router == null) _router = FindFirstObjectByType<PlayerInputRouter>();
                if (_router != null)
                {
                    _resumeMode = _router.Mode;
                    if (_resumeMode == InputMode.Dance || _resumeMode == InputMode.None) return; // the dance runs on the audio clock
                    _router.SetMode(InputMode.None); // also frees the cursor
                }
                _resumeTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
                Time.timeScale = 0f;
                AudioListener.pause = true;
                GamePaused = true;
            }
            _root.SetActive(true);
            Sfx.Ui(SoundIds.PauseOpen);
            if (DanceMinigame.Dancing) Sfx.Ui(SoundIds.DancePause); // the dance stops with its own sound
            ShowAstrolabe();
            GameSettings.Changed += RefreshSettings;
            _model = LocalModelService.Instance;
            if (_model != null) _model.StateChanged += OnModelState;
            _back.Enable();
            ShowPage(_settingsOnly ? Page.Settings : Page.Main);
            Animate(true);
        }

        /// <summary>Resume (or close the Title's Settings).</summary>
        public void Close()
        {
            if (!IsOpen || _leaving) return;
            Sfx.Ui(SoundIds.PauseClose);
            GameSettings.Save();
            if (_motion != null) StopCoroutine(_motion);
            _motion = StartCoroutine(CloseAnimated());
        }

        private IEnumerator CloseAnimated()
        {
            _back.Disable();
            yield return Slide(false);
            CloseNow();
        }

        private void CloseNow()
        {
            _back?.Disable();
            GameSettings.Changed -= RefreshSettings;
            if (_model != null) { _model.StateChanged -= OnModelState; _model = null; }
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (_root != null) _root.SetActive(false);
            _motion = null;
            if (_settingsOnly) return;
            Unfreeze();
            if (_router != null) _router.SetMode(_resumeMode);
        }

        private void Unfreeze()
        {
            Time.timeScale = _resumeTimeScale;
            AudioListener.pause = false;
            GamePaused = false;
        }

        /// <summary>Esc: one page back, or resume.</summary>
        public void Back()
        {
            if (!IsOpen || _leaving) return;
            if (_page == Page.Main || _settingsOnly) Close();
            else ShowPage(Page.Main);
        }

        // ------------------------------------------------------------------ pages

        private void ShowPage(Page page)
        {
            if (_root != null && _root.activeSelf && page != _page) Sfx.Ui(SoundIds.PausePage);
            _page = page;
            if (_settingsPage != null) _settingsPage.SetActive(page == Page.Settings);
            if (_confirmPage != null) _confirmPage.SetActive(page == Page.ConfirmRestart || page == Page.ConfirmQuit);
            GameManager game = GameManager.Instance;
            bool running = game != null && game.Flow != null && game.Flow.IsRunning;
            if (_subtitle != null) _subtitle.text = CrescentLayout.Subtitle(running, running ? game.Flow.Chapter : 0, running ? game.Flow.Phase : DayPhase.Day);

            switch (page)
            {
                case Page.Main:
                    SetTitle("PAUSED");
                    SetItems(0, 4,
                        ("Resume", false, true, () => Close()),
                        ("Settings", false, true, () => ShowPage(Page.Settings)),
                        ("Restart Chapter", false, CanRestart(), () => ShowPage(Page.ConfirmRestart)),
                        ("Quit to Title", true, true, () => ShowPage(Page.ConfirmQuit)));
                    break;
                case Page.Settings:
                    SetTitle("SETTINGS");
                    SetItems(4, 5, ("Back", false, true, () => Back())); // low on the rim, clear of the settings
                    RefreshSettings();
                    break;
                case Page.ConfirmRestart:
                    SetTitle("RESTART?");
                    if (_confirmText != null)
                        _confirmText.text = "Begin Chapter " + (running ? CrescentLayout.Roman(game.Flow.Chapter) : "") +
                                            " again from its beginning?\n<i>The clues and talks of this chapter are lost.</i>";
                    SetItems(3, 5, ("Restart the Chapter", true, true, () => RestartChapter()), ("Back", false, true, () => ShowPage(Page.Main)));
                    break;
                case Page.ConfirmQuit:
                    SetTitle("LEAVE?");
                    if (_confirmText != null)
                        _confirmText.text = "Return to the title screen?\n<i>Continue brings you back to the start of this chapter with the clues you found.</i>";
                    SetItems(3, 5, ("Leave the Palace", true, true, () => QuitToTitle()), ("Back", false, true, () => ShowPage(Page.Main)));
                    break;
            }
            LinkNavigation();
            SelectFirst();
        }

        private void SetTitle(string text)
        {
            if (_title != null) _title.text = text;
        }

        /// <summary>
        /// Puts the entries on the rim (gems on the ellipse) from slot firstSlot of slotCount evenly spaced slots,
        /// and hides the unused items.
        /// </summary>
        private void SetItems(int firstSlot, int slotCount, params (string label, bool danger, bool enabled, UnityEngine.Events.UnityAction action)[] entries)
        {
            for (int i = 0; i < _items.Length; i++)
            {
                CrescentMenuItem item = _items[i];
                if (item == null) continue;
                bool used = i < entries.Length;
                item.gameObject.SetActive(used);
                if (!used) continue;
                item.Text = entries[i].label;
                item.Danger = entries[i].danger;
                item.Interactable = entries[i].enabled;
                item.Button.onClick.RemoveAllListeners();
                item.Button.onClick.AddListener(entries[i].action);
                Vector2 gem = CrescentLayout.GemPosition(firstSlot + i, slotCount, 1080f, _arcCentre, _arcRadii);
                var rect = (RectTransform)item.transform;
                rect.anchoredPosition = new Vector2(gem.x + _gemInset, -gem.y);
            }
        }

        // Up / Down walk the visible items (and the settings controls); the slider keeps Left / Right for its value.
        private void LinkNavigation()
        {
            var chain = new System.Collections.Generic.List<Selectable>();
            if (_page == Page.Settings)
            {
                if (_tabs != null) chain.AddRange(_tabs.Controls());
                else
                {
                    if (_volumeSlider != null) chain.Add(_volumeSlider);
                    if (_onlineButton != null) chain.Add(_onlineButton);
                    if (_offlineButton != null) chain.Add(_offlineButton);
                }
            }
            foreach (CrescentMenuItem item in _items)
            {
                if (item != null && item.gameObject.activeSelf && item.Interactable) chain.Add(item.Button);
            }
            for (int i = 0; i < chain.Count; i++)
            {
                Navigation nav = new Navigation { mode = Navigation.Mode.Explicit };
                nav.selectOnUp = chain[(i - 1 + chain.Count) % chain.Count];
                nav.selectOnDown = chain[(i + 1) % chain.Count];
                chain[i].navigation = nav;
            }
            // Left / Right walk the tabs (each shows its page as it is reached).
            if (_page == Page.Settings && _tabs != null)
            {
                var tabs = new System.Collections.Generic.List<Button>(_tabs.TabButtons);
                for (int i = 0; i < tabs.Count; i++)
                {
                    Navigation nav = tabs[i].navigation;
                    nav.mode = Navigation.Mode.Explicit;
                    nav.selectOnLeft = tabs[(i - 1 + tabs.Count) % tabs.Count];
                    nav.selectOnRight = tabs[(i + 1) % tabs.Count];
                    if (!chain.Contains(tabs[i])) { nav.selectOnUp = chain.Count > 0 ? chain[chain.Count - 1] : null; nav.selectOnDown = chain.Count > 1 ? chain[1] : null; }
                    tabs[i].navigation = nav;
                }
            }
        }

        private void SelectFirst()
        {
            if (EventSystem.current == null) return;
            Selectable first = null;
            if (_page == Page.Settings && _tabs != null && _tabs.Controls().Count > 0) first = _tabs.Controls()[0];
            else if (_page == Page.Settings && _volumeSlider != null) first = _volumeSlider;
            else
            {
                foreach (CrescentMenuItem item in _items)
                {
                    if (item != null && item.gameObject.activeSelf && item.Interactable) { first = item.Button; break; }
                }
            }
            EventSystem.current.SetSelectedGameObject(null);
            if (first != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        // ------------------------------------------------------------------ actions

        /// <summary>Restart Chapter is off during a conversation (leave it first) and before a chapter runs.</summary>
        private static bool CanRestart()
        {
            GameManager game = GameManager.Instance;
            return game != null && game.Flow != null && game.Flow.IsRunning && !ConversationController.AnyOpen;
        }

        private void RestartChapter()
        {
            if (!CanRestart() || _leaving) return;
            Sfx.Ui(SoundIds.UiConfirm);
            if (_motion != null) StopCoroutine(_motion);
            _motion = StartCoroutine(RestartRoutine());
        }

        private IEnumerator RestartRoutine()
        {
            _leaving = true;
            _back.Disable();
            CelestialMotion motion = CelestialMotion.Instance;
            if (motion != null)
            {
                // Celestial Ember Burn: the frozen scene burns away and the chapter's first morning is underneath.
                yield return Slide(false);
                _root.SetActive(false);
                yield return null; // one frame without the menu, so the burn starts from the bare scene
                motion.BurnAround(() =>
                {
                    GameManager.Instance.RestartChapter();
                    GuardAI.ResetAll();
                    _leaving = false;
                    CloseNow(); // unfreezes and gives the input back
                });
                yield break;
            }
            yield return Slide(false, toBlack: true);
            GameManager.Instance.RestartChapter();
            GuardAI.ResetAll();
            _leaving = false;
            CloseNow(); // unfreezes and gives the input back
            _root.SetActive(true);
            yield return FadeDim(1f, 0f, 0.8f);
            _root.SetActive(false);
        }

        private void QuitToTitle()
        {
            if (_leaving) return;
            Sfx.Ui(SoundIds.QuitConfirm);
            if (_motion != null) StopCoroutine(_motion);
            _motion = StartCoroutine(QuitRoutine());
        }

        private IEnumerator QuitRoutine()
        {
            _leaving = true;
            _back.Disable();
            GameSettings.Save();
            CelestialMotion motion = CelestialMotion.Instance;
            if (motion != null)
            {
                // Celestial Astrolabe Iris: closes over the frozen scene, the title loads behind it, then it opens.
                yield return Slide(false);
                _root.SetActive(false);
                yield return null;
                motion.LoadWithIris(_titleScene);
                yield break;
            }
            yield return Slide(false, toBlack: true);
            Unfreeze();
            SceneManager.LoadScene(_titleScene);
        }

        // ------------------------------------------------------------------ settings

        private void OnVolumeSlider(float value)
        {
            GameSettings.Volume = value;
            UpdateVolumeVisuals(GameSettings.Volume);
        }

        private void RefreshSettings()
        {
            float volume = GameSettings.Volume;
            if (_volumeSlider != null) _volumeSlider.SetValueWithoutNotify(volume);
            UpdateVolumeVisuals(volume);
            AIMode mode = GameSettings.AIMode;
            if (_onlineRadio != null) _onlineRadio.sprite = mode == AIMode.Online ? _radioOn : _radioOff;
            if (_offlineRadio != null) _offlineRadio.sprite = mode == AIMode.Offline ? _radioOn : _radioOff;
            LocalModelService model = LocalModelService.Instance;
            if (_statusText != null) _statusText.text = GameSettings.AIStatusLine(mode, model != null ? model.State : (LocalModelState?)null);
            if (_tabs != null) _tabs.Refresh();
        }

        private void UpdateVolumeVisuals(float volume)
        {
            if (_volumeFill != null) _volumeFill.fillAmount = _trackPad + volume * (1f - 2f * _trackPad);
            if (_volumeValue != null) _volumeValue.text = GameSettings.VolumeLabel(volume);
        }

        private void OnModelState(LocalModelState state)
        {
            if (_page == Page.Settings) RefreshSettings();
        }

        // ------------------------------------------------------------------ motion (unscaled time: the game is frozen)

        private void Animate(bool open)
        {
            if (_motion != null) StopCoroutine(_motion);
            _motion = StartCoroutine(Slide(open));
        }

        private IEnumerator Slide(bool open, bool toBlack = false)
        {
            Color abyss = new Color32(0x07, 0x05, 0x0A, 0xFF);
            float dimFrom = _dim != null ? _dim.color.a : 0f;
            float dimTo = open ? DimAlpha : toBlack ? 1f : 0f;
            for (float t = 0f; t < SlideSeconds; t += Time.unscaledDeltaTime)
            {
                float k = open ? CelestialEase.Celestial.Evaluate(t / SlideSeconds) : CelestialEase.Veil.Evaluate(t / SlideSeconds);
                SetSlide(open ? k : 1f - k);
                if (_dim != null) _dim.color = new Color(abyss.r, abyss.g, abyss.b, Mathf.Lerp(dimFrom, dimTo, k));
                yield return null;
            }
            SetSlide(open ? 1f : 0f);
            if (_dim != null) _dim.color = new Color(abyss.r, abyss.g, abyss.b, dimTo);
            if (open) _motion = null;
        }

        // The Long Count shows the running chapter's night; not on the title (Settings only) or before a chapter runs.
        private void ShowAstrolabe()
        {
            if (_astrolabe == null) return;
            GameManager game = GameManager.Instance;
            bool running = !_settingsOnly && game != null && game.Flow != null && game.Flow.IsRunning;
            _astrolabe.gameObject.SetActive(running);
            if (running) _astrolabe.Show(game.Flow.Chapter, game.Flow.Phase);
        }

        private void SetSlide(float shown)
        {
            if (_astrolabeGroup != null) _astrolabeGroup.alpha = shown;
            if (_crescent != null) _crescent.anchoredPosition = new Vector2((1f - shown) * SlideDistance, 0f);
            if (_crescentGroup == null) return;
            _crescentGroup.alpha = shown;
            _crescentGroup.blocksRaycasts = _crescentGroup.interactable = shown > 0.01f;
        }

        private IEnumerator FadeDim(float from, float to, float seconds)
        {
            if (_dim == null) yield break;
            SetSlide(0f);
            Color c = _dim.color;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                _dim.color = new Color(c.r, c.g, c.b, Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            _dim.color = new Color(c.r, c.g, c.b, to);
        }
    }
}
