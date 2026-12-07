using UnityEngine;
using UnityEngine.UI;

namespace Week3
{
    /// <summary>
    /// HUD and end-of-level panels: coin counter, lives, sound toggle, level complete and game over.
    /// Everything is bound in one place so the scene stays easy to rewire in the Inspector.
    /// </summary>
    public class HudUI : MonoBehaviour
    {
        [Header("HUD labels")]
        public Text coinText;
        public Text livesText;
        public Text muteLabel;

        [Header("Buttons")]
        public Button muteButton;
        public Button playAgainButton;
        public Button retryButton;
        public Button startButton;
        public Button pauseButton;
        public Button resumeButton;
        public Button returnToMenuButton;

        [Header("Panels")]
        public GameObject completePanel;
        public GameObject gameOverPanel;
        public GameObject mainMenuPanel;
        public GameObject pausePanel;

        void Start()
        {
            if (completePanel != null) completePanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.StateChanged += Refresh;
                GameManager.Instance.LevelCompleted += ShowComplete;
                GameManager.Instance.GameOver += ShowGameOver;
                GameManager.Instance.FlowStateChanged += RefreshFlow;
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.MuteChanged += OnMuteChanged;
                OnMuteChanged(AudioManager.Instance.IsMuted);
            }

            if (muteButton != null) muteButton.onClick.AddListener(OnMuteClicked);
            if (playAgainButton != null) playAgainButton.onClick.AddListener(Restart);
            if (retryButton != null) retryButton.onClick.AddListener(Restart);
            if (startButton != null) startButton.onClick.AddListener(StartGame);
            if (pauseButton != null) pauseButton.onClick.AddListener(PauseGame);
            if (resumeButton != null) resumeButton.onClick.AddListener(ResumeGame);
            if (returnToMenuButton != null) returnToMenuButton.onClick.AddListener(ReturnToMainMenu);

            Refresh();
            RefreshFlow();
        }

        void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StateChanged -= Refresh;
                GameManager.Instance.LevelCompleted -= ShowComplete;
                GameManager.Instance.GameOver -= ShowGameOver;
                GameManager.Instance.FlowStateChanged -= RefreshFlow;
            }
            if (AudioManager.Instance != null) AudioManager.Instance.MuteChanged -= OnMuteChanged;
        }

        void Refresh()
        {
            if (GameManager.Instance == null) return;
            if (coinText != null)
                coinText.text = string.Format("Coins  {0} / {1}", GameManager.Instance.Coins, GameManager.Instance.TotalCoins);
            if (livesText != null)
                livesText.text = string.Format("Lives  {0}", Mathf.Max(0, GameManager.Instance.Lives));
        }

        void ShowComplete()
        {
            if (completePanel != null) completePanel.SetActive(true);
            RefreshFlow();
        }

        void ShowGameOver()
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(true);
            RefreshFlow();
        }

        void OnMuteClicked()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.ToggleMute();
        }

        void OnMuteChanged(bool muted)
        {
            if (muteLabel != null) muteLabel.text = muted ? "Muted" : "Sound";
        }

        void Restart()
        {
            if (GameManager.Instance != null) GameManager.Instance.RestartLevel();
        }

        void StartGame()
        {
            if (GameManager.Instance != null) GameManager.Instance.StartGame();
        }

        void PauseGame()
        {
            if (GameManager.Instance != null) GameManager.Instance.PauseGame();
        }

        void ResumeGame()
        {
            if (GameManager.Instance != null) GameManager.Instance.ResumeGame();
        }

        void ReturnToMainMenu()
        {
            if (GameManager.Instance != null) GameManager.Instance.ReturnToMainMenu();
        }

        void RefreshFlow()
        {
            if (GameManager.Instance == null) return;
            bool menu = GameManager.Instance.IsAtMainMenu;
            bool paused = GameManager.Instance.IsPaused;
            bool ended = GameManager.Instance.IsFinished;
            if (mainMenuPanel != null) mainMenuPanel.SetActive(menu);
            if (pausePanel != null) pausePanel.SetActive(paused);
            if (pauseButton != null) pauseButton.gameObject.SetActive(!menu && !paused && !ended);
        }
    }
}
