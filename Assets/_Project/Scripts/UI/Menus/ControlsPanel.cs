using System.Collections;
using SecretMission.Core;
using SecretMission.Core.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SecretMission.UI.Menus
{
    /// <summary>
    /// Bảng Controls (6.5): mỗi hàng là một action (Jump, Attack, Dash, Interact, Ninjutsu) với một nút bàn phím và một nút
    /// gamepad. Bấm nút → chờ phím mới (Esc hủy). Phím trùng action khác thì hai action đổi phím cho nhau.
    /// Lưu ngay vào PlayerPrefs qua <see cref="InputReaderSO.SaveBindingOverrides"/>; reader nạp lại mỗi lần khởi tạo.
    /// Di chuyển (WASD / mũi tên / cần analog) và Pause cố định, không đổi.
    /// </summary>
    public sealed class ControlsPanel : MonoBehaviour
    {
        // 1. Constants
        /// <summary>Chờ nhả phím vừa gán trước khi menu nhận Submit / Cancel lại (tránh tự mở đổi phím lần nữa).</summary>
        private const float SettleTime = 0.3f;
        private const string IdleHint = "Select a key to change it";
        private const string WaitingHint = "Press a key or button (Esc to cancel)";
        private const string WaitingLabel = "...";
        private const string MissingLabel = "-";

        // 2. Serialized fields
        [SerializeField] private InputReaderSO _input;

        [Header("Rows (cùng thứ tự)")]
        [SerializeField] private string[] _actionNames = new string[0];
        [SerializeField] private Button[] _keyboardButtons = new Button[0];
        [SerializeField] private Text[] _keyboardLabels = new Text[0];
        [SerializeField] private Button[] _gamepadButtons = new Button[0];
        [SerializeField] private Text[] _gamepadLabels = new Text[0];

        [Header("Footer")]
        [SerializeField] private Button _resetButton;
        [SerializeField] private Text _hint;

        // 3. Private fields
        private InputActionRebindingExtensions.RebindingOperation _operation;
        private float _busyUntil = -1f;

        // 4. Properties

        /// <summary>Đang chờ phím mới (hoặc vừa gán xong) — Main Menu bỏ qua Esc để không đóng bảng giữa chừng.</summary>
        public bool IsBusy => _operation != null || Time.unscaledTime < _busyUntil;

        public Selectable FirstSelectable => _keyboardButtons.Length > 0 ? _keyboardButtons[0] : _resetButton;

        // 6. Unity lifecycle
        private void OnEnable()
        {
            for (int i = 0; i < _actionNames.Length; i++)
            {
                int row = i;   // bắt biến riêng cho từng nút
                Listen(At(_keyboardButtons, i), () => StartRebind(row, RebindRules.KeyboardScheme));
                Listen(At(_gamepadButtons, i), () => StartRebind(row, RebindRules.GamepadScheme));
            }
            Listen(_resetButton, ResetToDefaults);
            SetHint(IdleHint);
            Refresh();
        }

        private void OnDisable()
        {
            _operation?.Cancel();
            DisposeOperation();
            foreach (Button button in _keyboardButtons)
            {
                Unlisten(button);
            }
            foreach (Button button in _gamepadButtons)
            {
                Unlisten(button);
            }
            Unlisten(_resetButton);
            SetNavigation(true);
        }

        // 8. Private methods
        private void StartRebind(int row, string scheme)
        {
            if (IsBusy || _input == null)
            {
                return;
            }
            InputAction action = _input.FindPlayerAction(_actionNames[row]);
            int index = action != null ? RebindRules.FindBindingIndex(action.bindings, scheme) : RebindRules.NotFound;
            if (index == RebindRules.NotFound)
            {
                GameLog.Warning($"[Controls] '{_actionNames[row]}' không có binding {scheme} để đổi.", this);
                return;
            }

            string previousPath = action.bindings[index].effectivePath;
            bool wasEnabled = action.enabled;
            action.Disable();   // Input System chỉ cho đổi phím khi action tắt
            SetNavigation(false);   // phím vừa bấm không được điều khiển menu
            SetLabel(scheme == RebindRules.GamepadScheme ? _gamepadLabels : _keyboardLabels, row, WaitingLabel);
            SetHint(WaitingHint);

            InputActionRebindingExtensions.RebindingOperation operation = action.PerformInteractiveRebinding(index)
                .WithExpectedControlType("Button")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.1f);
            if (scheme == RebindRules.GamepadScheme)
            {
                operation.WithControlsHavingToMatchPath("<Gamepad>");
            }
            else
            {
                operation.WithControlsExcluding("<Gamepad>").WithControlsExcluding("<Joystick>");
            }
            operation
                .OnComplete(_ => Finish(action, index, scheme, previousPath, wasEnabled, applied: true))
                .OnCancel(_ => Finish(action, index, scheme, previousPath, wasEnabled, applied: false));
            _operation = operation.Start();
        }

        private void Finish(InputAction action, int index, string scheme, string previousPath, bool wasEnabled, bool applied)
        {
            DisposeOperation();
            if (wasEnabled)
            {
                action.Enable();
            }
            if (applied)
            {
                SwapConflict(action, index, scheme, previousPath);
                _input.SaveBindingOverrides();
            }
            _busyUntil = Time.unscaledTime + SettleTime;
            SetHint(IdleHint);
            Refresh();
            if (isActiveAndEnabled)
            {
                StartCoroutine(RestoreNavigationAfterSettle());
            }
        }

        /// <summary>Phím mới đang dùng cho action khác cùng bộ điều khiển → action kia nhận phím cũ.</summary>
        private void SwapConflict(InputAction changed, int changedIndex, string scheme, string previousPath)
        {
            string newPath = changed.bindings[changedIndex].effectivePath;
            foreach (string actionName in _actionNames)
            {
                InputAction other = _input.FindPlayerAction(actionName);
                if (other == null)
                {
                    continue;
                }
                int index = RebindRules.FindBindingIndex(other.bindings, scheme);
                if (index == RebindRules.NotFound || (other == changed && index == changedIndex))
                {
                    continue;
                }
                if (other.bindings[index].effectivePath == newPath)
                {
                    other.ApplyBindingOverride(index, previousPath);
                }
            }
        }

        private void ResetToDefaults()
        {
            if (IsBusy || _input == null)
            {
                return;
            }
            _input.ResetBindingOverrides();
            Refresh();
        }

        private void Refresh()
        {
            if (_input == null)
            {
                return;
            }
            for (int i = 0; i < _actionNames.Length; i++)
            {
                InputAction action = _input.FindPlayerAction(_actionNames[i]);
                SetLabel(_keyboardLabels, i, DisplayString(action, RebindRules.KeyboardScheme));
                SetLabel(_gamepadLabels, i, DisplayString(action, RebindRules.GamepadScheme));
            }
        }

        private static string DisplayString(InputAction action, string scheme)
        {
            int index = action != null ? RebindRules.FindBindingIndex(action.bindings, scheme) : RebindRules.NotFound;
            return index == RebindRules.NotFound ? MissingLabel : action.GetBindingDisplayString(index);
        }

        private IEnumerator RestoreNavigationAfterSettle()
        {
            yield return new WaitForSecondsRealtime(SettleTime);
            SetNavigation(true);
        }

        private void DisposeOperation()
        {
            _operation?.Dispose();
            _operation = null;
        }

        private void SetHint(string text)
        {
            if (_hint != null)
            {
                _hint.text = Localizer.Tr(text);
            }
        }

        private static void SetNavigation(bool enabled)
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.sendNavigationEvents = enabled;
            }
        }

        private static void SetLabel(Text[] labels, int index, string text)
        {
            Text label = At(labels, index);
            if (label != null)
            {
                label.text = text;
            }
        }

        private static T At<T>(T[] items, int index) where T : class =>
            items != null && index >= 0 && index < items.Length ? items[index] : null;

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
                button.onClick.RemoveAllListeners();
            }
        }
    }
}
