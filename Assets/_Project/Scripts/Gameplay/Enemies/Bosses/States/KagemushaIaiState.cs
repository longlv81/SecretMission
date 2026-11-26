namespace SecretMission.Gameplay.Enemies.Bosses.States
{
    /// <summary>
    /// Iai hai nhịp (phase 3, 3000 ms): nhịp 1 (301, 1700 ms) là nhát chém cục bộ trước mặt; nhịp 2 (302, 1980 ms) là
    /// làn chém dâng lên toàn sân — <see cref="KagemushaArena"/> quét, trừ người đang ở chỗ trú (mép thềm hai bên, ván
    /// giữa sân). Từ đầu clip đấu trường giữ chỗ trú (không thả đèn lồng) tới hết clip. Hồi chiêu tính từ lúc xong.
    /// </summary>
    internal sealed class KagemushaIaiState : KagemushaState
    {
        public KagemushaIaiState(KagemushaBoss boss) : base(boss)
        {
        }

        public override void Enter()
        {
            Boss.FaceTarget();
            Animator.Play(KagemushaAnimation.RisingIai);
            SetRefugesReserved(true);
        }

        public override void Tick(float deltaTime)
        {
            if (Animator.IsFinished)
            {
                Boss.ChangeToNeutral();
            }
        }

        public override void FixedTick(float deltaTime) => Boss.StopHorizontal();

        public override void Exit()
        {
            Boss.CloseAttack();
            SetRefugesReserved(false);
            Boss.StartCooldown(KagemushaMove.Iai, Data.IaiCooldown);
        }

        public override void OnCue(KagemushaCue cue)
        {
            if (cue == KagemushaCue.ReserveTempestEscape)
            {
                SetRefugesReserved(true);
            }
        }

        private void SetRefugesReserved(bool isReserved)
        {
            if (Boss.Arena != null)
            {
                Boss.Arena.SetIaiActive(isReserved);
            }
        }
    }
}
