using NUnit.Framework;
using SecretMission.Gameplay.Player;

namespace SecretMission.Tests.EditMode
{
    public sealed class StaminaMeterTests
    {
        private const float Max = 100f;
        private const float RegenDelay = 0.5f;
        private const float RegenRate = 40f;

        private StaminaMeter _stamina;

        [SetUp]
        public void SetUp()
        {
            _stamina = new StaminaMeter();
            _stamina.Configure(Max, RegenDelay, RegenRate);
        }

        [Test]
        public void Configure_FirstTime_StartsFull()
        {
            Assert.AreEqual(Max, _stamina.Current);
            Assert.AreEqual(1f, _stamina.Normalized);
        }

        [Test]
        public void TrySpend_Enough_Deducts()
        {
            Assert.IsTrue(_stamina.TrySpend(30f));
            Assert.AreEqual(70f, _stamina.Current, 1e-4f);
        }

        [Test]
        public void TrySpend_NotEnough_KeepsValueAndFails()
        {
            _stamina.TrySpend(80f);

            Assert.IsFalse(_stamina.CanSpend(30f));
            Assert.IsFalse(_stamina.TrySpend(30f));
            Assert.AreEqual(20f, _stamina.Current, 1e-4f);
        }

        [Test]
        public void TrySpend_ExactlyAll_Succeeds()
        {
            Assert.IsTrue(_stamina.TrySpend(Max));
            Assert.AreEqual(0f, _stamina.Current, 1e-4f);
        }

        [Test]
        public void Tick_BeforeDelay_DoesNotRegen()
        {
            _stamina.TrySpend(50f);

            Assert.IsFalse(_stamina.Tick(RegenDelay * 0.5f));
            Assert.AreEqual(50f, _stamina.Current, 1e-4f);
        }

        [Test]
        public void Tick_AfterDelay_RegensAtRateAndClamps()
        {
            _stamina.TrySpend(50f);
            Assert.IsFalse(_stamina.Tick(RegenDelay - 0.1f));

            Assert.IsTrue(_stamina.Tick(0.5f));
            Assert.AreEqual(70f, _stamina.Current, 1e-3f);

            _stamina.Tick(10f);
            Assert.AreEqual(Max, _stamina.Current);
            Assert.IsFalse(_stamina.Tick(1f));
        }

        [Test]
        public void TrySpend_RestartsRegenDelay()
        {
            _stamina.TrySpend(30f);
            _stamina.Tick(RegenDelay + 0.1f);
            float afterRegen = _stamina.Current;

            _stamina.TrySpend(10f);
            _stamina.Tick(RegenDelay * 0.5f);

            Assert.AreEqual(afterRegen - 10f, _stamina.Current, 1e-4f);
        }

        [Test]
        public void Restore_ClampsToMax()
        {
            _stamina.TrySpend(20f);

            Assert.AreEqual(20f, _stamina.Restore(50f), 1e-4f);
            Assert.AreEqual(Max, _stamina.Current);
            Assert.AreEqual(0f, _stamina.Restore(-5f));
        }

        [Test]
        public void Configure_NewMax_KeepsRatio()
        {
            _stamina.TrySpend(50f);
            _stamina.Configure(200f, RegenDelay, RegenRate);

            Assert.AreEqual(100f, _stamina.Current, 1e-4f);
        }

        [Test]
        public void Refill_FillsToMax()
        {
            _stamina.TrySpend(60f);
            _stamina.Refill();

            Assert.AreEqual(Max, _stamina.Current);
        }
    }
}
