using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Combat
{
    /// <summary>Thông tin một lần gây sát thương (CLAUDE.md mục 3.6).</summary>
    public readonly struct DamageInfo
    {
        public DamageInfo(int amount, float poiseDamage, bool isHeavy, Vector2 knockbackDirection, float knockbackForce,
            GameObject source, bool breaksGuard = false)
        {
            BreaksGuard = breaksGuard;
            Amount = amount;
            PoiseDamage = poiseDamage;
            IsHeavy = isHeavy;
            KnockbackDirection = knockbackDirection;
            KnockbackForce = knockbackForce;
            Source = source;
        }

        public int Amount { get; }

        /// <summary>Lượng trừ vào thanh tỉnh táo (poise) của mục tiêu.</summary>
        public float PoiseDamage { get; }

        /// <summary>Cạn poise bởi đòn này → ngã khuỵu thay vì khựng nhẹ.</summary>
        public bool IsHeavy { get; }

        /// <summary>Hướng đẩy lùi (đã chuẩn hóa, hoặc zero).</summary>
        public Vector2 KnockbackDirection { get; }

        /// <summary>Độ lớn vận tốc đẩy lùi (unit/s).</summary>
        public float KnockbackForce { get; }

        /// <summary>Vận tốc đẩy lùi áp lên Rigidbody2D của mục tiêu khi bị ngắt động tác.</summary>
        public Vector2 KnockbackVelocity => KnockbackDirection * KnockbackForce;

        public GameObject Source { get; }

        /// <summary>Phá thế thủ (Kuji-kiri): đánh vào thế đỡ vẫn ăn trọn sát thương và vỡ thế ngay.</summary>
        public bool BreaksGuard { get; }

        /// <summary>Dựng từ số liệu đòn: đẩy theo hướng nhìn của người ra đòn, cộng lực hất lên.</summary>
        public static DamageInfo FromAttack(AttackData attack, int facing, GameObject source)
        {
            var knockback = new Vector2(attack.KnockbackForce * facing, attack.KnockbackLift);
            float force = knockback.magnitude;
            Vector2 direction = force > 0f ? knockback / force : Vector2.zero;
            return new DamageInfo(attack.Damage, attack.PoiseDamage, attack.IsHeavy, direction, force, source,
                attack.BreaksGuard);
        }
    }
}
