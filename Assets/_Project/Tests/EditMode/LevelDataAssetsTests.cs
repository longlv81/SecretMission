using NUnit.Framework;
using SecretMission.Data;
using UnityEditor;

namespace SecretMission.Tests.EditMode
{
    /// <summary>
    /// Asset <c>Level_StageXX</c> viết tay phải trỏ đúng script <see cref="LevelDataSO"/> (GUID trong .meta):
    /// sai GUID thì Unity đọc ra null → LevelManager báo "Thiếu LevelDataSO" và cổng ra không chuyển màn.
    /// </summary>
    public sealed class LevelDataAssetsTests
    {
        [TestCase("Assets/_Project/Data/Levels/Level_Stage01.asset", "Stage01_CastleGate")]
        [TestCase("Assets/_Project/Data/Levels/Level_Stage02.asset", "Stage02_BambooForest")]
        [TestCase("Assets/_Project/Data/Levels/Level_Stage03.asset", "Stage03_KagemushaCourtyard")]
        public void LevelAsset_LoadsAsLevelDataSO(string path, string stageId)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDataSO>(path);

            Assert.IsNotNull(level, $"{path} không load được thành LevelDataSO — kiểm tra m_Script GUID.");
            Assert.AreEqual(stageId, level.StageId);
        }

        [Test]
        public void Stage01_LeadsToStage02()
        {
            var stage01 = AssetDatabase.LoadAssetAtPath<LevelDataSO>("Assets/_Project/Data/Levels/Level_Stage01.asset");

            Assert.IsNotNull(stage01?.NextLevel, "Level_Stage01 ▸ Next Level phải trỏ Level_Stage02.");
            Assert.AreEqual("Stage_02_BambooForest", stage01.NextLevel.SceneName);
        }

        [Test]
        public void Stage02_LeadsToBossStage03()
        {
            var stage02 = AssetDatabase.LoadAssetAtPath<LevelDataSO>("Assets/_Project/Data/Levels/Level_Stage02.asset");

            Assert.IsNotNull(stage02?.NextLevel, "Level_Stage02 ▸ Next Level phải trỏ Level_Stage03.");
            Assert.AreEqual("Stage_03_KagemushaCourtyard", stage02.NextLevel.SceneName);
            Assert.AreEqual(LevelType.Boss, stage02.NextLevel.LevelType);
        }
    }
}
