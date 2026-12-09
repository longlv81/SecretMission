using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Bosses.States
{
    /// <summary>
    /// Độn khói (phase 3, 1160 ms): điểm đến chọn trước khi bắt đầu (dấu trên sân hiện ngay từ Out). TeleportVanish →
    /// bất tử + mất bóng sàn; TeleportRelocate → dời tới điểm đến; TeleportReveal → hiện lại. Không tự nối đòn chém —
    /// về Neutral, nghỉ <c>RevealWait</c>. Bị ngắt (tử trận) thì trả lại bóng sàn, tắt bất tử, ẩn dấu.
    /// </summary>
    internal sealed class KagemushaTeleportState : KagemushaState
    {
        private float _destinationX;
        private bool _hasRelocated;

        public KagemushaTeleportState(KagemushaBoss boss) : base(boss)
        {
        }

        public void Prepare(float destinationX) => _destinationX = destinationX;

        public override void Enter()
        {
            _hasRelocated = false;
            Boss.FaceTarget();
            Animator.Play(KagemushaAnimation.SmokeTeleportOut);
            Boss.SpawnFx(KagemushaFxAnimation.TeleportSmoke, Boss.Position);
            if (Boss.Arena != null)
            {
                Boss.Arena.ShowMarker(_destinationX);
            }
        }

        public override void Tick(float deltaTime)
        {
            if (!Animator.IsFinished)
            {
                return;
            }
            switch (Animator.Current)
            {
                case KagemushaAnimation.SmokeTeleportOut:
                    Hide();
                    Animator.Play(KagemushaAnimation.SmokeTeleportHidden);
                    break;
                case KagemushaAnimation.SmokeTeleportHidden:
                    Relocate();
                    Boss.FaceTarget();
                    Animator.Play(KagemushaAnimation.SmokeTeleportIn);
                    break;
                default:
                    Reveal();
                    Boss.ChangeToNeutral(Data.RevealWait);
                    break;
            }
        }

        public override void FixedTick(float deltaTime) => Boss.StopHorizontal();

        public override void Exit()
        {
            Reveal();
            Boss.StartCooldown(KagemushaMove.Teleport, Data.TeleportCooldown);
        }

        public override void OnCue(KagemushaCue cue)
        {
            switch (cue)
            {
                case KagemushaCue.TeleportVanish:
                    Hide();
                    break;
                case KagemushaCue.TeleportRelocate:
                    Relocate();
                    break;
                case KagemushaCue.TeleportReveal:
                    Reveal();
                    break;
            }
        }

        private void Hide()
        {
            Boss.IsInvulnerable = true;
            Boss.SetShadowVisible(false);
        }

        private void Relocate()
        {
            if (_hasRelocated)
            {
                return;
            }
            _hasRelocated = true;
            var destination = new Vector2(_destinationX, Boss.Position.y);
            Boss.Warp(destination);
            Boss.SpawnFx(KagemushaFxAnimation.TeleportSmoke, destination);
        }

        private void Reveal()
        {
            Boss.IsInvulnerable = false;
            Boss.SetShadowVisible(true);
            if (Boss.Arena != null)
            {
                Boss.Arena.HideMarker();
            }
        }
    }
}
