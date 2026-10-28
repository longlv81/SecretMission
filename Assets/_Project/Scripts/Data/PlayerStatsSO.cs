using UnityEngine;

namespace SecretMission.Data
{
    /// <summary>
    /// Chỉ số di chuyển & nhảy của Ninja tóc trắng (CLAUDE.md mục 3.1 — không hard-code trong code gameplay).
    /// Designer chỉnh trực tiếp trên asset <c>Data/Player/PlayerStats_Ninja.asset</c>, kể cả trong Play Mode.
    /// </summary>
    [CreateAssetMenu(menuName = "SecretMission/Data/Player Stats", fileName = "PlayerStats_Ninja")]
    public sealed class PlayerStatsSO : ScriptableObject
    {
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

        [Header("Katana Combo")]
        [Tooltip("Sau khi clip chém kết thúc, còn khoảng này (s) để bấm Attack nối đòn kế tiếp; quá hạn thì về đòn 1.")]
        [SerializeField, Min(0f)] private float _comboWindow = 0.25f;

        [Tooltip("Vận tốc lướt tới khi bắt đầu mỗi đòn trên mặt đất (unit/s). 0 = chém tại chỗ.")]
        [SerializeField, Min(0f)] private float _attackStepSpeed = 3f;

        [Tooltip("Giảm tốc ngang khi đang chém trên mặt đất (unit/s²). Thấp = trượt xa hơn sau cú lướt.")]
        [SerializeField, Min(0f)] private float _attackDeceleration = 25f;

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
        public float ComboWindow => _comboWindow;
        public float AttackStepSpeed => _attackStepSpeed;
        public float AttackDeceleration => _attackDeceleration;
        public float GroundCheckDistance => _groundCheckDistance;
        public float GroundCheckWidthRatio => _groundCheckWidthRatio;
        public float MinGroundNormalY => _minGroundNormalY;
    }
}
