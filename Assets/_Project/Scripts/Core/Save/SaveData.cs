using System;
using System.Collections.Generic;
using UnityEngine;

namespace SecretMission.Core.Save
{
    /// <summary>
    /// Tiến trình người chơi được ghi vào file JSON (<see cref="SaveService"/>): hokora checkpoint gần nhất,
    /// các stage đã qua và những thứ đã mở khóa. Chỉ chứa id dạng chuỗi — dữ liệu tĩnh (máu địch, loại màn...)
    /// nằm trong ScriptableObject, không nằm trong file save (CLAUDE.md mục 3.1).
    /// Cài đặt (âm lượng, phím) KHÔNG nằm ở đây mà ở PlayerPrefs (<c>SettingsStore</c>).
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        // 1. Constants
        /// <summary>Tăng khi đổi cấu trúc file; thêm bước nâng cấp trong <see cref="SaveSerializer"/>.</summary>
        public const int CurrentVersion = 2;

        // 2. Serialized fields (JsonUtility đọc/ghi các field này — đổi tên = mất dữ liệu save cũ)
        [SerializeField] private int _version = CurrentVersion;
        [SerializeField] private string _currentStageId = string.Empty;
        [SerializeField] private string _checkpointId = string.Empty;
        [SerializeField] private List<string> _clearedStages = new List<string>();
        [SerializeField] private List<string> _unlocks = new List<string>();
        [SerializeField] private long _savedAtUnixSeconds;
        [SerializeField] private int _coins;   // v2: tiền mon / koban đã nhặt (CoinPurse)

        // 4. Properties
        public int Version
        {
            get => _version;
            internal set => _version = value;
        }

        /// <summary>Stage người chơi đang dở (để "Tiếp tục"). Rỗng = chưa vào stage nào hoặc vừa qua màn.</summary>
        public string CurrentStageId => _currentStageId;

        /// <summary>Id hokora đã chạm gần nhất trong <see cref="CurrentStageId"/>. Rỗng = bắt đầu từ PlayerSpawn.</summary>
        public string CheckpointId => _checkpointId;

        public IReadOnlyList<string> ClearedStages => _clearedStages;

        public IReadOnlyList<string> Unlocks => _unlocks;

        public bool HasCheckpoint => !string.IsNullOrEmpty(_currentStageId) && !string.IsNullOrEmpty(_checkpointId);

        /// <summary>Tổng tiền mon đã nhặt, mang qua mọi stage (v2).</summary>
        public int Coins => _coins;

        public DateTimeOffset SavedAt => DateTimeOffset.FromUnixTimeSeconds(_savedAtUnixSeconds);

        // 7. Public methods

        /// <returns>true nếu checkpoint thay đổi (cần ghi file).</returns>
        public bool SetCheckpoint(string stageId, string checkpointId)
        {
            if (string.IsNullOrEmpty(stageId) || string.IsNullOrEmpty(checkpointId))
            {
                return false;
            }
            if (_currentStageId == stageId && _checkpointId == checkpointId)
            {
                return false;
            }
            _currentStageId = stageId;
            _checkpointId = checkpointId;
            return true;
        }

        /// <summary>Checkpoint đã lưu trong stage này (rỗng nếu đang ở stage khác / chưa có).</summary>
        public string CheckpointIn(string stageId) =>
            !string.IsNullOrEmpty(stageId) && _currentStageId == stageId ? _checkpointId : string.Empty;

        public void ClearCheckpoint()
        {
            _currentStageId = string.Empty;
            _checkpointId = string.Empty;
        }

        /// <summary>
        /// Đánh dấu qua màn. Checkpoint của stage đó bị xóa để lần chơi lại bắt đầu từ đầu.
        /// </summary>
        /// <returns>true nếu có thay đổi (lần đầu qua màn hoặc còn checkpoint dở).</returns>
        public bool MarkStageCleared(string stageId)
        {
            if (string.IsNullOrEmpty(stageId))
            {
                return false;
            }
            bool changed = AddUnique(_clearedStages, stageId);
            if (_currentStageId == stageId)
            {
                ClearCheckpoint();
                changed = true;
            }
            return changed;
        }

        public bool IsStageCleared(string stageId) => _clearedStages.Contains(stageId);

        /// <returns>true nếu id chưa được mở khóa trước đó.</returns>
        public bool Unlock(string unlockId) => !string.IsNullOrEmpty(unlockId) && AddUnique(_unlocks, unlockId);

        public bool IsUnlocked(string unlockId) => _unlocks.Contains(unlockId);

        /// <returns>true nếu số tiền thay đổi (cần ghi file). Số âm bị kẹp về 0.</returns>
        public bool SetCoins(int coins)
        {
            coins = Math.Max(0, coins);
            if (_coins == coins)
            {
                return false;
            }
            _coins = coins;
            return true;
        }

        // 8. Internal / private methods

        internal void StampSaveTime(DateTimeOffset now) => _savedAtUnixSeconds = now.ToUnixTimeSeconds();

        /// <summary>Sửa dữ liệu thiếu/lặp sau khi đọc từ JSON (file sửa tay, bản cũ thiếu field...).</summary>
        internal void Normalize()
        {
            _currentStageId ??= string.Empty;
            _checkpointId ??= string.Empty;
            if (string.IsNullOrEmpty(_currentStageId))
            {
                _checkpointId = string.Empty;
            }
            _clearedStages = Distinct(_clearedStages);
            _unlocks = Distinct(_unlocks);
            _coins = Math.Max(0, _coins);
        }

        private static bool AddUnique(List<string> list, string value)
        {
            if (list.Contains(value))
            {
                return false;
            }
            list.Add(value);
            return true;
        }

        private static List<string> Distinct(List<string> source)
        {
            var result = new List<string>();
            if (source == null)
            {
                return result;
            }
            foreach (string value in source)
            {
                if (!string.IsNullOrEmpty(value) && !result.Contains(value))
                {
                    result.Add(value);
                }
            }
            return result;
        }
    }
}
