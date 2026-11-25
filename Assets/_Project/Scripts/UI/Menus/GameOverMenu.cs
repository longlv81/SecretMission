using System.Collections;
using SecretMission.Core;
using SecretMission.Core.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SecretMission.UI.Menus
{
    /// <summary>
    /// Màn Game Over (6.3): nghe kênh <c>OnGameOver</c> (StageRespawner bắn khi Ninja hết mạng), chờ
    /// <see cref="_showDelay"/> giây thời gian thật cho xong animation tử trận rồi hiện khung washi
    /// <i>Retry Stage · Main Menu</i>. Retry tải lại màn từ đầu (hokora của màn đã bị xóa khỏi save, mạng đầy lại).
    /// Prefab <c>Prefabs/UI/GameOver_Canvas.prefab</c> dựng bởi menu Build HUD + Pause Menu (6.1, 6.2).
    /// </summary>
    public sealed class GameOverMenu : MonoBehaviour
    {
        // 1. Constants
        private const string MainMenuSceneName = "MainMenu";

        // 2. Serialized fields
        [SerializeField] private InputReaderSO _input;
        [SerializeField] private VoidEventChannelSO _gameOverChannel;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _retryButton;
        [SerializeField] private Button _mainMenuButton;

        [Tooltip("Chờ (s, thời gian thật) sau khi hết mạng rồi mới hiện bảng.")]
        [SerializeField, Min(0f)] private float _showDelay = 1.2f;

        // 4. Properties
        public bool IsShowing { get; private set; }

        // 6. Unity lifecycle
        private void Awake()
        {
            if (_panel != null)
            {
                _panel.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (_gameOverChannel != null)
            {
                _gameOverChannel.Raised += OnGameOver;
            }
            if (_retryButton != null)
            {
                _retryButton.onClick.AddListener(Retry);
            }
            if (_mainMenuButton != null)
            {
                _mainMenuButton.onClick.AddListener(QuitToMainMenu);
            }
        }

        private void OnDisable()
        {
            if (_gameOverChannel != null)
            {
                _gameOverChannel.Raised -= OnGameOver;
            }
            if (_retryButton != null)
            {
                _retryButton.onClick.RemoveListener(Retry);
            }
            if (_mainMenuButton != null)
            {
                _mainMenuButton.onClick.RemoveListener(QuitToMainMenu);
            }
        }

        // 8. Private methods
        private void OnGameOver()
        {
            if (!IsShowing)
            {
                StartCoroutine(Show());
            }
        }

        private IEnumerator Show()
        {
            IsShowing = true;
            if (_input != null)
            {
                _input.EnableUIInput();   // Ninja đứng yên, Pause (map Player) không mở được
            }
            yield return new WaitForSecondsRealtime(_showDelay);
            if (_panel != null)
            {
                _panel.SetActive(true);
            }
            if (EventSystem.current != null && _retryButton != null)
            {
                EventSystem.current.SetSelectedGameObject(_retryButton.gameObject);
            }
        }

        private void Retry() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        private void QuitToMainMenu()
        {
            if (!Application.CanStreamedLevelBeLoaded(MainMenuSceneName))
            {
                GameLog.Warning($"[GameOver] Scene '{MainMenuSceneName}' chưa có trong Build Profiles — chạy menu " +
                    "SecretMission ▸ Setup ▸ Build Main Menu (6.2, 6.3).", this);
                return;
            }
            SceneManager.LoadScene(MainMenuSceneName);
        }
    }
}
