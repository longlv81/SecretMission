using SecretMission.Core;

namespace SecretMission.Gameplay.Enemies.States
{
    /// <summary>
    /// Ra đòn (Ashigaru: đâm giáo "YariThrust"): Telegraph (báo hiệu) → Attack → Recover, đứng yên và khóa hướng suốt chuỗi
    /// (<see cref="EnemyAnimator.Face"/> tự bỏ qua lệnh quay cho tới khi Recover xong). Xong → hồi đòn, về Chase.
    /// Animation Event HitboxOpen/Close đã bắn qua <see cref="EnemyAnimationEvents"/>; chưa gây sát thương (Phase 2.1).
    /// </summary>
    internal sealed class EnemyAttackState : IState
    {
        private readonly EnemyController _owner;

        public EnemyAttackState(EnemyController owner) => _owner = owner;

        public void Enter() => _owner.Animator.Play(EnemyAnimation.Telegraph, restart: true);

        public void Tick(float deltaTime)
        {
            EnemyAnimator animator = _owner.Animator;
            if (!animator.IsCurrentFinished)
            {
                return;
            }

            switch (animator.Current)
            {
                case EnemyAnimation.Telegraph:
                    animator.Play(EnemyAnimation.Attack);
                    break;
                case EnemyAnimation.Attack:
                    animator.Play(EnemyAnimation.Recover);
                    break;
                default:
                    _owner.StartAttackCooldown();
                    _owner.ChangeToChase();
                    break;
            }
        }

        public void FixedTick(float deltaTime) => _owner.Move(0, 0f, deltaTime);

        public void Exit()
        {
        }
    }
}
