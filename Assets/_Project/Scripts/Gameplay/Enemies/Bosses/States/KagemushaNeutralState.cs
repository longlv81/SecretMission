namespace SecretMission.Gameplay.Enemies.Bosses.States
{
    /// <summary>
    /// Giữa hai đòn: áp dụng đổi phase đang chờ, bước / chạy về phía Ninja, hết thời gian nghỉ thì chọn đòn theo khoảng
    /// cách và hồi chiêu. Ninja đang trú trên cao (ván giữa sân, mép thềm) thì không chém, chỉ đứng chờ bên dưới.
    /// </summary>
    internal sealed class KagemushaNeutralState : KagemushaState
    {
        /// <summary>Gần hơn khoảng này (tỉ lệ ComboRange) thì đứng lại, không áp sát thêm.</summary>
        private const float ApproachStopRatio = 0.7f;

        private float _delay;
        private float _timer;
        private int _moveDirection;

        private bool IsRunning => !Boss.IsArmored && Boss.TargetDistanceX > Data.RunDistance;

        public KagemushaNeutralState(KagemushaBoss boss) : base(boss)
        {
        }

        public void Prepare(float decisionDelay) => _delay = decisionDelay;

        public override void Enter()
        {
            _timer = _delay;
            _moveDirection = 0;
            Boss.RestoreGravity();
            Animator.Play(IdleAnimation, restart: false);
        }

        public override void Tick(float deltaTime)
        {
            if (Boss.TryApplyPhaseTransition())
            {
                return;
            }
            if (!Boss.HasTarget)
            {
                _moveDirection = 0;
                Animator.Play(IdleAnimation, restart: false);
                return;
            }

            Boss.FaceTarget();
            _timer -= deltaTime;
            if (_timer <= 0f && TryChooseAttack())
            {
                return;
            }
            UpdateLocomotion();
        }

        public override void FixedTick(float deltaTime) => Boss.Move(_moveDirection, GetMoveSpeed(), deltaTime);

        public override void Exit() => _moveDirection = 0;

        private bool TryChooseAttack()
        {
            float distance = Boss.TargetDistanceX;
            bool canStrike = Boss.TargetHeight <= Data.AttackMaxHeight;

            if (!Boss.IsArmored)
            {
                if (Boss.IsReady(KagemushaMove.Tempest))
                {
                    Boss.ChangeToTempest();
                    return true;
                }
                if (canStrike && distance <= Data.ComboRange)
                {
                    Boss.ChangeToCombo();
                    return true;
                }
                if (canStrike && distance >= Data.TeleportMinRange && Boss.IsReady(KagemushaMove.Teleport)
                    && Boss.TryFindTeleportDestination(out float destinationX))
                {
                    Boss.ChangeToTeleport(destinationX);
                    return true;
                }
                return false;
            }

            if (Boss.Phase >= KagemushaPhaseRules.SmokePhase && Boss.IsReady(KagemushaMove.SmokeBomb) && !Boss.HasDecoys)
            {
                Boss.ChangeToSmokeBomb();
                return true;
            }
            if (!canStrike)
            {
                return false;
            }
            if (distance <= Data.ComboRange)
            {
                Boss.ChangeToCombo();
                return true;
            }
            if (distance >= Data.LungeMinRange && distance <= Data.LungeMaxRange && Boss.IsReady(KagemushaMove.Lunge)
                && !Boss.IsWallAhead(Boss.TargetDirection))
            {
                Boss.ChangeToLunge();
                return true;
            }
            if (distance >= Data.StompMinRange && distance <= Data.StompMaxRange && Boss.IsReady(KagemushaMove.Stomp))
            {
                Boss.ChangeToStomp();
                return true;
            }
            return false;
        }

        private void UpdateLocomotion()
        {
            float distance = Boss.TargetDistanceX;
            _moveDirection = distance > Data.ComboRange * ApproachStopRatio ? Boss.TargetDirection : 0;
            if (_moveDirection != 0 && Boss.IsWallAhead(_moveDirection))
            {
                _moveDirection = 0;
            }

            if (_moveDirection == 0)
            {
                Animator.Play(IdleAnimation, restart: false);
                return;
            }
            if (Boss.IsArmored)
            {
                Animator.Play(KagemushaAnimation.ArmoredWalk, restart: false);
                return;
            }
            Animator.Play(IsRunning ? KagemushaAnimation.UnarmoredRun : KagemushaAnimation.UnarmoredWalk, restart: false);
        }

        private float GetMoveSpeed()
        {
            if (Boss.IsArmored)
            {
                return Data.ArmoredWalkSpeed;
            }
            return IsRunning ? Data.UnarmoredRunSpeed : Data.UnarmoredWalkSpeed;
        }
    }
}
