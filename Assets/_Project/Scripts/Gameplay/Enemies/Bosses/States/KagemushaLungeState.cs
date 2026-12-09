using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Bosses.States
{
    /// <summary>
    /// Đâm lướt (đòn 104): hướng khóa từ đầu, lướt <c>LungeDistance</c> trong cửa sổ cue LungeStart → LungeStop (không
    /// đuổi theo mục tiêu, dừng ở tường / mép sân). Trúng (Health nhận đòn) → LungeRecover; hụt → LungeWhiff (thở dốc
    /// 1.6 s — cửa phạt đòn, không bao giờ bị hủy, kể cả để đổi phase).
    /// </summary>
    internal sealed class KagemushaLungeState : KagemushaState
    {
        private bool _isLunging;
        private bool _isRecovering;

        public KagemushaLungeState(KagemushaBoss boss) : base(boss)
        {
        }

        public override void Enter()
        {
            _isLunging = false;
            _isRecovering = false;
            Boss.StartCooldown(KagemushaMove.Lunge, Data.LungeCooldown);
            Boss.FaceTarget();
            Animator.Play(KagemushaAnimation.Lunge);
        }

        public override void Tick(float deltaTime)
        {
            if (!Animator.IsFinished)
            {
                return;
            }
            if (_isRecovering)
            {
                Boss.ChangeToNeutral();
                return;
            }
            _isLunging = false;
            _isRecovering = true;
            Animator.Play(Boss.AttackLanded ? KagemushaAnimation.LungeRecover : KagemushaAnimation.LungeWhiff);
        }

        public override void FixedTick(float deltaTime)
        {
            int direction = Animator.FacingDirection;
            if (!_isLunging || Boss.IsWallAhead(direction))
            {
                Boss.StopHorizontal();
                return;
            }
            float speed = Data.LungeWindow > 0f ? Data.LungeDistance / Data.LungeWindow : 0f;
            Boss.SetVelocity(new Vector2(direction * speed, Boss.Velocity.y));
        }

        public override void Exit()
        {
            _isLunging = false;
            Boss.StopHorizontal();
            Boss.CloseAttack();
        }

        public override void OnCue(KagemushaCue cue)
        {
            if (cue == KagemushaCue.LungeStart && !_isRecovering)
            {
                _isLunging = true;
            }
            else if (cue == KagemushaCue.LungeStop)
            {
                _isLunging = false;
            }
        }
    }
}
