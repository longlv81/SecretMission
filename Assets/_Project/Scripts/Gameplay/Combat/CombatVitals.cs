using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Combat
{
    /// <summary>
    /// Máu + thanh tỉnh táo + i-frames sau khi bị ngắt — logic thuần của <see cref="Health"/>, test được trong EditMode.
    /// Thứ tự xử lý một đòn: (1) đang i-frames / đã chết → bỏ qua; (2) trừ máu, hết máu → Killed;
    /// (3) trừ poise, còn → Absorbed; cạn → Staggered / Knockdown (đòn nặng) và bật i-frames sau khi bị đánh.
    /// </summary>
    public sealed class CombatVitals
    {
        private readonly PoiseMeter _poise = new();
        private float _hurtInvulnerabilityTime;
        private float _invulnerabilityTimer;

        public int MaxHealth { get; private set; }

        public int CurrentHealth { get; private set; }

        public float MaxPoise => _poise.Max;

        public float CurrentPoise => _poise.Current;

        public bool IsAlive => CurrentHealth > 0;

        /// <summary>Đang trong i-frames sau khi bị ngắt động tác.</summary>
        public bool IsRecovering => _invulnerabilityTimer > 0f;

        /// <summary>Áp chỉ số mới. <paramref name="refill"/> = hồi đầy máu và poise (lần đầu / hồi sinh).</summary>
        public void Configure(CombatStats stats, bool refill)
        {
            int maxHealth = Mathf.Max(1, stats.MaxHealth);
            CurrentHealth = refill ? maxHealth : Mathf.Min(CurrentHealth, maxHealth);
            MaxHealth = maxHealth;
            _poise.Configure(stats.MaxPoise, stats.PoiseRegenDelay, stats.PoiseRegenRate);
            _hurtInvulnerabilityTime = stats.HurtInvulnerabilityTime;
            if (refill)
            {
                _poise.Refill();
                _invulnerabilityTimer = 0f;
            }
        }

        /// <param name="isInvulnerable">i-frames từ bên ngoài (Dash, đòn lướt xuyên) tại thời điểm trúng.</param>
        public HitReaction TakeDamage(in DamageInfo info, bool isInvulnerable) =>
            TakeDamage(info, isInvulnerable, GuardModifier.None);

        /// <summary>
        /// Như trên, kèm thế thủ (Phase 3.3): đang đỡ thì sát thương nhân <see cref="GuardModifier.DamageMultiplier"/>,
        /// poise nhân <see cref="GuardModifier.PoiseMultiplier"/>. Còn poise → <see cref="HitReaction.Blocked"/>;
        /// cạn poise → vỡ thế thủ, luôn là <see cref="HitReaction.Knockdown"/> (ngã khuỵu) dù đòn không nặng.
        /// </summary>
        public HitReaction TakeDamage(in DamageInfo info, bool isInvulnerable, GuardModifier guard)
        {
            if (!IsAlive || isInvulnerable || IsRecovering)
            {
                return HitReaction.Ignored;
            }

            int damage = Mathf.Max(0, info.Amount);
            float poiseDamage = info.PoiseDamage;
            if (guard.IsGuarding && info.BreaksGuard)
            {
                // Phá thế thủ: không giảm sát thương, thế đỡ vỡ ngay (ngã khuỵu) dù poise còn.
                CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
                if (!IsAlive)
                {
                    return HitReaction.Killed;
                }
                _poise.Apply(poiseDamage);
                _invulnerabilityTimer = _hurtInvulnerabilityTime;
                return HitReaction.Knockdown;
            }
            if (guard.IsGuarding)
            {
                damage = Mathf.RoundToInt(damage * Mathf.Clamp01(guard.DamageMultiplier));
                poiseDamage *= Mathf.Max(0f, guard.PoiseMultiplier);
            }

            CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
            if (!IsAlive)
            {
                return HitReaction.Killed;
            }

            if (!_poise.Apply(poiseDamage))
            {
                return guard.IsGuarding ? HitReaction.Blocked : HitReaction.Absorbed;
            }

            if (guard.IsGuarding)
            {
                _invulnerabilityTimer = _hurtInvulnerabilityTime;
                return HitReaction.Knockdown;
            }

            _invulnerabilityTimer = _hurtInvulnerabilityTime;
            return info.IsHeavy ? HitReaction.Knockdown : HitReaction.Staggered;
        }

        /// <summary>Hồi máu (onigiri, sake...). Trả lượng máu thật sự hồi được.</summary>
        public int Heal(int amount)
        {
            if (!IsAlive || amount <= 0)
            {
                return 0;
            }
            int healed = Mathf.Min(amount, MaxHealth - CurrentHealth);
            CurrentHealth += healed;
            return healed;
        }

        public void Tick(float deltaTime)
        {
            if (_invulnerabilityTimer > 0f)
            {
                _invulnerabilityTimer -= deltaTime;
            }
            if (IsAlive)
            {
                _poise.Tick(deltaTime);
            }
        }
    }
}
