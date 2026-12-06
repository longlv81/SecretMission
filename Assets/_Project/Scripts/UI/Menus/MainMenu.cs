using System.Collections.Generic;
using SecretMission.Core;
using SecretMission.Core.Codex;
using SecretMission.Core.Localization;
using SecretMission.Core.Save;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SecretMission.UI.Menus
{
    /// <summary>
    /// Màn hình chính (Phase 6.2–6.4) trong scene <c>MainMenu</c>: Continue · New Game · Stage Select · Codex · Settings · Controls · Quit.
    /// <list type="bullet">
    /// <item><b>Continue</b> — tải stage đang dở (hokora trong save) hoặc stage đầu tiên chưa qua (<see cref="MenuRules.ContinueIndex"/>);
    /// tắt khi save trống.</item>
    /// <item><b>New Game</b> — xóa file save (giữ cài đặt PlayerPrefs) rồi vào stage đầu. Có tiến trình thì phải bấm 2 lần
    /// trong <see cref="ConfirmWindow"/> giây.</item>
    /// <item><b>Stage Select</b> — chơi lại stage đã mở (<see cref="MenuRules.IsUnlocked"/>).</item>
    /// <item><b>Codex</b> — <see cref="CodexPanel"/>: đọc các cuộn makimono kiến thức Edo đã nhặt trong màn.</item>
    /// <item><b>Settings</b> — <see cref="SettingsPanel"/>. Esc / nút B (UI Cancel) quay lại từ bảng con.</item>
    /// <item><b>Controls</b> — <see cref="ControlsPanel"/> (6.5): đổi phím bàn phím / gamepad. Đang chờ phím thì Esc
    /// chỉ hủy lần đổi, không đóng bảng.</item>
    /// </list>
    /// Prefab <c>Prefabs/UI/MainMenu_Canvas.prefab</c> dựng bởi menu <c>SecretMission ▸ Setup ▸ Build Main Menu (6.2, 6.3)</c>.
    /// </summary>
    public sealed class MainMenu : MonoBehaviour
    {
        // 1. Constants
        private const float ConfirmWindow = 3f;
        private const string NewGameText = "New Game";
        private const string ConfirmText = "Press again to erase";

        // 2. Serialized fields
        [Header("Data")]
        [SerializeField] private InputReaderSO _input;
        [SerializeField] private StageEntry[] _stages = new StageEntry[0];

        [Header("Panels")]
        [SerializeField] private GameObject _mainPanel;
        [SerializeField] private GameObject _stageSelectPanel;
        [SerializeField] private GameObject _settingsPanel;
        [SerializeField] private GameObject _controlsPanel;
        [SerializeField] private GameObject _codexPanel;

        [Header("Main")]
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _newGameButton;
        [SerializeField] private Text _newGameLabel;
        [SerializeField] private Button _stageSelectButton;
        [SerializeField] private Button _codexButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _controlsButton;
        [SerializeField] private Button _quitButton;

        [Header("Stage Select (cùng thứ tự với Stages)")]
        [SerializeField] private Button[] _stageButtons = new Button[0];
        [SerializeField] private Text[] _stageLabels = new Text[0];
        [SerializeField] private Button _stageBackButton;

        [Header("Settings")]
        [SerializeField] private SettingsPanel _settings;
        [SerializeField] private Button _settingsBackButton;

        [Header("Controls")]
        [SerializeField] private ControlsPanel _controls;
        [SerializeField] private Button _controlsBackButton;

        [Header("Codex")]
        [SerializeField] private CodexPanel _codex;
        [SerializeField] private Button _codexBackButton;

        // 3. Private fields
        private readonly List<string> _stageIds = new List<string>();
        private SaveManager _save;
        private float _confirmUntil = -1f;
        private bool _isLoading;

        // 6. Unity lifecycle
        private void OnEnable()
        {
            if (_input != null)
            {
                _input.CancelPressed += Back;
            }
            Listen(_continueButton, Continue);
            Listen(_newGameButton, NewGame);
            Listen(_stageSelectButton, ShowStageSelect);
            Listen(_codexButton, ShowCodex);
            Listen(_codexBackButton, Back);
            Listen(_settingsButton, ShowSettings);
            Listen(_controlsButton, ShowControls);
            Listen(_quitButton, Quit);
            Listen(_stageBackButton, Back);
            Listen(_settingsBackButton, Back);
            Listen(_controlsBackButton, Back);
            for (int i = 0; i < _stageButtons.Length; i++)
            {
                int index = i;   // bắt biến riêng cho từng nút
                Listen(_stageButtons[i], () => LoadStage(index));
            }
        }

        private void Start()
        {
            Time.timeScale = 1f;   // phòng khi về từ Pause Menu
            _save = SaveManager.GetOrCreate();
            if (_input != null)
            {
                _input.EnableUIInput();
            }
            if (_settings != null)
            {
                _settings.ApplySaved();
            }
            _stageIds.Clear();
            foreach (StageEntry stage in _stages)
            {
                _stageIds.Add(stage.StageId);
            }
            if (_stages.Length == 0)
            {
                GameLog.Warning("[MainMenu] Chưa có stage nào — chạy menu SecretMission ▸ Setup ▸ Build Main Menu (6.2, 6.3).",
                    this);
            }
            ShowMain(null);
        }

        private void Update()
        {
            if (_confirmUntil >= 0f && Time.unscaledTime > _confirmUntil)
            {
                ResetNewGameConfirm();
            }
        }

        private void OnDisable()
        {
            if (_input != null)
            {
                _input.CancelPressed -= Back;
            }
            Unlisten(_continueButton);
            Unlisten(_newGameButton);
            Unlisten(_stageSelectButton);
            Unlisten(_codexButton);
            Unlisten(_codexBackButton);
            Unlisten(_settingsButton);
            Unlisten(_controlsButton);
            Unlisten(_quitButton);
            Unlisten(_stageBackButton);
            Unlisten(_settingsBackButton);
            Unlisten(_controlsBackButton);
            foreach (Button button in _stageButtons)
            {
                Unlisten(button);
            }
        }

        // 8. Private methods — điều hướng bảng
        private void ShowMain(Button focus)
        {
            SetPanels(main: true, stages: false, settings: false, controls: false, codex: false);
            ResetNewGameConfirm();

            int continueIndex = ContinueIndex();
            SetInteractable(_continueButton, continueIndex != MenuRules.NoStage);
            SetInteractable(_stageSelectButton, _stages.Length > 0);
            SetInteractable(_newGameButton, _stages.Length > 0);
            LinkInteractable(_continueButton, _newGameButton, _stageSelectButton, _codexButton, _settingsButton, _controlsButton,
                _quitButton);

            Button first = _continueButton != null && _continueButton.interactable ? _continueButton : _newGameButton;
            Select(focus != null && focus.interactable ? focus : first);
        }

        private void ShowStageSelect()
        {
            SetPanels(main: false, stages: true, settings: false, controls: false, codex: false);
            var buttons = new List<Button>();
            Button firstOpen = null;
            for (int i = 0; i < _stageButtons.Length; i++)
            {
                bool hasStage = i < _stages.Length;
                bool isCleared = hasStage && IsCleared(_stages[i].StageId);
                bool isUnlocked = hasStage && MenuRules.IsUnlocked(i, _stageIds, IsCleared);
                SetInteractable(_stageButtons[i], isUnlocked);
                if (i < _stageLabels.Length && _stageLabels[i] != null && hasStage)
                {
                    _stageLabels[i].text = MenuRules.StageLabel(i, Localizer.Tr(_stages[i].DisplayName), isCleared, isUnlocked);
                }
                buttons.Add(_stageButtons[i]);
                if (isUnlocked && firstOpen == null)
                {
                    firstOpen = _stageButtons[i];
                }
            }
            buttons.Add(_stageBackButton);
            LinkInteractable(buttons.ToArray());
            Select(firstOpen != null ? firstOpen : _stageBackButton);
        }

        private void ShowSettings()
        {
            SetPanels(main: false, stages: false, settings: true, controls: false, codex: false);
            if (_settings != null && _settings.FirstSelectable != null)
            {
                Select(_settings.FirstSelectable);
            }
            else
            {
                Select(_settingsBackButton);
            }
        }

        private void ShowControls()
        {
            SetPanels(main: false, stages: false, settings: false, controls: true, codex: false);
            Select(_controls != null && _controls.FirstSelectable != null ? _controls.FirstSelectable : _controlsBackButton);
        }

        private void ShowCodex()
        {
            SetPanels(main: false, stages: false, settings: false, controls: false, codex: true);
            if (_codex != null)
            {
                _codex.Refresh(_save != null ? _save.Data : null);
            }
            Select(_codex != null && _codex.FirstSelectable != null ? _codex.FirstSelectable : _codexBackButton);
        }

        /// <summary>Esc / B / nút Back: từ bảng con về màn chính, focus lại nút đã mở bảng đó.</summary>
        private void Back()
        {
            if (_controls != null && _controls.IsBusy)
            {
                return;   // Esc đang dùng để hủy lần đổi phím — không đóng bảng
            }
            if (_controlsPanel != null && _controlsPanel.activeSelf)
            {
                ShowMain(_controlsButton);
            }
            else if (_codexPanel != null && _codexPanel.activeSelf)
            {
                ShowMain(_codexButton);
            }
            else if (_stageSelectPanel != null && _stageSelectPanel.activeSelf)
            {
                ShowMain(_stageSelectButton);
            }
            else if (_settingsPanel != null && _settingsPanel.activeSelf)
            {
                ShowMain(_settingsButton);   // tắt bảng → SettingsPanel.OnDisable lưu PlayerPrefs
            }
            else if (_confirmUntil >= 0f)
            {
                ResetNewGameConfirm();
            }
        }

        // 8. Private methods — hành động
        private void Continue()
        {
            int index = ContinueIndex();
            if (index != MenuRules.NoStage)
            {
                LoadStage(index);
            }
        }

        private void NewGame()
        {
            if (_stages.Length == 0)
            {
                return;
            }
            bool hasProgress = ContinueIndex() != MenuRules.NoStage || _save.Data.Coins > 0;
            if (hasProgress && _confirmUntil < 0f)
            {
                _confirmUntil = Time.unscaledTime + ConfirmWindow;
                if (_newGameLabel != null)
                {
                    _newGameLabel.text = Localizer.Tr(ConfirmText);
                }
                return;
            }
            ResetNewGameConfirm();
            // Cuộn Codex đã nhặt được giữ lại: kiến thức đã học không mất khi chơi lại từ đầu.
            _save.Service.DeleteSave(CodexProgress.IsCodexUnlock);
            GameLog.Info("[MainMenu] New Game — đã xóa save (giữ Codex).", this);
            LoadStage(0);
        }

        private void LoadStage(int index)
        {
            if (_isLoading || index < 0 || index >= _stages.Length)
            {
                return;
            }
            string sceneName = _stages[index].SceneName;
            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                _isLoading = true;
                SceneManager.LoadScene(sceneName);
                return;
            }
#if UNITY_EDITOR
            // Như LevelManager: scene đã dựng nhưng chưa vào Build Profiles vẫn chơi thử được trong Editor.
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets($"t:Scene {sceneName}"))
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == sceneName)
                {
                    GameLog.Warning($"[MainMenu] '{sceneName}' chưa có trong Build Profiles — Editor vẫn tải từ {path}.", this);
                    _isLoading = true;
                    UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path,
                        new LoadSceneParameters(LoadSceneMode.Single));
                    return;
                }
            }
