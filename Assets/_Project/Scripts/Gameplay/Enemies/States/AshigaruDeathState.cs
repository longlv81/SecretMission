using SecretMission.Core;
using UnityEngine;

namespace SecretMission.Gameplay.Enemies.States
{
    /// <summary>
    /// Hết máu: phát Death một lần, trượt nốt cú đẩy lùi rồi nằm yên. Xác nằm lại <c>CorpseLingerTime</c> giây sau khi
    /// clip xong rồi bị hủy (âm = nằm lại mãi). Không bao giờ rời state này.
    /// </summary>
    internal sealed class AshigaruDeathState : IState
    {
        private readonly AshigaruController _owner;
        private Vector2 _knockback;
        private bool _hasPendingKnockback;
        private float _lingerTimer;

        public AshigaruDeathState(AshigaruController owner) => _owner = owner;

        public void Prepare(Vector2 knockback) => _knockback = knockback;

        public void Enter()
        {
            AshigaruAnimator animator = _owner.Animator;
            animator.Play(AshigaruAnimation.Death, restart: true);
            if (!Mathf.Approximately(_knockback.x, 0f))
            {
                animator.Face(-_knockback.x);
            }
            _hasPendingKnockback = true;
            _lingerTimer = _owner.Data.CorpseLingerTime;
        }

        public void Tick(float deltaTime)
        {
            if (_lingerTimer < 0f || !_owner.Animator.IsCurrentFinished)
            {
                return;
            }
            _lingerTimer -= deltaTime;
            if (_lingerTimer <= 0f)
            {
                _lingerTimer = -1f;
                Object.Destroy(_owner.gameObject);
            }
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

        public void Exit()
        {
        }
    }
}
