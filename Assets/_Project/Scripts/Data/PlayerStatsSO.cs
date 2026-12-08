using UnityEngine;
using UnityEngine.Serialization;

namespace SecretMission.Data
{
    /// <summary>
    /// Chỉ số di chuyển, nhảy, Dash, bám mép, thả xuống ván, combo Katana 3 đòn, Ki + nhẫn thuật (Gama, Kuji), combat (máu, poise), thể lực, cảm giác đòn (Hit-Stop, rung camera) & hồi sinh của Ninja tóc trắng (CLAUDE.md mục 3.1 — không hard-code trong code gameplay).
    /// Designer chỉnh trực tiếp trên asset <c>Data/Player/PlayerStats_Ninja.asset</c>, kể cả trong Play Mode.
    /// </summary>
    [CreateAssetMenu(menuName = "SecretMission/Data/Player Stats", fileName = "PlayerStats_Ninja")]
    public sealed class PlayerStatsSO : ScriptableObject
    {
        /// <summary>Trả về khi hỏi đòn ngoài mảng (vd. designer bớt phần tử) — không lướt, không i-frames.</summary>
        private static readonly KatanaAttackStep DefaultComboStep = new KatanaAttackStep();

        [Header("Run")]
        [Tooltip("Tốc độ chạy tối đa (unit/s). 1 unit = 16 px.")]
        [SerializeField, Min(0f)] private float _maxRunSpeed = 8f;

        [Tooltip("Gia tốc khi bấm hướng trên mặt đất (unit/s²). Cao = bứt tốc gần như tức thì.")]
        [SerializeField, Min(0f)] private float _groundAcceleration = 90f;

        [Tooltip("Giảm tốc khi nhả phím trên mặt đất (unit/s²). Cao = dừng gọn, không trượt \"băng\".")]
        [SerializeField, Min(0f)] private float _groundDeceleration = 110f;

        [Tooltip("Gia tốc khi bấm ngược hướng đang chạy (unit/s²) — quay đầu nhanh cho cảm giác snappy.")]
        [SerializeField, Min(0f)] private float _groundTurnAcceleration = 160f;

        [Header("Air Control")]
        [Tooltip("Gia tốc ngang trên không (unit/s²).")]
        [SerializeField, Min(0f)] private float _airAcceleration = 60f;

        [Tooltip("Giảm tốc ngang trên không khi nhả phím (unit/s²). Thấp hơn mặt đất để giữ đà nhảy.")]
        [SerializeField, Min(0f)] private float _airDeceleration = 35f;

        [Tooltip("Gia tốc quay đầu trên không (unit/s²).")]
        [SerializeField, Min(0f)] private float _airTurnAcceleration = 100f;

        [Header("Jump")]
        [Tooltip("Độ cao nhảy tối đa khi giữ nút (unit). 3.5 ≈ 56 px ≈ 2 lần chiều cao nhân vật.")]
        [SerializeField, Min(0.1f)] private float _jumpHeight = 3.5f;

        [Tooltip("Thời gian từ lúc bật nhảy tới đỉnh (s). Nhỏ = nhảy nhanh, gọn; lớn = bồng bềnh.")]
        [SerializeField, Min(0.05f)] private float _jumpTimeToApex = 0.4f;

        [Tooltip("Độ cao của Double Jump (unit), tính từ vị trí bấm.")]
        [SerializeField, Min(0f)] private float _doubleJumpHeight = 2.5f;

        [Tooltip("Số lần nhảy trên không. 1 = Double Jump.")]
        [SerializeField, Min(0)] private int _airJumpCount = 1;

        [Tooltip("Hệ số trọng lực khi rơi. > 1 để rơi dứt khoát, không \"lơ lửng\".")]
        [SerializeField, Min(1f)] private float _fallGravityMultiplier = 1.6f;

        [Tooltip("Hệ số trọng lực khi nhả nút sớm lúc đang bay lên (variable jump height). Cao = nhảy thấp hơn.")]
        [SerializeField, Min(1f)] private float _jumpCutGravityMultiplier = 2.5f;

