using System;
using UnityEngine;

namespace SecretMission.Data
{
    /// <summary>
    /// Chỉ số di chuyển, tuần tra, tầm nhìn và truy đuổi của một loại kẻ địch (CLAUDE.md mục 3.1 — không hard-code).
    /// Asset: <c>Data/Enemies/&lt;Đội&gt;/EnemyData_&lt;Tên&gt;.asset</c> (đội theo <see cref="EnemyCorps"/>, vd. <c>Yari/</c>). Designer chỉnh trực tiếp, kể cả trong Play Mode.
    /// Mục Combat (máu, thanh tỉnh táo, đòn đánh) dùng chung giá trị gốc <see cref="CombatDefaults"/> cho mọi loại kẻ địch.
    /// </summary>
    [CreateAssetMenu(menuName = "SecretMission/Data/Enemy Data", fileName = "EnemyData_New")]
    public sealed class EnemyDataSO : ScriptableObject
    {
        [Header("Unit")]
        [Tooltip("Đội binh chủng theo vũ khí (Yari = đội giáo: Ashigaru + đội trưởng Kumigashira).")]
        [SerializeField] private EnemyCorps _corps = EnemyCorps.Unassigned;

        [Header("Movement")]
        [Tooltip("Tốc độ đi tuần (unit/s).")]
        [SerializeField, Min(0f)] private float _walkSpeed = 1.5f;

        [Tooltip("Tốc độ truy đuổi (unit/s). Nên chậm hơn Ninja (8) để người chơi còn thoát được.")]
        [SerializeField, Min(0f)] private float _chaseSpeed = 4.5f;

        [Tooltip("Gia tốc khi bắt đầu đi / chạy (unit/s²).")]
        [SerializeField, Min(0f)] private float _acceleration = 30f;

        [Tooltip("Giảm tốc khi dừng lại (unit/s²).")]
        [SerializeField, Min(0f)] private float _deceleration = 40f;

        [Header("Patrol")]
        [Tooltip("Quãng tuần tra mỗi bên tính từ điểm đặt trong scene (unit). Tổng đoạn tuần tra = 2 × giá trị này.")]
        [SerializeField, Min(0f)] private float _patrolDistance = 4f;

        [Tooltip("Thời gian đứng nghỉ ở mỗi đầu đoạn tuần tra trước khi quay lại (s).")]
        [SerializeField, Min(0f)] private float _patrolWaitTime = 1.2f;

        [Header("Vision")]
        [Tooltip("Vị trí mắt so với chân khi quay mặt sang phải (unit). Tự lật theo hướng nhìn.")]
        [SerializeField] private Vector2 _eyeOffset = new Vector2(0.27f, 1.8f);

        [Tooltip("Tầm nhìn tối đa từ mắt (unit).")]
        [SerializeField, Min(0f)] private float _visionRange = 7f;

        [Tooltip("Nửa góc mở của nón nhìn (độ). 30 = nón 60° quanh hướng mặt.")]
        [SerializeField, Range(0f, 180f)] private float _visionHalfAngle = 30f;

        [Tooltip("Mất dấu người chơi lâu hơn khoảng này (s) thì bỏ truy đuổi, quay về tuần tra.")]
        [SerializeField, Min(0f)] private float _loseSightTime = 2f;

        [Header("Chase")]
        [Tooltip("Đuổi xa khỏi điểm đặt quá khoảng này (unit) thì bỏ cuộc — tránh bị dụ đi khắp màn.")]
        [SerializeField, Min(0f)] private float _maxChaseDistance = 14f;

        [Tooltip("Người chơi trong khoảng ngang này (unit) thì dừng lại và ra đòn (Telegraph → Attack → Recover).")]
        [SerializeField, Min(0f)] private float _attackRange = 2.6f;

        [Tooltip("Chênh lệch độ cao tối đa (unit) vẫn ra đòn — người chơi đứng trên cao thì chỉ đứng canh.")]
        [SerializeField, Min(0f)] private float _attackMaxHeightDifference = 1.2f;

        [Tooltip("Nghỉ giữa hai lần đâm (s), tính từ lúc Recover kết thúc.")]
        [SerializeField, Min(0f)] private float _attackCooldown = 0.8f;

