using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Thanh Ki (khí) — nguồn năng lượng của nhẫn thuật. Đầy dần khi nhát Katana trúng địch và khi Ninja trúng đòn,
    /// tiêu khi Gama / Kuji được phóng ra. Không tự hồi theo thời gian. Thuần C# để test trong EditMode.
    /// </summary>
    public sealed class KiGauge
    {
        public float Max { get; private set; } = 100f;

        public float Current { get; private set; }

        /// <summary>Đổi trần Ki (gọi mỗi frame để chỉnh <c>PlayerStatsSO</c> trong Play Mode). Ki hiện có bị kẹp theo trần mới.</summary>
        public void Configure(float max)
        {
            Max = Mathf.Max(1f, max);
            Current = Mathf.Min(Current, Max);
        }

        /// <summary>Cộng Ki (kẹp ở trần). Trả lượng thật sự cộng được.</summary>
        public float Add(float amount)
        {
            if (amount <= 0f)
            {
                return 0f;
            }
            float before = Current;
            Current = Mathf.Min(Max, Current + amount);
            return Current - before;
        }

        public bool CanSpend(float cost) => cost <= 0f || Current >= cost - 0.0001f;

        /// <summary>Tiêu <paramref name="cost"/> nếu đủ; không đủ thì không trừ gì.</summary>
        public bool TrySpend(float cost)
        {
            if (!CanSpend(cost))
            {
                return false;
            }
            Current = Mathf.Max(0f, Current - Mathf.Max(0f, cost));
            return true;
        }

        /// <summary>Trừ Ki tới tối đa <paramref name="amount"/> (phạt ấn sai) — không bao giờ âm.</summary>
        public void Drain(float amount)
        {
            if (amount > 0f)
            {
                Current = Mathf.Max(0f, Current - amount);
            }
        }

        public void Clear() => Current = 0f;
    }
}