        [Tooltip("Tốc độ rơi tối đa (unit/s).")]
        [SerializeField, Min(0.1f)] private float _maxFallSpeed = 18f;

        [Tooltip("Coyote Time (s): vẫn nhảy được trong khoảng này sau khi bước khỏi mép.")]
        [SerializeField, Min(0f)] private float _coyoteTime = 0.1f;

        [Tooltip("Jump Buffer (s): bấm nhảy sớm trước khi tiếp đất trong khoảng này vẫn được tính.")]
        [SerializeField, Min(0f)] private float _jumpBufferTime = 0.1f;

        [Header("Dash")]
        [Tooltip("Tốc độ lướt (unit/s). Giữ cố định suốt pha lướt, không chịu trọng lực.")]
        [SerializeField, Min(0f)] private float _dashSpeed = 11.5f;

        [Tooltip("Thời gian một cú lướt (s). Quãng lướt = tốc độ × thời gian (11.5 × 0.32 ≈ 3.7 unit = 192 px art 52 PPU). " +
                 "Art: 0.16 s đầu là DashDepart, phần còn lại Ninja biến mất (để lại bóng mờ), hết lướt thì hiện ra + DashBrake.")]
        [SerializeField, Min(0.01f)] private float _dashDuration = 0.32f;

        [Tooltip("Thời gian bất tử tính từ lúc bắt đầu lướt (s). Có thể dài hơn pha lướt một chút để né đòn dễ hơn.")]
        [SerializeField, Min(0f)] private float _dashInvulnerabilityTime = 0.36f;

        [Tooltip("Cooldown (s), đếm từ lúc pha lướt kết thúc.")]
        [SerializeField, Min(0f)] private float _dashCooldown = 0.35f;

        [Tooltip("Dash Buffer (s): bấm Dash hơi sớm (đang cooldown / đang lướt) trong khoảng này vẫn được tính.")]
        [SerializeField, Min(0f)] private float _dashBufferTime = 0.1f;

        [Tooltip("Số lần Dash trên không trước khi chạm đất lại.")]
        [SerializeField, Min(0)] private int _airDashCount = 1;

        [Tooltip("Sau khi lướt xong, vận tốc ngang bị kẹp về MaxRunSpeed × hệ số này rồi giảm tốc tự nhiên.")]
        [SerializeField, Range(0f, 1f)] private float _dashExitSpeedRatio = 1f;

        [Header("Katana Combo")]
        [Tooltip("Các đòn trong chuỗi combo, theo thứ tự Attack1 → Attack3 (art redesign: chém ngang, chém hất lên, " +
                 "liên hoàn chém xuống–hất lên–quét ngang). Bớt phần tử = combo ngắn hơn. Đòn 3 có 2 nhát đầu dùng số liệu " +
                 "của mục này, nhát quét cuối dùng Combo Finisher.")]
        [SerializeField] private KatanaAttackStep[] _comboSteps =
        {
            new KatanaAttackStep("Yoko-giri", 0.3f, 0f, false,
                new AttackData(12, 12f, false, 3f, 1f, new Vector2(0.91f, 1.15f), new Vector2(1.69f, 1.33f))),
            new KatanaAttackStep("Kiri-age", 0.3f, 0f, false,
                new AttackData(12, 12f, false, 2f, 6f, new Vector2(0.73f, 1.69f), new Vector2(2.18f, 2.9f))),
            new KatanaAttackStep("Sandan-giri", 0f, 0f, false,
                new AttackData(9, 10f, false, 2f, 2f, new Vector2(0.73f, 1.69f), new Vector2(2.18f, 2.78f))),
        };

        [Tooltip("Nhát quét ngang cuối của đòn 3 (Animation Event HitboxOpen(4)) — knockback mạnh, làm ngã khuỵu.")]
        [FormerlySerializedAs("_finisherBurst")]
        [SerializeField] private AttackData _comboFinisher =
            new AttackData(20, 30f, true, 7f, 3f, new Vector2(0.97f, 1.15f), new Vector2(1.93f, 1.45f));

