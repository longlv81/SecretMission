using NUnit.Framework;
using SecretMission.Core.Timing;

namespace SecretMission.Tests.EditMode
{
    public sealed class HitStopTimerTests
    {
        private HitStopTimer _timer;

        [SetUp]
        public void SetUp() => _timer = new HitStopTimer();

        [Test]
        public void New_IsIdleAtFullSpeed()
        {
            Assert.IsFalse(_timer.IsActive);
            Assert.AreEqual(1f, _timer.TimeScale);
        }

        [Test]
        public void Request_StartsStopAtRequestedScale()
        {
            Assert.IsTrue(_timer.Request(0.1f, 0f));
            Assert.IsTrue(_timer.IsActive);
            Assert.AreEqual(0f, _timer.TimeScale);
        }

        [Test]
        public void Request_ZeroDuration_IsIgnored()
        {
            Assert.IsFalse(_timer.Request(0f, 0f));
            Assert.IsFalse(_timer.IsActive);
            Assert.AreEqual(1f, _timer.TimeScale);
        }

        [Test]
        public void Request_Overlapping_TakesLongestNotSum()
        {
            _timer.Request(0.05f, 0f);
            _timer.Request(0.1f, 0f);
            _timer.Request(0.05f, 0f);

            Assert.AreEqual(0.1f, _timer.Remaining, 1e-5f);
        }

        [Test]
        public void Request_Shorter_ReportsNoChange()
        {
            _timer.Request(0.1f, 0f);

            Assert.IsFalse(_timer.Request(0.05f, 0f));
        }

        [Test]
        public void Request_Overlapping_KeepsLowestTimeScale()
        {
            _timer.Request(0.1f, 0.2f);
            _timer.Request(0.05f, 0.05f);
            _timer.Request(0.05f, 0.5f);

            Assert.AreEqual(0.05f, _timer.TimeScale, 1e-5f);
        }

        [Test]
        public void Request_ClampsToMaxDuration()
        {
            _timer.Request(5f, 0f);

            Assert.AreEqual(HitStopTimer.MaxDuration, _timer.Remaining, 1e-5f);
        }

        [Test]
        public void Tick_EndsOnceAndRestoresScale()
        {
            _timer.Request(0.1f, 0f);

            Assert.IsFalse(_timer.Tick(0.06f));
            Assert.IsTrue(_timer.IsActive);
            Assert.IsTrue(_timer.Tick(0.06f));
            Assert.IsFalse(_timer.IsActive);
            Assert.AreEqual(1f, _timer.TimeScale);
            Assert.IsFalse(_timer.Tick(0.06f));
        }

        [Test]
        public void Request_AfterEnd_UsesNewScale()
        {
            _timer.Request(0.05f, 0f);
            _timer.Tick(0.1f);

            _timer.Request(0.05f, 0.3f);

            Assert.AreEqual(0.3f, _timer.TimeScale, 1e-5f);
        }

        [Test]
        public void Cancel_StopsImmediately()
        {
            _timer.Request(0.1f, 0f);
            _timer.Cancel();

            Assert.IsFalse(_timer.IsActive);
            Assert.AreEqual(1f, _timer.TimeScale);
        }
    }
}
