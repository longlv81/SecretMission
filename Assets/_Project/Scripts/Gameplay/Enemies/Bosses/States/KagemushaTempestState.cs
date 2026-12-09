namespace SecretMission.Gameplay.Enemies.Bosses.States
{
    /// <summary>
    /// Bão kiếm gió — Tempest Barrage (phase 3, clip <c>RisingIai</c> v6, 3840 ms). Chuỗi cố định, không đổi theo vị trí
    /// Ninja:
    /// <list type="number">
    /// <item>0–1700 ms <b>tụ lực</b>: khóa hướng, aura (curve trong clip), giữ chỗ trú (không thả đèn lồng), sân hiện
    /// <b>vùng cảnh báo đỏ</b> nhấp nháy đúng tầm của 3 nhát + đường kiếm gió.</item>
    /// <item>1700 ms nhát 1 chém xuống (301) + kiếm gió 1; 2160 ms nhát 2 chém ngược lên (302) + gió 2; 2620 ms nhát 3
    /// quét ngang (303) + gió 3. Chém gần và gió cùng nhát chỉ trừ máu một lần.</item>
    /// <item>2840 ms aura tắt (PowerUpEnded) → tắt cảnh báo; 1000 ms hồi thế — cửa phản công. Hết clip mới nhả chỗ trú.</item>
    /// </list>
    /// Hồi chiêu <c>TempestCooldown</c> tính từ lúc kết thúc. Bị ngắt (Ninja tử trận, boss chết) → gió còn bay biến mất.
    /// </summary>
    internal sealed class KagemushaTempestState : KagemushaState
    {
        public KagemushaTempestState(KagemushaBoss boss) : base(boss)
        {
        }

        public override void Enter()
        {
            Boss.FaceTarget();
            Boss.BeginTempest();
            SetRefugesReserved(true);
            Animator.Play(KagemushaAnimation.RisingIai);
            Boss.ShowTempestWarning();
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
            Boss.EndTempest();
            SetRefugesReserved(false);
            Boss.StartCooldown(KagemushaMove.Tempest, Data.TempestCooldown);
        }

        public override void OnCue(KagemushaCue cue)
        {
            switch (cue)
            {
                case KagemushaCue.ReserveTempestEscape:
                    SetRefugesReserved(true);
                    break;
                case KagemushaCue.ReleaseWindSlashOne:
                    Boss.LaunchWindSlash(1);
                    break;
                case KagemushaCue.ReleaseWindSlashTwo:
                    Boss.LaunchWindSlash(2);
                    break;
                case KagemushaCue.ReleaseWindSlashThree:
                    Boss.LaunchWindSlash(3);
                    break;
                case KagemushaCue.PowerUpEnded:
                    Boss.HideTempestWarning();
                    break;
            }
        }

        private void SetRefugesReserved(bool isReserved)
        {
            if (Boss.Arena != null)
            {
                Boss.Arena.SetTempestActive(isReserved);
            }
        }
    }
}
