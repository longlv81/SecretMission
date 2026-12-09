using UnityEngine;

namespace SecretMission.Data
{
    /// <summary>
    /// Số liệu trận boss Kagemusha (Phase 5.6 — <c>Docs/Characters/Kagemusha_Moveset.md</c>). Mặc định chép từ
    /// <c>Boss_Kagemusha_Moveset.json</c>; designer chỉnh ở <c>Data/Enemies/Katana/BossData_Kagemusha.asset</c>.
    /// Đọc bởi <c>Gameplay.Enemies.Bosses.KagemushaBoss</c> (AI) và <c>KagemushaArena</c> (chỗ trú, đèn lồng rơi lửa).
    /// Id đòn khớp tham số Animation Event <c>HitboxOpen(id)</c> trong clip: 101–105 có giáp, 201–203 sau khi vỡ giáp,
    /// 301–303 ba nhát chém rộng của Bão kiếm gió (Tempest Barrage, v6) — mỗi nhát kèm một kiếm gió bay (<c>WindSlash</c>).
    /// </summary>
    [CreateAssetMenu(menuName = "SecretMission/Data/Boss Kagemusha Data", fileName = "BossData_Kagemusha")]
    public sealed class KagemushaDataSO : ScriptableObject
    {
        // ── Danh tính + sống còn ──
        [Header("Identity")]
        [Tooltip("Tên hiện trên thanh máu boss (font pixel chỉ có ASCII).")]
        [SerializeField] private string _displayName = "KAGEMUSHA";

        [Header("Combat")]
        [Tooltip("Poise rất lớn = đòn của Ninja không bao giờ ngắt động tác boss (chỉ mất máu + flash trắng).")]
        [SerializeField] private CombatStats _combat = new CombatStats(800, 99999f, 0f, 0f, 0f);

        [Tooltip("Máu dưới tỉ lệ này (không tính bằng) → Phase 2: bom khói + bóng thế thân.")]
        [SerializeField, Range(0f, 1f)] private float _phase2Threshold = 0.5f;

        [Tooltip("Máu dưới tỉ lệ này → Phase 3: vỡ giáp, đòn nhanh, Bão kiếm gió, đèn lồng rơi lửa.")]
        [SerializeField, Range(0f, 1f)] private float _phase3Threshold = 0.2f;

        // ── Di chuyển ──
        [Header("Movement")]
        [SerializeField, Min(0f)] private float _acceleration = 30f;
        [SerializeField, Min(0f)] private float _deceleration = 40f;
        [SerializeField, Min(0f)] private float _armoredWalkSpeed = 1.8f;
        [SerializeField, Min(0f)] private float _unarmoredWalkSpeed = 2.34f;
        [SerializeField, Min(0f)] private float _unarmoredRunSpeed = 4.8f;

        [Tooltip("Phase 3: Ninja xa hơn khoảng này (unit) thì chạy thay vì đi.")]
        [SerializeField, Min(0f)] private float _runDistance = 4f;

        [Tooltip("Tia dò tường bắn ra trước thân bấy nhiêu unit.")]
        [SerializeField, Min(0f)] private float _wallProbeDistance = 0.2f;

        // ── Ra quyết định ──
        [Header("Decisions")]
        [Tooltip("Từ lúc vào trận tới đòn đầu tiên (s).")]
        [SerializeField, Min(0f)] private float _engageDelay = 1.2f;

        [Tooltip("Nghỉ giữa hai đòn khi còn giáp (s) — cửa sổ phản công của người chơi.")]
        [SerializeField, Min(0f)] private float _armoredDecisionDelay = 0.9f;

        [Tooltip("Nghỉ giữa hai đòn sau khi vỡ giáp (s).")]
        [SerializeField, Min(0f)] private float _unarmoredDecisionDelay = 0.45f;

        [Tooltip("Ninja trong khoảng này (unit, theo trục ngang) thì ra combo chém.")]
        [SerializeField, Min(0f)] private float _comboRange = 2.6f;

        [Tooltip("Ninja cao hơn chân boss quá khoảng này (đang trú trên ván / thềm) thì không chém, chờ dưới.")]
        [SerializeField, Min(0f)] private float _attackMaxHeight = 2.5f;

