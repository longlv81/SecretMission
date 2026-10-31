using UnityEngine;

namespace SecretMission.Gameplay.Combat
{
    /// <summary>
    /// Vùng nhận đòn (CLAUDE.md mục 3.6): đặt trên GameObject có collider thân (root của Player / Enemy) — layer của
    /// collider (Player / Enemy) quyết định hitbox nào quét trúng. Chuyển đòn tới <see cref="IDamageable"/> trên chính
    /// nó hoặc cha (thường là <see cref="Health"/>).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Hurtbox : MonoBehaviour
    {
        private IDamageable _owner;

        /// <summary>Đối tượng nhận sát thương — hitbox dùng để bỏ qua chính chủ của nó.</summary>
        public IDamageable Owner => _owner;

        public bool CanBeHit => isActiveAndEnabled && _owner != null && _owner.IsAlive;

        private void Awake() => _owner = GetComponentInParent<IDamageable>();

        public HitReaction ReceiveHit(in DamageInfo info) => CanBeHit ? _owner.TakeDamage(info) : HitReaction.Ignored;
    }
}