        [Tooltip("Đứng yên lâu chừng này (s) ở thế Idle thì phát KatanaCheck (kiểm tra kiếm) một lần. 0 = tắt.")]
        [SerializeField, Min(0f)] private float _idleCheckDelay = 8f;

        [Tooltip("Vận tốc lướt tới khi bắt đầu mỗi đòn trên mặt đất (unit/s). 0 = chém tại chỗ.")]
        [SerializeField, Min(0f)] private float _attackStepSpeed = 3f;

        [Tooltip("Giảm tốc ngang khi đang chém trên mặt đất (unit/s²). Thấp = trượt xa hơn sau cú lướt.")]
        [SerializeField, Min(0f)] private float _attackDeceleration = 25f;

        [Header("Ki & Ninjutsu")]
        [Tooltip("Ki tối đa. Đầu mỗi màn (Player sinh ra) thanh Ki đầy. Giá thuật & lượng hồi tính theo tỉ lệ của trần này.")]
        [SerializeField, Min(1f)] private float _maxKi = 100f;

        [Tooltip("Tỉ lệ trần Ki nhận mỗi lần nhát Katana trúng một kẻ địch (0.1 = 1/10 thanh). Nhẫn thuật trúng thì không cộng.")]
        [SerializeField, Range(0f, 1f)] private float _kiPerHitRatio = 0.1f;

        [Tooltip("Ki nhận trên mỗi điểm máu bị mất khi Ninja trúng đòn. 0 = tắt (mặc định: Ki chỉ hồi khi chém trúng / gần hokora).")]
        [SerializeField, Min(0f)] private float _kiPerDamageTaken;

        [Tooltip("Tỉ lệ trần Ki hồi mỗi giây khi đứng gần đền checkpoint (hokora).")]
        [SerializeField, Range(0f, 1f)] private float _shrineKiRegenRatio = 0.2f;

        [Tooltip("Bán kính (unit) quanh đền checkpoint (hokora) mà Ki tự hồi liên tục.")]
        [SerializeField, Min(0f)] private float _shrineKiRegenRadius = 3f;

        [Tooltip("Gama no Jutsu — cóc khổng lồ rơi xuống trước mặt, sóng chấn động quanh điểm đáp hất ngã địch đứng trên đất.")]
        [SerializeField] private NinjutsuData _gama = new NinjutsuData("Gama no Jutsu",
            new[] { SealDirection.Down, SealDirection.Up, SealDirection.Down }, 1f / 2f,
            new AttackData(30, 200f, true, 3f, 8f, new Vector2(4.88f, 0.73f), new Vector2(8.47f, 1.45f)));

        [Tooltip("Kuji-kiri — lưới chín nhát chém bay thẳng về trước, mỗi mục tiêu trúng một lần, phá thế thủ.")]
        [SerializeField] private NinjutsuData _kuji = new NinjutsuData("Kuji-kiri",
            new[] { SealDirection.Up, SealDirection.Down, SealDirection.Left, SealDirection.Right }, 2f / 3f,
            new AttackData(40, 120f, true, 6f, 3f, Vector2.zero, new Vector2(3.02f, 2.9f), breaksGuard: true));

        [Tooltip("Kuji-kiri: đoạn nhảy lùi trong clip KujiSlash — (thời điểm s, x unit về trước, y unit lên). " +
                 "Lấy từ motionTrack của art (Player_Ninja_Redesign_Gameplay.json ▸ kuji.recoilKeys).")]
        [SerializeField] private Vector3[] _kujiRecoilKeys =
        {
            new(0f, 0f, 0f), new(0.04f, 0f, 0f), new(0.12f, -0.18605f, 0.13953f), new(0.17f, -0.65116f, 0.65116f),
            new(0.22f, -1.11628f, 0.93023f), new(0.29f, -1.51163f, 0.51163f), new(0.37f, -1.76744f, 0f),
        };