        // ── Đâm lướt (Lunge) ──
        [Header("Lunge (104)")]
        [SerializeField, Min(0f)] private float _lungeMinRange = 2.4f;
        [SerializeField, Min(0f)] private float _lungeMaxRange = 5f;

        [Tooltip("Quãng lướt (unit) trong cửa sổ LungeStart → LungeStop (800–980 ms), không đuổi theo mục tiêu.")]
        [SerializeField, Min(0f)] private float _lungeDistance = 3.2f;

        [SerializeField, Min(0f)] private float _lungeWindow = 0.18f;
        [SerializeField, Min(0f)] private float _lungeCooldown = 4f;

        // ── Nhảy dậm (Jump Stomp) ──
        [Header("Jump Stomp (105)")]
        [SerializeField, Min(0f)] private float _stompMinRange = 3f;
        [SerializeField, Min(0f)] private float _stompMaxRange = 8f;
        [SerializeField, Min(0f)] private float _stompApexHeight = 2.8f;
        [SerializeField, Min(0.1f)] private float _stompGravity = 33.3f;

        [Tooltip("Quãng ngang tối đa một cú nhảy (unit) — khóa mục tiêu lúc cue LockStompTarget.")]
        [SerializeField, Min(0f)] private float _stompMaxHorizontal = 4f;

        [SerializeField, Min(0f)] private float _stompCooldown = 6.5f;

        // ── Phase 2: bom khói + bóng thế thân ──
        [Header("Phase 2 — Smoke Bomb + Decoys")]
        [SerializeField, Min(0f)] private float _smokeCooldown = 10f;
        [SerializeField, Min(0)] private int _firstDecoyCount = 2;
        [SerializeField, Min(0)] private int _decoyCount = 3;
        [SerializeField, Min(0f)] private float _decoyLifetime = 8f;

        [Tooltip("Thế thân / boss hiện ra cách Ninja tối thiểu (unit).")]
        [SerializeField, Min(0f)] private float _decoyMinPlayerDistance = 2f;

        [Tooltip("Khoảng cách tối thiểu giữa các bóng (unit).")]
        [SerializeField, Min(0f)] private float _decoySeparation = 2.5f;

        [Tooltip("Chờ thêm sau khi lộ diện rồi mới ra đòn kế (s).")]
        [SerializeField, Min(0f)] private float _revealWait = 0.3f;

        [Tooltip("Màu nhuộm bóng thế thân (thế thân dùng chung sprite với boss).")]
        [SerializeField] private Color _decoyTint = new Color(0.78f, 0.78f, 0.9f, 0.92f);

        [Tooltip("Bóng sàn của boss thật (decoy không có): lệch Y so với chân (unit).")]
        [SerializeField] private float _shadowOffsetY = -0.1667f;

        // ── Phase 3 ──
        [Header("Phase 3 — Unarmored")]
        [Tooltip("Hồi chiêu Bão kiếm gió (s), tính từ lúc chiêu kết thúc.")]
        [SerializeField, Min(0f)] private float _tempestCooldown = 8f;

        [Tooltip("Lần Bão kiếm gió đầu tiên sau khi vỡ giáp chờ bấy nhiêu giây.")]
        [SerializeField, Min(0f)] private float _tempestFirstDelay = 2.5f;

        [SerializeField, Min(0f)] private float _teleportCooldown = 5.5f;

        [Tooltip("Ninja xa hơn khoảng này thì Kagemusha độn khói áp sát thay vì chạy.")]
        [SerializeField, Min(0f)] private float _teleportMinRange = 4f;

        [SerializeField, Min(0f)] private float _teleportMaxDistance = 6f;
        [SerializeField, Min(0f)] private float _teleportMinPlayerDistance = 2f;

        // ── Đèn lồng rơi lửa ──
        [Header("Phase 3 — Lantern Fire")]
        [Tooltip("Sau ArmorBreak bấy nhiêu giây mới bắt đầu thả đèn.")]
        [SerializeField, Min(0f)] private float _lanternStartDelay = 1.2f;

