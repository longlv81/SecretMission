using System;

namespace SecretMission.Core
{
    /// <summary>
    /// FSM tối giản, không cấp phát khi chạy. Chủ sở hữu (PlayerController, EnemyBrain...)
    /// gọi <see cref="Tick"/> trong Update và <see cref="FixedTick"/> trong FixedUpdate.
    /// </summary>
    public sealed class StateMachine
    {
        public IState CurrentState { get; private set; }
        public IState PreviousState { get; private set; }

        /// <summary>(previous, current) — hữu ích cho debug overlay và animation.</summary>
        public event Action<IState, IState> StateChanged;

        public void ChangeState(IState newState)
        {
            if (newState == null)
            {
                throw new ArgumentNullException(nameof(newState));
            }

            if (newState == CurrentState)
            {
                return;
            }

            CurrentState?.Exit();
            PreviousState = CurrentState;
            CurrentState = newState;
            CurrentState.Enter();
            StateChanged?.Invoke(PreviousState, CurrentState);
        }

        public void Tick(float deltaTime) => CurrentState?.Tick(deltaTime);

        public void FixedTick(float deltaTime) => CurrentState?.FixedTick(deltaTime);
    }
}
