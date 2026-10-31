using NUnit.Framework;
using SecretMission.Gameplay.Combat;

namespace SecretMission.Tests.EditMode
{
    public sealed class PoiseMeterTests
    {
        private PoiseMeter _poise;

        [SetUp]
        public void SetUp()
        {
            _poise = new PoiseMeter();
            _poise.Configure(max: 30f, regenDelay: 1f, regenRate: 10f);
        }

        [Test]
        public void Configure_FirstTime_StartsFull() => Assert.AreEqual(30f, _poise.Current);

        [Test]
        public void Apply_WhileBarRemains_DoesNotBreak()
        {
            Assert.IsFalse(_poise.Apply(10f));
            Assert.IsFalse(_poise.Apply(10f));
            Assert.AreEqual(10f, _poise.Current, 1e-4f);
        }

        [Test]
        public void Apply_Depleting_BreaksAndRefills()
        {
            _poise.Apply(20f);

            Assert.IsTrue(_poise.Apply(15f));
            Assert.AreEqual(30f, _poise.Current);
        }

        [Test]
        public void Apply_ZeroMax_AlwaysBreaks()
        {
            _poise.Configure(0f, 0f, 0f);

            Assert.IsTrue(_poise.Apply(0f));
            Assert.IsTrue(_poise.Apply(5f));
        }

        [Test]
        public void Tick_WaitsForDelayThenRegenerates()
        {
            _poise.Apply(20f);

            _poise.Tick(0.9f);
            Assert.AreEqual(10f, _poise.Current, 1e-4f);

            _poise.Tick(0.1f);
            _poise.Tick(0.5f);
            Assert.Greater(_poise.Current, 10f);

            _poise.Tick(10f);
            Assert.AreEqual(30f, _poise.Current, 1e-4f);
        }

        [Test]
        public void Configure_NewMax_KeepsRatio()
        {
            _poise.Apply(15f);

            _poise.Configure(60f, 1f, 10f);

            Assert.AreEqual(30f, _poise.Current, 1e-4f);
        }
    }
}
