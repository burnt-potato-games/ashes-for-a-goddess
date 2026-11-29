// AI-assisted: Claude Code, 22.11.2026, title screen buttons: New Game, Continue (only with a save), Quit (Phase 8). Reviewed by: pending.
using Ashes.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ashes.UI
{
    /// <summary>
    /// In the Title scene with P_GameManager (start mode WaitForTitle). New Game / Continue load the Palace;
    /// GameManager keeps the chapter across the load and DayNightManager shows it. Settings comes in Phase 15.
    /// </summary>
    public class TitleMenu : MonoBehaviour
    {
        [SerializeField] private string _palaceScene = "Palace";
        [SerializeField] private Button _newGameButton;
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _quitButton;

        private bool _loading;

        private void Start()
        {
            if (_newGameButton != null) _newGameButton.onClick.AddListener(NewGame);
            if (_continueButton != null)
            {
                _continueButton.onClick.AddListener(Continue);
                _continueButton.interactable = GameManager.Instance != null && GameManager.Instance.HasSave;
            }
            if (_quitButton != null) _quitButton.onClick.AddListener(Quit);
        }

        public void NewGame()
        {
            if (_loading || GameManager.Instance == null) return;
            _loading = true;
            GameManager.Instance.StartInScene(_palaceScene, false);
        }

        public void Continue()
        {
            if (_loading || GameManager.Instance == null || !GameManager.Instance.HasSave) return;
            _loading = true;
            GameManager.Instance.StartInScene(_palaceScene, true);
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