        [Header("Combat")]
        [Tooltip("Máu, thanh tỉnh táo (poise) — còn thanh thì trúng đòn vẫn mất máu nhưng không bị ngắt đòn đang ra.")]
        [SerializeField] private CombatStats _combat = new CombatStats();

        [Tooltip("Đòn đánh chính (Ashigaru: đâm giáo) — áp trong đoạn HitboxOpen → HitboxClose của clip.")]
        [SerializeField] private AttackData _attack =
            new AttackData(20, 25f, false, 6f, 2f, new Vector2(1.9f, 1f), new Vector2(2.2f, 0.5f));

        [Tooltip("Đòn phụ trong cùng clip Attack, chọn bằng tham số HitboxOpen(id): id 1 = Attack ở trên, " +
                 "id 2 = phần tử 0 của mảng này, id 3 = phần tử 1... (Kumigashira: đòn hất giáo kết thúc combo).")]
        [SerializeField] private AttackData[] _extraAttacks = Array.Empty<AttackData>();

        [Tooltip("Xác nằm lại bấy nhiêu giây sau khi clip Death chạy xong rồi biến mất. Âm = nằm lại mãi.")]
        [SerializeField] private float _corpseLingerTime = 3f;

        [Header("Telegraph")]
        [Tooltip("Giữ thế báo hiệu thêm bấy nhiêu giây sau khi clip Telegraph chạy xong rồi mới ra đòn (s). " +
                 "Đòn nặng (Samurai) nên > 0 để người chơi đọc được ý đồ và kịp né.")]
        [SerializeField, Min(0f)] private float _telegraphHoldTime;

        [Header("Guard (Samurai)")]
        [Tooltip("Biết thủ thế đỡ đòn: thấy Ninja vung kiếm (hoặc đang chờ hồi đòn) trong tầm thì đứng thủ, " +
                 "đòn chém vào mặt trước bị đỡ.")]
        [SerializeField] private bool _canGuard;

        [Tooltip("Ninja trong khoảng ngang này (unit, phía trước) thì mới thủ thế.")]
        [SerializeField, Min(0f)] private float _guardRange = 3.2f;

        [Tooltip("Giữ thế thủ tối đa bấy nhiêu giây rồi quay lại truy đuổi.")]
        [SerializeField, Min(0f)] private float _guardHoldTime = 1.2f;

        [Tooltip("Nghỉ bấy nhiêu giây sau khi hạ thế thủ mới thủ lại được (s) — cửa sổ để người chơi tấn công.")]
        [SerializeField, Min(0f)] private float _guardCooldown = 2.5f;

        [Tooltip("Tỉ lệ sát thương lọt qua khi đỡ (0 = đỡ trọn, 0.2 = mất 20% máu).")]
        [SerializeField, Range(0f, 1f)] private float _guardDamageMultiplier;

        [Tooltip("Tỉ lệ poise bị trừ khi đỡ. Đỡ quá nhiều đòn → cạn poise → vỡ thế thủ, ngã khuỵu (thưởng cho combo dồn).")]
        [SerializeField, Range(0f, 2f)] private float _guardPoiseMultiplier = 0.6f;

        [Tooltip("Đỡ được bấy nhiêu đòn thì phản đòn ngay (bỏ qua Telegraph). 0 = không phản đòn.")]
        [SerializeField, Min(0)] private int _counterAfterBlocks = 2;

        [Header("Ranged (Ninja đối thủ)")]
        [Tooltip("Prefab đạn có component Projectile (vd. Projectile_Shuriken). Để trống = không có đòn tầm xa.")]
        [SerializeField] private GameObject _projectilePrefab;

        [Tooltip("Số liệu sát thương của một viên đạn.")]
        [SerializeField] private AttackData _rangedAttack =
            new AttackData(10, 10f, false, 3f, 1f, Vector2.zero, Vector2.zero);

        [Tooltip("Chỉ ném khi Ninja xa hơn khoảng này (unit) — gần hơn thì dùng đòn cận chiến.")]
        [SerializeField, Min(0f)] private float _rangedMinRange = 3f;

        [Tooltip("Tầm ném tối đa (unit).")]
        [SerializeField, Min(0f)] private float _rangedMaxRange = 8f;

        [Tooltip("Khi truy đuổi, dừng lại ở khoảng cách này (unit) để ném thay vì lao vào cận chiến.")]
        [SerializeField, Min(0f)] private float _rangedPreferredDistance = 5.5f;