        [Header("Combat")]
        [Tooltip("Máu, thanh tỉnh táo (poise) và i-frames sau khi bị đánh. Ninja có poise gốc = 0 — trúng đòn nào cũng bị ngắt.")]
        [SerializeField] private CombatStats _combat = new CombatStats(
            CombatDefaults.PlayerBaseHealth, CombatDefaults.PlayerBasePoise, 0f, 0f, CombatDefaults.PlayerHurtInvulnerabilityTime);

        [Tooltip("Thời gian mất điều khiển khi bị đánh khựng (s) — khớp độ dài clip Hurt.")]
        [SerializeField, Min(0f)] private float _hurtStunTime = 0.28f;

        [Tooltip("Thời gian mất điều khiển khi trúng đòn nặng / ngã khuỵu (s).")]
        [SerializeField, Min(0f)] private float _knockdownStunTime = 0.6f;

        [Tooltip("Giảm tốc ngang khi đang bị đẩy lùi (unit/s²).")]
        [SerializeField, Min(0f)] private float _knockbackDeceleration = 20f;

        [Header("Stamina")]
        [Tooltip("Thể lực tối đa. Dash tiêu thể lực; không đủ thì không lướt được.")]
        [SerializeField, Min(0f)] private float _maxStamina = 100f;

        [Tooltip("Thể lực tiêu mỗi lần Dash. 30 / 100 = lướt liền tối đa 3 lần rồi phải chờ hồi.")]
        [SerializeField, Min(0f)] private float _dashStaminaCost = 30f;

        [Tooltip("Sau lần tiêu thể lực cuối, chờ khoảng này (s) mới bắt đầu hồi.")]
        [SerializeField, Min(0f)] private float _staminaRegenDelay = 0.5f;

        [Tooltip("Tốc độ hồi thể lực (điểm/s).")]
        [SerializeField, Min(0f)] private float _staminaRegenRate = 45f;

        [Header("Hit Feel")]
        [Tooltip("Hit-Stop khi chém trúng mà địch chỉ mất máu / khựng nhẹ (s, thời gian thật). 0 = tắt.")]
        [SerializeField, Range(0f, 0.3f)] private float _hitStopLight = 0.05f;

        [Tooltip("Hit-Stop khi đòn làm địch ngã khuỵu (s).")]
        [SerializeField, Range(0f, 0.3f)] private float _hitStopHeavy = 0.09f;

        [Tooltip("Hit-Stop khi đòn kết liễu địch (s).")]
        [SerializeField, Range(0f, 0.3f)] private float _hitStopKill = 0.12f;

        [Tooltip("Hit-Stop khi Ninja bị đánh trúng (s).")]
        [SerializeField, Range(0f, 0.3f)] private float _hurtHitStop = 0.08f;

        [Tooltip("timeScale trong lúc khựng. 0 = đứng hẳn; 0.05 = gần đứng nhưng vẫn \"trôi\" nhẹ.")]
        [SerializeField, Range(0f, 1f)] private float _hitStopTimeScale = 0f;

        [Tooltip("Lực rung camera khi chém trúng thường (Cinemachine Impulse, unit). 0 = tắt.")]
        [SerializeField, Min(0f)] private float _shakeLight = 0.08f;

        [Tooltip("Lực rung camera khi đòn làm địch ngã khuỵu.")]
        [SerializeField, Min(0f)] private float _shakeHeavy = 0.2f;

        [Tooltip("Lực rung camera khi kết liễu địch.")]
        [SerializeField, Min(0f)] private float _shakeKill = 0.28f;

        [Tooltip("Lực rung camera khi Ninja bị đánh trúng.")]
        [SerializeField, Min(0f)] private float _hurtShake = 0.25f;

        [Tooltip("Thời gian một lần rung (s).")]
        [SerializeField, Min(0.01f)] private float _shakeDuration = 0.18f;

