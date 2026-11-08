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
