using SecretMission.Core;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies.States
{
    /// <summary>
    /// Thủ thế (Samurai — Phase 3.3): đứng yên giữ thế kiếm (clip Telegraph, dừng ở frame cuối — chưa có clip Guard riêng).
    /// Trong lúc này <see cref="EnemyController.IsGuarding"/> = true nên đòn vào mặt trước bị đỡ
    /// (<see cref="Combat.HitReaction.Blocked"/>); phản đòn do <see cref="EnemyController"/> quyết theo số đòn đã đỡ.
    /// Hạ thế khi hết <see cref="Data.EnemyDataSO.GuardHoldTime"/>, mất dấu, hoặc người chơi vòng ra sau lưng → Chase.
    /// Rời state (vì bất cứ lý do gì) đều bắt đầu thời gian nghỉ thủ thế — cửa sổ để người chơi tấn công.
    /// </summary>
    internal sealed class EnemyGuardState : IState
    {
        /// <summary>Người chơi ra sau lưng quá khoảng này (unit) thì hạ thế thủ để quay lại.</summary>
        private const float BehindThreshold = 0.3f;

        private readonly EnemyController _owner;
        private float _timer;

        public EnemyGuardState(EnemyController owner) => _owner = owner;

        public void Enter()
        {
            _timer = 0f;
            _owner.Animator.Play(EnemyAnimation.Telegraph, restart: true);
        }

        public void Tick(float deltaTime)
        {
            _timer += deltaTime;
            float toTargetX = _owner.LastKnownTargetPosition.x - _owner.transform.position.x;
            bool isTargetBehind = toTargetX * _owner.FacingDirection < -BehindThreshold;
            if (_timer >= _owner.Data.GuardHoldTime || !_owner.CanSeeTarget || isTargetBehind)
            {
                _owner.ChangeToChase();
            }
        }

        public void FixedTick(float deltaTime) => _owner.Move(0, 0f, deltaTime);

        public void Exit() => _owner.StartGuardCooldown();
    }
}
