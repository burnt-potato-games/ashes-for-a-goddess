// AI-assisted: Claude Code, 22.11.2026, title screen buttons: New Game, Continue (only with a save), Quit (Phase 8; Settings opens the Celestial Settings page, the Celestial Opening and loading ritual: Phase 15, 04.12.2026; the Celestial title menu row: Phase 15 step 7; the Prologue video before New Game: Phase 14, 09.12.2026). Reviewed by: pending.
using Ashes.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>
    /// In the Title scene with P_GameManager (start mode WaitForTitle). New Game / Continue load the Palace;
    /// GameManager keeps the chapter across the load and DayNightManager shows it. Settings opens UI_PauseMenu
    /// in its Settings-only mode.
    /// </summary>
    public class TitleMenu : MonoBehaviour
    {
        [SerializeField] private string _palaceScene = "Palace";
        [SerializeField] private Button _newGameButton;
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _quitButton;
        [Tooltip("UI_PauseMenu in Settings-only mode; found in the scene when empty.")]
        [SerializeField] private PauseMenu _settings;
        [Tooltip("Celestial title: the row of menu items, which rises in when the menu shows (optional).")]
        [SerializeField] private CanvasGroup _menuRow;
        [Tooltip("Celestial title: embers rise from below and dust drifts (the kit's Opening loop), optional.")]
        [SerializeField] private CelestialParticles _ambience;

        private bool _loading;

        private void Start()
        {
            if (_newGameButton != null) _newGameButton.onClick.AddListener(NewGame);
            if (_continueButton != null)
            {
                _continueButton.onClick.AddListener(Continue);
                bool hasSave = GameManager.Instance != null && GameManager.Instance.HasSave;
                _continueButton.interactable = hasSave;
                CrescentMenuItem item = _continueButton.GetComponent<CrescentMenuItem>();
                if (item != null) item.Interactable = hasSave; // dims to Ash like the pause menu's disabled items
            }
            if (_settings == null) _settings = FindFirstObjectByType<PauseMenu>();
            if (_settingsButton != null)
            {
                _settingsButton.onClick.AddListener(OpenSettings);
                _settingsButton.gameObject.SetActive(_settings != null);
            }
            if (_quitButton != null) _quitButton.onClick.AddListener(Quit);
            if (_ambience != null)
            {
                _ambience.Emit(CelestialParticleKind.Rise, 6f, CelestialHue.Ember);
                _ambience.Emit(CelestialParticleKind.Dust, 8f, CelestialHue.Star);
            }

            // The Celestial Opening plays once per session before the menu shows (Phase 15).
            CelestialMotion motion = CelestialMotion.Instance;
            if (motion != null && !CelestialMotion.OpeningPlayed)
            {
                SetMenuVisible(false);
                if (!motion.PlayOpening(() => SetMenuVisible(true))) SetMenuVisible(true);
            }
        }

        private void SetMenuVisible(bool visible)
        {
            if (this == null) return;
            CanvasGroup group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
            if (!visible) return;
            if (_menuRow != null) StartCoroutine(RiseIn());
            if (UnityEngine.EventSystems.EventSystem.current != null && _newGameButton != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(_newGameButton.gameObject);
        }

        // The menu row rises in under the title (Celestial ease, 0.7 s), like the kit's "press any key" line.
        private System.Collections.IEnumerator RiseIn()
        {
            var rect = (RectTransform)_menuRow.transform;
            Vector2 rest = rect.anchoredPosition;
            for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime)
            {
                float k = CelestialEase.Celestial.Evaluate(t / 0.7f);
                _menuRow.alpha = k;
                rect.anchoredPosition = rest + new Vector2(0f, -20f * (1f - k));
                yield return null;
            }
            _menuRow.alpha = 1f;
            rect.anchoredPosition = rest;
        }

        public void NewGame()
        {
            if (_loading || GameManager.Instance == null) return;
            _loading = true;
            // The Prologue "Ash" plays first (StoryVideo, Phase 14); without the clip the game starts at once.
            if (!StoryVideo.Play(StoryVideo.Prologue, () => Load(false))) Load(false);
        }

        public void Continue()
        {
            if (_loading || GameManager.Instance == null || !GameManager.Instance.HasSave) return;
            _loading = true;
            Load(true);
        }

        // With UI_CelestialMotion in the scene the palace loads behind the Celestial loading ritual.
        private void Load(bool continueGame)
        {
            GameManager game = GameManager.Instance;
            CelestialMotion motion = CelestialMotion.Instance;
            if (motion == null)
            {
                game.StartInScene(_palaceScene, continueGame);
                return;
            }
            bool sawLoading = false;
            motion.LoadWithRitual(
                () => game.StartInScene(_palaceScene, continueGame),
                () => game.LoadProgress,
                () =>
                {
                    if (game.IsLoading) sawLoading = true;
                    return sawLoading && !game.IsLoading;
                });
        }

        public void OpenSettings()
        {
            if (!_loading && _settings != null) _settings.Open();
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