        [SerializeField, Min(0f)] private float _lanternCycle = 5f;
        [SerializeField, Min(0f)] private float _lanternWarningTime = 1.2f;
        [SerializeField, Min(0.01f)] private float _lanternFallTime = 0.38f;
        [SerializeField, Min(0f)] private float _fireDuration = 1.8f;
        [SerializeField, Min(0)] private int _fireDamage = 12;
        [SerializeField, Min(0f)] private float _fireTickInterval = 0.6f;
        [SerializeField, Min(1)] private int _maxFires = 2;

        [Tooltip("Vùng cháy (unit): rộng × cao, tâm đáy ở chỗ đèn rơi.")]
        [SerializeField] private Vector2 _fireSize = new Vector2(1.6f, 1f);

        [Tooltip("Đèn rơi xong treo lại sau bấy nhiêu giây (chu kỳ kế mới được chọn lại).")]
        [SerializeField, Min(0f)] private float _lanternRehangDelay = 3f;

        // ── Tử trận ──
        [Header("Death")]
        [SerializeField, Min(0f)] private float _deathFadeTime = 1.4f;

        // ── Đòn ──
        [Header("Attacks — armored (101–105)")]
        [SerializeField] private AttackData _heavyCut1 = new AttackData(20, 40f, false, 5f, 2f, new Vector2(1.4f, 1.5f), new Vector2(2.6f, 2.8f));
        [SerializeField] private AttackData _heavyCut2 = new AttackData(24, 40f, false, 5f, 2f, new Vector2(1.4f, 1.5f), new Vector2(2.6f, 2.8f));
        [SerializeField] private AttackData _wideSweep = new AttackData(30, 60f, true, 7f, 3f, new Vector2(0f, 1.25f), new Vector2(6.4f, 2.4f));
        [SerializeField] private AttackData _lunge = new AttackData(34, 60f, true, 8f, 2.5f, new Vector2(2.1f, 1.45f), new Vector2(3.8f, 1.1f));
        [SerializeField] private AttackData _jumpStomp = new AttackData(28, 60f, true, 6f, 5f, new Vector2(0f, 0.35f), new Vector2(4.8f, 0.7f));

        [Header("Attacks — unarmored (201–203)")]
        [SerializeField] private AttackData _fastCut1 = new AttackData(16, 30f, false, 4f, 2f, new Vector2(1.4f, 1.5f), new Vector2(2.6f, 2.8f));
        [SerializeField] private AttackData _fastCut2 = new AttackData(18, 30f, false, 4f, 2f, new Vector2(1.4f, 1.5f), new Vector2(2.6f, 2.8f));
        [SerializeField] private AttackData _fastSweep = new AttackData(24, 50f, true, 6f, 3f, new Vector2(0f, 1.25f), new Vector2(6.4f, 2.4f));

        [Header("Attacks — Tempest Barrage (301–303)")]
        [Tooltip("Nhát 1 — chém xuống rộng (1700–1820 ms).")]
        [SerializeField] private AttackData _tempestCut1 = new AttackData(24, 50f, true, 6f, 3f, new Vector2(0.8f, 1.7f), new Vector2(7.2f, 3.4f));

        [Tooltip("Nhát 2 — chém ngược lên rộng (2160–2280 ms).")]
        [SerializeField] private AttackData _tempestCut2 = new AttackData(24, 50f, true, 6f, 3f, new Vector2(0.8f, 1.7f), new Vector2(7.2f, 3.4f));

        [Tooltip("Nhát 3 — quét ngang rộng (2620–2740 ms).")]
        [SerializeField] private AttackData _tempestCut3 = new AttackData(24, 50f, true, 6f, 3f, new Vector2(0.8f, 1.7f), new Vector2(7.2f, 3.4f));

        [Header("Wind Slash (projectile của Tempest)")]
        [Tooltip("Sát thương kiếm gió; Hitbox Offset = tâm va chạm so với gốc kiếm gió (Y bằng chân boss), Size = khung va chạm.")]
        [SerializeField] private AttackData _windSlash = new AttackData(22, 40f, false, 6f, 2f, new Vector2(0f, 1.725f), new Vector2(2.4f, 3f));

        [Tooltip("Chỗ sinh kiếm gió so với chân boss khi quay phải (unit) — tự lật theo hướng.")]
        [SerializeField] private Vector2 _windSpawnOffset = new Vector2(1.4f, 0f);

        [SerializeField, Min(0f)] private float _windSpeed = 14f;

