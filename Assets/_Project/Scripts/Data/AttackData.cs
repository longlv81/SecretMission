using System;
using UnityEngine;

namespace SecretMission.Data
{
    /// <summary>
    /// Số liệu sát thương + vùng chém của một đòn (katana của Ninja, giáo của Ashigaru...).
    /// Vùng chém tính khi quay mặt sang phải, gốc tọa độ ở chân đối tượng; tự lật theo hướng nhìn.
    /// </summary>
    [Serializable]
    public sealed class AttackData
    {
        [Tooltip("Máu bị trừ mỗi lần trúng.")]
        [SerializeField, Min(0)] private int _damage = 10;

        [Tooltip("Lượng trừ vào thanh tỉnh táo (poise) của mục tiêu.")]
        [SerializeField, Min(0f)] private float _poiseDamage = 10f;

        [Tooltip("Đòn nặng: làm cạn thanh tỉnh táo thì mục tiêu ngã khuỵu (HurtHeavy) thay vì chỉ khựng (HurtLight).")]
        [SerializeField] private bool _isHeavy;

        [Tooltip("Vận tốc đẩy lùi theo phương ngang (unit/s) — chỉ áp khi mục tiêu bị ngắt động tác.")]
        [SerializeField, Min(0f)] private float _knockbackForce = 4f;

        [Tooltip("Vận tốc hất lên (unit/s) cùng lúc đẩy lùi.")]
        [SerializeField, Min(0f)] private float _knockbackLift = 2f;

        [Tooltip("Phá thế thủ: trúng mặt trước lúc mục tiêu đang đỡ (Samurai) vẫn ăn trọn sát thương và vỡ thế (ngã khuỵu). " +
                 "Dùng cho Kuji-kiri.")]
        [SerializeField] private bool _breaksGuard;

        [Tooltip("Tâm vùng chém so với chân, khi quay mặt sang phải (unit).")]
        [SerializeField] private Vector2 _hitboxOffset = new Vector2(0.9f, 0.9f);

        [Tooltip("Kích thước vùng chém (unit).")]
        [SerializeField] private Vector2 _hitboxSize = new Vector2(1.4f, 1.4f);

        public AttackData()
        {
        }

        public AttackData(int damage, float poiseDamage, bool isHeavy, float knockbackForce, float knockbackLift,
            Vector2 hitboxOffset, Vector2 hitboxSize, bool breaksGuard = false)
        {
            _breaksGuard = breaksGuard;
            _damage = damage;
            _poiseDamage = poiseDamage;
            _isHeavy = isHeavy;
            _knockbackForce = knockbackForce;
            _knockbackLift = knockbackLift;
            _hitboxOffset = hitboxOffset;
            _hitboxSize = hitboxSize;
        }

        public int Damage => _damage;
        public float PoiseDamage => _poiseDamage;
        public bool IsHeavy => _isHeavy;
        public float KnockbackForce => _knockbackForce;
        public float KnockbackLift => _knockbackLift;
        public bool BreaksGuard => _breaksGuard;
        public Vector2 HitboxOffset => _hitboxOffset;
        public Vector2 HitboxSize => _hitboxSize;
    }
}
