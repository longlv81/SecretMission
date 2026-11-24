using SecretMission.Core;

namespace SecretMission.Gameplay.Enemies.States
{
    /// <summary>
    /// Ra đòn: Telegraph (báo hiệu) → giữ thế <see cref="Data.EnemyDataSO.TelegraphHoldTime"/> → Attack → Recover, đứng yên
    /// và khóa hướng suốt chuỗi (<see cref="EnemyAnimator.Face"/> tự bỏ qua lệnh quay cho tới khi Recover xong).
    /// Xong → hồi đòn, về Chase. Phản đòn sau khi đỡ (<see cref="Prepare"/> với skipTelegraph) vào thẳng Attack.
    /// Hitbox / đạn do <see cref="EnemyController"/> mở theo event HitboxOpen của clip Attack.
    /// </summary>
    internal sealed class EnemyAttackState : IState
    {
        private readonly EnemyController _owner;
        private bool _skipTelegraph;
        private float _telegraphHoldTimer;

        public EnemyAttackState(EnemyController owner) => _owner = owner;

        public void Prepare(bool skipTelegraph) => _skipTelegraph = skipTelegraph;

        public void Enter()
        {
            _telegraphHoldTimer = 0f;
            _owner.Animator.Play(_skipTelegraph ? EnemyAnimation.Attack : EnemyAnimation.Telegraph, restart: true);
        }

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
                    // Clip Telegraph dừng ở frame cuối — đứng im thêm một nhịp cho đòn nặng dễ đọc.
                    _telegraphHoldTimer += deltaTime;
                    if (_telegraphHoldTimer >= _owner.Data.TelegraphHoldTime)
                    {
                        animator.Play(EnemyAnimation.Attack);
                    }
                    break;
                case EnemyAnimation.Attack:
                    _owner.CompleteRangedShot();
                    animator.Play(EnemyAnimation.Recover);
                    break;
                default:
                    _owner.StartAttackCooldown();
                    _owner.ChangeToChase();
                    break;
            }
        }

        public void FixedTick(float deltaTime) => _owner.Move(0, 0f, deltaTime);

        public void Exit() => _skipTelegraph = false;
    }
}
