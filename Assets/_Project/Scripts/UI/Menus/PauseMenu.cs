using SecretMission.Core;
using SecretMission.Core.Timing;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SecretMission.UI.Menus
{
    /// <summary>
    /// Pause Menu trong màn (Phase 6.2): bấm Pause (Esc / Start) → dừng game, mở khung giấy washi với
    /// Tiếp tục · Chơi lại màn · Về màn hình chính. Esc / nút B (UI Cancel) hoặc Tiếp tục → chơi tiếp.
    /// Dừng game = hủy Hit-Stop đang chạy rồi đặt <c>Time.timeScale = 0</c> (CLAUDE.md Phase 2.3 — chỉ HitStopManager và
    /// Pause Menu được đụng timeScale), chuyển input sang map UI để Ninja không nhận lệnh.
    /// Prefab <c>Prefabs/UI/PauseMenu_Canvas.prefab</c> dựng bởi menu Build HUD + Pause Menu (6.1, 6.2).
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        // 1. Constants
        private const string MainMenuSceneName = "MainMenu";

        // 2. Serialized fields
        [SerializeField] private InputReaderSO _input;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _mainMenuButton;

        // 4. Properties
        public bool IsPaused { get; private set; }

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
            if (_input != null)
            {
                _input.PausePressed += Pause;
                _input.CancelPressed += Resume;
            }
            AddListener(_resumeButton, Resume);
            AddListener(_restartButton, RestartStage);
            AddListener(_mainMenuButton, QuitToMainMenu);
        }

        private void OnDisable()
        {
            if (_input != null)
            {
                _input.PausePressed -= Pause;
                _input.CancelPressed -= Resume;
            }
            RemoveListener(_resumeButton, Resume);
            RemoveListener(_restartButton, RestartStage);
            RemoveListener(_mainMenuButton, QuitToMainMenu);
            if (IsPaused)
            {
                // Scene bị hủy khi đang dừng (thoát Play Mode...) — đừng để game kẹt ở timeScale 0.
                Time.timeScale = 1f;
                IsPaused = false;
            }
        }

        // 7. Public methods
        public void Pause()
        {
            if (IsPaused)
            {
                return;
            }
            if (HitStopManager.HasInstance)
            {
                HitStopManager.Instance.Cancel();
            }
            IsPaused = true;
            Time.timeScale = 0f;
            if (_input != null)
            {
                _input.EnableUIInput();
            }
            if (_panel != null)
            {
                _panel.SetActive(true);
            }
            if (EventSystem.current != null && _resumeButton != null)
            {
                // Chọn sẵn "Tiếp tục" để bàn phím / gamepad điều hướng được ngay.
                EventSystem.current.SetSelectedGameObject(_resumeButton.gameObject);
            }
        }

        public void Resume()
        {
            if (!IsPaused)
            {
                return;
            }
            Unpause();
            if (_input != null)
            {
                _input.EnableGameplayInput();
            }
        }

        // 8. Private methods
        private void RestartStage()
        {
            Unpause();
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void QuitToMainMenu()
        {
            if (!Application.CanStreamedLevelBeLoaded(MainMenuSceneName))
            {
                GameLog.Warning($"[PauseMenu] Scene '{MainMenuSceneName}' chưa có trong Build Profiles — chạy menu " +
                    "SecretMission ▸ Setup ▸ Setup Bootstrap (0.7).", this);
                return;
            }
            Unpause();
            if (_input != null)
            {
                _input.EnableUIInput();
            }
            SceneManager.LoadScene(MainMenuSceneName);
        }

        private void Unpause()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (_panel != null)
            {
                _panel.SetActive(false);
            }
        }

        private static void AddListener(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.AddListener(action);
            }
        }

        private static void RemoveListener(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.RemoveListener(action);
            }
        }
    }
}
