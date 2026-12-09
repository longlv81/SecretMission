using NUnit.Framework;
using SecretMission.Gameplay.Player;

namespace SecretMission.Tests.EditMode
{
    public sealed class HorizontalMotionTests
    {
        private const float MaxSpeed = 8f;
        private const float Acceleration = 80f;
        private const float Deceleration = 100f;
        private const float TurnAcceleration = 160f;
        private const float Step = 0.02f;

        private static readonly HorizontalMotion Motion = new(MaxSpeed, Acceleration, Deceleration, TurnAcceleration);

        [Test]
        public void Step_FromRest_AcceleratesTowardInput()
        {
            Assert.AreEqual(Acceleration * Step, Motion.Step(0f, 1, Step), 1e-5f);
            Assert.AreEqual(-Acceleration * Step, Motion.Step(0f, -1, Step), 1e-5f);
        }

        [Test]
        public void Step_NeverExceedsMaxSpeed()
        {
            float velocity = 0f;
            for (int i = 0; i < 100; i++)
            {
                velocity = Motion.Step(velocity, 1, Step);
            }

            Assert.AreEqual(MaxSpeed, velocity, 1e-5f);
        }

        [Test]
        public void Step_NoInput_DeceleratesToZeroWithoutOvershoot()
        {
            Assert.AreEqual(MaxSpeed - Deceleration * Step, Motion.Step(MaxSpeed, 0, Step), 1e-5f);
            Assert.AreEqual(0f, Motion.Step(0.5f, 0, Step));
            Assert.AreEqual(0f, Motion.Step(-0.5f, 0, Step));
        }

        [Test]
        public void Step_OppositeInput_UsesTurnAcceleration()
        {
            Assert.AreEqual(MaxSpeed - TurnAcceleration * Step, Motion.Step(MaxSpeed, -1, Step), 1e-5f);
        }

        [TestCase(0f, 0)]
        [TestCase(0.2f, 0)]
        [TestCase(-0.2f, 0)]
        [TestCase(0.5f, 1)]
        [TestCase(-1f, -1)]
        public void QuantizeDirection_AppliesThreshold(float axis, int expected)
        {
            Assert.AreEqual(expected, PlayerController.QuantizeDirection(axis));
        }
    }
}
