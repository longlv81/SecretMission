using SecretMission.Core;
using SecretMission.Data;

namespace SecretMission.Gameplay.Enemies.Bosses.States
{
    /// <summary>
    /// Base cho state của <see cref="KagemushaBoss"/>: truy cập boss + số liệu, nhận cue Animation Event
    /// (<see cref="KagemushaCue"/>) của clip đang phát.
    /// </summary>
    internal abstract class KagemushaState : IState
    {
        protected KagemushaState(KagemushaBoss boss) => Boss = boss;

        protected KagemushaBoss Boss { get; }

        protected KagemushaAnimator Animator => Boss.Animator;

        protected KagemushaDataSO Data => Boss.Data;

        /// <summary>Clip đứng / đi / chạy theo giáp hiện tại.</summary>
        protected KagemushaAnimation IdleAnimation =>
            Boss.IsArmored ? KagemushaAnimation.ArmoredIdle : KagemushaAnimation.UnarmoredIdle;

        public virtual void Enter()
        {
        }

        public virtual void Tick(float deltaTime)
        {
        }

        public virtual void FixedTick(float deltaTime)
        {
        }

        public virtual void Exit()
        {
        }

        /// <summary>Cue <c>BossCue(id)</c> của clip đang phát.</summary>
        public virtual void OnCue(KagemushaCue cue)
        {
        }
    }
}
