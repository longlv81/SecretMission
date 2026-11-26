namespace SecretMission.Gameplay.Enemies.Bosses.States
{
    /// <summary>
    /// Combo chém 3 nhát: có giáp HeavyCut1 → HeavyCut2 → WideSweep (chậm, báo hiệu rõ; nhát 3 quét rộng — né bằng Dash
    /// i-frames hoặc nhảy qua); không giáp FastCut1 → FastCut2 → FastSweep. Hướng khóa trong mỗi nhát, chỉ xoay lại
    /// về phía Ninja giữa hai nhát. Đứng yên khi chém.
    /// </summary>
    internal sealed class KagemushaComboState : KagemushaState
    {
        private static readonly KagemushaAnimation[] ArmoredChain =
        {
            KagemushaAnimation.HeavyCut1, KagemushaAnimation.HeavyCut2, KagemushaAnimation.WideSweep,
        };

        private static readonly KagemushaAnimation[] UnarmoredChain =
        {
            KagemushaAnimation.FastCut1, KagemushaAnimation.FastCut2, KagemushaAnimation.FastSweep,
        };

        private KagemushaAnimation[] _chain;
        private int _index;

        public KagemushaComboState(KagemushaBoss boss) : base(boss)
        {
        }

        public override void Enter()
        {
            _chain = Boss.IsArmored ? ArmoredChain : UnarmoredChain;
            _index = 0;
            Boss.FaceTarget();
            Animator.Play(_chain[0]);
        }

        public override void Tick(float deltaTime)
        {
            if (!Animator.IsFinished)
            {
                return;
            }
            _index++;
            if (_index >= _chain.Length)
            {
                Boss.ChangeToNeutral();
                return;
            }
            Boss.FaceTarget();
            Animator.Play(_chain[_index]);
        }

        public override void FixedTick(float deltaTime) => Boss.Move(0, 0f, deltaTime);

        public override void Exit() => Boss.CloseAttack();
    }
}
