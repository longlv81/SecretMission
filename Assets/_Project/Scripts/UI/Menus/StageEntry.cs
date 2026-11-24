using System;
using UnityEngine;

namespace SecretMission.UI.Menus
{
    /// <summary>
    /// Một dòng trong màn chọn stage. Menu Editor <c>Build Main Menu (6.2, 6.3)</c> chép từ <c>LevelDataSO</c>
    /// (assembly UI không tham chiếu Gameplay — CLAUDE.md 3.7), theo thứ tự chuỗi <c>Next Level</c>.
    /// </summary>
    [Serializable]
    public struct StageEntry
    {
        [SerializeField] private string _stageId;
        [SerializeField] private string _displayName;
        [SerializeField] private string _sceneName;

        public StageEntry(string stageId, string displayName, string sceneName)
        {
            _stageId = stageId;
            _displayName = displayName;
            _sceneName = sceneName;
        }

        public string StageId => _stageId ?? string.Empty;

        public string DisplayName => string.IsNullOrEmpty(_displayName) ? StageId : _displayName;

        public string SceneName => _sceneName ?? string.Empty;
    }
}
