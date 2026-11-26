namespace SecretMission.Gameplay.Enemies.Bosses.States
{
    /// <summary>
    /// Vỡ giáp — cảnh mở phase 3 (1400 ms, bất tử, chờ hết clip): cue ClearDecoys tan mọi bóng, ArmorRemoved đổi sang
    /// bộ clip không giáp. Xong: đấu trường bắt đầu thả đèn lồng (sau <c>LanternStartDelay</c>), Bão kiếm gió đầu tiên chờ
    /// <c>TempestFirstDelay</c>.
    /// </summary>
    internal sealed class KagemushaArmorBreakState : KagemushaState
    {
        public KagemushaArmorBreakState(KagemushaBoss boss) : base(boss)
        {
        }

        public override void Enter()
        {
            Boss.CloseAttack();
            Boss.IsInvulnerable = true;
            Boss.FaceTarget();
            Animator.Play(KagemushaAnimation.ArmorBreak);
        }

        public override void Tick(float deltaTime)
        {
            if (!Animator.IsFinished)
            {
                return;
            }
            Boss.ClearDecoys();
            Boss.RemoveArmor();
            Boss.StartCooldown(KagemushaMove.Tempest, Data.TempestFirstDelay);
            Boss.StartCooldown(KagemushaMove.Teleport, 0f);
            if (Boss.Arena != null)
            {
                Boss.Arena.BeginLanternPhase();
            }
            Boss.ChangeToNeutral();
        }

        public override void FixedTick(float deltaTime) => Boss.StopHorizontal();

        public override void Exit() => Boss.IsInvulnerable = false;

        public override void OnCue(KagemushaCue cue)
        {
            if (cue == KagemushaCue.ClearDecoys)
            {
                Boss.ClearDecoys();
            }
            else if (cue == KagemushaCue.ArmorRemoved)
            {
                Boss.RemoveArmor();
            }
        }
    }
}
