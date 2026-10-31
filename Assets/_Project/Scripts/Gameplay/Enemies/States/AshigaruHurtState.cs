using SecretMission.Core;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies.States
{
    /// <summary>
    /// Bị ngắt động tác khi thanh tỉnh táo cạn: HurtLight (khựng) hoặc HurtHeavy (ngã khuỵu — đòn nặng).
    /// Hủy đòn đang ra (clip mới tự đóng hitbox), quay về phía kẻ đánh, bị đẩy lùi rồi giảm tốc. Hết clip → báo động, Chase.
    /// Trúng thêm đòn ngắt trong lúc này thì phát lại từ đầu (<see cref="AshigaruController.ChangeToHurt"/>).
    /// </summary>
    internal sealed class AshigaruHurtState : IState
    {
        private readonly AshigaruController _owner;
        private bool _isHeavy;
        private Vector2 _knockback;
        private bool _hasPendingKnockback;

        public AshigaruHurtState(AshigaruController owner) => _owner = owner;

        public void Prepare(bool isHeavy, Vector2 knockback)
        {
            _isHeavy = isHeavy;
            _knockback = knockback;
        }

        public void Enter()
        {
            AshigaruAnimator animator = _owner.Animator;
            animator.Play(_isHeavy ? AshigaruAnimation.HurtHeavy : AshigaruAnimation.HurtLight, restart: true);
            // Bị đẩy về phía sau lưng → mặt hướng về kẻ đánh. Face được phép vì clip hiện tại đã là Hurt.
            if (!Mathf.Approximately(_knockback.x, 0f))
            {
                animator.Face(-_knockback.x);
            }
            _hasPendingKnockback = true;
        }

        public void Tick(float deltaTime)
        {
            if (!_owner.Animator.IsCurrentFinished)
            {
                return;
            }
            // Vừa bị đánh thì chưa phản đòn ngay — cho người chơi khoảng thở để nối combo / rút lui.
            _owner.StartAttackCooldown();
            _owner.ChangeToChase();
        }

        public void FixedTick(float deltaTime)
        {
            if (_hasPendingKnockback)
            {
                _hasPendingKnockback = false;
                _owner.SetVelocity(_knockback);
                return;
            }
            _owner.Move(0, 0f, deltaTime);
        }

        public void Exit() => _hasPendingKnockback = false;
    }
}
