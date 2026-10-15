using System;
using SecretMission.Core;
using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Phase 1.2–1.3: di chuyển trái/phải có gia tốc/giảm tốc, ground check, Jump / Double Jump
    /// với Coyote Time, Jump Buffer và variable jump height (CLAUDE.md mục 1.2).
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

        /// <summary>Đang bay lên do chính cú nhảy (chỉ khi đó nhả nút mới cắt độ cao — không áp cho knockback).</summary>
        private bool _isJumpRising;
        private JumpKind _lastJumpKind;

        /// <summary>Vừa nhảy ở FixedUpdate — Update sẽ phát lại clip từ đầu (Double Jump liên tiếp).</summary>
        private bool _hasPendingJumpAnimation;

        // 4. Properties
        public bool IsGrounded { get; private set; }

        public Vector2 Velocity => _rigidbody.linearVelocity;

        // 5. Events
        public event Action Landed;

        /// <summary>Bắn khi bật nhảy (dùng cho SFX/VFX bụi, afterimage...).</summary>
        public event Action<JumpKind> Jumped;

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
        }

        private void Update()
        {
            _moveDirection = QuantizeDirection(_input.Move.x);
            UpdateAnimation();
        }

        private void FixedUpdate()
        {
            float deltaTime = Time.fixedDeltaTime;
            UpdateGrounded();
            UpdateJump(deltaTime);
            ApplyGravity();
            ApplyHorizontalMovement(deltaTime);
        }

        private void OnDisable()
        {
            _input.JumpPressed -= OnJumpPressed;
            _moveDirection = 0;
            _jumpTracker.Reset();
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

            float height = jump == JumpKind.Ground ? _stats.JumpHeight : _stats.DoubleJumpHeight;
            // Đặt thẳng vận tốc (không cộng dồn) để Double Jump lúc đang rơi vẫn cao đúng như thiết kế.
            velocity.y = JumpPhysics.LaunchVelocityFor(height, GetBaseGravity());
            _rigidbody.linearVelocity = velocity;

            IsGrounded = false;
            _isJumpRising = true;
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

        private float GetBaseGravity() => JumpPhysics.GravityFor(_stats.JumpHeight, _stats.JumpTimeToApex);

        private void ApplyHorizontalMovement(float deltaTime)
        {
            HorizontalMotion motion = IsGrounded
                ? new HorizontalMotion(_stats.MaxRunSpeed, _stats.GroundAcceleration, _stats.GroundDeceleration, _stats.GroundTurnAcceleration)
                : new HorizontalMotion(_stats.MaxRunSpeed, _stats.AirAcceleration, _stats.AirDeceleration, _stats.AirTurnAcceleration);

            Vector2 velocity = _rigidbody.linearVelocity;
            velocity.x = motion.Step(velocity.x, _moveDirection, deltaTime);
            _rigidbody.linearVelocity = velocity;
        }

        private void UpdateAnimation()
        {
            if (_animator == null)
            {
                return;
            }

            _animator.Face(_moveDirection);

            Vector2 velocity = _rigidbody.linearVelocity;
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
