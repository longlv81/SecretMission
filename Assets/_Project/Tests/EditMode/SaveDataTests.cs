using NUnit.Framework;
using SecretMission.Core.Save;

namespace SecretMission.Tests.EditMode
{
    /// <summary><see cref="SaveData"/> + <see cref="SaveSerializer"/>: luật checkpoint / qua màn / mở khóa và JSON.</summary>
    public sealed class SaveDataTests
    {
        [Test]
        public void SetCheckpoint_RecordsStageAndId_AndReportsChangeOnce()
        {
            var data = new SaveData();

            Assert.IsTrue(data.SetCheckpoint("Stage01", "Checkpoint_Hokora_01"));
            Assert.IsFalse(data.SetCheckpoint("Stage01", "Checkpoint_Hokora_01"), "Cùng hokora → không cần ghi lại.");
            Assert.AreEqual("Checkpoint_Hokora_01", data.CheckpointIn("Stage01"));
            Assert.AreEqual(string.Empty, data.CheckpointIn("Stage02"), "Checkpoint chỉ thuộc về stage đã ghi.");
            Assert.IsTrue(data.HasCheckpoint);
        }

        [Test]
        public void SetCheckpoint_IgnoresEmptyIds()
        {
            var data = new SaveData();

            Assert.IsFalse(data.SetCheckpoint("", "Checkpoint_Hokora_01"));
            Assert.IsFalse(data.SetCheckpoint("Stage01", null));
            Assert.IsFalse(data.HasCheckpoint);
        }

        [Test]
        public void MarkStageCleared_AddsOnce_AndClearsThatStagesCheckpoint()
        {
            var data = new SaveData();
            data.SetCheckpoint("Stage01", "Checkpoint_Hokora_02");

            Assert.IsTrue(data.MarkStageCleared("Stage01"));
            Assert.IsFalse(data.MarkStageCleared("Stage01"));
            Assert.IsTrue(data.IsStageCleared("Stage01"));
            Assert.AreEqual(1, data.ClearedStages.Count);
            Assert.IsFalse(data.HasCheckpoint, "Qua màn → chơi lại bắt đầu từ PlayerSpawn.");
        }

        [Test]
        public void MarkStageCleared_KeepsCheckpointOfAnotherStage()
        {
            var data = new SaveData();
            data.SetCheckpoint("Stage02", "Checkpoint_Hokora_01");

            data.MarkStageCleared("Stage01");

            Assert.AreEqual("Checkpoint_Hokora_01", data.CheckpointIn("Stage02"));
        }

        [Test]
        public void Unlock_IsUnique()
        {
            var data = new SaveData();

            Assert.IsTrue(data.Unlock("stage.Stage02"));
            Assert.IsFalse(data.Unlock("stage.Stage02"));
            Assert.IsFalse(data.Unlock(""));
            Assert.IsTrue(data.IsUnlocked("stage.Stage02"));
            Assert.AreEqual(1, data.Unlocks.Count);
        }

        [Test]
        public void Json_RoundTripsAllProgress()
        {
            var data = new SaveData();
            data.MarkStageCleared("Stage01");
            data.SetCheckpoint("Stage02", "Checkpoint_Hokora_03");
            data.Unlock("stage.Stage02");

            string json = SaveSerializer.ToJson(data);

            Assert.IsTrue(SaveSerializer.TryFromJson(json, out SaveData loaded));
            Assert.AreEqual(SaveData.CurrentVersion, loaded.Version);
            Assert.AreEqual("Checkpoint_Hokora_03", loaded.CheckpointIn("Stage02"));
            Assert.IsTrue(loaded.IsStageCleared("Stage01"));
            Assert.IsTrue(loaded.IsUnlocked("stage.Stage02"));
        }

        [Test]
        public void SetCoins_ReportsChange_AndClampsNegative()
        {
            var data = new SaveData();

            Assert.IsTrue(data.SetCoins(30));
            Assert.IsFalse(data.SetCoins(30), "Cùng số tiền → không cần ghi lại.");
            Assert.IsTrue(data.SetCoins(-5));
            Assert.AreEqual(0, data.Coins);
        }

        [Test]
        public void Json_RoundTripsCoins()
        {
            var data = new SaveData();
            data.SetCoins(120);

            Assert.IsTrue(SaveSerializer.TryFromJson(SaveSerializer.ToJson(data), out SaveData loaded));
            Assert.AreEqual(120, loaded.Coins);
        }

        [Test]
        public void TryFromJson_MigratesVersion1WithoutCoins()
        {
            const string v1 = "{\"_version\":1,\"_currentStageId\":\"Stage01\",\"_checkpointId\":\"Checkpoint_Hokora_02\"}";

            Assert.IsTrue(SaveSerializer.TryFromJson(v1, out SaveData loaded));
            Assert.AreEqual(SaveData.CurrentVersion, loaded.Version);
            Assert.AreEqual(0, loaded.Coins);
            Assert.AreEqual("Checkpoint_Hokora_02", loaded.CheckpointIn("Stage01"), "Bản v1 giữ nguyên tiến trình cũ.");
        }

        [Test]
        public void TryFromJson_ClampsNegativeCoins()
        {
            Assert.IsTrue(SaveSerializer.TryFromJson("{\"_version\":2,\"_coins\":-40}", out SaveData loaded));
            Assert.AreEqual(0, loaded.Coins);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("{ not json")]
        [TestCase("{\"_version\": 0}")]
        [TestCase("{\"_version\": 999}")]
        public void TryFromJson_RejectsBrokenOrNewerFiles(string json)
        {
            Assert.IsFalse(SaveSerializer.TryFromJson(json, out SaveData data));
            Assert.IsNull(data);
        }

        [Test]
        public void TryFromJson_RepairsDuplicatesAndOrphanCheckpoint()
        {
            const string handEdited =
                "{\"_version\":1,\"_currentStageId\":\"\",\"_checkpointId\":\"Checkpoint_Hokora_01\"," +
                "\"_clearedStages\":[\"Stage01\",\"Stage01\",\"\"],\"_unlocks\":[\"a\",\"a\"]}";

            Assert.IsTrue(SaveSerializer.TryFromJson(handEdited, out SaveData data));
            Assert.AreEqual(1, data.ClearedStages.Count);
            Assert.AreEqual(1, data.Unlocks.Count);
            Assert.IsFalse(data.HasCheckpoint);
            Assert.AreEqual(string.Empty, data.CheckpointId, "Checkpoint không có stage đi kèm bị bỏ.");
        }
    }
}
