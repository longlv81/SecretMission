using NUnit.Framework;
using SecretMission.Gameplay.Player;

namespace SecretMission.Tests.EditMode
{
    public sealed class ComboTrackerTests
    {
        private const int MaxSteps = 3;
        private const float ComboWindow = 0.25f;
        private const float Step = 0.02f;

        private ComboTracker _tracker;

        [SetUp]
        public void SetUp()
        {
            _tracker = new ComboTracker();
            _tracker.Configure(MaxSteps, ComboWindow);
        }

        [Test]
        public void Tick_WithoutPress_StartsNothing()
        {
            Assert.AreEqual(0, _tracker.Tick(Step, isStepFinished: true));
            Assert.IsFalse(_tracker.IsAttacking);
        }

        [Test]
        public void Tick_Press_StartsFirstStepOnce()
        {
            _tracker.QueueAttack();

            Assert.AreEqual(1, _tracker.Tick(Step, isStepFinished: true));
            Assert.IsTrue(_tracker.IsAttacking);
            Assert.AreEqual(0, _tracker.Tick(Step, isStepFinished: false));
        }

        [Test]
        public void Tick_PressDuringAttack_ChainsWhenStepFinishes()
        {
            StartStep();
            _tracker.QueueAttack();

            Assert.AreEqual(0, _tracker.Tick(Step, isStepFinished: false));
            Assert.AreEqual(2, _tracker.Tick(Step, isStepFinished: true));
        }

        [Test]
        public void Tick_PressInsideComboWindow_ChainsNextStep()
        {
            StartStep();
            _tracker.Tick(Step, isStepFinished: true);
            Assert.IsFalse(_tracker.IsAttacking);

            _tracker.Tick(ComboWindow * 0.5f, isStepFinished: true);
            _tracker.QueueAttack();

            Assert.AreEqual(2, _tracker.Tick(Step, isStepFinished: true));
        }

        [Test]
        public void Tick_PressAfterComboWindow_RestartsAtFirstStep()
        {
            StartStep();
            _tracker.Tick(Step, isStepFinished: true);
            _tracker.Tick(ComboWindow + Step, isStepFinished: true);
            Assert.AreEqual(0, _tracker.CurrentStep);

            _tracker.QueueAttack();

            Assert.AreEqual(1, _tracker.Tick(Step, isStepFinished: true));
        }

        [Test]
        public void Tick_AfterFinalStep_DropsMashedInputAndResets()
        {
            for (int i = 1; i <= MaxSteps; i++)
            {
                _tracker.QueueAttack();
                Assert.AreEqual(i, _tracker.Tick(Step, isStepFinished: true));
            }

            _tracker.QueueAttack();
            Assert.AreEqual(0, _tracker.Tick(Step, isStepFinished: true));
            Assert.AreEqual(0, _tracker.CurrentStep);
            Assert.AreEqual(0, _tracker.Tick(Step, isStepFinished: true));
        }

        [Test]
        public void Tick_PressDuringAttack_ChainsEarlyWhenChainOpens()
        {
            StartStep();
            _tracker.QueueAttack();

            Assert.AreEqual(0, _tracker.Tick(Step, isStepFinished: false, isChainOpen: false));
            Assert.AreEqual(2, _tracker.Tick(Step, isStepFinished: false, isChainOpen: true));
            Assert.IsTrue(_tracker.IsAttacking);
        }

        [Test]
        public void Tick_ChainOpenWithoutPress_KeepsAttackingUntilClipEnds()
        {
            StartStep();

            Assert.AreEqual(0, _tracker.Tick(Step, isStepFinished: false, isChainOpen: true));
            Assert.IsTrue(_tracker.IsAttacking);
            Assert.AreEqual(1, _tracker.CurrentStep);
        }

        [Test]
        public void Tick_ChainOpenOnFinalStep_DoesNotLoopCombo()
        {
            for (int i = 1; i <= MaxSteps; i++)
            {
                _tracker.QueueAttack();
                Assert.AreEqual(i, _tracker.Tick(Step, isStepFinished: true));
            }

            _tracker.QueueAttack();
            Assert.AreEqual(0, _tracker.Tick(Step, isStepFinished: false, isChainOpen: true));
            Assert.IsTrue(_tracker.IsAttacking);
            Assert.AreEqual(MaxSteps, _tracker.CurrentStep);
        }

        [Test]
        public void Reset_CancelsComboAndQueuedInput()
        {
            StartStep();
            _tracker.QueueAttack();

            _tracker.Reset();

            Assert.IsFalse(_tracker.IsAttacking);
            Assert.AreEqual(0, _tracker.CurrentStep);
            Assert.AreEqual(0, _tracker.Tick(Step, isStepFinished: true));
        }

        private void StartStep()
        {
            _tracker.QueueAttack();
            _tracker.Tick(Step, isStepFinished: true);
        }
    }
}
