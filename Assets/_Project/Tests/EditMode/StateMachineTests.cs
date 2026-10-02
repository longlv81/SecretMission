using System;
using System.Collections.Generic;
using NUnit.Framework;
using SecretMission.Core;

namespace SecretMission.Tests.EditMode
{
    public sealed class StateMachineTests
    {
        private sealed class RecordingState : IState
        {
            private readonly string _name;
            private readonly List<string> _log;

            public RecordingState(string name, List<string> log)
            {
                _name = name;
                _log = log;
            }

            public float LastTick { get; private set; }
            public float LastFixedTick { get; private set; }

            public void Enter() => _log.Add(_name + ".Enter");
            public void Tick(float deltaTime) => LastTick = deltaTime;
            public void FixedTick(float deltaTime) => LastFixedTick = deltaTime;
            public void Exit() => _log.Add(_name + ".Exit");
        }

        private List<string> _log;
        private StateMachine _machine;
        private RecordingState _idle;
        private RecordingState _run;

        [SetUp]
        public void SetUp()
        {
            _log = new List<string>();
            _machine = new StateMachine();
            _idle = new RecordingState("Idle", _log);
            _run = new RecordingState("Run", _log);
        }

        [Test]
        public void ChangeState_ExitsOldBeforeEnteringNew()
        {
            _machine.ChangeState(_idle);
            _machine.ChangeState(_run);

            CollectionAssert.AreEqual(new[] { "Idle.Enter", "Idle.Exit", "Run.Enter" }, _log);
            Assert.AreSame(_run, _machine.CurrentState);
            Assert.AreSame(_idle, _machine.PreviousState);
        }

        [Test]
        public void ChangeState_ToSameState_DoesNothing()
        {
            _machine.ChangeState(_idle);
            _machine.ChangeState(_idle);

            CollectionAssert.AreEqual(new[] { "Idle.Enter" }, _log);
        }

        [Test]
        public void ChangeState_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _machine.ChangeState(null));
        }

        [Test]
        public void ChangeState_RaisesStateChanged()
        {
            IState from = null;
            IState to = null;
            _machine.ChangeState(_idle);
            _machine.StateChanged += (previous, current) =>
            {
                from = previous;
                to = current;
            };

            _machine.ChangeState(_run);

            Assert.AreSame(_idle, from);
            Assert.AreSame(_run, to);
        }

        [Test]
        public void TickAndFixedTick_ForwardToCurrentState()
        {
            _machine.ChangeState(_idle);

            _machine.Tick(0.016f);
            _machine.FixedTick(0.02f);

            Assert.AreEqual(0.016f, _idle.LastTick);
            Assert.AreEqual(0.02f, _idle.LastFixedTick);
        }

        [Test]
        public void Tick_WithoutState_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
            {
                _machine.Tick(0.016f);
                _machine.FixedTick(0.02f);
            });
        }
    }
}
