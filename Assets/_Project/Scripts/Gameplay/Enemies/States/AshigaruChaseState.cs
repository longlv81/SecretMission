using SecretMission.Core;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies.States
{
    /// <summary>
    /// Chạy (Chase) tới vị trí người chơi lần cuối nhìn thấy. Người chơi ra sau lưng → Turn; trong tầm giáo → Attack.
    /// Bị tường / mép vực chặn hoặc đã tới nơi → đứng canh (Idle). Mất dấu quá lâu hoặc bị dụ quá xa → về Patrol.
    /// </summary>
    internal sealed class AshigaruChaseState : IState
    {
        /// <summary>Người chơi phải ra sau lưng quá khoảng này (unit) mới quay đầu — tránh lật liên tục khi họ nhảy qua đầu.</summary>
        private const float TurnThreshold = 0.3f;

        /// <summary>Tới gần vị trí lần cuối thấy trong khoảng này (unit) thì dừng lại nhìn quanh.</summary>
        private const float ArrivalDistance = 0.3f;

        private readonly AshigaruController _owner;
        private int _moveDirection;

        public AshigaruChaseState(AshigaruController owner) => _owner = owner;

        public void Enter() => _moveDirection = 0;

        public void Tick(float deltaTime)
        {
            if (_owner.TimeSinceTargetSeen > _owner.Data.LoseSightTime || IsBeyondLeash())
            {
                _owner.ChangeToPatrol(startWaiting: true);
                return;
            }

            int facing = _owner.FacingDirection;
            float toTargetX = _owner.LastKnownTargetPosition.x - _owner.transform.position.x;
            if (toTargetX * facing < -TurnThreshold)
            {
                _owner.ChangeToTurn(resumeChase: true);
                return;
            }

            if (_owner.IsTargetInAttackRange && _owner.CanAttack)
            {
                _owner.ChangeToAttack();
                return;
            }

            // Thấy người chơi thì dừng ở tầm giáo (chờ hồi đòn); mất dấu thì đi tới đúng chỗ cuối cùng thấy họ.
            float stopDistance = _owner.CanSeeTarget ? _owner.Data.AttackRange : ArrivalDistance;
            bool shouldMove = Mathf.Abs(toTargetX) > stopDistance && !_owner.IsPathBlocked(facing);
            _moveDirection = shouldMove ? facing : 0;
            _owner.Animator.Play(shouldMove ? AshigaruAnimation.Chase : AshigaruAnimation.Idle);
        }

        public void FixedTick(float deltaTime) => _owner.Move(_moveDirection, _owner.Data.ChaseSpeed, deltaTime);

        public void Exit() => _moveDirection = 0;

        /// <summary>Đã đuổi quá xa khỏi nhà và người chơi còn ở xa hơn nữa.</summary>
        private bool IsBeyondLeash()
        {
            float fromHomeX = _owner.transform.position.x - _owner.HomePosition.x;
            if (Mathf.Abs(fromHomeX) < _owner.Data.MaxChaseDistance)
            {
                return false;
            }
            float toTargetX = _owner.LastKnownTargetPosition.x - _owner.transform.position.x;
            return toTargetX * fromHomeX > 0f;
        }
    }
}
