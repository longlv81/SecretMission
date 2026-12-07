using System;
using SecretMission.Core.Settings;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SecretMission.Core
{
    /// <summary>
    /// Cầu nối duy nhất giữa Input System và game (CLAUDE.md mục 3.1). Gameplay/UI không đọc
    /// InputAction trực tiếp mà đăng ký event ở đây → dễ đổi phím, dễ giả lập input trong test.
    /// Chỉ một map bật tại một thời điểm: Player (gameplay) hoặc UI (menu, pause).
    /// </summary>
    [CreateAssetMenu(menuName = "SecretMission/Input/Input Reader", fileName = "InputReader_Main")]
    public sealed class InputReaderSO : ScriptableObject
    {
        // Tên phải khớp InputSystem_Actions.inputactions — EditMode test kiểm tra điều này.
        internal const string PlayerMapName = "Player";
        internal const string UIMapName = "UI";
        internal const string MoveActionName = "Move";
        internal const string JumpActionName = "Jump";
        internal const string DashActionName = "Dash";
        internal const string AttackActionName = "Attack";
        internal const string InteractActionName = "Interact";
        internal const string NinjutsuActionName = "Ninjutsu";
        internal const string PauseActionName = "Pause";
        internal const string CancelActionName = "Cancel";

        [SerializeField] private InputActionAsset _actions;

        /// <summary>
        /// Bản sao runtime của <see cref="_actions"/>. Asset gốc cũng là project-wide actions
        /// (<c>InputSystem.actions</c>) mà Input System tự bật/hủy state khi vào/thoát Play Mode; dùng chung
        /// một InputActionState với nó khiến map của reader dính state đã bị hủy
        /// ("Control index out of range", NullReferenceException trong BindingState). Bản sao có state riêng.
        /// </summary>
        private InputActionAsset _runtimeActions;
        private InputActionMap _playerMap;
        private InputActionMap _uiMap;
        private InputAction _move;
        private InputAction _jump;
        private InputAction _dash;
        private InputAction _attack;
        private InputAction _interact;
        private InputAction _ninjutsu;
        private InputAction _pause;
        private InputAction _cancel;
        private bool _isInitialized;

        /// <summary>Hướng di chuyển hiện tại (đọc trong Update/FixedUpdate của Player).</summary>
        public Vector2 Move { get; private set; }

        /// <summary>Đang giữ nút nhảy — dùng cho variable jump height.</summary>
        public bool IsJumpHeld { get; private set; }

        public bool IsGameplayInputEnabled => _isInitialized && _playerMap.enabled;

        public event Action<Vector2> MoveChanged;
        public event Action JumpPressed;
        public event Action JumpReleased;
        public event Action DashPressed;
        public event Action AttackPressed;

        /// <summary>Vào / buông thế kết ấn (nhẫn thuật). Mặc định E / LB.</summary>
        public event Action NinjutsuPressed;

        /// <summary>Bắn khi giữ đủ lâu (action Interact dùng Hold interaction) — tránh kích hoạt nhầm hokora.</summary>
        public event Action InteractPerformed;

        public event Action PausePressed;

        /// <summary>Esc / B trong map UI — đóng menu, thoát Pause.</summary>
        public event Action CancelPressed;

#if UNITY_EDITOR
        private void OnEnable() => UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
#endif

        private void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
#endif
            Teardown();
        }

        /// <summary>Bật điều khiển nhân vật, tắt điều khiển menu.</summary>
        public void EnableGameplayInput()
        {
            Initialize();
            _uiMap.Disable();
            _playerMap.Enable();
        }

        /// <summary>Bật điều khiển menu (Pause, Stage Result...), tắt điều khiển nhân vật.</summary>
        public void EnableUIInput()
        {
            Initialize();
            _playerMap.Disable();
            ResetGameplayState();
            _uiMap.Enable();
        }

        /// <summary>Tắt toàn bộ — dùng khi chuyển cảnh, cutscene.</summary>
        public void DisableAllInput()
        {
            if (!_isInitialized)
            {
                return;
            }

            _playerMap.Disable();
            _uiMap.Disable();
            ResetGameplayState();
        }

        /// <summary>Action của map Player theo tên (màn đổi phím 6.5). Null nếu không có.</summary>
        public InputAction FindPlayerAction(string actionName)
        {
            Initialize();
            return _playerMap.FindAction(actionName);
        }

        /// <summary>Lưu mọi phím đã đổi vào PlayerPrefs (<see cref="GameSettings.BindingOverridesJson"/>).</summary>
        public void SaveBindingOverrides()
        {
            Initialize();
            var store = new SettingsStore();
            GameSettings settings = store.Load();
            settings.BindingOverridesJson = _runtimeActions.SaveBindingOverridesAsJson();
            store.Save(settings);
        }

        /// <summary>Trả mọi phím về mặc định của file .inputactions và lưu lại.</summary>
        public void ResetBindingOverrides()
        {
            Initialize();
            _runtimeActions.RemoveAllBindingOverrides();
            SaveBindingOverrides();
        }

        // Khởi tạo lười thay vì trong OnEnable: OnEnable của ScriptableObject chạy cả lúc
        // Editor load asset (chưa Play), khi đó không nên đụng tới InputAction.
        private void Initialize()
        {
            if (_isInitialized)
            {
                return;
            }

            if (_actions == null)
            {
                throw new InvalidOperationException($"{name}: chưa gán InputActionAsset.");
            }

            _runtimeActions = Instantiate(_actions);
            _runtimeActions.name = $"{_actions.name} ({name})";
            ApplySavedBindingOverrides();
            _playerMap = _runtimeActions.FindActionMap(PlayerMapName, throwIfNotFound: true);
            _uiMap = _runtimeActions.FindActionMap(UIMapName, throwIfNotFound: true);

            _move = _playerMap.FindAction(MoveActionName, throwIfNotFound: true);
            _jump = _playerMap.FindAction(JumpActionName, throwIfNotFound: true);
            _dash = _playerMap.FindAction(DashActionName, throwIfNotFound: true);
            _attack = _playerMap.FindAction(AttackActionName, throwIfNotFound: true);
            _interact = _playerMap.FindAction(InteractActionName, throwIfNotFound: true);
            _ninjutsu = _playerMap.FindAction(NinjutsuActionName, throwIfNotFound: true);
            _pause = _playerMap.FindAction(PauseActionName, throwIfNotFound: true);
            _cancel = _uiMap.FindAction(CancelActionName, throwIfNotFound: true);

            _move.performed += OnMove;
            _move.canceled += OnMove;
            _jump.performed += OnJumpPerformed;
            _jump.canceled += OnJumpCanceled;
            _dash.performed += OnDashPerformed;
            _attack.performed += OnAttackPerformed;
            _interact.performed += OnInteractPerformed;
            _ninjutsu.performed += OnNinjutsuPerformed;
            _pause.performed += OnPausePerformed;
            _cancel.performed += OnCancelPerformed;

            _isInitialized = true;
        }

        /// <summary>
        /// Áp phím người chơi đã đổi (6.5) lên bản sao runtime. Bản sao bị hủy khi thoát Play Mode nên mỗi lần
        /// <see cref="Initialize"/> đều nạp lại từ PlayerPrefs.
        /// </summary>
        private void ApplySavedBindingOverrides()
        {
            string json = new SettingsStore().Load().BindingOverridesJson;
            if (string.IsNullOrEmpty(json))
            {
                return;
            }
            try
            {
                _runtimeActions.LoadBindingOverridesFromJson(json);
            }
            catch (Exception exception)
            {
                GameLog.Warning($"{name}: không đọc được phím đã đổi ({exception.Message}) → dùng phím mặc định.");
            }
        }

        private void Teardown()
        {
            if (!_isInitialized)
            {
                return;
            }

            _move.performed -= OnMove;
            _move.canceled -= OnMove;
            _jump.performed -= OnJumpPerformed;
            _jump.canceled -= OnJumpCanceled;
            _dash.performed -= OnDashPerformed;
            _attack.performed -= OnAttackPerformed;
            _interact.performed -= OnInteractPerformed;
            _ninjutsu.performed -= OnNinjutsuPerformed;
            _pause.performed -= OnPausePerformed;
            _cancel.performed -= OnCancelPerformed;

            _playerMap.Disable();
            _uiMap.Disable();
            if (Application.isPlaying)
            {
                Destroy(_runtimeActions);
            }
            else
            {
                DestroyImmediate(_runtimeActions);
            }
            _runtimeActions = null;

            ResetGameplayState();
            _isInitialized = false;
        }

#if UNITY_EDITOR
        // Dự án tắt Domain Reload khi vào Play Mode (Project Settings ▸ Editor ▸ Enter Play Mode Options),
        // nên field của ScriptableObject sống qua nhiều lần Play, còn Input System thì hủy InputActionState
        // của asset khi thoát Play Mode. Nếu giữ nguyên map/action đã cache, lần Play sau bấm phím sẽ ném
        // NullReferenceException trong InputActionState.BindingState. Gỡ sạch ở hai đầu Play Mode để
        // Initialize() lần sau lấy lại map/action mới.
        private void OnPlayModeStateChanged(UnityEditor.PlayModeStateChange change)
        {
            if (change == UnityEditor.PlayModeStateChange.ExitingPlayMode
                || change == UnityEditor.PlayModeStateChange.ExitingEditMode)
            {
                DisableAllInput();
                Teardown();
            }
        }
#endif

        private void ResetGameplayState()
        {
            Move = Vector2.zero;
            IsJumpHeld = false;
        }

        private void OnMove(InputAction.CallbackContext context)
        {
            Move = context.ReadValue<Vector2>();
            MoveChanged?.Invoke(Move);
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            IsJumpHeld = true;
            JumpPressed?.Invoke();
        }

        private void OnJumpCanceled(InputAction.CallbackContext context)
        {
            IsJumpHeld = false;
            JumpReleased?.Invoke();
        }

        private void OnDashPerformed(InputAction.CallbackContext context) => DashPressed?.Invoke();

        private void OnAttackPerformed(InputAction.CallbackContext context) => AttackPressed?.Invoke();

        private void OnInteractPerformed(InputAction.CallbackContext context) => InteractPerformed?.Invoke();

        private void OnNinjutsuPerformed(InputAction.CallbackContext context) => NinjutsuPressed?.Invoke();

        private void OnPausePerformed(InputAction.CallbackContext context) => PausePressed?.Invoke();

        private void OnCancelPerformed(InputAction.CallbackContext context) => CancelPressed?.Invoke();
    }
}
