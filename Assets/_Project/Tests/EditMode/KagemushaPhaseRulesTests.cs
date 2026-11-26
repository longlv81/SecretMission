using NUnit.Framework;
using SecretMission.Gameplay.Enemies.Bosses;

namespace SecretMission.Tests.EditMode
{
    /// <summary>Phase 5.6: luật đổi phase của Kagemusha — dưới hẳn ngưỡng, chỉ tăng, vượt hai ngưỡng thì vào thẳng phase 3.</summary>
    public sealed class KagemushaPhaseRulesTests
    {
        private const float Phase2 = 0.5f;
        private const float Phase3 = 0.2f;

        [TestCase(800, 1)]
        [TestCase(400, 1)]   // đúng 50% chưa đổi (strictly below)
        [TestCase(399, 2)]
        [TestCase(160, 2)]   // đúng 20% vẫn phase 2
        [TestCase(159, 3)]
        [TestCase(0, 3)]
        public void Evaluate_UsesStrictlyBelowThresholds(int health, int expected)
        {
            Assert.AreEqual(expected, KagemushaPhaseRules.Evaluate(1, health, 800, Phase2, Phase3));
        }

        [Test]
        public void Evaluate_NeverGoesBack()
        {
            Assert.AreEqual(2, KagemushaPhaseRules.Evaluate(2, 800, 800, Phase2, Phase3), "Hồi máu không quay lại phase 1.");
            Assert.AreEqual(3, KagemushaPhaseRules.Evaluate(3, 500, 800, Phase2, Phase3));
        }

        [Test]
        public void Evaluate_CrossingBothThresholdsJumpsToPhase3()
        {
            Assert.AreEqual(3, KagemushaPhaseRules.Evaluate(1, 100, 800, Phase2, Phase3));
        }

        [Test]
        public void Evaluate_InvalidMaxKeepsCurrentPhase()
        {
            Assert.AreEqual(2, KagemushaPhaseRules.Evaluate(2, 0, 0, Phase2, Phase3));
        }
    }
}