#endif
            GameLog.Error($"[MainMenu] Không tìm thấy scene '{sceneName}' — chạy SecretMission ▸ Level ▸ Build All Stages.",
                this);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // 8. Private methods — tiện ích
        private int ContinueIndex() =>
            _save == null ? MenuRules.NoStage : MenuRules.ContinueIndex(_stageIds, _save.Data.CurrentStageId, IsCleared);

        private bool IsCleared(string stageId) => _save != null && _save.Data.IsStageCleared(stageId);

        private void ResetNewGameConfirm()
        {
            _confirmUntil = -1f;
            if (_newGameLabel != null)
            {
                _newGameLabel.text = Localizer.Tr(NewGameText);
            }
        }

        private void SetPanels(bool main, bool stages, bool settings, bool controls, bool codex)
        {
            // Tắt trước, bật sau: SettingsPanel.OnDisable lưu cài đặt trước khi bảng khác hiện.
            SetActive(_codexPanel, codex);
            SetActive(_controlsPanel, controls);
            SetActive(_settingsPanel, settings);
            SetActive(_stageSelectPanel, stages);
            SetActive(_mainPanel, main);
        }

        private static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active)
            {
                go.SetActive(active);
            }
        }

        private static void SetInteractable(Selectable selectable, bool interactable)
        {
            if (selectable != null)
            {
                selectable.interactable = interactable;
            }
        }

        /// <summary>Lên/xuống vòng tròn qua các nút đang bấm được (bỏ qua nút khóa / Continue khi chưa có save).</summary>
        private static void LinkInteractable(params Selectable[] selectables)
        {
            var active = new List<Selectable>();
            foreach (Selectable selectable in selectables)
            {
                if (selectable != null && selectable.interactable)
                {
                    active.Add(selectable);
                }
            }
            for (int i = 0; i < active.Count; i++)
            {
                Navigation navigation = active[i].navigation;
                navigation.mode = Navigation.Mode.Explicit;
                navigation.selectOnUp = active[(i - 1 + active.Count) % active.Count];
                navigation.selectOnDown = active[(i + 1) % active.Count];
                active[i].navigation = navigation;
            }
        }

        private static void Select(Selectable selectable)
        {
            if (EventSystem.current != null && selectable != null)
            {
                EventSystem.current.SetSelectedGameObject(selectable.gameObject);
            }
        }

        private static void Listen(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.AddListener(action);
            }
        }

        private static void Unlisten(Button button)
        {
            if (button != null)
            {
                button.onClick.RemoveAllListeners();   // chỉ gỡ listener runtime; prefab không có listener lưu sẵn
            }
        }
    }
}
