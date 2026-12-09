using SecretMission.Core.Codex;
using SecretMission.Core.Localization;
using SecretMission.Core.Save;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SecretMission.UI.Menus
{
    /// <summary>
    /// Bảng Codex ở Main Menu (mục đích giáo dục): cột trái liệt kê mọi mục của <see cref="CodexLibrarySO"/>
    /// ("3. Ashigaru" hoặc "3. ? ? ?" nếu chưa nhặt cuộn), cột phải hiện tiêu đề + dòng phụ + nội dung của mục đang
    /// chọn — đi lên/xuống bằng phím / D-pad là đọc luôn, không cần bấm. Mục chưa mở gợi ý stage có cuộn.
    /// Dựng bởi <c>MainMenuSetup</c> (Build Main Menu); <see cref="MainMenu"/> bật/tắt và gọi <see cref="Refresh"/>.
    /// </summary>
    public sealed class CodexPanel : MonoBehaviour
    {
        // 2. Serialized fields
        [Header("Data")]
        [SerializeField] private CodexLibrarySO _library;

        [Header("List (cùng thứ tự với Library)")]
        [SerializeField] private Button[] _entryButtons = new Button[0];
        [SerializeField] private Text[] _entryLabels = new Text[0];

        [Header("Page")]
        [SerializeField] private Text _progressText;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _subtitleText;
        [SerializeField] private Text _bodyText;

        // 3. Private fields
        private SaveData _data;
        private GameObject _lastSelected;

        // 4. Properties
        /// <summary>Nút đầu tiên để focus khi mở bảng.</summary>
        public Selectable FirstSelectable => _entryButtons.Length > 0 ? _entryButtons[0] : null;

        // 6. Unity lifecycle
        private void Update()
        {
            // Đọc mục theo nút đang được chọn (phím / D-pad / chuột rê) — không cần bấm.
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected == _lastSelected)
            {
                return;
            }
            _lastSelected = selected;
            for (int i = 0; i < _entryButtons.Length; i++)
            {
                if (_entryButtons[i] != null && _entryButtons[i].gameObject == selected)
                {
                    ShowPage(i);
                    return;
                }
            }
        }

        // 7. Public methods

        /// <summary>Cập nhật nhãn danh sách + tiến độ theo save hiện tại rồi hiện mục đầu tiên.</summary>
        public void Refresh(SaveData data)
        {
            _data = data;
            _lastSelected = null;
            int total = _library != null ? _library.Count : 0;
            for (int i = 0; i < _entryLabels.Length; i++)
            {
                if (_entryLabels[i] == null)
                {
                    continue;
                }
                CodexEntry entry = i < total ? _library.Entries[i] : null;
                _entryLabels[i].text = entry == null ? string.Empty
                    : CodexRules.EntryLabel(i, entry.Title, CodexProgress.IsCollected(_data, entry.Id));
            }
            if (_progressText != null)
            {
                _progressText.text = CodexRules.ProgressText(
                    _library != null ? CodexProgress.CountCollected(_data, _library.Entries) : 0, total);
            }
            ShowPage(0);
        }

        // 8. Private methods
        private void ShowPage(int index)
        {
            CodexEntry entry = _library != null && index >= 0 && index < _library.Count ? _library.Entries[index] : null;
            if (entry == null)
            {
                SetText(_titleText, string.Empty);
                SetText(_subtitleText, string.Empty);
                SetText(_bodyText, string.Empty);
                return;
            }
            bool isCollected = CodexProgress.IsCollected(_data, entry.Id);
            // Chữ trong CodexLibrary là tiếng Anh gốc; bản dịch tra theo chính chữ đó (Strings_<ngôn ngữ>.json).
            SetText(_titleText, isCollected ? Localizer.Tr(entry.Title) : CodexRules.LockedTitle);
            SetText(_subtitleText, isCollected ? Localizer.Tr(entry.Subtitle) : string.Empty);
            SetText(_bodyText, isCollected ? Localizer.Tr(entry.Body) : CodexRules.LockedBody(entry.FoundIn));
        }

        private static void SetText(Text label, string text)
        {
            if (label != null)
            {
                label.text = text;
            }
        }
    }
}
