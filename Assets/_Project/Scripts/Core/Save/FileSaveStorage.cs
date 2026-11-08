using System;
using System.IO;

namespace SecretMission.Core.Save
{
    /// <summary>
    /// Lưu JSON vào thư mục (thường là <c>Application.persistentDataPath</c>).
    /// Ghi ra file <c>.tmp</c> trước rồi mới thay file chính, file cũ giữ lại làm <c>.bak</c> —
    /// tắt game / mất điện giữa chừng không làm hỏng save.
    /// </summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        // 3. Private fields
        private readonly string _path;
        private readonly string _backupPath;
        private readonly string _tempPath;

        public FileSaveStorage(string directory, string fileName)
        {
            if (string.IsNullOrEmpty(directory))
            {
                throw new ArgumentException("Save directory is empty.", nameof(directory));
            }
            if (string.IsNullOrEmpty(fileName))
            {
                throw new ArgumentException("Save file name is empty.", nameof(fileName));
            }
            _path = Path.Combine(directory, fileName);
            _backupPath = _path + ".bak";
            _tempPath = _path + ".tmp";
        }

        // 4. Properties
        public string FilePath => _path;

        public string BackupPath => _backupPath;

        // 7. Public methods
        public bool TryRead(out string json) => TryReadFile(_path, out json);

        public bool TryReadBackup(out string json) => TryReadFile(_backupPath, out json);

        public void Write(string json)
        {
            string directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(_tempPath, json);

            if (!File.Exists(_path))
            {
                File.Move(_tempPath, _path);
                return;
            }

            try
            {
                File.Replace(_tempPath, _path, _backupPath);
            }
            catch (Exception exception) when (exception is IOException || exception is PlatformNotSupportedException)
            {
                // Một số nền tảng/hệ file không hỗ trợ File.Replace → làm từng bước.
                File.Copy(_path, _backupPath, true);
                File.Delete(_path);
                File.Move(_tempPath, _path);
            }
        }

        public void Delete()
        {
            DeleteIfExists(_path);
            DeleteIfExists(_backupPath);
            DeleteIfExists(_tempPath);
        }

        // 8. Private methods
        private static bool TryReadFile(string path, out string json)
        {
            json = null;
            if (!File.Exists(path))
            {
                return false;
            }
            try
            {
                json = File.ReadAllText(path);
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                return false;
            }
        }

        private static void DeleteIfExists(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
