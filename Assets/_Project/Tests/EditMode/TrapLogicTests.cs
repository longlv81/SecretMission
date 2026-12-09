using System;
using NUnit.Framework;
using SecretMission.Gameplay.Traps;

namespace SecretMission.Tests.EditMode
{
    /// <summary>Phase 4.4: chu trình cửa sập tre + con lắc khúc gỗ.</summary>
    public sealed class TrapLogicTests
    {
        [Test]
        public void Trapdoor_ShakesThenOpensThenCloses()
        {
            var cycle = new TrapdoorCycle(0.5f, 2f);
            Assert.AreEqual(TrapdoorPhase.Closed, cycle.Phase);
            Assert.IsTrue(cycle.Trigger());
            Assert.AreEqual(TrapdoorPhase.Shaking, cycle.Phase);
            Assert.IsTrue(cycle.IsSolid, "Đang rung vẫn đứng được.");

            cycle.Tick(0.4f, false);
            Assert.AreEqual(TrapdoorPhase.Shaking, cycle.Phase);
            cycle.Tick(0.2f, false);
            Assert.AreEqual(TrapdoorPhase.Open, cycle.Phase);
            Assert.IsFalse(cycle.IsSolid);

            cycle.Tick(2.1f, false);
            Assert.AreEqual(TrapdoorPhase.Closed, cycle.Phase);
        }

        [Test]
        public void Trapdoor_WaitsUntilEmptyBeforeClosing()
        {
            var cycle = new TrapdoorCycle(0f, 1f);
            cycle.Trigger();
            cycle.Tick(0.01f, false);
            Assert.AreEqual(TrapdoorPhase.Open, cycle.Phase);

            cycle.Tick(5f, isOccupied: true);
            Assert.AreEqual(TrapdoorPhase.Open, cycle.Phase);

            cycle.Tick(0.01f, isOccupied: false);
            Assert.AreEqual(TrapdoorPhase.Closed, cycle.Phase);
        }

        [Test]
        public void Trapdoor_TriggerIgnoredUnlessClosed()
        {
            var cycle = new TrapdoorCycle(1f, 1f);
            cycle.Trigger();
            Assert.IsFalse(cycle.Trigger());
            Assert.Throws<ArgumentOutOfRangeException>(() => cycle.Configure(-1f, 1f));
        }

        [Test]
        public void Pendulum_StartsCentredAndPeaksAtQuarterPeriod()
        {
            Assert.AreEqual(0f, PendulumMotion.Angle(0f, 60f, 2f, 0f), 1e-4f);
            Assert.AreEqual(60f, PendulumMotion.Angle(0.5f, 60f, 2f, 0f), 1e-3f);
            Assert.AreEqual(-60f, PendulumMotion.Angle(1.5f, 60f, 2f, 0f), 1e-3f);
            Assert.AreEqual(0f, PendulumMotion.Angle(1f, 60f, 0f, 0f));
        }

        [Test]
        public void Pendulum_VelocitySignMatchesSwingDirection()
        {
            Assert.Greater(PendulumMotion.AngularVelocity(0f, 60f, 2f, 0f), 0f);
            Assert.Less(PendulumMotion.AngularVelocity(1f, 60f, 2f, 0f), 0f);
            Assert.AreEqual(0f, PendulumMotion.AngularVelocity(0.5f, 60f, 2f, 0f), 1e-3f);
        }
    }
}
