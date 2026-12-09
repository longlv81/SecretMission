using SecretMission.Core;
using SecretMission.Data;
using SecretMission.Gameplay.Combat;
using UnityEngine;

namespace SecretMission.Gameplay.Traps
{
    /// <summary>Gây sát thương bẫy lên người chơi qua <see cref="Hurtbox"/> — dùng chung cho mọi bẫy (Phase 4.4).</summary>
    public static class TrapDamage
    {
        /// <param name="facing">Hướng đẩy lùi (+1 phải, -1 trái).</param>
        /// <returns><see cref="HitReaction.Ignored"/> nếu không phải người chơi / đang bất tử.</returns>
        public static HitReaction TryHitPlayer(Collider2D other, AttackData attack, int facing, GameObject source)
        {
            Rigidbody2D body = other.attachedRigidbody;
            if (attack == null || body == null || body.gameObject.layer != GameLayers.Player)
            {
                return HitReaction.Ignored;
            }
            if (!other.TryGetComponent(out Hurtbox hurtbox) && !body.TryGetComponent(out hurtbox))
            {
                return HitReaction.Ignored;
            }
            return hurtbox.ReceiveHit(DamageInfo.FromAttack(attack, facing >= 0 ? 1 : -1, source));
        }

        /// <summary>Hướng từ <paramref name="from"/> tới <paramref name="target"/> theo trục x (đứng ngay trên = +1).</summary>
        public static int DirectionAway(Vector2 from, Vector2 target) => target.x >= from.x ? 1 : -1;
    }
}
