using SecretMission.Core;

namespace SecretMission.Gameplay.Enemies.States
{
    /// <summary>
    /// Đâm giáo "YariThrust": Telegraph (báo hiệu) → Thrust → Recover, đứng yên và khóa hướng suốt chuỗi
    /// (<see cref="AshigaruAnimator.Face"/> tự bỏ qua lệnh quay cho tới khi Recover xong). Xong → hồi đòn, về Chase.
    /// Animation Event HitboxOpen/Close đã bắn qua <see cref="AshigaruAnimationEvents"/>; chưa gây sát thương (Phase 2.1).
    /// </summary>
    internal sealed class AshigaruAttackState : IState
    {
        private readonly AshigaruController _owner;

        public AshigaruAttackState(AshigaruController owner) => _owner = owner;

        public void Enter() => _owner.Animator.Play(AshigaruAnimation.Telegraph, restart: true);

        public void Tick(float deltaTime)
        {
            AshigaruAnimator animator = _owner.Animator;
            if (!animator.IsCurrentFinished)
            {
                return;
            }

            switch (animator.Current)
            {
                case AshigaruAnimation.Telegraph:
                    animator.Play(AshigaruAnimation.Thrust);
                    break;
                case AshigaruAnimation.Thrust:
                    animator.Play(AshigaruAnimation.Recover);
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
