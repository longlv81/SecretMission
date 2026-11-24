using SecretMission.Core;
using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Combat
{
    /// <summary>
    /// Bù nhìn rơm tập kiếm (<i>wara-ningyō</i>) — hình nộm để thử cảm giác đòn (Definition of Done của Phase 2).
    /// Nhận đòn như kẻ địch (layer Enemy, <see cref="Hurtbox"/> + <see cref="Health"/> + <see cref="HitFlash"/>), nên
    /// Hit-Stop, rung camera, flash trắng chạy y như chém Ashigaru — nhưng không bao giờ ngã: hết máu thì hồi đầy ngay.
    /// Mỗi đòn làm bù nhìn lắc quanh chân (lò xo tắt dần), đòn ngắt poise / kết liễu lắc mạnh hơn.
    /// Bật <see cref="_logHits"/> để xem sát thương từng nhát trong Console khi cân chỉnh combo.
    /// Đặt bằng menu <b>SecretMission ▸ Setup ▸ Add Training Dummy To Scene (2.3)</b>.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class TrainingDummy : MonoBehaviour
    {
        // 2. Serialized fields
        [Header("Combat")]
        [Tooltip("Máu & thanh tỉnh táo của bù nhìn. Poise > 0 để thấy khác biệt giữa đòn bị \"nuốt\" và đòn ngắt.")]
        [SerializeField] private CombatStats _combat = new CombatStats(200, 40f, 1.5f, 20f, 0f);

        [Header("Wobble")]
        [Tooltip("Thân bù nhìn (con có SpriteRenderer) — xoay quanh gốc của nó (đặt ở chân).")]
        [SerializeField] private Transform _visual;

        [Tooltip("Góc lắc khi trúng đòn thường (độ).")]
        [SerializeField, Min(0f)] private float _lightWobbleAngle = 6f;

        [Tooltip("Góc lắc khi đòn ngắt poise / làm ngã / kết liễu (độ).")]
        [SerializeField, Min(0f)] private float _heavyWobbleAngle = 16f;

        [Tooltip("Độ cứng lò xo — cao = lắc nhanh.")]
        [SerializeField, Min(0f)] private float _wobbleStiffness = 260f;

        [Tooltip("Độ tắt dần — cao = dừng lắc sớm.")]
        [SerializeField, Min(0f)] private float _wobbleDamping = 9f;

        [Header("Debug")]
        [SerializeField] private bool _logHits = true;

        // 3. Private fields
        private Health _health;
        private float _angle;
        private float _angularVelocity;

        // 4. Properties
        /// <summary>Tổng sát thương nhận từ lúc vào màn (để so combo).</summary>
        public int TotalDamage { get; private set; }

        // 6. Unity lifecycle
        private void Awake()
        {
            _health = TryGetComponent(out Health health) ? health : gameObject.AddComponent<Health>();
            if (!TryGetComponent(out Hurtbox _))
            {
                gameObject.AddComponent<Hurtbox>();
            }
            if (!TryGetComponent(out HitFlash _))
            {
                gameObject.AddComponent<HitFlash>();
            }
            _health.Configure(_combat, refill: true);
        }

        private void OnEnable() => _health.Damaged += OnDamaged;

        private void Update()
        {
            if (_visual == null || (Mathf.Approximately(_angle, 0f) && Mathf.Approximately(_angularVelocity, 0f)))
            {
                return;
            }
            // Lò xo tắt dần (Euler bán ẩn) — dùng deltaTime có scale nên bù nhìn cũng "khựng" trong Hit-Stop.
            float deltaTime = Time.deltaTime;
            _angularVelocity += (-_wobbleStiffness * _angle - _wobbleDamping * _angularVelocity) * deltaTime;
            _angle += _angularVelocity * deltaTime;
            _visual.localRotation = Quaternion.Euler(0f, 0f, _angle);
        }

        private void OnDisable() => _health.Damaged -= OnDamaged;

        // 8. Private methods
        private void OnDamaged(DamageInfo info, HitReaction reaction)
        {
            TotalDamage += info.Amount;

            // Bị đẩy về phía +x thì ngọn bù nhìn nghiêng sang +x (góc z âm).
            float direction = info.KnockbackDirection.x >= 0f ? -1f : 1f;
            float kick = reaction == HitReaction.Absorbed ? _lightWobbleAngle : _heavyWobbleAngle;
            // Quy góc mong muốn ra vận tốc góc ban đầu của lò xo (biên độ ≈ v / ω).
            _angularVelocity += direction * kick * Mathf.Sqrt(_wobbleStiffness);

            if (_logHits)
            {
                GameLog.Info($"[Wara-ningyō] -{info.Amount} HP, -{info.PoiseDamage} poise → {reaction} " +
                    $"(còn {_health.CurrentHealth}/{_health.MaxHealth}, tổng {TotalDamage})", this);
            }

            if (reaction == HitReaction.Killed)
            {
                // Bù nhìn không bao giờ ngã — hồi đầy để chém tiếp.
                _health.Configure(_combat, refill: true);
            }
        }
    }
}
