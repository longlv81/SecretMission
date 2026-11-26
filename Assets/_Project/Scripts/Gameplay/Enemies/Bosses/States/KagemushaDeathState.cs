using UnityEngine;

namespace SecretMission.Gameplay.Enemies.Bosses.States
{
    /// <summary>
    /// Tử trận: đóng mọi đòn, tan bóng thế thân, đấu trường tắt đèn lửa + mở cổng chắn; thân mờ dần trong
    /// <c>DeathFadeTime</c> giữa làn khói rồi biến mất → <c>KagemushaBoss.MarkDefeated</c> (cổng ra mở).
    /// Kagemusha_AC không có clip chết riêng — giữ dáng đứng hiện tại (thế thân tan biến đúng kiểu ninja).
    /// </summary>
    internal sealed class KagemushaDeathState : KagemushaState
    {
        private float _timer;
        private bool _isDone;

        public KagemushaDeathState(KagemushaBoss boss) : base(boss)
        {
        }

        public override void Enter()
        {
            _timer = 0f;
            _isDone = false;
            Boss.CloseAttack();
            Boss.ClearDecoys();
            Boss.IsInvulnerable = false;
            Boss.RestoreGravity();
            Boss.SetShadowVisible(true);
            Animator.Play(IdleAnimation);
            Boss.SpawnFx(KagemushaFxAnimation.SmokePuff, Boss.Position);
            if (Boss.Arena != null)
            {
                Boss.Arena.EndEncounter();
            }
        }

        public override void Tick(float deltaTime)
        {
            if (_isDone)
            {
                return;
            }
            _timer += deltaTime;
            float fade = Data.DeathFadeTime > 0f ? Mathf.Clamp01(_timer / Data.DeathFadeTime) : 1f;
            SpriteRenderer renderer = Animator.Renderer;
            Color color = renderer.color;
            color.a = 1f - fade;
            renderer.color = color;
            if (fade < 1f)
            {
                return;
            }
            _isDone = true;
            Boss.SpawnFx(KagemushaFxAnimation.SmokePuff, Boss.Position);
            Boss.DisableBody();
            Animator.gameObject.SetActive(false);
            Boss.MarkDefeated();
        }

        public override void FixedTick(float deltaTime)
        {
            if (!_isDone)
            {
                Boss.StopHorizontal();
            }
        }
    }
}
