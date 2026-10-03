using UnityEngine;

namespace SecretMission.Data
{
    /// <summary>
    /// Chỉ số di chuyển của Ninja tóc trắng (CLAUDE.md mục 3.1 — không hard-code trong code gameplay).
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
        public float GroundCheckDistance => _groundCheckDistance;
        public float GroundCheckWidthRatio => _groundCheckWidthRatio;
        public float MinGroundNormalY => _minGroundNormalY;
    }
}
