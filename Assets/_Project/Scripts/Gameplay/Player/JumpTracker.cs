using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Quyết định "có được nhảy không, nhảy kiểu gì" — Coyote Time, Jump Buffer và số lượt nhảy trên không.
    /// Thuần C# (không phụ thuộc MonoBehaviour) để test được trong EditMode.
    /// Thứ tự gọi mỗi bước vật lý: <see cref="Configure"/> → <see cref="Tick"/> → <see cref="TryConsume"/>.
    /// </summary>
    public sealed class JumpTracker
    {
        private float _coyoteTime;
        private float _bufferTime;
        private int _maxAirJumps;

        private float _coyoteTimer;
        private float _bufferTimer;

        /// <summary>Số lượt nhảy trên không còn lại; hồi đầy khi chạm đất.</summary>
        public int AirJumpsRemaining { get; private set; }

        /// <summary>Đang có lần bấm Jump chờ xử lý (chưa hết hạn buffer).</summary>
        public bool HasBufferedJump => _bufferTimer > 0f;

        /// <summary>Còn trong cửa sổ nhảy từ mặt đất (đang đứng trên đất hoặc vừa rời mép).</summary>
        public bool CanGroundJump => _coyoteTimer > 0f;

        /// <summary>Cập nhật thông số (gọi mỗi bước để designer chỉnh <c>PlayerStatsSO</c> ngay trong Play Mode).</summary>
        public void Configure(float coyoteTime, float bufferTime, int maxAirJumps)
        {
            _coyoteTime = Mathf.Max(0f, coyoteTime);
            _bufferTime = Mathf.Max(0f, bufferTime);
            _maxAirJumps = Mathf.Max(0, maxAirJumps);
            AirJumpsRemaining = Mathf.Min(AirJumpsRemaining, _maxAirJumps);
        }

        /// <summary>Ghi nhận một lần bấm Jump; được giữ trong <c>bufferTime</c> giây nếu chưa nhảy được ngay.</summary>
        public void BufferJump()
        {
            // Buffer = 0 vẫn phải xử lý được lần bấm ở bước vật lý kế tiếp.
            _bufferTimer = Mathf.Max(_bufferTime, float.Epsilon);
        }

        /// <summary>Đếm lùi các timer; đứng trên đất thì làm mới Coyote Time và hồi lượt nhảy trên không.</summary>
        public void Tick(float deltaTime, bool isGrounded)
        {
            if (isGrounded)
            {
                _coyoteTimer = _coyoteTime;
                AirJumpsRemaining = _maxAirJumps;
            }
            else
            {
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - deltaTime);
            }
        }

        /// <summary>
        /// Dùng lần bấm đang buffer nếu nhảy được. Ưu tiên nhảy mặt đất (kể cả Coyote), sau đó tới nhảy trên không.
        /// Không nhảy được thì buffer vẫn giữ tới khi hết hạn — bấm hơi sớm trước khi tiếp đất vẫn nhảy.
        /// </summary>
        public JumpKind TryConsume(float deltaTime)
        {
            if (_bufferTimer <= 0f)
            {
                return JumpKind.None;
            }

            if (_coyoteTimer > 0f)
            {
                _bufferTimer = 0f;
                // Đóng Coyote ngay để bước sau (vẫn sát mặt đất) không nhảy mặt đất lần nữa.
                _coyoteTimer = 0f;
                return JumpKind.Ground;
            }

            if (AirJumpsRemaining > 0)
            {
                _bufferTimer = 0f;
                AirJumpsRemaining--;
                return JumpKind.Air;
            }

            _bufferTimer = Mathf.Max(0f, _bufferTimer - deltaTime);
            return JumpKind.None;
        }

        /// <summary>
        /// Bỏ lần bấm Jump đang buffer và đóng Coyote Time: lần bấm đó đã dùng vào việc khác (Xuống + Nhảy để thả
        /// xuống ván, buông mép). Lượt nhảy trên không giữ nguyên — vẫn Double Jump được khi đang rơi.
        /// </summary>
        public void CancelGroundJump()
        {
            _bufferTimer = 0f;
            _coyoteTimer = 0f;
        }

        /// <summary>Xóa mọi trạng thái (vd. khi respawn hoặc tắt component).</summary>
        public void Reset()
        {
            _coyoteTimer = 0f;
            _bufferTimer = 0f;
            AirJumpsRemaining = 0;
        }
    }
}
