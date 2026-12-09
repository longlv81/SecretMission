using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Quyết định "có được Dash không" và theo dõi thời gian lướt, i-frames, cooldown, số lượt Dash trên không.
    /// Thuần C# (không phụ thuộc MonoBehaviour) để test được trong EditMode.
    /// Thứ tự gọi mỗi bước vật lý: <see cref="Configure"/> → <see cref="Tick"/> → <see cref="TryStart"/>.
    /// </summary>
    public sealed class DashTracker
    {
        private float _duration;
        private float _cooldown;
        private float _bufferTime;
        private float _invulnerabilityTime;
        private int _maxAirDashes;

        private float _dashTimer;
        private float _invulnerabilityTimer;
        private float _cooldownTimer;
        private float _bufferTimer;

        /// <summary>Đang trong pha lướt (Controller khóa vận tốc ngang, tắt trọng lực).</summary>
        public bool IsDashing => _dashTimer > 0f;

        /// <summary>Đang có i-frames — Hurtbox (Phase 2.1) phải bỏ qua sát thương khi true.</summary>
        public bool IsInvulnerable => _invulnerabilityTimer > 0f;

        /// <summary>Thời gian còn lại trước khi Dash lại được (s). Đếm từ lúc pha lướt kết thúc.</summary>
        public float CooldownRemaining => _cooldownTimer;

        /// <summary>Số lượt Dash trên không còn lại; hồi đầy khi chạm đất.</summary>
        public int AirDashesRemaining { get; private set; }

        /// <summary>Đang có lần bấm Dash chờ xử lý (chưa hết hạn buffer).</summary>
        public bool HasBufferedDash => _bufferTimer > 0f;

        /// <summary>Cập nhật thông số (gọi mỗi bước để designer chỉnh <c>PlayerStatsSO</c> ngay trong Play Mode).</summary>
        public void Configure(float duration, float cooldown, float bufferTime, float invulnerabilityTime, int maxAirDashes)
        {
            _duration = Mathf.Max(0f, duration);
            _cooldown = Mathf.Max(0f, cooldown);
            _bufferTime = Mathf.Max(0f, bufferTime);
            _invulnerabilityTime = Mathf.Max(0f, invulnerabilityTime);
            _maxAirDashes = Mathf.Max(0, maxAirDashes);
            AirDashesRemaining = Mathf.Min(AirDashesRemaining, _maxAirDashes);
        }

        /// <summary>Ghi nhận một lần bấm Dash; được giữ trong <c>bufferTime</c> giây nếu chưa Dash được ngay.</summary>
        public void BufferDash()
        {
            // Buffer = 0 vẫn phải xử lý được lần bấm ở bước vật lý kế tiếp.
            _bufferTimer = Mathf.Max(_bufferTime, float.Epsilon);
        }

        /// <summary>
        /// Đếm lùi các timer. Trả về true đúng một lần, ở bước pha lướt vừa hết hạn (để Controller trả lại điều khiển).
        /// Đứng trên đất (và không đang lướt) thì hồi lượt Dash trên không.
        /// </summary>
        public bool Tick(float deltaTime, bool isGrounded)
        {
            _invulnerabilityTimer = Mathf.Max(0f, _invulnerabilityTimer - deltaTime);

            bool hasEnded = false;
            if (_dashTimer > 0f)
            {
                _dashTimer = Mathf.Max(0f, _dashTimer - deltaTime);
                if (_dashTimer == 0f)
                {
                    _cooldownTimer = _cooldown;
                    hasEnded = true;
                }
            }
            else
            {
                _cooldownTimer = Mathf.Max(0f, _cooldownTimer - deltaTime);
            }

            // Không hồi trong lúc lướt: Dash sát mặt đất rồi lao khỏi mép vẫn phải tốn lượt trên không như thường.
            if (isGrounded && !IsDashing)
            {
                AirDashesRemaining = _maxAirDashes;
            }
            return hasEnded;
        }

        /// <summary>
        /// Dùng lần bấm đang buffer nếu Dash được (không đang lướt, hết cooldown, còn lượt nếu ở trên không).
        /// Không Dash được thì buffer vẫn giữ tới khi hết hạn — bấm hơi sớm trước khi hết cooldown vẫn Dash.
        /// </summary>
        /// <param name="canAfford">
        /// Đủ thể lực chưa (Phase 2.4). false thì xử lý như đang cooldown: buffer vẫn đếm lùi, thể lực hồi kịp trong
        /// thời gian buffer thì vẫn lướt.
        /// </param>
        public bool TryStart(float deltaTime, bool isGrounded, bool canAfford = true)
        {
            if (_bufferTimer <= 0f)
            {
                return false;
            }

            bool hasCharge = isGrounded || AirDashesRemaining > 0;
            if (IsDashing || _cooldownTimer > 0f || !hasCharge || !canAfford || _duration <= 0f)
            {
                _bufferTimer = Mathf.Max(0f, _bufferTimer - deltaTime);
                return false;
            }

            _bufferTimer = 0f;
            if (!isGrounded)
            {
                AirDashesRemaining--;
            }
            _dashTimer = _duration;
            _invulnerabilityTimer = _invulnerabilityTime;
            return true;
        }

        /// <summary>
        /// Kết thúc pha lướt sớm (vd. nhảy để hủy Dash) và bắt đầu cooldown. I-frames vẫn chạy hết thời gian của chúng
        /// để hủy Dash không bị phạt mất bất tử.
        /// </summary>
        public void Cancel()
        {
            if (!IsDashing)
            {
                return;
            }
            _dashTimer = 0f;
            _cooldownTimer = _cooldown;
        }

        /// <summary>Xóa mọi trạng thái (vd. khi respawn hoặc tắt component).</summary>
        public void Reset()
        {
            _dashTimer = 0f;
            _invulnerabilityTimer = 0f;
            _cooldownTimer = 0f;
            _bufferTimer = 0f;
            AirDashesRemaining = 0;
        }
    }
}
