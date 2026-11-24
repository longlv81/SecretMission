using System;
using SecretMission.Core.Events;
using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Combat
{
    /// <summary>
    /// Máu + thanh tỉnh táo (poise) của một đối tượng chiến đấu (CLAUDE.md mục 3.4, 3.6). Chủ thể (PlayerController,
    /// EnemyController) gọi <see cref="Configure"/> với <see cref="CombatStats"/> từ SO của nó, cấp hàm kiểm tra
    /// i-frames, rồi lắng nghe <see cref="Damaged"/> để chuyển sang Hurt / Death. Logic nằm ở <see cref="CombatVitals"/>.
    /// Kênh sự kiện (tùy chọn) để HUD lắng nghe mà Gameplay không tham chiếu UI.
    /// </summary>
    public sealed class Health : MonoBehaviour, IDamageable
    {
        // 2. Serialized fields
        [Header("Event Channels (optional)")]
        [Tooltip("Raise (current, max) mỗi khi máu đổi — vd. OnPlayerHealthChanged cho HUD.")]
        [SerializeField] private IntIntEventChannelSO _healthChangedChannel;

        [Tooltip("Raise khi hết máu — vd. OnPlayerDied / OnEnemyKilled.")]
        [SerializeField] private VoidEventChannelSO _diedChannel;

        // 3. Private fields
        private readonly CombatVitals _vitals = new();
        private Func<bool> _isInvulnerable;
        private Func<DamageInfo, bool> _isGuarding;
        private float _guardDamageMultiplier;
        private float _guardPoiseMultiplier;
        private bool _isConfigured;

        // 4. Properties
        public bool IsAlive => _vitals.IsAlive;
        public int CurrentHealth => _vitals.CurrentHealth;
        public int MaxHealth => _vitals.MaxHealth;
        public float CurrentPoise => _vitals.CurrentPoise;
        public float MaxPoise => _vitals.MaxPoise;

        /// <summary>Đang i-frames (từ chủ thể, hoặc sau khi vừa bị ngắt động tác).</summary>
        public bool IsInvulnerable => _vitals.IsRecovering || (_isInvulnerable != null && _isInvulnerable());

        // 5. Events
        /// <summary>Mỗi lần trúng đòn được nhận (không bắn khi <see cref="HitReaction.Ignored"/>).</summary>
        public event Action<DamageInfo, HitReaction> Damaged;

        /// <summary>(current, max).</summary>
        public event Action<int, int> HealthChanged;

        public event Action Died;

        // 6. Unity lifecycle
        private void Update() => _vitals.Tick(Time.deltaTime);

        // 7. Public methods
        /// <summary>
        /// Áp chỉ số. Lần đầu (hoặc <paramref name="refill"/>) hồi đầy máu + poise; gọi lại sau đó chỉ cập nhật trần
        /// (designer chỉnh SO trong Play Mode).
        /// </summary>
        public void Configure(CombatStats stats, Func<bool> isInvulnerable = null, bool refill = false)
        {
            if (stats == null)
            {
                throw new ArgumentNullException(nameof(stats));
            }
            bool shouldRefill = refill || !_isConfigured;
            _vitals.Configure(stats, shouldRefill);
            _isInvulnerable = isInvulnerable ?? _isInvulnerable;
            _isConfigured = true;
            if (shouldRefill)
            {
                RaiseHealthChanged();
            }
        }

        /// <summary>
        /// Thế thủ (Phase 3.3): <paramref name="isGuarding"/> nhận đòn sắp trúng, trả true nếu đỡ được (đang thủ + đòn vào
        /// mặt trước). Gọi lại mỗi frame được — designer chỉnh tỉ lệ trong Play Mode. null = không bao giờ đỡ.
        /// </summary>
        public void SetGuard(Func<DamageInfo, bool> isGuarding, float damageMultiplier, float poiseMultiplier)
        {
            _isGuarding = isGuarding;
            _guardDamageMultiplier = damageMultiplier;
            _guardPoiseMultiplier = poiseMultiplier;
        }

        public HitReaction TakeDamage(in DamageInfo info)
        {
            bool isInvulnerable = _isInvulnerable != null && _isInvulnerable();
            GuardModifier guard = _isGuarding != null && _isGuarding(info)
                ? new GuardModifier(_guardDamageMultiplier, _guardPoiseMultiplier)
                : GuardModifier.None;
            HitReaction reaction = _vitals.TakeDamage(info, isInvulnerable, guard);
            if (reaction == HitReaction.Ignored)
            {
                return reaction;
            }

            RaiseHealthChanged();
            Damaged?.Invoke(info, reaction);
            if (reaction == HitReaction.Killed)
            {
                Died?.Invoke();
                if (_diedChannel != null)
                {
                    _diedChannel.Raise();
                }
            }
            return reaction;
        }

        public int Heal(int amount)
        {
            int healed = _vitals.Heal(amount);
            if (healed > 0)
            {
                RaiseHealthChanged();
            }
            return healed;
        }

        // 8. Private methods
        private void RaiseHealthChanged()
        {
            HealthChanged?.Invoke(_vitals.CurrentHealth, _vitals.MaxHealth);
            if (_healthChangedChannel != null)
            {
                _healthChangedChannel.Raise(_vitals.CurrentHealth, _vitals.MaxHealth);
            }
        }
    }
}
