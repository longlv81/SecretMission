using System;
using SecretMission.Core;
using SecretMission.Core.Events;
using SecretMission.Data;
using SecretMission.Gameplay.Combat;
using SecretMission.Gameplay.Vfx;
using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Phase 1.2–1.4: di chuyển trái/phải có gia tốc/giảm tốc, ground check, Jump / Double Jump
    /// với Coyote Time, Jump Buffer và variable jump height, Dash có i-frames + cooldown (CLAUDE.md mục 1.2).
    /// Bám mép: đang rơi + giữ hướng vào tường thì chộp mép đá (chỉ địa hình rắn, layer Ground) và treo; Lên = leo lên,
    /// Nhảy = bật lên, Xuống / hướng ra xa tường = buông. Xuống + Nhảy trên ván một chiều (layer OneWayPlatform) = thả xuyên qua ván.
    /// Phase 2.2: Katana Combo 3 đòn Attack1 → Attack3 (art redesign) qua <see cref="ComboTracker"/> — kiếm trong vỏ thì
    /// rút kiếm (Draw) trước đòn 1; combo dừng thì tra kiếm (Sheathe → ReturnIdle). Số liệu từng đòn trong
    /// <see cref="PlayerStatsSO"/>.ComboSteps (+ ComboFinisher cho nhát quét cuối đòn 3), timing nối đòn từ Animation
    /// Event qua <see cref="PlayerAnimationEvents"/>. Kết ấn + nhẫn thuật Gama / Kuji + thanh Ki ở
    /// <c>PlayerController.Ninjutsu.cs</c>.
    /// Phase 2.1: <see cref="Hitbox"/> mở theo event HitboxOpen của clip chém (số liệu đòn trong ComboSteps[i].Hit),
    /// <see cref="Health"/> nhận đòn — poise gốc 0 nên trúng đòn nào cũng bị ngắt sang Hurt (đẩy lùi, mất điều khiển
    /// HurtStunTime / KnockdownStunTime, rồi i-frames), hết máu thì Death.
    /// Đọc input qua <see cref="InputReaderSO"/> trong Update, áp vật lý trong FixedUpdate.
    /// Phase 2.3–2.5: Hit-Stop / rung camera ở <see cref="PlayerCombatFeedback"/>, flash trắng ở <see cref="HitFlash"/>;
    /// Dash tiêu thể lực (<see cref="StaminaMeter"/>); tử trận → <c>StageRespawner</c> gọi <see cref="Revive"/> tại hokora.
    /// Chọn animation Idle/Run/Jump/Fall tạm thời ở đây — sẽ chuyển vào Player FSM ở Phase 1.5.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed partial class PlayerController : MonoBehaviour
    {
        // 1. Constants
        /// <summary>Dưới ngưỡng này coi như đứng yên — tránh nháy Run ↔ Idle do sai số vật lý.</summary>
        private const float MinRunSpeed = 0.1f;

        /// <summary>Stick analog phải nghiêng quá ngưỡng này mới tính là bấm hướng.</summary>
        private const float MoveInputThreshold = 0.25f;

        /// <summary>Vận tốc đi lên tối đa vẫn tính là đứng trên đất (sai số khi tiếp đất / lên dốc).</summary>
        private const float MaxGroundedRiseSpeed = 0.1f;

        /// <summary>Số kết quả BoxCast ground check tối đa (sàn + ván chồng nhau hiếm khi quá vài collider).</summary>
        private const int GroundHitCapacity = 4;

        /// <summary>Pháp tuyến ngang tối thiểu (|x|) để coi là mặt tường dựng đứng khi dò mép.</summary>
        private const float MinWallNormalX = 0.9f;

        /// <summary>Điểm dò mặt mép nằm lấn vào trong tường bấy nhiêu (unit) — 2 px, tránh trúng đúng góc.</summary>
        private const float LedgeProbeInset = 0.125f;

        /// <summary>Thu nhỏ hộp kiểm tra chỗ trống (treo / đứng sau khi leo) để không tính mặt tiếp xúc là vướng.</summary>
        private const float ClearanceShrink = 0.9f;

        /// <summary>Số đòn tối đa = số clip Attack1..AttackN liên tiếp trong <see cref="PlayerAnimation"/>.</summary>
        private const int MaxComboSteps = PlayerAnimation.Attack3 - PlayerAnimation.Attack1 + 1;

        /// <summary>HitboxOpen(4) = nhát quét cuối của đòn 3 (<see cref="PlayerStatsSO.ComboFinisher"/>).</summary>
        private const int ComboFinisherHitId = 4;

        /// <summary>|vy| dưới ngưỡng này (unit/s) trên không thì phát JumpApex.</summary>
        private const float ApexSpeedThreshold = 1.5f;

        /// <summary>Rơi nhanh hơn ngưỡng này (unit/s) rồi chạm đất mới tung khói tiếp đất.</summary>
        private const float LandingSmokeMinFallSpeed = 4f;

        // 2. Serialized fields
        [Header("Data")]
        [SerializeField] private PlayerStatsSO _stats;

        [Header("References")]
        [SerializeField] private InputReaderSO _input;

        [Tooltip("Để trống sẽ tự tìm trong con (Visual).")]
        [SerializeField] private PlayerAnimator _animator;

        [Tooltip("Nhận Animation Event của clip chém. Để trống sẽ tự tìm trong con (Visual).")]
        [SerializeField] private PlayerAnimationEvents _animationEvents;

        [Header("VFX (gán bởi menu Build Player Animations 5.1)")]
        [Tooltip("Khói tiếp đất (LandingSmoke) — tung ở chân khi rơi chạm đất.")]
        [SerializeField] private VfxSpawner _landingSmokeSpawner;

        [Tooltip("Khói chân khi hiện ra và hãm lại sau Dash (DashFootSmoke).")]
        [SerializeField] private VfxSpawner _dashSmokeSpawner;

        [Tooltip("Bóng mờ đứng yên ở chỗ Ninja biến mất giữa cú Dash (DashSilhouette).")]
        [SerializeField] private VfxSpawner _dashSilhouetteSpawner;

        [Tooltip("Prefab Gama no Jutsu (khói triệu hồi, cóc, sóng chấn động) — Prefabs/VFX/Jutsu_Gama.prefab.")]
        [SerializeField] private SpriteSequence _gamaEffectPrefab;

        [Tooltip("Prefab lưới chín nhát Kuji-kiri — Prefabs/VFX/Jutsu_Kuji.prefab.")]
        [SerializeField] private KujiCutWave _kujiEffectPrefab;

        [Header("Event Channels (optional)")]
        [Tooltip("Raise khi Ninja tử trận — LevelManager / màn Game Over lắng nghe (Phase 2.5).")]
        [SerializeField] private VoidEventChannelSO _playerDiedChannel;

        [Tooltip("Raise (current, max) khi thể lực đổi — OnPlayerStaminaChanged cho HUD (Phase 2.4 / 6.1).")]
        [SerializeField] private IntIntEventChannelSO _staminaChangedChannel;

        [Tooltip("Raise (current, max) khi Ki đổi — OnPlayerKiChanged cho HUD.")]
        [SerializeField] private IntIntEventChannelSO _kiChangedChannel;

        [Tooltip("Raise chuỗi ấn đang kết (vd. \"v ^\"), rỗng = ẩn — OnPlayerSealsChanged cho HUD.")]
        [SerializeField] private StringEventChannelSO _sealsChangedChannel;

        // 3. Private fields
        private Rigidbody2D _rigidbody;
        private Collider2D _collider;
        private Health _health;
        private Hitbox _hitbox;

        /// <summary>Thời gian mất điều khiển còn lại sau khi bị ngắt động tác (0 = không bị đánh).</summary>
        private float _hurtTimer;

        /// <summary>Vừa bị đánh ở Update/event — FixedUpdate áp vận tốc đẩy lùi.</summary>
        private bool _hasPendingKnockback;
        private Vector2 _pendingKnockback;
        private bool _hasPendingHurtAnimation;
        private int _moveDirection;
        private int _verticalDirection;
        private ContactFilter2D _groundFilter;
        private readonly RaycastHit2D[] _groundHits = new RaycastHit2D[GroundHitCapacity];

        /// <summary>Collider đang đứng lên (null nếu trên không) và nó có phải ván một chiều không.</summary>
        private Collider2D _groundCollider;
        private bool _isOnOneWayPlatform;

        /// <summary>Ván đang thả xuyên qua (bỏ va chạm & bỏ qua khi ground check) — null nếu không thả.</summary>
        private Collider2D _dropThroughPlatform;
        private float _dropThroughTimer;

        private LedgeState _ledgeState;
        private int _ledgeDirection;
        private Vector2 _ledgeClimbPosition;
        private float _ledgeRegrabTimer;
        private bool _hasPendingLedgeAnimation;
        private bool _isLedgeClimbFinished;
        private readonly JumpTracker _jumpTracker = new();
        private readonly DashTracker _dashTracker = new();
        private readonly ComboTracker _comboTracker = new();
        private readonly StaminaMeter _stamina = new();

        /// <summary>Giá trị (làm tròn) đã raise lên kênh thể lực lần gần nhất — chỉ raise khi số nguyên đổi.</summary>
        private int _lastRaisedStamina = -1;

        /// <summary>Bất tử còn lại sau khi hồi sinh (s).</summary>
        private float _respawnInvulnerabilityTimer;

        /// <summary>Đòn vừa bắt đầu ở Update — FixedUpdate sẽ áp cú lướt tới (vật lý chỉ trong FixedUpdate).</summary>
        private bool _hasPendingAttackStep;

        /// <summary>Clip chém đã qua event ComboWindowOpen — bấm Attack sẽ cắt follow-through, nối đòn ngay.</summary>
        private bool _isComboChainOpen;

        /// <summary>Đang trong đoạn LungeStart → LungeEnd của clip chém (Attack2/4/5).</summary>
        private bool _isLunging;

        /// <summary>Cú lướt vừa kết thúc — FixedUpdate sẽ dừng hẳn vận tốc ngang (không trượt tiếp sau đòn).</summary>
        private bool _hasPendingLungeStop;

        /// <summary>Kiếm đang trên tay (sau combo / Kuji) — đứng yên thì phát Sheathe → ReturnIdle trước khi về Idle.</summary>
        private bool _isSwordDrawn;

        /// <summary>Đang phát Draw (rút kiếm) trước Attack1 — combo chưa tính là xong clip.</summary>
        private bool _isDrawingSword;

        /// <summary>Đã tra kiếm xong, đang phát ReturnIdle.</summary>
        private bool _isReturningToIdle;

        /// <summary>Bị đánh lúc đang cầm kiếm → clip HurtDrawn.</summary>
        private bool _isHurtWithSwordDrawn;

        /// <summary>Vừa tiếp đất (từ trên không) — đứng yên thì phát Land trước Idle.</summary>
        private bool _hasPendingLand;

        /// <summary>Dash vừa xong trên mặt đất — đứng yên thì phát DashBrake (hiện ra, hãm lại).</summary>
        private bool _hasPendingDashBrake;

        /// <summary>Đang ẩn thân giữa cú Dash (sau DashDepart).</summary>
        private bool _isDashHidden;

        /// <summary>Tốc độ rơi lớn nhất trong lần bay hiện tại (khói tiếp đất).</summary>
        private float _peakFallSpeed;

        /// <summary>Thời gian đứng yên ở Idle (KatanaCheck).</summary>
        private float _idleTimer;

        /// <summary>Hướng quay mặt cuối cùng (-1/+1) — Dash khi không bấm hướng sẽ lướt theo hướng này.</summary>
        private int _facingDirection = 1;
        private int _dashDirection;
        private bool _hasPendingDashAnimation;

        /// <summary>Đang bay lên do chính cú nhảy (chỉ khi đó nhả nút mới cắt độ cao — không áp cho knockback).</summary>
        private bool _isJumpRising;
        private JumpKind _lastJumpKind;

        /// <summary>Vừa nhảy ở FixedUpdate — Update sẽ phát lại clip từ đầu (Double Jump liên tiếp).</summary>
        private bool _hasPendingJumpAnimation;


        // 4. Properties
        public bool IsGrounded { get; private set; }

        public Vector2 Velocity => _rigidbody.linearVelocity;

        public bool IsDashing => _dashTracker.IsDashing;

        /// <summary>Đang treo hoặc đang leo lên mép đá.</summary>
        public bool IsOnLedge => _ledgeState != LedgeState.None;

        /// <summary>Đang thả xuyên qua ván một chiều.</summary>
        public bool IsDroppingThrough => _dropThroughPlatform != null;

        /// <summary>
        /// Đang có i-frames (Dash, hồi sinh, hoặc đoạn lướt của đòn có cờ IsInvulnerableDuringLunge).
        /// Hurtbox (Phase 2.1) kiểm tra cờ này trước khi nhận sát thương.
        /// </summary>
        public bool IsInvulnerable => _dashTracker.IsInvulnerable
            || _respawnInvulnerabilityTimer > 0f
            || (_isLunging && _stats.GetComboStep(ComboStep).IsInvulnerableDuringLunge);

        public bool IsAttacking => _comboTracker.IsAttacking;

        /// <summary>Đòn hiện tại trong chuỗi combo (1-based), 0 nếu không chém.</summary>
        public int ComboStep => _comboTracker.CurrentStep;

        /// <summary>Đang bị ngắt động tác (Hurt / ngã khuỵu) — mất điều khiển.</summary>
        public bool IsHurt => _hurtTimer > 0f;

        public bool IsDead { get; private set; }

        public Health Health => _health;

        public PlayerStatsSO Stats => _stats;

        /// <summary>Thể lực hiện tại (Phase 2.4).</summary>
        public float CurrentStamina => _stamina.Current;

        public float MaxStamina => _stamina.Max;

        // 5. Events
        public event Action Landed;

        /// <summary>Bắn khi bật nhảy (dùng cho SFX/VFX bụi, afterimage...).</summary>
        public event Action<JumpKind> Jumped;

        /// <summary>Bắn khi bắt đầu lướt (SFX, afterimage, trừ Stamina ở Phase 2.4).</summary>
        public event Action DashStarted;

        /// <summary>Bắn khi pha lướt kết thúc — hết thời gian hoặc bị hủy bởi cú nhảy.</summary>
        public event Action DashEnded;

        /// <summary>Bắn khi chộp được mép đá (SFX tay bám, bụi đá).</summary>
        public event Action LedgeGrabbed;

        /// <summary>Bắn khi leo lên xong, đã đứng trên mép.</summary>
        public event Action LedgeClimbed;

        /// <summary>Bắn khi Xuống + Nhảy thả xuyên qua ván một chiều (SFX ván gỗ kẽo kẹt).</summary>
        public event Action DroppedThrough;

        /// <summary>Bắn khi bắt đầu một đòn Katana (1-based) — dùng cho SFX vung kiếm, VFX vệt chém.</summary>
        public event Action<int> AttackStarted;

        /// <summary>Bắn khi bị ngắt động tác; true = đòn nặng (ngã khuỵu).</summary>
        public event Action<bool> Hurt;

        public event Action Died;

        /// <summary>Bắn sau khi hồi sinh tại hokora (đầy máu, thể lực).</summary>
        public event Action Revived;

        /// <summary>(current, max) mỗi khi thể lực đổi — Dash tiêu, hồi dần, vật phẩm.</summary>
        public event Action<float, float> StaminaChanged;

        // 6. Unity lifecycle
        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
            _collider = GetComponent<Collider2D>();
            _groundFilter = new ContactFilter2D { useTriggers = false };
            _groundFilter.SetLayerMask(GameLayers.GroundMask);
            if (_animator == null)
            {
                _animator = GetComponentInChildren<PlayerAnimator>();
            }
            if (_animationEvents == null)
            {
                _animationEvents = GetComponentInChildren<PlayerAnimationEvents>();
            }

            // Prefab cũ chưa có component combat thì gắn lúc chạy — chạy lại menu Setup Combat (2.1) để lưu vào prefab.
            _health = GetOrAddComponent<Health>();
            GetOrAddComponent<Hurtbox>();
            _hitbox = GetOrAddComponent<Hitbox>();
            _hitbox.SetTargetMask(GameLayers.EnemyMask);
            _health.Configure(_stats.Combat, () => IsInvulnerable, refill: true);
            _stamina.Configure(_stats.MaxStamina, _stats.StaminaRegenDelay, _stats.StaminaRegenRate);
            _ki.Configure(_stats.MaxKi);
            // Mỗi màn là một scene mới → Player sinh ra với thanh Ki đầy.
            _ki.Fill();

            // Phase 2.3: flash trắng khi trúng đòn + Hit-Stop / rung camera.
            GetOrAddComponent<HitFlash>();
            _combatFeedback = GetOrAddComponent<PlayerCombatFeedback>();
        }

        private void OnEnable()
        {
            // Tạm thời Player tự bật map gameplay; khi có GameManager (Phase 4/6) việc này chuyển sang đó.
            _input.EnableGameplayInput();
            _input.JumpPressed += OnJumpPressed;
            _input.DashPressed += OnDashPressed;
            _input.AttackPressed += OnAttackPressed;
            _input.NinjutsuPressed += OnNinjutsuPressed;
            if (_animationEvents != null)
            {
                _animationEvents.ComboWindowOpened += OnComboWindowOpened;
                _animationEvents.LungeStarted += OnLungeStarted;
                _animationEvents.LungeEnded += OnLungeEnded;
                _animationEvents.HitboxOpened += OnHitboxOpened;
                _animationEvents.HitboxClosed += OnHitboxClosed;
                _animationEvents.NinjutsuReleased += OnNinjutsuReleased;
            }
            _health.Damaged += OnDamaged;
            _hitbox.Hit += OnHitLanded;
        }

        private void Start()
        {
            RaiseStaminaChanged(force: true);
            RaiseKiChanged(force: true);
            RaiseSealsChanged(string.Empty);
        }

        private void Update()
        {
            // Cập nhật trần máu/poise mỗi frame để designer chỉnh PlayerStatsSO trong Play Mode.
            _health.Configure(_stats.Combat);
            UpdateStamina(Time.deltaTime);
            _ki.Configure(_stats.MaxKi);
            UpdateShrineKi(Time.deltaTime);
            _respawnInvulnerabilityTimer = Mathf.Max(0f, _respawnInvulnerabilityTimer - Time.deltaTime);
            if (IsDead || IsHurt)
            {
                _moveDirection = 0;
                _verticalDirection = 0;
                _hurtTimer = Mathf.Max(0f, _hurtTimer - Time.deltaTime);
                UpdateAnimation();
                return;
            }

            _moveDirection = QuantizeDirection(_input.Move.x);
            _verticalDirection = QuantizeDirection(_input.Move.y);
            // Trong lúc chém giữ nguyên hướng để đòn không "lật" giữa chừng — chỉ đổi ở đầu mỗi đòn.
            // Đang bám mép thì luôn nhìn vào tường.
            if (IsUsingNinjutsu)
            {
                // Kết ấn / thi triển: khóa di chuyển, hướng; input hướng thành ấn tay.
                UpdateNinjutsu();
                return;
            }
            if (_moveDirection != 0 && !IsDashing && !IsAttacking && !IsOnLedge)
            {
                _facingDirection = _moveDirection;
            }
            UpdateCombo(Time.deltaTime);
            if (TryBeginPendingSeals())
            {
                // Vừa phát HandSealEnter — không để UpdateAnimation (PlayStandingAnimation) đè lại bằng Idle.
                return;
            }
            UpdateAnimation();
        }

        private void FixedUpdate()
        {
            float deltaTime = Time.fixedDeltaTime;
            UpdateGrounded();
            UpdateDropThrough(deltaTime);
            if (IsDead || IsHurt || _hasPendingKnockback)
            {
                UpdateHurtPhysics(deltaTime);
                return;
            }
            _ledgeRegrabTimer = Mathf.Max(0f, _ledgeRegrabTimer - deltaTime);
            if (!IsOnLedge)
            {
                TryGrabLedge(deltaTime);
            }
            if (IsOnLedge)
            {
                UpdateLedge(deltaTime);
                return;
            }
            if (IsUsingNinjutsu)
            {
                UpdateNinjutsuPhysics(deltaTime);
                return;
            }
            TryDropThrough();
            UpdateDash(deltaTime);
            UpdateJump(deltaTime);
            StopAfterLunge();
            ApplyAttackStep();
            if (IsDashing)
            {
                ApplyDashVelocity();
                return;
            }
            ApplyGravity();
            if (_isLunging && IsAttacking)
            {
                ApplyLungeVelocity();
                return;
            }
            ApplyHorizontalMovement(deltaTime);
        }

        private void OnDisable()
        {
            _input.JumpPressed -= OnJumpPressed;
            _input.DashPressed -= OnDashPressed;
            _input.AttackPressed -= OnAttackPressed;
            _input.NinjutsuPressed -= OnNinjutsuPressed;
            if (_animationEvents != null)
            {
                _animationEvents.ComboWindowOpened -= OnComboWindowOpened;
                _animationEvents.LungeStarted -= OnLungeStarted;
                _animationEvents.LungeEnded -= OnLungeEnded;
                _animationEvents.HitboxOpened -= OnHitboxOpened;
                _animationEvents.HitboxClosed -= OnHitboxClosed;
                _animationEvents.NinjutsuReleased -= OnNinjutsuReleased;
            }
            _health.Damaged -= OnDamaged;
            _hitbox.Hit -= OnHitLanded;
            _hurtTimer = 0f;
            _hasPendingKnockback = false;
            _moveDirection = 0;
            _verticalDirection = 0;
            EndDropThrough();
            _ledgeState = LedgeState.None;
            _jumpTracker.Reset();
            _dashTracker.Reset();
            CancelCombo();
            CancelNinjutsu();
            _isSwordDrawn = false;
            _isReturningToIdle = false;
            _isJumpRising = false;
            ShowAfterDash();
        }

        // 7. Public methods
        /// <summary>
        /// Hồi sinh sau khi tử trận (Phase 2.5) — <c>StageRespawner</c> gọi sau khi đã dời thân tới hokora: đầy máu, đầy
        /// thể lực, xóa mọi trạng thái hành động, bất tử <see cref="PlayerStatsSO.RespawnInvulnerabilityTime"/> giây.
        /// Gọi lúc còn sống cũng được (hồi đầy, vd. debug).
        /// </summary>
        public void Revive()
        {
            IsDead = false;
            _hurtTimer = 0f;
            _hasPendingKnockback = false;
            _hasPendingHurtAnimation = false;
            InterruptActions();
            _hasPendingHurtAnimation = false;
            EndDropThrough();
            _rigidbody.linearVelocity = Vector2.zero;
            _health.Configure(_stats.Combat, refill: true);
            _stamina.Refill();
            RaiseStaminaChanged(force: true);
            _respawnInvulnerabilityTimer = _stats.RespawnInvulnerabilityTime;
            RaiseKiChanged(force: true);
            if (_animator != null)
            {
                _animator.Face(_facingDirection);
                _animator.Play(PlayerAnimation.Idle, restart: true);
            }
            Revived?.Invoke();
        }

        /// <summary>Hồi thể lực ngay (trà xanh, bánh dango — Phase 4.5). Trả lượng thật sự hồi được.</summary>
        public float RestoreStamina(float amount)
        {
            float restored = _stamina.Restore(amount);
            if (restored > 0f)
            {
                RaiseStaminaChanged();
            }
            return restored;
        }

        /// <summary>Quy đổi trục input về -1/0/+1 để chạy luôn đạt tốc tối đa (cảm giác "digital" của pixel platformer).</summary>
        public static int QuantizeDirection(float axis)
        {
            if (axis > MoveInputThreshold)
            {
                return 1;
            }
            return axis < -MoveInputThreshold ? -1 : 0;
        }

        // 8. Private methods
        private T GetOrAddComponent<T>() where T : Component =>
            TryGetComponent(out T component) ? component : gameObject.AddComponent<T>();

        /// <summary>Đang bị đánh / đã chết — bỏ qua mọi input (kể cả buffer, tránh bung đòn ngay khi hồi lại).</summary>
        private bool IsControlLocked => IsDead || IsHurt;

        private void OnJumpPressed()
        {
            if (!IsControlLocked && !IsUsingNinjutsu)
            {
                _jumpTracker.BufferJump();
            }
        }

        private void OnDashPressed()
        {
            // Đang bám mép thì bỏ qua — nếu buffer lại, cú Dash sẽ bất ngờ bật ra ngay khi buông tay.
            if (!IsOnLedge && !IsControlLocked && !IsUsingNinjutsu)
            {
                _dashTracker.BufferDash();
            }
        }

        private void OnAttackPressed()
        {
            if (!IsOnLedge && !IsControlLocked && !IsUsingNinjutsu)
            {
                _pendingSealEntry = false;
                _comboTracker.QueueAttack();
            }
        }

        private void OnHitboxOpened(int hitId)
        {
            if (!IsAttacking)
            {
                return;
            }
            AttackData attack = hitId == ComboFinisherHitId ? _stats.ComboFinisher : _stats.GetComboStep(hitId).Hit;
            _hitbox.Open(attack, _facingDirection);
        }

        private void OnHitboxClosed() => _hitbox.Close();

        /// <summary>
        /// Katana chém vào thế thủ (Samurai — Phase 3.3): kiếm bật lại, Ninja lùi một chút về phía sau để người chơi
        /// cảm được là bị đỡ. Đang lướt thì bỏ qua (giữ đà lướt). Nhát Katana trúng (kể cả bị đỡ) cộng 1/10 trần Ki;
        /// nhẫn thuật trúng thì không (lúc đó không ở trạng thái chém).
        /// </summary>
        private void OnHitLanded(Hurtbox target, HitReaction reaction)
        {
            if (IsAttacking)
            {
                GainKi(_stats.KiPerHitRatio * _ki.Max);
            }
            if (reaction != HitReaction.Blocked || _isLunging || IsDashing)
            {
                return;
            }
            float awayFromTarget = target != null
                ? Mathf.Sign(transform.position.x - target.transform.position.x)
                : -_facingDirection;
            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.x = awayFromTarget * _stats.BlockedRecoilSpeed;
            _rigidbody.linearVelocity = velocity;
        }

        private void OnDamaged(DamageInfo info, HitReaction reaction)
        {
            if (reaction != HitReaction.Ignored && reaction != HitReaction.Killed)
            {
                GainKi(info.Amount * _stats.KiPerDamageTaken);
            }
            if (reaction == HitReaction.Killed)
            {
                Die(info);
                return;
            }
            if (!reaction.IsInterrupt())
            {
                return;
            }

            bool isHeavy = reaction == HitReaction.Knockdown;
            InterruptActions();
            _hurtTimer = Mathf.Max(0.01f, isHeavy ? _stats.KnockdownStunTime : _stats.HurtStunTime);
            QueueKnockback(info);
            Hurt?.Invoke(isHeavy);
        }

        private void Die(in DamageInfo info)
        {
            if (IsDead)
            {
                return;
            }
            IsDead = true;
            _hurtTimer = 0f;
            InterruptActions();
            QueueKnockback(info);
            Died?.Invoke();
            if (_playerDiedChannel != null)
            {
                _playerDiedChannel.Raise();
            }
        }

        /// <summary>Bị đánh ngắt: hủy chém, Dash, bám mép, thả ván; quay mặt về phía kẻ đánh.</summary>
        private void InterruptActions()
        {
            _isHurtWithSwordDrawn = _isSwordDrawn || _isDrawingSword || IsAttacking || _isKujiSlashing;
            CancelCombo();
            CancelNinjutsu();
            _isSwordDrawn = false;
            _isReturningToIdle = false;
            _hasPendingLand = false;
            _hasPendingDashBrake = false;
            if (IsDashing)
            {
                _dashTracker.Cancel();
                DashEnded?.Invoke();
            }
            ShowAfterDash();
            _dashTracker.Reset();
            _jumpTracker.Reset();
            if (IsOnLedge)
            {
                _ledgeState = LedgeState.None;
                _ledgeRegrabTimer = _stats.LedgeRegrabCooldown;
            }
            _isJumpRising = false;
            _hasPendingHurtAnimation = true;
        }

        private void QueueKnockback(in DamageInfo info)
        {
            _pendingKnockback = info.KnockbackVelocity;
            _hasPendingKnockback = true;
            // Bị đẩy về phía sau lưng → mặt hướng về kẻ đánh.
            if (!Mathf.Approximately(_pendingKnockback.x, 0f))
            {
                _facingDirection = _pendingKnockback.x > 0f ? -1 : 1;
            }
        }

        /// <summary>Lúc bị đánh / đã chết: chỉ chịu đẩy lùi + trọng lực, giảm tốc ngang dần.</summary>
        private void UpdateHurtPhysics(float deltaTime)
        {
            if (_hasPendingKnockback)
            {
                _hasPendingKnockback = false;
                _rigidbody.linearVelocity = _pendingKnockback;
                IsGrounded = IsGrounded && _pendingKnockback.y <= 0f;
            }

            ApplyGravity();
            var motion = new HorizontalMotion(_stats.MaxRunSpeed, 0f, _stats.KnockbackDeceleration, 0f);
            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.x = motion.Step(velocity.x, 0, deltaTime);
            _rigidbody.linearVelocity = velocity;
        }

        private void OnComboWindowOpened() => _isComboChainOpen = IsAttacking;

        private void OnLungeStarted() => _isLunging = IsAttacking;

        private void OnLungeEnded() => EndLunge();

        /// <summary>Kết thúc đoạn lướt và hẹn dừng vận tốc ngang ở FixedUpdate kế tiếp.</summary>
        private void EndLunge()
        {
            if (_isLunging)
            {
                _hasPendingLungeStop = true;
            }
            _isLunging = false;
        }

        /// <summary>Hủy chuỗi chém (nhảy / Dash cắt ngang, tắt component).</summary>
        private void CancelCombo()
        {
            if (_hitbox != null)
            {
                _hitbox.Close();
            }
            _comboTracker.Reset();
            _hasPendingAttackStep = false;
            _isDrawingSword = false;
            _isComboChainOpen = false;
            _isLunging = false;
            _hasPendingLungeStop = false;
        }

        private void UpdateCombo(float deltaTime)
        {
            int stepCount = Mathf.Clamp(_stats.ComboStepCount, 1, MaxComboSteps);
            _comboTracker.Configure(stepCount, _stats.GetComboStep(ComboStep).ComboWindow);

            // Đang lướt thì không chém; bấm Attack lúc đó vẫn xếp hàng, ra đòn ngay khi Dash xong.
            if (IsDashing || IsOnLedge)
            {
                return;
            }

            // Kiếm trong vỏ: đòn 1 bắt đầu bằng Draw — rút xong mới phát Attack1 (frame cuối Draw = frame đầu Attack1).
            if (_isDrawingSword)
            {
                if (_animator != null && !_animator.IsCurrentFinished)
                {
                    return;
                }
                _isDrawingSword = false;
                PlayAttackClip(PlayerAnimation.Attack1);
                return;
            }

            bool isStepFinished = _animator == null || _animator.IsCurrentFinished;
            int step = _comboTracker.Tick(deltaTime, isStepFinished, _isComboChainOpen);
            if (!IsAttacking)
            {
                EndLunge();
            }
            if (step == 0)
            {
                return;
            }

            _isComboChainOpen = false;
            EndLunge();
            _hasPendingLand = false;
            _hasPendingDashBrake = false;
            _isReturningToIdle = false;

            if (_moveDirection != 0)
            {
                _facingDirection = _moveDirection;
            }
            bool needsDraw = step == 1 && !_isSwordDrawn && _animator != null;
            _isSwordDrawn = true;
            if (needsDraw)
            {
                _isDrawingSword = true;
                _animator.Face(_facingDirection);
                _animator.Play(PlayerAnimation.Draw, restart: true);
            }
            else
            {
                PlayAttackClip(PlayerAnimation.Attack1 + (step - 1));
            }
            _hasPendingAttackStep = true;
            AttackStarted?.Invoke(step);
        }

        private void PlayAttackClip(PlayerAnimation attack)
        {
            if (_animator != null)
            {
                _animator.Face(_facingDirection);
                _animator.Play(attack, restart: true);
            }
        }

        private void ApplyAttackStep()
        {
            if (!_hasPendingAttackStep)
            {
                return;
            }

            _hasPendingAttackStep = false;
            if (!IsGrounded || !_comboTracker.IsAttacking)
            {
                return;
            }

            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.x = _facingDirection * _stats.AttackStepSpeed;
            _rigidbody.linearVelocity = velocity;
        }

        /// <summary>
        /// Hết cú lướt thì dừng ngay: nếu để giảm tốc tự nhiên từ 35 unit/s (đòn 5), nhân vật trượt thêm một
        /// đoạn dài sau khi đòn đã xong. Quãng lướt chỉ là đoạn LungeStart → LungeEnd.
        /// </summary>
        private void StopAfterLunge()
        {
            if (!_hasPendingLungeStop)
            {
                return;
            }

            _hasPendingLungeStop = false;
            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.x = 0f;
            _rigidbody.linearVelocity = velocity;
        }

        /// <summary>Lướt tới tốc độ cố định của đòn hiện tại (kể cả trên không); trọng lực vẫn áp như thường.</summary>
        private void ApplyLungeVelocity()
        {
            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.x = _facingDirection * _stats.GetComboStep(ComboStep).LungeSpeed;
            _rigidbody.linearVelocity = velocity;
        }

        private void UpdateGrounded()
        {
            // Hộp mỏng đặt cao hơn chân một khoảng = distance rồi quét xuống 2×distance (tới dưới chân 1×distance).
            // Không để hộp chạm sàn ngay từ đầu: queriesStartInColliders = false sẽ bỏ qua collider đang chồng lấn.
            Bounds bounds = _collider.bounds;
            float distance = _stats.GroundCheckDistance;
            var size = new Vector2(bounds.size.x * _stats.GroundCheckWidthRatio, distance);
            var origin = new Vector2(bounds.center.x, bounds.min.y + distance * 1.5f);
            int hitCount = Physics2D.BoxCast(origin, size, 0f, Vector2.down, _groundFilter, _groundHits, distance * 2f);

            // Lấy mặt gần nhất, bỏ qua ván đang thả xuyên qua. Đứng chồng lên cả sàn rắn lẫn ván thì tính là sàn rắn
            // (Xuống + Nhảy khi đó là nhảy thường, không rơi xuyên).
            RaycastHit2D hit = default;
            bool hasSolidGround = false;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D candidate = _groundHits[i];
                if (candidate.collider == _dropThroughPlatform || candidate.normal.y < _stats.MinGroundNormalY)
                {
                    continue;
                }
                hasSolidGround |= candidate.collider.gameObject.layer != GameLayers.OneWayPlatform;
                if (hit.collider == null || candidate.distance < hit.distance)
                {
                    hit = candidate;
                }
            }

            // Đang bay lên (xuyên one-way platform) thì chưa tính là chạm đất.
            bool isGrounded = hit.collider != null && _rigidbody.linearVelocity.y <= MaxGroundedRiseSpeed;

            if (!isGrounded)
            {
                _peakFallSpeed = Mathf.Max(_peakFallSpeed, -_rigidbody.linearVelocity.y);
            }
            if (isGrounded && !IsGrounded)
            {
                OnLanded(hit.point);
                Landed?.Invoke();
            }
            IsGrounded = isGrounded;
            _groundCollider = isGrounded ? hit.collider : null;
            _isOnOneWayPlatform = isGrounded && !hasSolidGround;
        }

        /// <summary>
        /// Xuống + Nhảy khi đứng trên ván một chiều: bỏ va chạm với ván thay vì nhảy. Lần bấm Jump bị tiêu luôn
        /// (không nhảy Coyote ngay sau đó); lượt Double Jump vẫn còn.
        /// </summary>
        private void TryDropThrough()
        {
            if (!_isOnOneWayPlatform || _verticalDirection >= 0 || !_jumpTracker.HasBufferedJump)
            {
                return;
            }

            _dropThroughPlatform = _groundCollider;
            _dropThroughTimer = _stats.DropThroughTime;
            Physics2D.IgnoreCollision(_collider, _dropThroughPlatform, true);
            _jumpTracker.CancelGroundJump();

            IsGrounded = false;
            _groundCollider = null;
            _isOnOneWayPlatform = false;
            _isJumpRising = false;
            CancelCombo();

            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.y = Mathf.Min(velocity.y, -_stats.DropThroughSpeed);
            _rigidbody.linearVelocity = velocity;
            DroppedThrough?.Invoke();
        }

        /// <summary>
        /// Bật lại va chạm với ván khi đã hết thời gian tối thiểu VÀ thân không còn chồng lên ván — nếu bật sớm,
        /// PlatformEffector2D sẽ đẩy nhân vật ngược lên mặt ván.
        /// </summary>
        private void UpdateDropThrough(float deltaTime)
        {
            if (_dropThroughPlatform == null)
            {
                // Ván bị hủy giữa chừng (Unity null) — chỉ cần xóa tham chiếu.
                _dropThroughPlatform = null;
                return;
            }

            _dropThroughTimer -= deltaTime;
            if (_dropThroughTimer > 0f || _collider.Distance(_dropThroughPlatform).isOverlapped)
            {
                return;
            }
            EndDropThrough();
        }

        private void EndDropThrough()
        {
            if (_dropThroughPlatform != null)
            {
                Physics2D.IgnoreCollision(_collider, _dropThroughPlatform, false);
            }
            _dropThroughPlatform = null;
            _dropThroughTimer = 0f;
        }

        /// <summary>
        /// Chộp mép đá: đang rơi, giữ hướng vào tường, trước mặt là tường rắn mà mặt trên của nó ngang tầm tay,
        /// và chỗ treo còn trống. Chỉ địa hình rắn (<see cref="GameLayers.SolidGroundMask"/>) — ván một chiều không bám được.
        /// </summary>
        private void TryGrabLedge(float deltaTime)
        {
            Vector2 velocity = _rigidbody.linearVelocity;
            bool canGrab = !IsGrounded && !IsDashing && velocity.y <= 0f && _moveDirection != 0
                && _verticalDirection >= 0 && _ledgeRegrabTimer <= 0f;
            if (!canGrab)
            {
                return;
            }

            int direction = _moveDirection;
            Bounds bounds = _collider.bounds;
            float handY = bounds.min.y + LedgeGeometry.HandHeight;
            // Cộng quãng rơi của một bước để rơi nhanh cũng không vượt qua cửa sổ giữa hai bước vật lý.
            float window = _stats.LedgeGrabWindow + Mathf.Abs(velocity.y) * deltaTime;

            // 1. Tường dựng đứng ngay trước mặt, thấp hơn đáy cửa sổ (chắc chắn nằm dưới mặt mép).
            var wallOrigin = new Vector2(bounds.center.x, handY - window - _stats.GroundCheckDistance);
            RaycastHit2D wall = Physics2D.Raycast(wallOrigin, new Vector2(direction, 0f),
                bounds.extents.x + _stats.LedgeGrabReach, GameLayers.SolidGroundMask);
            if (wall.collider == null || Mathf.Abs(wall.normal.x) < MinWallNormalX)
            {
                return;
            }

            // 2. Mặt trên của mép trong cửa sổ quanh tầm tay. Điểm dò phải ở ngoài khối đá — nếu nằm trong thì đó là
            //    tường cao liền khối, không có mép để bám.
            float wallX = wall.point.x;
            var topOrigin = new Vector2(wallX + direction * LedgeProbeInset, handY + window);
            if (Physics2D.OverlapPoint(topOrigin, GameLayers.SolidGroundMask) != null)
            {
                return;
            }
            RaycastHit2D top = Physics2D.Raycast(topOrigin, Vector2.down, window * 2f, GameLayers.SolidGroundMask);
            if (top.collider == null || top.normal.y < _stats.MinGroundNormalY
                || !LedgeGeometry.IsWithinGrabWindow(top.point.y, handY, window))
            {
                return;
            }

            // 3. Chỗ treo không vướng gì (vd. trần thấp, bậc đá nhô ra).
            float ledgeTopY = top.point.y;
            Vector2 hangFeet = LedgeGeometry.HangPosition(wallX, ledgeTopY, direction, bounds.extents.x);
            if (!IsBodySpaceFree(hangFeet, bounds.size))
            {
                return;
            }

            _ledgeState = LedgeState.Hanging;
            _ledgeDirection = direction;
            _facingDirection = direction;
            _ledgeClimbPosition = LedgeGeometry.ClimbPosition(wallX, ledgeTopY, direction);
            _rigidbody.position = FeetToBodyPosition(hangFeet, bounds);
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.gravityScale = 0f;
            _isJumpRising = false;
            _hasPendingLedgeAnimation = true;
            CancelCombo();
            LedgeGrabbed?.Invoke();
        }

        /// <summary>
        /// Treo / leo: giữ yên tại chỗ (không trọng lực). Treo được tính như đứng trên đất — hồi Double Jump, Dash
        /// trên không; Nhảy = bật lên như nhảy từ mặt đất. Xuống (kể cả Xuống + Nhảy) hoặc hướng ra xa tường = buông;
        /// Lên = leo lên nếu đủ chỗ.
        /// </summary>
        private void UpdateLedge(float deltaTime)
        {
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.gravityScale = 0f;
            _dashTracker.Tick(deltaTime, isGrounded: true);
            _jumpTracker.Configure(_stats.CoyoteTime, _stats.JumpBufferTime, _stats.AirJumpCount);
            _jumpTracker.Tick(deltaTime, isGrounded: true);

            if (_ledgeState == LedgeState.Climbing)
            {
                if (_isLedgeClimbFinished)
                {
                    FinishLedgeClimb();
                }
                return;
            }

            // Xuống hoặc bấm hướng ra xa tường = buông tay.
            if (_verticalDirection < 0 || _moveDirection == -_ledgeDirection)
            {
                ReleaseLedge();
                return;
            }

            JumpKind jump = _jumpTracker.TryConsume(deltaTime);
            if (jump != JumpKind.None)
            {
                ReleaseLedge();
                Launch(jump);
                return;
            }

            if (_verticalDirection > 0 && IsBodySpaceFree(_ledgeClimbPosition, _collider.bounds.size))
            {
                _ledgeState = LedgeState.Climbing;
                _isLedgeClimbFinished = false;
                _hasPendingLedgeAnimation = true;
            }
        }

        /// <summary>Buông tay: rơi tự do, chờ cooldown mới chộp lại được; không còn nhảy Coyote từ mép.</summary>
        private void ReleaseLedge()
        {
            _ledgeState = LedgeState.None;
            _ledgeRegrabTimer = _stats.LedgeRegrabCooldown;
            _jumpTracker.CancelGroundJump();
        }

        /// <summary>Clip leo đã xong: dời collider lên chỗ đứng khớp frame cuối, trả điều khiển.</summary>
        private void FinishLedgeClimb()
        {
            _ledgeState = LedgeState.None;
            _isLedgeClimbFinished = false;
            _rigidbody.position = FeetToBodyPosition(_ledgeClimbPosition, _collider.bounds);
            _rigidbody.linearVelocity = Vector2.zero;
            // Đã đứng trên mép — báo ngay để Update không chen một frame Fall trước bước ground check kế tiếp.
            IsGrounded = true;
            LedgeClimbed?.Invoke();
        }

        /// <summary>Hộp cỡ thân (thu nhỏ một chút) đặt chân tại <paramref name="feet"/> có trống địa hình rắn không.</summary>
        private static bool IsBodySpaceFree(Vector2 feet, Vector2 bodySize)
        {
            var center = new Vector2(feet.x, feet.y + bodySize.y * 0.5f);
            return Physics2D.OverlapBox(center, bodySize * ClearanceShrink, 0f, GameLayers.SolidGroundMask) == null;
        }

        /// <summary>Đổi điểm giữa đáy collider sang vị trí Rigidbody2D (collider có thể lệch offset so với gốc).</summary>
        private Vector2 FeetToBodyPosition(Vector2 feet, Bounds bounds)
        {
            var currentFeet = new Vector2(bounds.center.x, bounds.min.y);
            return feet + (_rigidbody.position - currentFeet);
        }

        private void UpdateJump(float deltaTime)
        {
            _jumpTracker.Configure(_stats.CoyoteTime, _stats.JumpBufferTime, _stats.AirJumpCount);
            _jumpTracker.Tick(deltaTime, IsGrounded);

            Vector2 velocity = _rigidbody.linearVelocity;
            if (velocity.y <= 0f || IsGrounded)
            {
                _isJumpRising = false;
            }

            JumpKind jump = _jumpTracker.TryConsume(deltaTime);
            if (jump != JumpKind.None)
            {
                Launch(jump);
            }
        }

        /// <summary>Bật nhảy (từ đất, trên không hoặc từ mép đá).</summary>
        private void Launch(JumpKind jump)
        {
            Vector2 velocity = _rigidbody.linearVelocity;

            // Nhảy hủy Dash ngay (dash-jump) — giữ được đà ngang đã kẹp ở EndDash.
            if (IsDashing)
            {
                _dashTracker.Cancel();
                EndDash(isJumpCancel: true);
                velocity = _rigidbody.linearVelocity;
            }

            float height = jump == JumpKind.Ground ? _stats.JumpHeight : _stats.DoubleJumpHeight;
            // Đặt thẳng vận tốc (không cộng dồn) để Double Jump lúc đang rơi vẫn cao đúng như thiết kế.
            velocity.y = JumpPhysics.LaunchVelocityFor(height, GetBaseGravity());
            _rigidbody.linearVelocity = velocity;

            IsGrounded = false;
            _isJumpRising = true;
            _hasPendingLand = false;
            _hasPendingDashBrake = false;
            _isReturningToIdle = false;
            _pendingSealEntry = false;
            // Nhảy cắt ngang đòn chém (animation cancel) để giữ cảm giác "thoắt ẩn thoắt hiện".
            CancelCombo();
            _lastJumpKind = jump;
            _hasPendingJumpAnimation = true;
            Jumped?.Invoke(jump);
        }

        /// <summary>
        /// Trọng lực do <see cref="PlayerStatsSO"/> quyết định (độ cao + thời gian lên đỉnh), quy về
        /// <c>gravityScale</c> để vẫn dùng solver của Rigidbody2D. Tính lại mỗi bước để chỉnh số trong Play Mode.
        /// </summary>
        private void ApplyGravity()
        {
            Vector2 velocity = _rigidbody.linearVelocity;
            float multiplier = JumpPhysics.GravityMultiplier(velocity.y, _isJumpRising, _input.IsJumpHeld,
                _stats.FallGravityMultiplier, _stats.JumpCutGravityMultiplier);

            float worldGravity = Mathf.Abs(Physics2D.gravity.y);
            _rigidbody.gravityScale = worldGravity > 0f ? GetBaseGravity() * multiplier / worldGravity : 0f;

            if (velocity.y < -_stats.MaxFallSpeed)
            {
                velocity.y = -_stats.MaxFallSpeed;
                _rigidbody.linearVelocity = velocity;
            }
        }

        private void UpdateDash(float deltaTime)
        {
            _dashTracker.Configure(_stats.DashDuration, _stats.DashCooldown, _stats.DashBufferTime,
                _stats.DashInvulnerabilityTime, _stats.AirDashCount);

            if (_dashTracker.Tick(deltaTime, IsGrounded))
            {
                EndDash();
            }

            // Phase 2.4: Dash tiêu thể lực. Không đủ thì lần bấm vẫn nằm trong buffer — hồi kịp thì vẫn lướt.
            float staminaCost = _stats.DashStaminaCost;
            if (_dashTracker.TryStart(deltaTime, IsGrounded, _stamina.CanSpend(staminaCost)))
            {
                _stamina.TrySpend(staminaCost);
                RaiseStaminaChanged();
                // Không bấm hướng thì lướt theo hướng đang quay mặt.
                _dashDirection = _moveDirection != 0 ? _moveDirection : _facingDirection;
                _facingDirection = _dashDirection;
                _isJumpRising = false;
                _hasPendingDashAnimation = true;
                _hasPendingDashBrake = false;
                _hasPendingLand = false;
                _isReturningToIdle = false;
                _pendingSealEntry = false;
                // Dash cắt ngang đòn chém (né khẩn cấp giữa combo).
                CancelCombo();
                DashStarted?.Invoke();
            }
        }

        /// <summary>Lướt ngang tốc độ cố định, không trọng lực — giữ quỹ đạo thẳng, dễ đọc và dễ canh khoảng cách.</summary>
        private void ApplyDashVelocity()
        {
            _rigidbody.gravityScale = 0f;
            _rigidbody.linearVelocity = new Vector2(_dashDirection * _stats.DashSpeed, 0f);
        }

        /// <summary>Trả điều khiển: kẹp vận tốc ngang để không "trượt" xa sau Dash, phần còn lại do HorizontalMotion giảm tốc.</summary>
        private void EndDash(bool isJumpCancel = false)
        {
            float exitSpeed = _stats.MaxRunSpeed * _stats.DashExitSpeedRatio;
            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.x = Mathf.Clamp(velocity.x, -exitSpeed, exitSpeed);
            _rigidbody.linearVelocity = velocity;
            // Hiện ra lại: trên mặt đất thì hãm lại (DashBrake) + khói chân tại chỗ tiếp đất.
            _hasPendingDashBrake = IsGrounded && !isJumpCancel;
            if (_hasPendingDashBrake && _dashSmokeSpawner != null)
            {
                _dashSmokeSpawner.Spawn(_rigidbody.position, _dashDirection);
            }
            DashEnded?.Invoke();
        }

        /// <summary>Hiện lại nhân vật nếu đang ẩn giữa cú Dash (hết lướt, bị đánh, nhảy cắt ngang).</summary>
        private void ShowAfterDash()
        {
            if (!_isDashHidden)
            {
                return;
            }
            _isDashHidden = false;
            if (_animator != null)
            {
                _animator.SetVisible(true);
            }
        }

        /// <summary>Chạm đất từ trên không: phát Land khi đứng yên, tung khói nếu rơi đủ nhanh.</summary>
        private void OnLanded(Vector2 groundPoint)
        {
            bool isHardLanding = _peakFallSpeed >= LandingSmokeMinFallSpeed;
            _peakFallSpeed = 0f;
            if (IsDashing || IsUsingNinjutsu)
            {
                return;
            }
            _hasPendingLand = true;
            if (isHardLanding && _landingSmokeSpawner != null)
            {
                _landingSmokeSpawner.Spawn(new Vector2(_rigidbody.position.x, groundPoint.y), _facingDirection);
            }
        }

        private void UpdateStamina(float deltaTime)
        {
            _stamina.Configure(_stats.MaxStamina, _stats.StaminaRegenDelay, _stats.StaminaRegenRate);
            if (!IsDead && _stamina.Tick(deltaTime))
            {
                RaiseStaminaChanged();
            }
        }

        private void RaiseStaminaChanged(bool force = false)
        {
            StaminaChanged?.Invoke(_stamina.Current, _stamina.Max);
            int current = Mathf.RoundToInt(_stamina.Current);
            if (_staminaChangedChannel == null || (!force && current == _lastRaisedStamina))
            {
                return;
            }
            _lastRaisedStamina = current;
            _staminaChangedChannel.Raise(current, Mathf.RoundToInt(_stamina.Max));
        }

        private float GetBaseGravity() => JumpPhysics.GravityFor(_stats.JumpHeight, _stats.JumpTimeToApex);

        private void ApplyHorizontalMovement(float deltaTime)
        {
            // Chém trên mặt đất: khóa input ngang, chỉ trượt nốt cú lướt tới. Trên không vẫn điều khiển được.
            bool isGroundAttack = IsGrounded && _comboTracker.IsAttacking;
            HorizontalMotion motion = isGroundAttack
                ? new HorizontalMotion(_stats.MaxRunSpeed, 0f, _stats.AttackDeceleration, 0f)
                : IsGrounded
                    ? new HorizontalMotion(_stats.MaxRunSpeed, _stats.GroundAcceleration, _stats.GroundDeceleration, _stats.GroundTurnAcceleration)
                    : new HorizontalMotion(_stats.MaxRunSpeed, _stats.AirAcceleration, _stats.AirDeceleration, _stats.AirTurnAcceleration);

            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.x = motion.Step(velocity.x, isGroundAttack ? 0 : _moveDirection, deltaTime);
            _rigidbody.linearVelocity = velocity;
        }

        private void UpdateAnimation()
        {
            if (_animator == null)
            {
                // Không có clip để chờ thì leo lên ngay.
                _isLedgeClimbFinished = _ledgeState == LedgeState.Climbing;
                return;
            }

            Vector2 velocity = _rigidbody.linearVelocity;
            if (IsDead || IsHurt)
            {
                _animator.Face(_facingDirection);
                PlayerAnimation hurt = _isHurtWithSwordDrawn ? PlayerAnimation.HurtDrawn : PlayerAnimation.Hurt;
                _animator.Play(IsDead ? PlayerAnimation.Death : hurt, restart: _hasPendingHurtAnimation);
                _hasPendingHurtAnimation = false;
                return;
            }

            if (IsOnLedge)
            {
                UpdateLedgeAnimation();
                return;
            }

            if (IsDashing)
            {
                UpdateDashAnimation();
                return;
            }

            _hasPendingDashAnimation = false;
            ShowAfterDash();
            if (_comboTracker.IsAttacking)
            {
                // Clip chém (và Draw) do UpdateCombo phát; giữ nguyên tới khi xong đòn.
                _idleTimer = 0f;
                return;
            }

            _animator.Face(_moveDirection);
            if (IsGrounded && !_hasPendingJumpAnimation && Mathf.Abs(velocity.x) <= MinRunSpeed && _moveDirection == 0)
            {
                PlayStandingAnimation();
                return;
            }

            // Chạy / nhảy / rơi đều dùng sprite kiếm trong vỏ; di chuyển cắt ngang Land / DashBrake / tra kiếm.
            _idleTimer = 0f;
            _isSwordDrawn = false;
            _isReturningToIdle = false;
            _hasPendingLand = false;
            _hasPendingDashBrake = false;
            if (_hasPendingJumpAnimation)
            {
                _hasPendingJumpAnimation = false;
                _animator.Play(GetJumpAnimation(), restart: true);
            }
            else if (IsGrounded)
            {
                _animator.Play(PlayerAnimation.Run);
            }
            else if (_animator.Current == PlayerAnimation.DoubleJump && !_animator.IsCurrentFinished)
            {
                // Vòng lộn đã vẽ trọn trong clip — để chạy hết rồi mới sang Fall.
            }
            else if (velocity.y > ApexSpeedThreshold)
            {
                _animator.Play(PlayerAnimation.Jump);
            }
            else if (velocity.y > -ApexSpeedThreshold)
            {
                _animator.Play(PlayerAnimation.JumpApex);
            }
            else
            {
                _animator.Play(PlayerAnimation.Fall);
            }
        }

        /// <summary>
        /// Dash (art: DashSequence.json): DashDepart → Ninja biến mất, để lại bóng mờ đứng yên ở chỗ biến mất → hết lướt
        /// thì hiện ra (DashBrake trên mặt đất, xem <see cref="EndDash"/>).
        /// </summary>
        private void UpdateDashAnimation()
        {
            _isSwordDrawn = false;
            _isReturningToIdle = false;
            _idleTimer = 0f;
            _animator.Face(_dashDirection);
            if (_hasPendingDashAnimation)
            {
                _hasPendingDashAnimation = false;
                ShowAfterDash();
                _animator.Play(PlayerAnimation.Dash, restart: true);
                return;
            }
            if (_isDashHidden || !_animator.IsCurrentFinished)
            {
                return;
            }
            _isDashHidden = true;
            _animator.SetVisible(false);
            if (_dashSilhouetteSpawner != null)
            {
                _dashSilhouetteSpawner.Spawn(_rigidbody.position, _dashDirection);
            }
        }

        /// <summary>
        /// Đứng yên trên đất: giữ thế chém trong combo window → tra kiếm (Sheathe → ReturnIdle) → Idle. Vừa tiếp đất /
        /// vừa Dash xong thì phát Land / DashBrake trước. Đứng lâu thì kiểm tra kiếm (IdleCheck).
        /// </summary>
        private void PlayStandingAnimation()
        {
            if (ComboStep > 0)
            {
                // Còn trong combo window: giữ frame cuối để đòn kế nối liền mạch.
                return;
            }

            if (_hasPendingDashBrake)
            {
                if (PlayUntilFinished(PlayerAnimation.DashBrake))
                {
                    return;
                }
                _hasPendingDashBrake = false;
                _hasPendingLand = false;
            }

            if (_hasPendingLand)
            {
                if (PlayUntilFinished(PlayerAnimation.Land))
                {
                    return;
                }
                _hasPendingLand = false;
            }

            if (_isSwordDrawn)
            {
                if (PlayUntilFinished(PlayerAnimation.Sheathe))
                {
                    return;
                }
                _isSwordDrawn = false;
                _isReturningToIdle = true;
            }

            if (_isReturningToIdle)
            {
                if (PlayUntilFinished(PlayerAnimation.ReturnIdle))
                {
                    return;
                }
                _isReturningToIdle = false;
            }

            if (_animator.Current == PlayerAnimation.IdleCheck)
            {
                if (!_animator.IsCurrentFinished)
                {
                    return;
                }
                _idleTimer = 0f;
            }
            else if (_stats.IdleCheckDelay > 0f && _animator.Current == PlayerAnimation.Idle)
            {
                _idleTimer += Time.deltaTime;
                if (_idleTimer >= _stats.IdleCheckDelay)
                {
                    _idleTimer = 0f;
                    _animator.Play(PlayerAnimation.IdleCheck, restart: true);
                    return;
                }
            }
            _animator.Play(PlayerAnimation.Idle);
        }

        /// <summary>Phát <paramref name="animation"/> (không restart nếu đang phát); true = chưa chạy xong.</summary>
        private bool PlayUntilFinished(PlayerAnimation animation)
        {
            if (_animator.Current != animation)
            {
                _animator.Play(animation, restart: true);
                return true;
            }
            return !_animator.IsCurrentFinished;
        }

        /// <summary>LedgeGrab chạy một lượt rồi sang LedgeHang; LedgeClimb chạy hết thì báo FixedUpdate dời lên mép.</summary>
        private void UpdateLedgeAnimation()
        {
            _isSwordDrawn = false;
            _isReturningToIdle = false;
            _hasPendingLand = false;
            _animator.Face(_ledgeDirection);
            bool restart = _hasPendingLedgeAnimation;
            _hasPendingLedgeAnimation = false;

            if (_ledgeState == LedgeState.Climbing)
            {
                _animator.Play(PlayerAnimation.LedgeClimb, restart);
                if (!restart && _animator.IsCurrentFinished)
                {
                    _isLedgeClimbFinished = true;
                }
                return;
            }

            if (restart)
            {
                _animator.Play(PlayerAnimation.LedgeGrab, restart: true);
            }
            else if (_animator.Current != PlayerAnimation.LedgeGrab || _animator.IsCurrentFinished)
            {
                _animator.Play(PlayerAnimation.LedgeHang);
            }
        }

        private PlayerAnimation GetJumpAnimation()
        {
            return _lastJumpKind == JumpKind.Air ? PlayerAnimation.DoubleJump : PlayerAnimation.Jump;
        }

        private enum LedgeState
        {
            None,
            Hanging,
            Climbing,
        }
    }
}
