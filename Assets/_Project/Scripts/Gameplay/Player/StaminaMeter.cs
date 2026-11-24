using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Thể lực (Stamina) của Ninja — Phase 2.4. Thuần C# để test trong EditMode.
    /// Dash tiêu thể lực (<see cref="TrySpend"/>): không đủ thì không lướt. Sau lần tiêu cuối <c>regenDelay</c> giây
    /// thể lực hồi dần <c>regenRate</c> điểm/s. Trà xanh / bánh dango (Phase 4.5) gọi <see cref="Restore"/>.
    /// </summary>
    public sealed class StaminaMeter
    {
        private float _regenDelay;
        private float _regenRate;
        private float _timeSinceSpend;
        private bool _isConfigured;

        public float Max { get; private set; }

        public float Current { get; private set; }

        /// <summary>Tỉ lệ 0–1 (HUD).</summary>
        public float Normalized => Max > 0f ? Current / Max : 0f;

        /// <summary>
        /// Cập nhật thông số (gọi mỗi frame để designer chỉnh <c>PlayerStatsSO</c> trong Play Mode). Lần đầu thì đầy thanh;
        /// sau đó giữ tỉ lệ thanh hiện tại khi đổi Max.
        /// </summary>
        public void Configure(float max, float regenDelay, float regenRate)
        {
            max = Mathf.Max(0f, max);
            Current = !_isConfigured ? max : Max > 0f ? Current / Max * max : max;
            Max = max;
            _regenDelay = Mathf.Max(0f, regenDelay);
            _regenRate = Mathf.Max(0f, regenRate);
            _isConfigured = true;
        }

        /// <summary>Đủ thể lực cho <paramref name="cost"/> chưa (không trừ).</summary>
        public bool CanSpend(float cost) => Current >= Mathf.Max(0f, cost);

        /// <summary>Trừ <paramref name="cost"/> nếu đủ; không đủ thì giữ nguyên và trả false. Trừ được thì hồi lại từ đầu delay.</summary>
        public bool TrySpend(float cost)
        {
            cost = Mathf.Max(0f, cost);
            if (Current < cost)
            {
                return false;
            }
            Current -= cost;
            _timeSinceSpend = 0f;
            return true;
        }

        /// <summary>Hồi ngay một lượng (vật phẩm). Trả lượng thật sự hồi được.</summary>
        public float Restore(float amount)
        {
            float restored = Mathf.Clamp(amount, 0f, Max - Current);
            Current += restored;
            return restored;
        }

        public void Refill()
        {
            Current = Max;
            _timeSinceSpend = _regenDelay;
        }

        /// <returns>true nếu giá trị thay đổi ở bước này (để chỉ bắn event khi cần).</returns>
        public bool Tick(float deltaTime)
        {
            _timeSinceSpend += deltaTime;
            if (_timeSinceSpend < _regenDelay || Current >= Max || _regenRate <= 0f)
            {
                return false;
            }
            Current = Mathf.Min(Max, Current + _regenRate * deltaTime);
            return true;
        }
    }
}
