using SecretMission.Core;

namespace SecretMission.Gameplay.Enemies.States
{
    /// <summary>
    /// Quay đầu: đứng lại, phát clip Turn và chỉ lật hướng đúng một lần khi clip chạy xong
    /// (Enemy_Ashigaru_Moveset.json — turnFlip). Sau đó về Chase hoặc Patrol.
    /// </summary>
    internal sealed class AshigaruTurnState : IState
    {
        private readonly AshigaruController _owner;
        private bool _shouldResumeChase;

        public AshigaruTurnState(AshigaruController owner) => _owner = owner;

        public void Prepare(bool resumeChase) => _shouldResumeChase = resumeChase;

        public void Enter() => _owner.Animator.Play(AshigaruAnimation.Turn, restart: true);

        public void Tick(float deltaTime)
        {
            if (!_owner.Animator.IsCurrentFinished)
            {
                return;
            }

            _owner.Animator.Face(-_owner.FacingDirection);
            if (_shouldResumeChase)
            {
                _owner.ChangeToChase();
            }
            else
            {
                _owner.ChangeToPatrol(startWaiting: false);
            }
        }

        public void FixedTick(float deltaTime) => _owner.Move(0, 0f, deltaTime);

        public void Exit()
        {
        }
    }
}
