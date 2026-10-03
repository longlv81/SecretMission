using System;
using SecretMission.Core;
using SecretMission.Data;
using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Phase 1.2: di chuyển trái/phải có gia tốc/giảm tốc + ground check (CLAUDE.md mục 1.2).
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

        // 4. Properties
        public bool IsGrounded { get; private set; }

        public Vector2 Velocity => _rigidbody.linearVelocity;

        // 5. Events
        public event Action Landed;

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
        }

        private void Update()
        {
            _moveDirection = QuantizeDirection(_input.Move.x);
            UpdateAnimation();
        }

        private void FixedUpdate()
        {
            UpdateGrounded();
            ApplyHorizontalMovement(Time.fixedDeltaTime);
        }

        private void OnDisable()
        {
            _moveDirection = 0;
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
            if (IsGrounded)
            {
                _animator.Play(Mathf.Abs(velocity.x) > MinRunSpeed ? PlayerAnimation.Run : PlayerAnimation.Idle);
            }
            else
            {
                _animator.Play(velocity.y > 0f ? PlayerAnimation.Jump : PlayerAnimation.Fall);
            }
        }
    }
}
