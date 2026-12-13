using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>
    /// A small paper sheet asking whether to return to the title (no, with Esc, or yes). Pauses the current game
    /// until the player answers.
    /// </summary>
    public sealed class ReturnToMenuPanel : BasePanel
    {
        [SerializeField] Button yesButton;
        [SerializeField] Button noButton;

        float previousTimeScale = 1f;
        bool previousUiPaused;
        GameManager pausedGame;
        bool open;

        public override UIPanelType TypeOfPanel => UIPanelType.RETURN_TO_MENU_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.WINDOW;
        public override UIPanelLayer Layer => UIPanelLayer.Overlay;

        void Awake()
        {
            yesButton.onClick.AddListener(ConfirmReturn);
            noButton.onClick.AddListener(OnClose);
            CasinoTheme.ApplyFonts(transform);
        }

        public override void OnEnter(params object[] datas)
        {
            gameObject.SetActive(true);
            if (open)
                return;

            open = true;
            previousTimeScale = Time.timeScale;
            pausedGame = GameManager.Instance;
            previousUiPaused = pausedGame != null && pausedGame.IsUiPaused;
            pausedGame?.SetUiPaused(true);
            Time.timeScale = 0f;
        }

        public override void OnExit()
        {
            RestorePause();
            gameObject.SetActive(false);
        }

        public override void OnClose() => UIManager.Instance.ClosePanel(TypeOfPanel);

        void OnDisable() => RestorePause();

        void RestorePause()
        {
            if (!open)
                return;
            open = false;
            Time.timeScale = previousTimeScale;
            if (pausedGame != null)
                pausedGame.SetUiPaused(previousUiPaused);
            pausedGame = null;
        }

        public void ConfirmReturn()
        {
            if (!open)
                return;

            var game = pausedGame;
            var scene = game != null ? game.gameObject.scene : gameObject.scene;
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path)
                || !Application.CanStreamedLevelBeLoaded(scene.path))
            {
                Debug.LogError("[ReturnToMenuPanel] The game scene must be in the build scene list to return to its title screen.", this);
                return;
            }

            OnClose();
            game?.EndSessionForMainMenu();
            PlayerPrefs.Save();
            // The new title screen starts unpaused, even when the previous game was already paused.
            Time.timeScale = 1f;
            UIManager.ResetForSceneReload();
            SceneManager.LoadScene(scene.path);
        }
    }
}
