using System;
using UnityEngine;

namespace SecretMission.Data
{
    /// <summary>
    /// Chỉ số sống còn chung cho mọi đối tượng chiến đấu (Ninja và mọi loại kẻ địch) — nhúng trong
    /// <see cref="PlayerStatsSO"/> và <see cref="EnemyDataSO"/>. Đọc bởi <c>Gameplay.Combat.Health</c>.
    /// </summary>
    [Serializable]
    public sealed class CombatStats
    {
        [Tooltip("Máu tối đa.")]
        [SerializeField, Min(1)] private int _maxHealth = CombatDefaults.EnemyBaseHealth;

        [Tooltip("Thanh \"tỉnh táo\" (poise) tối đa. Còn thanh thì trúng đòn vẫn mất máu nhưng không bị ngắt động tác; " +
                 "cạn thì bị ngắt sang Hurt / ngã khuỵu rồi thanh hồi đầy. 0 = trúng đòn nào cũng bị ngắt.")]
        [SerializeField, Min(0f)] private float _maxPoise = CombatDefaults.EnemyBasePoise;

        [Tooltip("Không trúng đòn trong khoảng này (s) thì thanh tỉnh táo bắt đầu hồi.")]
        [SerializeField, Min(0f)] private float _poiseRegenDelay = CombatDefaults.EnemyPoiseRegenDelay;

        [Tooltip("Tốc độ hồi thanh tỉnh táo (điểm/s).")]
        [SerializeField, Min(0f)] private float _poiseRegenRate = CombatDefaults.EnemyPoiseRegenRate;

        [Tooltip("Bất tử sau khi bị ngắt động tác (s) — chống bị khóa đòn liên hoàn. 0 = không có.")]
        [SerializeField, Min(0f)] private float _hurtInvulnerabilityTime;

        public CombatStats()
        {
        }

        public CombatStats(int maxHealth, float maxPoise, float poiseRegenDelay, float poiseRegenRate, float hurtInvulnerabilityTime)
        {
            _maxHealth = maxHealth;
            _maxPoise = maxPoise;
            _poiseRegenDelay = poiseRegenDelay;
            _poiseRegenRate = poiseRegenRate;
            _hurtInvulnerabilityTime = hurtInvulnerabilityTime;
        }

        public int MaxHealth => _maxHealth;
        public float MaxPoise => _maxPoise;
        public float PoiseRegenDelay => _poiseRegenDelay;
        public float PoiseRegenRate => _poiseRegenRate;
        public float HurtInvulnerabilityTime => _hurtInvulnerabilityTime;
    }
}
