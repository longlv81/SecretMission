using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Bosses.States
{
    /// <summary>
    /// Nhảy dậm (đòn 105, phase 1–2): Windup (cue LockStompTarget khóa chỗ đáp — đấu trường hiện dấu đỏ) → bay theo
    /// đường đạn (đỉnh <c>StompApexHeight</c>, trọng lực <c>StompGravity</c>, tối đa <c>StompMaxHorizontal</c>) → Rise /
    /// Fall → chạm nền mới phát Land (event HitboxOpen(105) mở sóng xung đất 120 ms) + bụi; còn 580 ms phản công.
    /// Chỗ đáp kẹp trong mặt sân; boss không đáp lên ván một chiều (collider loại layer OneWayPlatform).
    /// </summary>
    internal sealed class KagemushaStompState : KagemushaState
    {
        private const float MinAirTimeBeforeLanding = 0.1f;
        private const float MaxAirTime = 2.5f;

        private enum Step
        {
            Windup,
            Air,
            Land,
        }

        private Step _step;
        private float _targetX;
        private bool _hasLockedTarget;
        private float _airTime;
        private float _horizontalSpeed;

        public KagemushaStompState(KagemushaBoss boss) : base(boss)
        {
        }

        public override void Enter()
        {
            _step = Step.Windup;
            _hasLockedTarget = false;
            Boss.StartCooldown(KagemushaMove.Stomp, Data.StompCooldown);
            Boss.FaceTarget();
            Animator.Play(KagemushaAnimation.JumpStompWindup);
        }

        public override void Tick(float deltaTime)
        {
            switch (_step)
            {
                case Step.Windup:
                    if (Animator.IsFinished)
                    {
                        TakeOff();
                    }
                    break;
                case Step.Air:
                    _airTime += deltaTime;
                    if (Animator.Current == KagemushaAnimation.JumpStompRise && Boss.Velocity.y < 0f)
                    {
                        Animator.Play(KagemushaAnimation.JumpStompFall);
                    }
                    bool hasLanded = _airTime >= MinAirTimeBeforeLanding && Boss.Velocity.y <= 0f && Boss.IsGrounded;
                    if (hasLanded || _airTime >= MaxAirTime)
                    {
                        Land();
                    }
                    break;
                case Step.Land:
                    if (Animator.IsFinished)
                    {
                        Boss.ChangeToNeutral();
                    }
                    break;
            }
        }

        public override void FixedTick(float deltaTime)
        {
            if (_step != Step.Air)
            {
                Boss.StopHorizontal();
                return;
            }
            float speed = Boss.IsWallAhead(Animator.FacingDirection) ? 0f : _horizontalSpeed;
            Boss.SetVelocity(new Vector2(speed, Boss.Velocity.y));
        }

        public override void Exit()
        {
            Boss.RestoreGravity();
            Boss.CloseAttack();
            if (Boss.Arena != null)
            {
                Boss.Arena.HideMarker();
            }
        }

        public override void OnCue(KagemushaCue cue)
        {
            if (cue == KagemushaCue.LockStompTarget && _step == Step.Windup)
            {
                LockTarget();
            }
        }

        private void LockTarget()
        {
            _hasLockedTarget = true;
            float x = Boss.Position.x;
            float wanted = Boss.HasTarget ? Boss.TargetPosition.x : x;
            _targetX = Boss.ClampToFloor(Mathf.Clamp(wanted, x - Data.StompMaxHorizontal, x + Data.StompMaxHorizontal));
            if (Boss.Arena != null)
            {
                Boss.Arena.ShowMarker(_targetX);
            }
        }

        private void TakeOff()
        {
            if (!_hasLockedTarget)
            {
                LockTarget();
            }
            float gravity = Data.StompGravity;
            float launchSpeed = Mathf.Sqrt(2f * gravity * Data.StompApexHeight);
            float flightTime = 2f * launchSpeed / gravity;
            _horizontalSpeed = flightTime > 0f ? (_targetX - Boss.Position.x) / flightTime : 0f;
            if (_horizontalSpeed != 0f)
            {
                Animator.Face(_horizontalSpeed > 0f ? 1 : -1);
            }
            Boss.SetGravity(gravity);
            Boss.SetVelocity(new Vector2(_horizontalSpeed, launchSpeed));
            _airTime = 0f;
            _step = Step.Air;
            Animator.Play(KagemushaAnimation.JumpStompRise);
        }

        private void Land()
        {
            _step = Step.Land;
            Boss.RestoreGravity();
            Boss.SetVelocity(Vector2.zero);
            Animator.Play(KagemushaAnimation.JumpStompLand);
            Boss.SpawnFx(KagemushaFxAnimation.StompDust, Boss.Position);
            if (Boss.Arena != null)
            {
                Boss.Arena.HideMarker();
            }
        }
    }
}
