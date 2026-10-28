using System;
using SecretMission.Core;
using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Phase 1.2–1.4: di chuyển trái/phải có gia tốc/giảm tốc, ground check, Jump / Double Jump
    /// với Coyote Time, Jump Buffer và variable jump height, Dash có i-frames + cooldown (CLAUDE.md mục 1.2).
    /// Phase 2.2: Katana Combo "Gekka" Attack1 → Attack5 qua <see cref="ComboTracker"/> — số liệu từng đòn trong
    /// <see cref="PlayerStatsSO"/>.ComboSteps, timing (lướt tới, nối đòn sớm) từ Animation Event qua
    /// <see cref="PlayerAnimationEvents"/>. Chưa có Hitbox (Phase 2.1).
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

        /// <summary>Số đòn tối đa = số clip Attack1..AttackN liên tiếp trong <see cref="PlayerAnimation"/>.</summary>
        private const int MaxComboSteps = PlayerAnimation.Attack5 - PlayerAnimation.Attack1 + 1;

        // 2. Serialized fields
        [Header("Data")]
        [SerializeField] private PlayerStatsSO _stats;

        [Header("References")]
        [SerializeField] private InputReaderSO _input;

        [Tooltip("Để trống sẽ tự tìm trong con (Visual).")]
        [SerializeField] private PlayerAnimator _animator;

        [Tooltip("Nhận Animation Event của clip chém. Để trống sẽ tự tìm trong con (Visual).")]
        [SerializeField] private PlayerAnimationEvents _animationEvents;

        // 3. Private fields
        private Rigidbody2D _rigidbody;
        private Collider2D _collider;
        private int _moveDirection;
        private readonly JumpTracker _jumpTracker = new();
        private readonly DashTracker _dashTracker = new();
        private readonly ComboTracker _comboTracker = new();

        /// <summary>Đòn vừa bắt đầu ở Update — FixedUpdate sẽ áp cú lướt tới (vật lý chỉ trong FixedUpdate).</summary>
        private bool _hasPendingAttackStep;

        /// <summary>Clip chém đã qua event ComboWindowOpen — bấm Attack sẽ cắt follow-through, nối đòn ngay.</summary>
        private bool _isComboChainOpen;

        /// <summary>Đang trong đoạn LungeStart → LungeEnd của clip chém (Attack2/4/5).</summary>
        private bool _isLunging;

        /// <summary>Cú lướt vừa kết thúc — FixedUpdate sẽ dừng hẳn vận tốc ngang (không trượt tiếp sau đòn).</summary>
        private bool _hasPendingLungeStop;

        /// <summary>Kiếm còn trên tay sau đòn 1–4 — đứng yên thì phát Sheathe trước khi về Idle.</summary>
        private bool _isSwordDrawn;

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

        /// <summary>
        /// Đang có i-frames (Dash, hoặc đoạn lướt của đòn có i-frames như Senkō Rengiri).
        /// Hurtbox (Phase 2.1) kiểm tra cờ này trước khi nhận sát thương.
        /// </summary>
        public bool IsInvulnerable => _dashTracker.IsInvulnerable
            || (_isLunging && _stats.GetComboStep(ComboStep).IsInvulnerableDuringLunge);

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
            if (_animationEvents == null)
            {
                _animationEvents = GetComponentInChildren<PlayerAnimationEvents>();
            }
        }

        private void OnEnable()
        {
            // Tạm thời Player tự bật map gameplay; khi có GameManager (Phase 4/6) việc này chuyển sang đó.
            _input.EnableGameplayInput();
            _input.JumpPressed += OnJumpPressed;
            _input.DashPressed += OnDashPressed;
            _input.AttackPressed += OnAttackPressed;
            if (_animationEvents != null)
            {
                _animationEvents.ComboWindowOpened += OnComboWindowOpened;
                _animationEvents.LungeStarted += OnLungeStarted;
                _animationEvents.LungeEnded += OnLungeEnded;
            }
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
            if (_animationEvents != null)
            {
                _animationEvents.ComboWindowOpened -= OnComboWindowOpened;
                _animationEvents.LungeStarted -= OnLungeStarted;
                _animationEvents.LungeEnded -= OnLungeEnded;
            }
            _moveDirection = 0;
            _jumpTracker.Reset();
            _dashTracker.Reset();
            CancelCombo();
            _isSwordDrawn = false;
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
            _comboTracker.Reset();
            _hasPendingAttackStep = false;
            _isComboChainOpen = false;
            _isLunging = false;
            _hasPendingLungeStop = false;
        }

        private void UpdateCombo(float deltaTime)
        {
            int stepCount = Mathf.Clamp(_stats.ComboStepCount, 1, MaxComboSteps);
            _comboTracker.Configure(stepCount, _stats.GetComboStep(ComboStep).ComboWindow);

            // Đang lướt thì không chém; bấm Attack lúc đó vẫn xếp hàng, ra đòn ngay khi Dash xong.
            if (IsDashing)
            {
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
            // Senkō Rengiri kết thúc với kiếm đã tra vào vỏ; các đòn khác dừng ở thế chūdan.
            PlayerAnimation attack = PlayerAnimation.Attack1 + (step - 1);
            _isSwordDrawn = attack != PlayerAnimation.Attack5;

            if (_moveDirection != 0)
            {
                _facingDirection = _moveDirection;
            }
            if (_animator != null)
            {
                _animator.Face(_facingDirection);
                _animator.Play(attack, restart: true);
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

            if (_dashTracker.TryStart(deltaTime, IsGrounded))
            {
                // Không bấm hướng thì lướt theo hướng đang quay mặt.
                _dashDirection = _moveDirection != 0 ? _moveDirection : _facingDirection;
                _facingDirection = _dashDirection;
                _isJumpRising = false;
                _hasPendingDashAnimation = true;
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
                _isSwordDrawn = false;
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
            if (IsGrounded && !_hasPendingJumpAnimation && Mathf.Abs(velocity.x) <= MinRunSpeed)
            {
                PlayStandingAnimation();
                return;
            }

            // Chạy / nhảy / rơi đều dùng sprite kiếm trong vỏ.
            _isSwordDrawn = false;
            if (_hasPendingJumpAnimation)
            {
                _hasPendingJumpAnimation = false;
                _animator.Play(GetJumpAnimation(), restart: true);
            }
            else if (IsGrounded)
            {
                _animator.Play(PlayerAnimation.Run);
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

        /// <summary>Đứng yên trên đất: giữ thế chém trong combo window, tra kiếm (Sheathe) rồi mới về Idle.</summary>
        private void PlayStandingAnimation()
        {
            if (ComboStep > 0)
            {
                // Còn trong combo window: giữ frame cuối (thế chūdan) để đòn kế nối liền mạch.
                return;
            }

            if (_isSwordDrawn)
            {
                _animator.Play(PlayerAnimation.Sheathe);
                if (!_animator.IsCurrentFinished)
                {
                    return;
                }
                _isSwordDrawn = false;
            }
            _animator.Play(PlayerAnimation.Idle);
        }

        private PlayerAnimation GetJumpAnimation()
        {
            return _lastJumpKind == JumpKind.Air ? PlayerAnimation.DoubleJump : PlayerAnimation.Jump;
        }
    }
}
