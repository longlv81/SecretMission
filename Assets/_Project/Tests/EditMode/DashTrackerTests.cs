using NUnit.Framework;
using SecretMission.Gameplay.Player;

namespace SecretMission.Tests.EditMode
{
    public sealed class DashTrackerTests
    {
        private const float Duration = 0.15f;
        private const float Cooldown = 0.3f;
        private const float BufferTime = 0.1f;
        private const float InvulnerabilityTime = 0.2f;
        private const float Step = 0.02f;

        private DashTracker _tracker;

        [SetUp]
        public void SetUp()
        {
            _tracker = new DashTracker();
            _tracker.Configure(Duration, Cooldown, BufferTime, InvulnerabilityTime, maxAirDashes: 1);
            _tracker.Tick(Step, isGrounded: true);
        }

        [Test]
        public void TryStart_WithoutPress_ReturnsFalse()
        {
            Assert.IsFalse(_tracker.TryStart(Step, isGrounded: true));
            Assert.IsFalse(_tracker.IsDashing);
        }

        [Test]
        public void TryStart_PressOnGround_StartsDashWithIFrames()
        {
            _tracker.BufferDash();

            Assert.IsTrue(_tracker.TryStart(Step, isGrounded: true));
            Assert.IsTrue(_tracker.IsDashing);
            Assert.IsTrue(_tracker.IsInvulnerable);
            Assert.IsFalse(_tracker.HasBufferedDash);
        }

        [Test]
        public void TryStart_CannotAfford_KeepsBufferUntilStaminaReturns()
        {
            _tracker.BufferDash();

            Assert.IsFalse(_tracker.TryStart(Step, isGrounded: true, canAfford: false));
            Assert.IsFalse(_tracker.IsDashing);
            Assert.IsTrue(_tracker.HasBufferedDash);

            Assert.IsTrue(_tracker.TryStart(Step, isGrounded: true, canAfford: true));
            Assert.IsTrue(_tracker.IsDashing);
        }

        [Test]
        public void TryStart_CannotAffordPastBuffer_DropsPress()
        {
            _tracker.BufferDash();
            for (float t = 0f; t <= BufferTime + Step; t += Step)
            {
                _tracker.TryStart(Step, isGrounded: true, canAfford: false);
            }

            Assert.IsFalse(_tracker.HasBufferedDash);
            Assert.IsFalse(_tracker.TryStart(Step, isGrounded: true, canAfford: true));
        }

        [Test]
        public void Tick_AfterDuration_EndsDashOnceAndStartsCooldown()
        {
            StartDash(isGrounded: true);

            int endCount = 0;
            for (float t = 0f; t < Duration + Step; t += Step)
            {
                if (_tracker.Tick(Step, isGrounded: true))
                {
                    endCount++;
                }
            }

            Assert.AreEqual(1, endCount);
            Assert.IsFalse(_tracker.IsDashing);
            Assert.Greater(_tracker.CooldownRemaining, 0f);
        }

        [Test]
        public void IFrames_LastInvulnerabilityTime_IndependentOfDuration()
        {
            StartDash(isGrounded: true);

            Advance(Duration + Step, isGrounded: true);
            Assert.IsFalse(_tracker.IsDashing);
            Assert.IsTrue(_tracker.IsInvulnerable, "I-frames dài hơn pha lướt phải còn hiệu lực.");

            Advance(InvulnerabilityTime, isGrounded: true);
            Assert.IsFalse(_tracker.IsInvulnerable);
        }

        [Test]
        public void TryStart_DuringCooldown_Fails_ThenSucceedsAfterCooldown()
        {
            StartDash(isGrounded: true);
            Advance(Duration + Step, isGrounded: true);

            _tracker.BufferDash();
            Assert.IsFalse(_tracker.TryStart(Step, isGrounded: true));

            Advance(Cooldown + Step, isGrounded: true);
            _tracker.BufferDash();
            Assert.IsTrue(_tracker.TryStart(Step, isGrounded: true));
        }

        [Test]
        public void TryStart_PressShortlyBeforeCooldownEnds_IsBuffered()
        {
            StartDash(isGrounded: true);
            Advance(Duration + Step, isGrounded: true);
            Advance(Cooldown - BufferTime * 0.5f, isGrounded: true);

            _tracker.BufferDash();
            bool hasStarted = false;
            for (float t = 0f; t < BufferTime && !hasStarted; t += Step)
            {
                _tracker.Tick(Step, isGrounded: true);
                hasStarted = _tracker.TryStart(Step, isGrounded: true);
            }

            Assert.IsTrue(hasStarted);
        }

        [Test]
        public void TryStart_BufferExpires_DoesNotDashLater()
        {
            StartDash(isGrounded: true);
            Advance(Duration + Step, isGrounded: true);

            _tracker.BufferDash();
            for (float t = 0f; t < Cooldown + Step; t += Step)
            {
                _tracker.Tick(Step, isGrounded: true);
                Assert.IsFalse(_tracker.TryStart(Step, isGrounded: true));
            }

            Assert.IsFalse(_tracker.HasBufferedDash);
        }

        [Test]
        public void TryStart_InAir_ConsumesAirDash_UntilGrounded()
        {
            StartDash(isGrounded: false);
            Assert.AreEqual(0, _tracker.AirDashesRemaining);

            Advance(Duration + Cooldown + Step * 2f, isGrounded: false);
            _tracker.BufferDash();
            Assert.IsFalse(_tracker.TryStart(Step, isGrounded: false), "Hết lượt Dash trên không.");

            _tracker.Tick(Step, isGrounded: true);
            Assert.AreEqual(1, _tracker.AirDashesRemaining);
        }

        [Test]
        public void Tick_GroundedWhileDashing_DoesNotRefillAirDash()
        {
            StartDash(isGrounded: false);

            _tracker.Tick(Step, isGrounded: true);

            Assert.IsTrue(_tracker.IsDashing);
            Assert.AreEqual(0, _tracker.AirDashesRemaining);
        }

        [Test]
        public void Cancel_EndsDashAndStartsCooldown_KeepsIFrames()
        {
            StartDash(isGrounded: true);

            _tracker.Cancel();

            Assert.IsFalse(_tracker.IsDashing);
            Assert.AreEqual(Cooldown, _tracker.CooldownRemaining, 1e-5f);
            Assert.IsTrue(_tracker.IsInvulnerable);
            Assert.IsFalse(_tracker.Tick(Step, isGrounded: true), "Đã hủy thì Tick không báo kết thúc lần nữa.");
        }

        [Test]
        public void Reset_ClearsEverything()
        {
            StartDash(isGrounded: false);
            _tracker.BufferDash();

            _tracker.Reset();

            Assert.IsFalse(_tracker.IsDashing);
            Assert.IsFalse(_tracker.IsInvulnerable);
            Assert.IsFalse(_tracker.HasBufferedDash);
            Assert.AreEqual(0f, _tracker.CooldownRemaining);
        }

        private void StartDash(bool isGrounded)
        {
            _tracker.BufferDash();
            Assert.IsTrue(_tracker.TryStart(Step, isGrounded));
        }

        private void Advance(float seconds, bool isGrounded)
        {
            for (float t = 0f; t < seconds; t += Step)
            {
                _tracker.Tick(Step, isGrounded);
            }
        }
    }
}
