using SecretMission.Core;

namespace SecretMission.Gameplay.Enemies.States
{
    /// <summary>
    /// Đi tuần (Walk) tới đầu đoạn tuần tra theo hướng đang nhìn, đứng nghỉ (Idle) rồi quay đầu (Turn).
    /// Gặp tường / mép vực trước khi tới đầu đoạn cũng coi như tới nơi. Thấy người chơi → Chase.
    /// </summary>
    internal sealed class AshigaruPatrolState : IState
    {
        private readonly AshigaruController _owner;
        private bool _shouldStartWaiting;
        private bool _isWaiting;
        private float _waitTimer;
        private int _moveDirection;

        public AshigaruPatrolState(AshigaruController owner) => _owner = owner;

        /// <summary>
        /// <paramref name="startWaiting"/> = đứng nhìn quanh trước khi đi tiếp (vd. vừa mất dấu người chơi).
        /// </summary>
        public void Prepare(bool startWaiting) => _shouldStartWaiting = startWaiting;

        public void Enter()
        {
            _isWaiting = false;
            _moveDirection = 0;
            if (_shouldStartWaiting)
            {
                StartWaiting();
            }
        }

        public void Tick(float deltaTime)
        {
            if (_owner.CanSeeTarget)
            {
                _owner.ChangeToChase();
                return;
            }

            if (_isWaiting)
            {
                _waitTimer -= deltaTime;
                if (_waitTimer <= 0f)
                {
                    _owner.ChangeToTurn(resumeChase: false);
                }
                return;
            }

            // Đã vượt qua đầu đoạn theo hướng đang nhìn (kể cả khi bị kéo ra ngoài lúc truy đuổi) thì nghỉ rồi quay lại;
            // đang ở ngoài đoạn mà nhìn về phía nhà thì cứ đi tiếp vào trong.
            int facing = _owner.FacingDirection;
            float endX = _owner.HomePosition.x + facing * _owner.Data.PatrolDistance;
            bool hasReachedEnd = (_owner.transform.position.x - endX) * facing >= 0f;
            if (hasReachedEnd || _owner.IsPathBlocked(facing))
            {
                StartWaiting();
                return;
            }

            _moveDirection = facing;
            _owner.Animator.Play(AshigaruAnimation.Walk);
        }

        public void FixedTick(float deltaTime) => _owner.Move(_moveDirection, _owner.Data.WalkSpeed, deltaTime);

        public void Exit()
        {
            _shouldStartWaiting = false;
        }

        private void StartWaiting()
        {
            _isWaiting = true;
            _waitTimer = _owner.Data.PatrolWaitTime;
            _moveDirection = 0;
            _owner.Animator.Play(AshigaruAnimation.Idle);
        }
    }
}
