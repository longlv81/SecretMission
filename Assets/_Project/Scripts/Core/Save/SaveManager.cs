using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SecretMission.Core.Save
{
    /// <summary>
    /// Service lưu tiến trình toàn cục (CLAUDE.md 3.2), đặt dưới <c>--- SYSTEMS ---</c> của scene Bootstrap.
    /// Ghi file <c>save.json</c> trong <see cref="Application.persistentDataPath"/> ngay khi tiến trình đổi
    /// (chạm hokora, qua màn, mở khóa) — không chờ thoát game.
    /// Bấm Play thẳng từ một Stage (không qua Bootstrap) thì <see cref="GetOrCreate"/> tự tạo.
    /// </summary>
    public sealed class SaveManager : Singleton<SaveManager>
    {
        // 1. Constants
        public const string SaveFileName = "save.json";

        // 4. Properties
        public static string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        public SaveService Service { get; private set; }

        public SaveData Data => Service.Data;

        public SaveLoadResult LastLoadResult { get; private set; }

        // 6. Unity lifecycle
        protected override void Awake()
        {
            base.Awake();
            if (Instance != this)
            {
                return;
            }
            Service = new SaveService(new FileSaveStorage(Application.persistentDataPath, SaveFileName));
            LastLoadResult = Service.Load();
            GameLog.Info($"Save: {LastLoadResult} — {SaveFilePath}");
        }

        // 7. Public methods

        /// <summary>Trả về SaveManager hiện có, hoặc tạo mới khi Play thẳng từ scene Stage.</summary>
        public static SaveManager GetOrCreate()
        {
            if (HasInstance)
            {
                return Instance;
            }
            GameLog.Warning("Save: chưa có SaveManager (không chạy từ Bootstrap) → tự tạo.");
            return new GameObject(nameof(SaveManager)).AddComponent<SaveManager>();
        }

        /// <summary>Ghi nhận hokora vừa chạm và lưu file nếu khác lần trước.</summary>
        public void RecordCheckpoint(string stageId, string checkpointId)
        {
            if (Data.SetCheckpoint(stageId, checkpointId))
            {
                Service.Save();
            }
        }

        /// <summary>Đánh dấu qua màn + mở khóa phần thưởng của màn, rồi lưu file.</summary>
        public void RecordStageCleared(string stageId, IEnumerable<string> unlocks = null)
        {
            bool changed = Data.MarkStageCleared(stageId);
            if (unlocks != null)
            {
                foreach (string unlockId in unlocks)
                {
                    changed |= Data.Unlock(unlockId);
                }
            }
            if (changed)
            {
                Service.Save();
            }
        }

        /// <summary>Lưu tổng tiền mon (gọi mỗi lần nhặt koban — ghi ngay, không chờ thoát game).</summary>
        public void RecordCoins(int coins)
        {
            if (Data.SetCoins(coins))
            {
                Service.Save();
            }
        }

        /// <summary>Xóa hokora đã lưu nếu nó thuộc stage này (Game Over → chơi lại từ đầu màn).</summary>
        public void ClearCheckpoint(string stageId)
        {
            if (string.IsNullOrEmpty(stageId) || Data.CurrentStageId != stageId)
            {
                return;
            }
            Data.ClearCheckpoint();
            Service.Save();
        }

        public void RecordUnlock(string unlockId)
        {
            if (Data.Unlock(unlockId))
            {
                Service.Save();
            }
        }
    }
}
