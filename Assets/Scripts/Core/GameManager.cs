using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Week3
{
    /// <summary>
    /// Owns the level state: coins collected, lives, respawn, level complete and game over.
    /// Other scripts talk to it through GameManager.Instance.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Rules")]
        [SerializeField] int startingLives = 3;
        [SerializeField] float respawnDelay = 1.1f;
        [Tooltip("Lose a life and respawn if the player falls this far below the spawn point.")]
        [SerializeField] float fallDeathDistance = 12f;

        [Header("References")]
        [SerializeField] PlayerController player;
        [SerializeField] Transform spawnPoint;

        [Header("Mobile performance")]
        [Tooltip("60 is smooth on most phones; 30 saves battery and heat.")]
        [SerializeField] int targetFrameRate = 60;

        public int Coins { get; private set; }
        public int TotalCoins { get; private set; }
        public int Lives { get; private set; }
        public float ElapsedTime { get; private set; }
        public bool IsFinished { get; private set; }
        public bool IsPaused { get; private set; }
        public bool IsAtMainMenu { get; private set; }

        static bool startAtMainMenuOnLoad = true;

        public event Action StateChanged;      // coins or lives changed
        public event Action LevelCompleted;
        public event Action GameOver;
        public event Action FlowStateChanged;

        bool dying;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 0f;
            // Mobile defaults: an explicit frame-rate cap, no vSync, screen stays awake while playing.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFrameRate;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            if (Instance == this) Instance = null;
        }

        /// <summary>Called by the level builder once the scene objects exist.</summary>
        public void Setup(PlayerController playerController, Transform playerSpawn)
        {
            player = playerController;
            spawnPoint = playerSpawn;
        }

        void Start()
        {
            TotalCoins = FindObjectsOfType<Coin>().Length;
            Lives = startingLives;
            if (player != null && spawnPoint != null) player.Teleport(spawnPoint.position);
            StateChanged?.Invoke();
            if (startAtMainMenuOnLoad) ShowMainMenu();
            else StartGame();
        }

        void Update()
        {
            if (!IsFinished) ElapsedTime += Time.deltaTime;
            // Catch missed collisions or falls off the edge so the runner cannot disappear
            // below the world and accumulate an enormous, imprecise transform position.
            if (!IsAtMainMenu && !IsPaused && !IsFinished && !dying
                && player != null && player.gameObject.activeInHierarchy
                && spawnPoint != null
                && player.transform.position.y < spawnPoint.position.y - fallDeathDistance)
            {
                PlayerDied();
            }

            // Keyboard shortcut in the Editor: R restarts the level.
            if (Input.GetKeyDown(KeyCode.R)) RestartLevel();
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) TogglePause();
            if (IsAtMainMenu && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) StartGame();
        }

        public void StartGame()
        {
            IsAtMainMenu = false;
            IsPaused = false;
            startAtMainMenuOnLoad = false;
            Time.timeScale = 1f;
            FlowStateChanged?.Invoke();
        }

        public void ShowMainMenu()
        {
            IsAtMainMenu = true;
            IsPaused = false;
            Time.timeScale = 0f;
            FlowStateChanged?.Invoke();
        }

        public void PauseGame()
        {
            if (IsAtMainMenu || IsFinished || IsPaused) return;
            IsPaused = true;
            Time.timeScale = 0f;
            FlowStateChanged?.Invoke();
        }

        public void ResumeGame()
        {
            if (!IsPaused) return;
            IsPaused = false;
            Time.timeScale = 1f;
            FlowStateChanged?.Invoke();
        }

        public void TogglePause()
        {
            if (IsPaused) ResumeGame();
            else PauseGame();
        }

        public void ReturnToMainMenu()
        {
            startAtMainMenuOnLoad = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void AddCoin(int amount)
        {
            AddCoin();
        }

        public void AddCoin()
        {
            Coins++;
            StateChanged?.Invoke();
        }

        /// <summary>Player was hurt: lose a life, show the burst, respawn or end the run.</summary>
        public void PlayerDied()
        {
            if (IsFinished || dying) return;
            dying = true;

            Lives--;
            StateChanged?.Invoke();

            if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.Death);

            if (player != null)
            {
                ParticleBurst.Spawn(player.transform.position + Vector3.up * 0.5f, new Color(0.85f, 0.25f, 0.3f), 26);
                player.gameObject.SetActive(false);
            }

            StartCoroutine(AfterDeath());
        }

        IEnumerator AfterDeath()
        {
            yield return new WaitForSeconds(respawnDelay);

            if (Lives <= 0)
            {
                IsFinished = true;
                GameOver?.Invoke();
                yield break;
            }

            if (player != null && spawnPoint != null) player.Respawn(spawnPoint.position);
            dying = false;
        }

        public void ReachFinish()
        {
            if (IsFinished) return;
            IsFinished = true;
            if (player != null) player.CelebrateWithTrophy();
            if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.Win);
            LevelCompleted?.Invoke();
        }

        public void RestartLevel()
        {
            startAtMainMenuOnLoad = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
