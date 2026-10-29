using NUnit.Framework;
using SecretMission.Gameplay.Player;

namespace SecretMission.Tests.EditMode
{
    public sealed class JumpTrackerTests
    {
        private const float CoyoteTime = 0.1f;
        private const float BufferTime = 0.1f;
        private const float Step = 0.02f;

        private JumpTracker _tracker;

        [SetUp]
        public void SetUp()
        {
            _tracker = new JumpTracker();
            _tracker.Configure(CoyoteTime, BufferTime, maxAirJumps: 1);
        }

        [Test]
        public void TryConsume_WithoutPress_ReturnsNone()
        {
            _tracker.Tick(Step, isGrounded: true);

            Assert.AreEqual(JumpKind.None, _tracker.TryConsume(Step));
        }

        [Test]
        public void TryConsume_PressOnGround_ReturnsGroundOnce()
        {
            _tracker.Tick(Step, isGrounded: true);
            _tracker.BufferJump();

            Assert.AreEqual(JumpKind.Ground, _tracker.TryConsume(Step));
            Assert.AreEqual(JumpKind.None, _tracker.TryConsume(Step));
        }

        [Test]
        public void TryConsume_WithinCoyoteTime_ReturnsGround()
        {
            _tracker.Tick(Step, isGrounded: true);
            _tracker.Tick(CoyoteTime * 0.5f, isGrounded: false);
            _tracker.BufferJump();

            Assert.AreEqual(JumpKind.Ground, _tracker.TryConsume(Step));
            Assert.AreEqual(1, _tracker.AirJumpsRemaining, "Nhảy Coyote không được tiêu lượt Double Jump.");
        }

        [Test]
        public void TryConsume_AfterCoyoteTime_UsesAirJump()
        {
            _tracker.Tick(Step, isGrounded: true);
            _tracker.Tick(CoyoteTime + Step, isGrounded: false);
            _tracker.BufferJump();

            Assert.AreEqual(JumpKind.Air, _tracker.TryConsume(Step));
            Assert.AreEqual(0, _tracker.AirJumpsRemaining);
        }

        [Test]
        public void TryConsume_SecondPressInAir_IsDoubleJumpThenNothing()
        {
            _tracker.Tick(Step, isGrounded: true);
            _tracker.BufferJump();
            Assert.AreEqual(JumpKind.Ground, _tracker.TryConsume(Step));

            _tracker.Tick(Step, isGrounded: false);
            _tracker.BufferJump();
            Assert.AreEqual(JumpKind.Air, _tracker.TryConsume(Step));

            _tracker.Tick(Step, isGrounded: false);
            _tracker.BufferJump();
            Assert.AreEqual(JumpKind.None, _tracker.TryConsume(Step));
        }

        [Test]
        public void Tick_Landing_RestoresAirJumps()
        {
            _tracker.Tick(Step, isGrounded: false);
            _tracker.Tick(CoyoteTime + Step, isGrounded: false);
            _tracker.BufferJump();
            _tracker.TryConsume(Step);
            Assert.AreEqual(0, _tracker.AirJumpsRemaining);

            _tracker.Tick(Step, isGrounded: true);

            Assert.AreEqual(1, _tracker.AirJumpsRemaining);
        }

        [Test]
        public void TryConsume_PressShortlyBeforeLanding_JumpsOnLanding()
        {
            _tracker.Configure(CoyoteTime, BufferTime, maxAirJumps: 0);
            _tracker.Tick(CoyoteTime + Step, isGrounded: false);
            _tracker.BufferJump();
            Assert.AreEqual(JumpKind.None, _tracker.TryConsume(Step));

            _tracker.Tick(Step, isGrounded: true);

            Assert.AreEqual(JumpKind.Ground, _tracker.TryConsume(Step));
        }

        [Test]
        public void TryConsume_BufferExpired_DoesNotJumpOnLanding()
        {
            _tracker.Configure(CoyoteTime, BufferTime, maxAirJumps: 0);
            _tracker.Tick(CoyoteTime + Step, isGrounded: false);
            _tracker.BufferJump();
            for (int i = 0; i < 10; i++)
            {
                _tracker.Tick(Step, isGrounded: false);
                _tracker.TryConsume(Step);
            }

            _tracker.Tick(Step, isGrounded: true);

            Assert.AreEqual(JumpKind.None, _tracker.TryConsume(Step));
        }

        [Test]
        public void BufferJump_ZeroBufferTime_StillJumpsOnNextStep()
        {
            _tracker.Configure(CoyoteTime, bufferTime: 0f, maxAirJumps: 1);
            _tracker.Tick(Step, isGrounded: true);
            _tracker.BufferJump();

            Assert.AreEqual(JumpKind.Ground, _tracker.TryConsume(Step));
        }

        [Test]
        public void CancelGroundJump_DropsBufferedPressAndCoyote()
        {
            _tracker.Tick(Step, isGrounded: true);
            _tracker.BufferJump();

            _tracker.CancelGroundJump();

            Assert.IsFalse(_tracker.HasBufferedJump, "Lần bấm đã dùng để thả xuống ván, không được nhảy nữa.");
            Assert.IsFalse(_tracker.CanGroundJump);
            Assert.AreEqual(JumpKind.None, _tracker.TryConsume(Step));
        }

        [Test]
        public void CancelGroundJump_KeepsAirJump()
        {
            _tracker.Tick(Step, isGrounded: true);
            _tracker.CancelGroundJump();
            _tracker.Tick(Step, isGrounded: false);
            _tracker.BufferJump();

            Assert.AreEqual(JumpKind.Air, _tracker.TryConsume(Step), "Rơi xuống khỏi ván vẫn Double Jump được.");
        }
    }
}
