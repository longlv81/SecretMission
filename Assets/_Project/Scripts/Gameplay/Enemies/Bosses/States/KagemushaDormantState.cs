namespace SecretMission.Gameplay.Enemies.Bosses.States
{
    /// <summary>Đứng chờ giữa sân (trước trận, hoặc khi Ninja tử trận) — không làm gì tới khi <c>Engage</c>.</summary>
    internal sealed class KagemushaDormantState : KagemushaState
    {
        public KagemushaDormantState(KagemushaBoss boss) : base(boss)
        {
        }

        public override void Enter()
        {
            Boss.CloseAttack();
            Boss.RestoreGravity();
            Boss.IsInvulnerable = false;
            Boss.SetShadowVisible(true);
            Animator.Play(IdleAnimation, restart: false);
        }

        public override void FixedTick(float deltaTime) => Boss.StopHorizontal();
    }
}