        [Tooltip("Tốc độ bay của đạn (unit/s).")]
        [SerializeField, Min(0.1f)] private float _projectileSpeed = 12f;

        [Tooltip("Đạn tự biến mất sau bấy nhiêu giây.")]
        [SerializeField, Min(0.05f)] private float _projectileLifetime = 1.2f;

        [Tooltip("Điểm xuất phát của đạn so với chân khi quay mặt sang phải (unit). Tự lật theo hướng nhìn.")]
        [SerializeField] private Vector2 _projectileSpawnOffset = new Vector2(0.6f, 1.1f);

        [Header("Spawning")]
        [Tooltip("Prefab của loại địch này — EnemyFactory / EnemySpawner dùng để tạo địch lúc chạy.")]
        [SerializeField] private GameObject _prefab;

        [Header("Environment Probes")]
        [Tooltip("Điểm dò mép vực nằm trước mép collider bấy nhiêu (unit).")]
        [SerializeField, Min(0f)] private float _ledgeProbeAhead = 0.3f;

        [Tooltip("Độ sâu dò mặt đất dưới điểm dò mép (unit). Không có đất trong khoảng này = mép vực, dừng lại.")]
        [SerializeField, Min(0.01f)] private float _ledgeProbeDepth = 0.6f;

        [Tooltip("Khoảng dò tường phía trước mép collider (unit).")]
        [SerializeField, Min(0.01f)] private float _wallProbeDistance = 0.15f;

        public EnemyCorps Corps => _corps;
        public float WalkSpeed => _walkSpeed;
        public float ChaseSpeed => _chaseSpeed;
        public float Acceleration => _acceleration;
        public float Deceleration => _deceleration;
        public float PatrolDistance => _patrolDistance;
        public float PatrolWaitTime => _patrolWaitTime;
        public Vector2 EyeOffset => _eyeOffset;
        public float VisionRange => _visionRange;
        public float VisionHalfAngle => _visionHalfAngle;
        public float LoseSightTime => _loseSightTime;
        public float MaxChaseDistance => _maxChaseDistance;
        public float AttackRange => _attackRange;
        public float AttackMaxHeightDifference => _attackMaxHeightDifference;
        public float AttackCooldown => _attackCooldown;
        public CombatStats Combat => _combat;
        public AttackData Attack => _attack;
        public int ExtraAttackCount => _extraAttacks?.Length ?? 0;
        public float CorpseLingerTime => _corpseLingerTime;
        public float TelegraphHoldTime => _telegraphHoldTime;
        public bool CanGuard => _canGuard;
        public float GuardRange => _guardRange;
        public float GuardHoldTime => _guardHoldTime;
        public float GuardCooldown => _guardCooldown;
        public float GuardDamageMultiplier => _guardDamageMultiplier;
        public float GuardPoiseMultiplier => _guardPoiseMultiplier;
        public int CounterAfterBlocks => _counterAfterBlocks;
        public GameObject ProjectilePrefab => _projectilePrefab;
        public bool HasRangedAttack => _projectilePrefab != null;
        public AttackData RangedAttack => _rangedAttack;
        public float RangedMinRange => _rangedMinRange;
        public float RangedMaxRange => _rangedMaxRange;
        public float RangedPreferredDistance => _rangedPreferredDistance;
        public float ProjectileSpeed => _projectileSpeed;
        public float ProjectileLifetime => _projectileLifetime;
        public Vector2 ProjectileSpawnOffset => _projectileSpawnOffset;
        public GameObject Prefab => _prefab;
        public float LedgeProbeAhead => _ledgeProbeAhead;
        public float LedgeProbeDepth => _ledgeProbeDepth;
        public float WallProbeDistance => _wallProbeDistance;

        /// <summary>
        /// Số liệu đòn cho cửa sổ <c>HitboxOpen(attackId)</c>: 1 (hoặc id không hợp lệ) = <see cref="Attack"/>,
        /// 2 trở đi = đòn phụ tương ứng — để một clip Attack có nhiều nhát với số liệu khác nhau.
        /// </summary>
        public AttackData GetAttack(int attackId)
        {
            int index = attackId - 2;
            return _extraAttacks != null && index >= 0 && index < _extraAttacks.Length && _extraAttacks[index] != null
                ? _extraAttacks[index]
                : _attack;
        }
    }
}
