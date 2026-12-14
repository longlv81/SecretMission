using UnityEngine;

namespace SecretMission.Gameplay.Player
{
    /// <summary>
    /// Thanh Ki (khí) — nguồn năng lượng của nhẫn thuật. Đầy khi bắt đầu màn, hồi khi nhát Katana trúng địch và liên tục
    /// khi đứng gần đền checkpoint (hokora); tiêu khi Gama / Kuji được phóng ra. Thuần C# để test trong EditMode.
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

        /// <summary>Đổ đầy thanh (đầu màn).</summary>
        public void Fill() => Current = Max;

        /// <summary>Cộng <paramref name="ratio"/> × trần (0.1 = 1/10 thanh). Trả lượng thật sự cộng được.</summary>
        public float AddRatio(float ratio) => Add(ratio * Max);

        /// <summary>Đủ Ki cho thuật giá <paramref name="costRatio"/> × trần.</summary>
        public bool CanSpendRatio(float costRatio) => CanSpend(Mathf.Clamp01(costRatio) * Max);

        /// <summary>Tiêu <paramref name="costRatio"/> × trần nếu đủ.</summary>
        public bool TrySpendRatio(float costRatio) => TrySpend(Mathf.Clamp01(costRatio) * Max);
    }
}
