using System;
using SecretMission.Core;
using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Phase 1.2–1.4: di chuyển trái/phải có gia tốc/giảm tốc, ground check, Jump / Double Jump
    /// với Coyote Time, Jump Buffer và variable jump height, Dash có i-frames + cooldown (CLAUDE.md mục 1.2).
    /// Phase 2.2 (bản đầu): Katana Combo Attack1 → Attack3 qua <see cref="ComboTracker"/> — chưa có Hitbox.
    /// Đọc input qua <see cref="InputReaderSO"/> trong Update, áp vật lý trong FixedUpdate.
    /// Chọn animation Idle/Run/Jump/Fall tạm thời ở đây — sẽ chuyển vào Player FSM ở Phase 1.5.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        // 1. Constants
        /// <summary>Dưới ngưỡng này coi như đứng yên — tránh nháy Run ↔ Idle do sai số vật lý.</summary>
        private const float MinRunSpeed = 0.1f;

        /// <summary>Stick analog phải nghiêng quá ngưỡng này mới tính là bấm hướng.</summary>
        private const float MoveInputThreshold = 0.25f;

        /// <summary>Vận tốc đi lên tối đa vẫn tính là đứng trên đất (sai số khi tiếp đất / lên dốc).</summary>
        private const float MaxGroundedRiseSpeed = 0.1f;

        /// <summary>Số đòn trong chuỗi = số clip Attack1..AttackN liên tiếp trong <see cref="PlayerAnimation"/>.</summary>
        private const int ComboStepCount = PlayerAnimation.Attack3 - PlayerAnimation.Attack1 + 1;

        // 2. Serialized fields
        [Header("Data")]
        [SerializeField] private PlayerStatsSO _stats;

        [Header("References")]
        [SerializeField] private InputReaderSO _input;

        [Tooltip("Để trống sẽ tự tìm trong con (Visual).")]
        [SerializeField] private PlayerAnimator _animator;

        // 3. Private fields
        private Rigidbody2D _rigidbody;
        private Collider2D _collider;
        private int _moveDirection;
        private readonly JumpTracker _jumpTracker = new();
        private readonly DashTracker _dashTracker = new();
        private readonly ComboTracker _comboTracker = new();

        /// <summary>Đòn vừa bắt đầu ở Update — FixedUpdate sẽ áp cú lướt tới (vật lý chỉ trong FixedUpdate).</summary>
        private bool _hasPendingAttackStep;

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

        /// <summary>Đang có i-frames của Dash. Hurtbox (Phase 2.1) kiểm tra cờ này trước khi nhận sát thương.</summary>
        public bool IsInvulnerable => _dashTracker.IsInvulnerable;

        public bool IsAttacking => _comboTracker.IsAttacking;

        /// <summary>Đòn hiện tại trong chuỗi combo (1-based), 0 nếu không chém.</summary>
        public int ComboStep => _comboTracker.CurrentStep;

        // 5. Events
        public event Action Landed;

        /// <summary>Bắn khi bật nhảy (dùng cho SFX/VFX bụi, afterimage...).</summary>
        public event Action<JumpKind> Jumped;

        /// <summary>Bắn khi bắt đầu lướt (SFX, afterimage, trừ Stamina ở Phase 2.4).</summary>
        public event Action DashStarted;

        /// <summary>Bắn khi pha lướt kết thúc — hết thời gian hoặc bị hủy bởi cú nhảy.</summary>
        public event Action DashEnded;

        /// <summary>Bắn khi bắt đầu một đòn Katana (1-based) — dùng cho SFX vung kiếm, VFX vệt chém.</summary>
        public event Action<int> AttackStarted;

        // 6. Unity lifecycle
        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
            _collider = GetComponent<Collider2D>();
            if (_animator == null)
            {
                _animator = GetComponentInChildren<PlayerAnimator>();
            }
        }

        private void OnEnable()
        {
            // Tạm thời Player tự bật map gameplay; khi có GameManager (Phase 4/6) việc này chuyển sang đó.
            _input.EnableGameplayInput();
            _input.JumpPressed += OnJumpPressed;
            _input.DashPressed += OnDashPressed;
            _input.AttackPressed += OnAttackPressed;
        }

        private void Update()
        {
            _moveDirection = QuantizeDirection(_input.Move.x);
            // Trong lúc chém giữ nguyên hướng để đòn không "lật" giữa chừng — chỉ đổi ở đầu mỗi đòn.
            if (_moveDirection != 0 && !IsDashing && !IsAttacking)
            {
                _facingDirection = _moveDirection;
            }
            UpdateCombo(Time.deltaTime);
            UpdateAnimation();
        }

        private void FixedUpdate()
        {
            float deltaTime = Time.fixedDeltaTime;
            UpdateGrounded();
            UpdateDash(deltaTime);
            UpdateJump(deltaTime);
            ApplyAttackStep();
            if (IsDashing)
            {
                ApplyDashVelocity();
                return;
            }
            ApplyGravity();
            ApplyHorizontalMovement(deltaTime);
        }

        private void OnDisable()
        {
            _input.JumpPressed -= OnJumpPressed;
            _input.DashPressed -= OnDashPressed;
            _input.AttackPressed -= OnAttackPressed;
            _moveDirection = 0;
            _jumpTracker.Reset();
            _dashTracker.Reset();
            _comboTracker.Reset();
            _hasPendingAttackStep = false;
            _isJumpRising = false;
        }

        // 7. Public methods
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
        private void OnJumpPressed() => _jumpTracker.BufferJump();

        private void OnDashPressed() => _dashTracker.BufferDash();

        private void OnAttackPressed() => _comboTracker.QueueAttack();

        private void UpdateCombo(float deltaTime)
        {
            _comboTracker.Configure(ComboStepCount, _stats.ComboWindow);

            // Đang lướt thì không chém; bấm Attack lúc đó vẫn xếp hàng, ra đòn ngay khi Dash xong.
            if (IsDashing)
            {
                return;
            }

            bool isStepFinished = _animator == null || _animator.IsCurrentFinished;
            int step = _comboTracker.Tick(deltaTime, isStepFinished);
            if (step == 0)
            {
                return;
            }

            if (_moveDirection != 0)
            {
                _facingDirection = _moveDirection;
            }
            if (_animator != null)
            {
                _animator.Face(_facingDirection);
                _animator.Play(PlayerAnimation.Attack1 + (step - 1), restart: true);
            }
            _hasPendingAttackStep = true;
            AttackStarted?.Invoke(step);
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

        private void UpdateGrounded()
        {
            // Hộp mỏng đặt cao hơn chân một khoảng = distance rồi quét xuống 2×distance (tới dưới chân 1×distance).
            // Không để hộp chạm sàn ngay từ đầu: queriesStartInColliders = false sẽ bỏ qua collider đang chồng lấn.
            Bounds bounds = _collider.bounds;
            float distance = _stats.GroundCheckDistance;
            var size = new Vector2(bounds.size.x * _stats.GroundCheckWidthRatio, distance);
            var origin = new Vector2(bounds.center.x, bounds.min.y + distance * 1.5f);
            RaycastHit2D hit = Physics2D.BoxCast(origin, size, 0f, Vector2.down, distance * 2f, GameLayers.GroundMask);

            // Đang bay lên (xuyên one-way platform) thì chưa tính là chạm đất.
            bool isGrounded = hit.collider != null
                && hit.normal.y >= _stats.MinGroundNormalY
                && _rigidbody.linearVelocity.y <= MaxGroundedRiseSpeed;

            if (isGrounded && !IsGrounded)
            {
                Landed?.Invoke();
            }
            IsGrounded = isGrounded;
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
            if (jump == JumpKind.None)
            {
                return;
            }

            // Nhảy hủy Dash ngay (dash-jump) — giữ được đà ngang đã kẹp ở EndDash.
            if (IsDashing)
            {
                _dashTracker.Cancel();
                EndDash();
                velocity = _rigidbody.linearVelocity;
            }

            float height = jump == JumpKind.Ground ? _stats.JumpHeight : _stats.DoubleJumpHeight;
            // Đặt thẳng vận tốc (không cộng dồn) để Double Jump lúc đang rơi vẫn cao đúng như thiết kế.
            velocity.y = JumpPhysics.LaunchVelocityFor(height, GetBaseGravity());
            _rigidbody.linearVelocity = velocity;

            IsGrounded = false;
            _isJumpRising = true;
            // Nhảy cắt ngang đòn chém (animation cancel) để giữ cảm giác "thoắt ẩn thoắt hiện".
            _comboTracker.Reset();
            _hasPendingAttackStep = false;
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

            if (_dashTracker.TryStart(deltaTime, IsGrounded))
            {
                // Không bấm hướng thì lướt theo hướng đang quay mặt.
                _dashDirection = _moveDirection != 0 ? _moveDirection : _facingDirection;
                _facingDirection = _dashDirection;
                _isJumpRising = false;
                _hasPendingDashAnimation = true;
                // Dash cắt ngang đòn chém (né khẩn cấp giữa combo).
                _comboTracker.Reset();
                _hasPendingAttackStep = false;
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
        private void EndDash()
        {
            float exitSpeed = _stats.MaxRunSpeed * _stats.DashExitSpeedRatio;
            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.x = Mathf.Clamp(velocity.x, -exitSpeed, exitSpeed);
            _rigidbody.linearVelocity = velocity;
            DashEnded?.Invoke();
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
                return;
            }

            Vector2 velocity = _rigidbody.linearVelocity;
            if (IsDashing)
            {
                _animator.Face(_dashDirection);
                _animator.Play(PlayerAnimation.Dash, restart: _hasPendingDashAnimation);
                _hasPendingDashAnimation = false;
                return;
            }

            _hasPendingDashAnimation = false;
            if (_comboTracker.IsAttacking)
            {
                // Clip chém do UpdateCombo phát; giữ nguyên tới khi xong đòn.
                return;
            }

            _animator.Face(_moveDirection);
            if (_hasPendingJumpAnimation)
            {
                _hasPendingJumpAnimation = false;
                _animator.Play(GetJumpAnimation(), restart: true);
            }
            else if (IsGrounded)
            {
                _animator.Play(Mathf.Abs(velocity.x) > MinRunSpeed ? PlayerAnimation.Run : PlayerAnimation.Idle);
            }
            else if (velocity.y > 0f)
            {
                _animator.Play(_isJumpRising ? GetJumpAnimation() : PlayerAnimation.Jump);
            }
            else
            {
                _animator.Play(PlayerAnimation.Fall);
            }
        }

        private PlayerAnimation GetJumpAnimation()
        {
            return _lastJumpKind == JumpKind.Air ? PlayerAnimation.DoubleJump : PlayerAnimation.Jump;
        }
    }
}
