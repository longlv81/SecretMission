using System;
using System.IO;

namespace SecretMission.Core.Save
{
    /// <summary>
    /// Đọc/ghi <see cref="SaveData"/> qua một <see cref="ISaveStorage"/>. Class C# thường (không phải MonoBehaviour)
    /// để test được trong EditMode; <see cref="SaveManager"/> bọc nó thành service toàn cục.
    /// </summary>
    public sealed class SaveService
    {
        // 3. Private fields
        private readonly ISaveStorage _storage;
        private readonly Func<DateTimeOffset> _clock;

        public SaveService(ISaveStorage storage, Func<DateTimeOffset> clock = null)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _clock = clock ?? (() => DateTimeOffset.UtcNow);
        }

        // 4. Properties
        public SaveData Data { get; private set; } = new SaveData();

        // 5. Events
        /// <summary>Bắn sau khi ghi file thành công (UI hiện biểu tượng "đã lưu").</summary>
        public event Action<SaveData> Saved;

        /// <summary>Bắn sau <see cref="Load"/> và <see cref="DeleteSave"/> (dữ liệu được thay mới).</summary>
        public event Action<SaveData> Loaded;

        // 7. Public methods
        public SaveLoadResult Load()
        {
            SaveLoadResult result;
            if (TryLoad(_storage.TryRead, out SaveData data))
            {
                result = SaveLoadResult.Loaded;
            }
            else if (TryLoad(_storage.TryReadBackup, out data))
            {
                result = SaveLoadResult.RestoredFromBackup;
                GameLog.Warning("Save: file chính hỏng, đã khôi phục từ bản sao lưu.");
            }
            else
            {
                bool hadFile = _storage.TryRead(out _) || _storage.TryReadBackup(out _);
                result = hadFile ? SaveLoadResult.Corrupted : SaveLoadResult.NoSave;
                if (hadFile)
                {
                    GameLog.Error("Save: không đọc được file save (hỏng hoặc từ bản game mới hơn) → bắt đầu tiến trình mới.");
                }
                data = new SaveData();
            }

            Data = data;
            Loaded?.Invoke(Data);
            return result;
        }

        /// <returns>false nếu ghi thất bại (ổ đầy, không có quyền...). Dữ liệu trong bộ nhớ vẫn giữ.</returns>
        public bool Save()
        {
            Data.StampSaveTime(_clock());
            try
            {
                _storage.Write(SaveSerializer.ToJson(Data));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                GameLog.Error($"Save: ghi file thất bại — {exception.Message}");
                return false;
            }
            Saved?.Invoke(Data);
            return true;
        }

        /// <summary>Xóa file save và bắt đầu lại từ đầu (nút "New Game" / menu Editor).</summary>
        public void DeleteSave()
        {
            _storage.Delete();
            Data = new SaveData();
            Loaded?.Invoke(Data);
        }

        /// <summary>
        /// New Game nhưng giữ lại các mục mở khóa thỏa <paramref name="keepUnlock"/> (vd. cuộn Codex đã đọc — kiến thức
        /// không mất khi chơi lại). Còn mục nào được giữ thì ghi file mới ngay.
        /// </summary>
        public void DeleteSave(Func<string, bool> keepUnlock)
        {
            var kept = new System.Collections.Generic.List<string>();
            if (keepUnlock != null)
            {
                foreach (string unlockId in Data.Unlocks)
                {
                    if (keepUnlock(unlockId))
                    {
                        kept.Add(unlockId);
                    }
                }
            }
            DeleteSave();
            if (kept.Count == 0)
            {
                return;
            }
            foreach (string unlockId in kept)
            {
                Data.Unlock(unlockId);
            }
            Save();
        }

        // 8. Private methods
        private delegate bool ReadFunc(out string json);

        private static bool TryLoad(ReadFunc read, out SaveData data)
        {
            data = null;
            return read(out string json) && SaveSerializer.TryFromJson(json, out data);
        }
    }
}
