using SecretMission.Core;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies.States
{
    /// <summary>
    /// Chạy (Chase) tới vị trí người chơi lần cuối nhìn thấy. Người chơi ra sau lưng → Turn; vung kiếm trước mặt (địch biết
    /// đỡ) → Guard; trong tầm đòn → Attack; trong tầm ném (địch tầm xa) → Attack chế độ ném.
    /// Bị tường / mép vực chặn hoặc đã tới nơi → đứng canh (Idle). Mất dấu quá lâu → về Patrol.
    /// Tới giới hạn truy đuổi (MaxChaseDistance) thì không đi xa thêm: còn thấy người chơi thì đứng canh ở mép và vẫn
    /// ra đòn khi họ vào tầm; mất dấu ở phía ngoài giới hạn mới bỏ cuộc về Patrol.
    /// </summary>
    internal sealed class EnemyChaseState : IState
    {
        /// <summary>Người chơi phải ra sau lưng quá khoảng này (unit) mới quay đầu — tránh lật liên tục khi họ nhảy qua đầu.</summary>
        private const float TurnThreshold = 0.3f;

        /// <summary>Tới gần vị trí lần cuối thấy trong khoảng này (unit) thì dừng lại nhìn quanh.</summary>
        private const float ArrivalDistance = 0.3f;

        private readonly EnemyController _owner;
        private int _moveDirection;

        public EnemyChaseState(EnemyController owner) => _owner = owner;

        public void Enter() => _moveDirection = 0;

        public void Tick(float deltaTime)
        {
            if (_owner.TimeSinceTargetSeen > _owner.Data.LoseSightTime)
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

            // Xét tầm đòn TRƯỚC giới hạn truy đuổi: trước đây bỏ cuộc ở mép làm Patrol ↔ Chase lật qua lại mỗi frame
            // (Patrol thấy người chơi → Chase → quá giới hạn → Patrol...) nên không bao giờ tới được lệnh đâm.
            // Samurai: Ninja vung kiếm trước mặt → thủ thế trước khi tính chuyện ra đòn.
            if (_owner.ShouldGuard)
            {
                _owner.ChangeToGuard();
                return;
            }

            if (_owner.IsTargetInAttackRange && _owner.CanAttack)
            {
                _owner.ChangeToAttack();
                return;
            }

            // Ninja đối thủ: còn xa thì ném đạn thay vì lao vào.
            if (_owner.IsTargetInRangedRange && _owner.CanAttack)
            {
                _owner.ChangeToAttack(isRanged: true);
                return;
            }

            bool isAtLeash = IsBeyondLeash();
            if (isAtLeash && !_owner.CanSeeTarget)
            {
                _owner.ChangeToPatrol(startWaiting: true);
                return;
            }

            // Thấy người chơi thì dừng ở tầm đòn (chờ hồi đòn); mất dấu thì đi tới đúng chỗ cuối cùng thấy họ.
            // Ở mép giới hạn thì đứng canh, không bước ra ngoài thêm.
            // Địch tầm xa giữ khoảng cách ném; người chơi áp sát thì vẫn đâm/chém cận chiến như thường.
            float engageDistance = _owner.Data.HasRangedAttack
                ? Mathf.Max(_owner.Data.AttackRange, _owner.Data.RangedPreferredDistance)
                : _owner.Data.AttackRange;
            float stopDistance = _owner.CanSeeTarget ? engageDistance : ArrivalDistance;
            bool shouldMove = !isAtLeash && Mathf.Abs(toTargetX) > stopDistance && !_owner.IsPathBlocked(facing);
            _moveDirection = shouldMove ? facing : 0;
            _owner.Animator.Play(shouldMove ? EnemyAnimation.Chase : EnemyAnimation.Idle);
        }

        public void FixedTick(float deltaTime) => _owner.Move(_moveDirection, _owner.Data.ChaseSpeed, deltaTime);

        public void Exit() => _moveDirection = 0;

        /// <summary>Đã tới giới hạn truy đuổi và người chơi (vị trí lần cuối thấy) còn ở phía ngoài nữa.</summary>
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