        [Tooltip("Sống tối đa (s) — hết thì tan (WindImpact), không gây sát thương nữa.")]
        [SerializeField, Min(0.05f)] private float _windLifetime = 1.1f;

        [SerializeField, Min(0f)] private float _windMaxDistance = 15.4f;

        [Tooltip("Số kiếm gió bay cùng lúc tối đa (một chiêu phóng 3).")]
        [SerializeField, Min(1)] private int _windMaxActive = 3;

        // ── Properties ──
        public string DisplayName => _displayName;
        public CombatStats Combat => _combat;
        public float Phase2Threshold => _phase2Threshold;
        public float Phase3Threshold => _phase3Threshold;

        public float Acceleration => _acceleration;
        public float Deceleration => _deceleration;
        public float ArmoredWalkSpeed => _armoredWalkSpeed;
        public float UnarmoredWalkSpeed => _unarmoredWalkSpeed;
        public float UnarmoredRunSpeed => _unarmoredRunSpeed;
        public float RunDistance => _runDistance;
        public float WallProbeDistance => _wallProbeDistance;

        public float EngageDelay => _engageDelay;
        public float ArmoredDecisionDelay => _armoredDecisionDelay;
        public float UnarmoredDecisionDelay => _unarmoredDecisionDelay;
        public float ComboRange => _comboRange;
        public float AttackMaxHeight => _attackMaxHeight;

        public float LungeMinRange => _lungeMinRange;
        public float LungeMaxRange => _lungeMaxRange;
        public float LungeDistance => _lungeDistance;
        public float LungeWindow => _lungeWindow;
        public float LungeCooldown => _lungeCooldown;

        public float StompMinRange => _stompMinRange;
        public float StompMaxRange => _stompMaxRange;
        public float StompApexHeight => _stompApexHeight;
        public float StompGravity => _stompGravity;
        public float StompMaxHorizontal => _stompMaxHorizontal;
        public float StompCooldown => _stompCooldown;

        public float SmokeCooldown => _smokeCooldown;
        public int FirstDecoyCount => _firstDecoyCount;
        public int DecoyCount => _decoyCount;
        public float DecoyLifetime => _decoyLifetime;
        public float DecoyMinPlayerDistance => _decoyMinPlayerDistance;
        public float DecoySeparation => _decoySeparation;
        public float RevealWait => _revealWait;
        public Color DecoyTint => _decoyTint;
        public float ShadowOffsetY => _shadowOffsetY;

        public float TempestCooldown => _tempestCooldown;
        public float TempestFirstDelay => _tempestFirstDelay;
        public float TeleportCooldown => _teleportCooldown;
        public float TeleportMinRange => _teleportMinRange;
        public float TeleportMaxDistance => _teleportMaxDistance;
        public float TeleportMinPlayerDistance => _teleportMinPlayerDistance;

        public float LanternStartDelay => _lanternStartDelay;
        public float LanternCycle => _lanternCycle;
        public float LanternWarningTime => _lanternWarningTime;
        public float LanternFallTime => _lanternFallTime;
        public float FireDuration => _fireDuration;
        public int FireDamage => _fireDamage;
        public float FireTickInterval => _fireTickInterval;
        public int MaxFires => _maxFires;
        public Vector2 FireSize => _fireSize;
        public float LanternRehangDelay => _lanternRehangDelay;

        public float DeathFadeTime => _deathFadeTime;

        public AttackData WindSlash => _windSlash;
        public Vector2 WindSpawnOffset => _windSpawnOffset;
        public float WindSpeed => _windSpeed;
        public float WindLifetime => _windLifetime;
        public float WindMaxDistance => _windMaxDistance;
        public int WindMaxActive => _windMaxActive;

        /// <summary>Số liệu đòn theo id của Animation Event <c>HitboxOpen(id)</c>; id lạ → null (bỏ qua).</summary>
        public AttackData GetAttack(int attackId) => attackId switch
        {
            101 => _heavyCut1,
            102 => _heavyCut2,
            103 => _wideSweep,
            104 => _lunge,
            105 => _jumpStomp,
            201 => _fastCut1,
            202 => _fastCut2,
            203 => _fastSweep,
            301 => _tempestCut1,
            302 => _tempestCut2,
            303 => _tempestCut3,
            _ => null,
        };
    }
}