        [Tooltip("Katana chém vào thế thủ của Samurai (bị đỡ) → Ninja bật ngược lại với tốc độ này (unit/s). " +
                 "Không áp khi đang lướt (Dash).")]
        [SerializeField, Min(0f)] private float _blockedRecoilSpeed = 4f;

        [Header("Death & Respawn")]
        [Tooltip("Tử trận → chờ khoảng này (s, thời gian thật) rồi hồi sinh tại hokora gần nhất.")]
        [SerializeField, Min(0f)] private float _respawnDelay = 1.6f;

        [Tooltip("Bất tử ngay sau khi hồi sinh (s) — tránh vừa hiện ra đã bị địch đứng cạnh đánh.")]
        [SerializeField, Min(0f)] private float _respawnInvulnerabilityTime = 1.5f;

        [Tooltip("Số mạng mỗi lần vào màn (6.3). Tử trận lần thứ N → Game Over (Retry Stage / Main Menu). " +
                 "0 = vô hạn. Rơi hố (KillZone) không mất mạng.")]
        [SerializeField, Min(0)] private int _livesPerStage = 3;

        [Header("Ledge Grab")]
        [Tooltip("Khoảng tối đa (unit) từ mép collider tới tường mà vẫn chộp được mép đá khi đang rơi.")]
        [SerializeField, Min(0f)] private float _ledgeGrabReach = 0.2f;

        [Tooltip("Sai lệch độ cao (unit) giữa tầm tay và mặt trên của mép mà vẫn chộp được. Cộng thêm quãng rơi " +
                 "của một bước vật lý nên rơi nhanh cũng không \"trượt\" qua mép.")]
        [SerializeField, Min(0.01f)] private float _ledgeGrabWindow = 0.25f;

        [Tooltip("Sau khi buông mép (bấm Xuống), chờ khoảng này (s) mới chộp mép lại được — tránh dính lại ngay.")]
        [SerializeField, Min(0f)] private float _ledgeRegrabCooldown = 0.3f;

        [Header("Drop Through")]
        [Tooltip("Xuống + Nhảy trên ván một chiều: bỏ va chạm với ván ít nhất khoảng này (s), rồi tới khi thân đã ra khỏi ván.")]
        [SerializeField, Min(0.02f)] private float _dropThroughTime = 0.15f;

        [Tooltip("Vận tốc rơi ban đầu khi thả xuống khỏi ván (unit/s) — rời ván ngay, không khựng.")]
        [SerializeField, Min(0f)] private float _dropThroughSpeed = 3f;

        [Header("Ground Check")]
        [Tooltip("Khoảng BoxCast xuống dưới chân collider (unit). Nhỏ để không \"dính\" đất khi vừa rời mép.")]
        [SerializeField, Min(0.001f)] private float _groundCheckDistance = 0.05f;

        [Tooltip("Bề ngang hộp kiểm tra so với collider (0–1). < 1 để không bám vào tường cạnh bên.")]
        [SerializeField, Range(0.1f, 1f)] private float _groundCheckWidthRatio = 0.9f;

        [Tooltip("Pháp tuyến bề mặt tối thiểu (y) để tính là mặt đất. 0.7 ≈ dốc tối đa ~45°.")]
        [SerializeField, Range(0f, 1f)] private float _minGroundNormalY = 0.7f;

