using System.Collections.Generic;
using NUnit.Framework;
using SecretMission.UI.Menus;

namespace SecretMission.Tests.EditMode
{
    /// <summary><see cref="MenuRules"/>: mở khóa stage, đích của nút Continue, chữ nút chọn stage, phần trăm âm lượng (6.2–6.4).</summary>
    public sealed class MenuRulesTests
    {
        private static readonly string[] Stages = { "Stage01", "Stage02", "Stage03" };

        private static System.Func<string, bool> Cleared(params string[] ids)
        {
            var set = new HashSet<string>(ids);
            return set.Contains;
        }

        [Test]
        public void IsUnlocked_FirstStageAlwaysOpen()
        {
            Assert.IsTrue(MenuRules.IsUnlocked(0, Stages, Cleared()));
            Assert.IsFalse(MenuRules.IsUnlocked(1, Stages, Cleared()));
        }

        [Test]
        public void IsUnlocked_NextStageOpensWhenPreviousCleared()
        {
            System.Func<string, bool> cleared = Cleared("Stage01");
            Assert.IsTrue(MenuRules.IsUnlocked(1, Stages, cleared));
            Assert.IsFalse(MenuRules.IsUnlocked(2, Stages, cleared));
        }

        [Test]
        public void IsUnlocked_ClearedStageStaysOpen()
        {
            Assert.IsTrue(MenuRules.IsUnlocked(2, Stages, Cleared("Stage03")));
        }

        [TestCase(-1)]
        [TestCase(3)]
        public void IsUnlocked_OutOfRangeIsLocked(int index)
        {
            Assert.IsFalse(MenuRules.IsUnlocked(index, Stages, Cleared("Stage01", "Stage02", "Stage03")));
        }

        [Test]
        public void ContinueIndex_EmptySave_IsNoStage()
        {
            Assert.AreEqual(MenuRules.NoStage, MenuRules.ContinueIndex(Stages, string.Empty, Cleared()));
        }

        [Test]
        public void ContinueIndex_PrefersStageWithCheckpoint()
        {
            Assert.AreEqual(2, MenuRules.ContinueIndex(Stages, "Stage03", Cleared("Stage01")));
        }

        [Test]
        public void ContinueIndex_FirstUnclearedAfterProgress()
        {
            Assert.AreEqual(1, MenuRules.ContinueIndex(Stages, string.Empty, Cleared("Stage01")));
        }

        [Test]
        public void ContinueIndex_AllCleared_LastStage()
        {
            Assert.AreEqual(2, MenuRules.ContinueIndex(Stages, null, Cleared("Stage01", "Stage02", "Stage03")));
        }

        [Test]
        public void ContinueIndex_UnknownCurrentStage_FallsBackToCleared()
        {
            Assert.AreEqual(1, MenuRules.ContinueIndex(Stages, "Removed", Cleared("Stage01")));
        }

        [Test]
        public void StageLabel_ShowsState()
        {
            Assert.AreEqual("1. Castle Gate", MenuRules.StageLabel(0, "Castle Gate", false, true));
            Assert.AreEqual("2. Bamboo  (cleared)", MenuRules.StageLabel(1, "Bamboo", true, true));
            Assert.AreEqual("3. ???  (locked)", MenuRules.StageLabel(2, "Secret", false, false));
        }

        [TestCase(0f, "0%")]
        [TestCase(0.5f, "50%")]
        [TestCase(1f, "100%")]
        [TestCase(1.4f, "100%")]
        [TestCase(-0.2f, "0%")]
        public void Percent_RoundsAndClamps(float value, string expected)
        {
            Assert.AreEqual(expected, MenuRules.Percent(value));
        }
    }
}
