namespace SecretMission.Gameplay.Enemies.Bosses.States
{
    /// <summary>
    /// Bom khói (phase 2, cũng là cảnh mở phase 2): cue ReleaseSmokeBomb (500 ms) phụt khói, cue RevealDecoys
    /// (1200 ms) boss thật đổi chỗ và lộ ra cùng 2 (lần đầu) / 3 bóng thế thân. Xong clip chờ thêm ít nhất
    /// <c>RevealWait</c> để người chơi kịp tìm bóng sàn trước đòn kế.
    /// </summary>
    internal sealed class KagemushaSmokeBombState : KagemushaState
    {
        private int _decoyCount;

        public KagemushaSmokeBombState(KagemushaBoss boss) : base(boss)
        {
        }

        public override void Enter()
        {
            Boss.StartCooldown(KagemushaMove.SmokeBomb, Data.SmokeCooldown);
            _decoyCount = Boss.NextDecoyCount;
            Boss.FaceTarget();
            Animator.Play(KagemushaAnimation.SmokeBomb);
        }

        public override void Tick(float deltaTime)
        {
            if (Animator.IsFinished)
            {
                float delay = Data.ArmoredDecisionDelay > Data.RevealWait ? Data.ArmoredDecisionDelay : Data.RevealWait;
                Boss.ChangeToNeutral(delay);
            }
        }

        public override void FixedTick(float deltaTime) => Boss.StopHorizontal();

        public override void OnCue(KagemushaCue cue)
        {
            if (cue == KagemushaCue.ReleaseSmokeBomb)
            {
                Boss.SpawnFx(KagemushaFxAnimation.SmokePuff, Boss.Position);
            }
            else if (cue == KagemushaCue.RevealDecoys)
            {
                Boss.RevealDecoys(_decoyCount);
            }
        }
    }
}