        public float MaxRunSpeed => _maxRunSpeed;
        public float GroundAcceleration => _groundAcceleration;
        public float GroundDeceleration => _groundDeceleration;
        public float GroundTurnAcceleration => _groundTurnAcceleration;
        public float AirAcceleration => _airAcceleration;
        public float AirDeceleration => _airDeceleration;
        public float AirTurnAcceleration => _airTurnAcceleration;
        public float JumpHeight => _jumpHeight;
        public float JumpTimeToApex => _jumpTimeToApex;
        public float DoubleJumpHeight => _doubleJumpHeight;
        public int AirJumpCount => _airJumpCount;
        public float FallGravityMultiplier => _fallGravityMultiplier;
        public float JumpCutGravityMultiplier => _jumpCutGravityMultiplier;
        public float MaxFallSpeed => _maxFallSpeed;
        public float CoyoteTime => _coyoteTime;
        public float JumpBufferTime => _jumpBufferTime;
        public float DashSpeed => _dashSpeed;
        public float DashDuration => _dashDuration;
        public float DashInvulnerabilityTime => _dashInvulnerabilityTime;
        public float DashCooldown => _dashCooldown;
        public float DashBufferTime => _dashBufferTime;
        public int AirDashCount => _airDashCount;
        public float DashExitSpeedRatio => _dashExitSpeedRatio;
        public int ComboStepCount => _comboSteps?.Length ?? 0;
        public float AttackStepSpeed => _attackStepSpeed;
        public float AttackDeceleration => _attackDeceleration;
        public AttackData ComboFinisher => _comboFinisher;
        public float IdleCheckDelay => _idleCheckDelay;
        public float MaxKi => _maxKi;
        public float KiPerHitRatio => _kiPerHitRatio;
        public float KiPerDamageTaken => _kiPerDamageTaken;
        public float ShrineKiRegenRatio => _shrineKiRegenRatio;
        public float ShrineKiRegenRadius => _shrineKiRegenRadius;
        public NinjutsuData Gama => _gama;
        public NinjutsuData Kuji => _kuji;
        public Vector3[] KujiRecoilKeys => _kujiRecoilKeys;
        public CombatStats Combat => _combat;
        public float HurtStunTime => _hurtStunTime;
        public float KnockdownStunTime => _knockdownStunTime;
        public float KnockbackDeceleration => _knockbackDeceleration;
        public float MaxStamina => _maxStamina;
        public float DashStaminaCost => _dashStaminaCost;
        public float StaminaRegenDelay => _staminaRegenDelay;
        public float StaminaRegenRate => _staminaRegenRate;
        public float HitStopLight => _hitStopLight;
        public float HitStopHeavy => _hitStopHeavy;
        public float HitStopKill => _hitStopKill;
        public float HurtHitStop => _hurtHitStop;
        public float HitStopTimeScale => _hitStopTimeScale;
        public float ShakeLight => _shakeLight;
        public float ShakeHeavy => _shakeHeavy;
        public float ShakeKill => _shakeKill;
        public float HurtShake => _hurtShake;
        public float ShakeDuration => _shakeDuration;
        public float BlockedRecoilSpeed => _blockedRecoilSpeed;
        public float RespawnDelay => _respawnDelay;
        public float RespawnInvulnerabilityTime => _respawnInvulnerabilityTime;
        public int LivesPerStage => _livesPerStage;
        public float LedgeGrabReach => _ledgeGrabReach;
        public float LedgeGrabWindow => _ledgeGrabWindow;
        public float LedgeRegrabCooldown => _ledgeRegrabCooldown;
        public float DropThroughTime => _dropThroughTime;
        public float DropThroughSpeed => _dropThroughSpeed;
        public float GroundCheckDistance => _groundCheckDistance;
        public float GroundCheckWidthRatio => _groundCheckWidthRatio;
        public float MinGroundNormalY => _minGroundNormalY;

        /// <summary>Số liệu nhẫn thuật; <see cref="NinjutsuKind.None"/> → null.</summary>
        public NinjutsuData GetNinjutsu(NinjutsuKind kind) => kind switch
        {
            NinjutsuKind.Gama => _gama,
            NinjutsuKind.Kuji => _kuji,
            _ => null,
        };

        /// <summary>Số liệu đòn thứ <paramref name="step"/> (1-based). Ngoài phạm vi thì trả đòn mặc định.</summary>
        public KatanaAttackStep GetComboStep(int step) =>
            _comboSteps != null && step >= 1 && step <= _comboSteps.Length ? _comboSteps[step - 1] : DefaultComboStep;
    }
}
