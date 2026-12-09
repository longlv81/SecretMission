using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SecretMission.Core.Save;
using UnityEngine;
using UnityEngine.TestTools;

namespace SecretMission.Tests.EditMode
{
    /// <summary>
    /// <see cref="SaveService"/> với file thật trong thư mục tạm: lưu/đọc lại, khôi phục từ .bak, file hỏng.
    /// Không đụng tới <c>Application.persistentDataPath</c> nên không ảnh hưởng save đang chơi.
    /// </summary>
    public sealed class SaveServiceTests
    {
        private static readonly DateTimeOffset FixedNow = new DateTimeOffset(2026, 11, 7, 10, 0, 0, TimeSpan.Zero);

        private string _directory;
        private FileSaveStorage _storage;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "SecretMissionSaveTests_" + Guid.NewGuid().ToString("N"));
            _storage = new FileSaveStorage(_directory, "save.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        [Test]
        public void Load_WithoutFile_StartsFreshProgress()
        {
            var service = new SaveService(_storage);

            Assert.AreEqual(SaveLoadResult.NoSave, service.Load());
            Assert.IsFalse(service.Data.HasCheckpoint);
            Assert.AreEqual(0, service.Data.ClearedStages.Count);
        }

        [Test]
        public void Save_ThenLoadInNewService_RestoresProgressAndTimestamp()
        {
            var writer = new SaveService(_storage, () => FixedNow);
            writer.Load();
            writer.Data.SetCheckpoint("Stage01", "Checkpoint_Hokora_02");
            writer.Data.Unlock("stage.Stage02");
            Assert.IsTrue(writer.Save());

            var reader = new SaveService(_storage);

            Assert.AreEqual(SaveLoadResult.Loaded, reader.Load());
            Assert.AreEqual("Checkpoint_Hokora_02", reader.Data.CheckpointIn("Stage01"));
            Assert.IsTrue(reader.Data.IsUnlocked("stage.Stage02"));
            Assert.AreEqual(FixedNow, reader.Data.SavedAt);
        }

        [Test]
        public void Save_KeepsPreviousFileAsBackup()
        {
            var service = new SaveService(_storage);
            service.Data.SetCheckpoint("Stage01", "Checkpoint_Hokora_01");
            service.Save();
            service.Data.SetCheckpoint("Stage01", "Checkpoint_Hokora_02");
            service.Save();

            Assert.IsTrue(_storage.TryReadBackup(out string backupJson));
            Assert.IsTrue(SaveSerializer.TryFromJson(backupJson, out SaveData backup));
            Assert.AreEqual("Checkpoint_Hokora_01", backup.CheckpointIn("Stage01"));
            Assert.IsFalse(File.Exists(_storage.FilePath + ".tmp"), "File tạm phải được dọn sau khi ghi.");
        }

        [Test]
        public void Load_CorruptMainFile_RestoresFromBackup()
        {
            var service = new SaveService(_storage);
            service.Data.SetCheckpoint("Stage01", "Checkpoint_Hokora_01");
            service.Save();
            service.Data.SetCheckpoint("Stage01", "Checkpoint_Hokora_02");
            service.Save();
            File.WriteAllText(_storage.FilePath, "{ cut off by power loss");

            var reader = new SaveService(_storage);

            Assert.AreEqual(SaveLoadResult.RestoredFromBackup, reader.Load());
            Assert.AreEqual("Checkpoint_Hokora_01", reader.Data.CheckpointIn("Stage01"));
        }

        [Test]
        public void Load_EverythingCorrupt_StartsFreshAndLogsError()
        {
            Directory.CreateDirectory(_directory);
            File.WriteAllText(_storage.FilePath, "garbage");
            File.WriteAllText(_storage.BackupPath, "garbage");
            LogAssert.Expect(LogType.Error, new Regex("Save: không đọc được"));

            var service = new SaveService(_storage);

            Assert.AreEqual(SaveLoadResult.Corrupted, service.Load());
            Assert.IsFalse(service.Data.HasCheckpoint);
        }

        [Test]
        public void DeleteSave_RemovesFilesAndResetsData()
        {
            var service = new SaveService(_storage);
            service.Data.MarkStageCleared("Stage01");
            service.Save();
            service.Save();

            service.DeleteSave();

            Assert.IsFalse(File.Exists(_storage.FilePath));
            Assert.IsFalse(File.Exists(_storage.BackupPath));
            Assert.IsFalse(service.Data.IsStageCleared("Stage01"));
            Assert.AreEqual(SaveLoadResult.NoSave, new SaveService(_storage).Load());
        }

        [Test]
        public void Saved_FiresOnlyAfterSuccessfulWrite()
        {
            var service = new SaveService(_storage);
            int savedCount = 0;
            service.Saved += _ => savedCount++;

            service.Save();

            Assert.AreEqual(1, savedCount);
        }
    }
}
