using NUnit.Framework;
using SecretMission.Gameplay.Player;

namespace SecretMission.Tests.EditMode
{
    public sealed class JumpPhysicsTests
    {
        private const float Height = 3.5f;
        private const float TimeToApex = 0.4f;
        private const float FallMultiplier = 1.6f;
        private const float CutMultiplier = 2.5f;

        [Test]
        public void GravityFor_MatchesKinematics()
        {
            Assert.AreEqual(2f * Height / (TimeToApex * TimeToApex), JumpPhysics.GravityFor(Height, TimeToApex), 1e-4f);
        }

        [Test]
        public void LaunchVelocity_ReachesApexAtDesignedTimeAndHeight()
        {
            float gravity = JumpPhysics.GravityFor(Height, TimeToApex);
            float velocity = JumpPhysics.LaunchVelocityFor(Height, gravity);

            Assert.AreEqual(TimeToApex, velocity / gravity, 1e-4f, "Thời gian lên đỉnh = v / g");
            Assert.AreEqual(Height, velocity * velocity / (2f * gravity), 1e-4f, "Độ cao đỉnh = v² / 2g");
        }

        [Test]
        public void InvalidInput_ReturnsZero()
        {
            Assert.AreEqual(0f, JumpPhysics.GravityFor(0f, TimeToApex));
            Assert.AreEqual(0f, JumpPhysics.GravityFor(Height, 0f));
            Assert.AreEqual(0f, JumpPhysics.LaunchVelocityFor(Height, 0f));
        }

        [Test]
        public void GravityMultiplier_SelectsByPhase()
        {
            Assert.AreEqual(1f, JumpPhysics.GravityMultiplier(5f, isJumpRising: true, isJumpHeld: true, FallMultiplier, CutMultiplier));
            Assert.AreEqual(CutMultiplier, JumpPhysics.GravityMultiplier(5f, isJumpRising: true, isJumpHeld: false, FallMultiplier, CutMultiplier));
            Assert.AreEqual(FallMultiplier, JumpPhysics.GravityMultiplier(-1f, isJumpRising: false, isJumpHeld: true, FallMultiplier, CutMultiplier));
        }

        [Test]
        public void GravityMultiplier_RisingWithoutJump_IsNotCut()
        {
            // Bị hất lên (knockback) mà không bấm nhảy thì không áp jump-cut.
            Assert.AreEqual(1f, JumpPhysics.GravityMultiplier(5f, isJumpRising: false, isJumpHeld: false, FallMultiplier, CutMultiplier));
        }
    }
}
