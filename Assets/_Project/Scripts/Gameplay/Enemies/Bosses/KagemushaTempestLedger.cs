namespace SecretMission.Gameplay.Enemies.Bosses
{
    /// <summary>
    /// Sổ ghi trúng đòn của một lần Bão kiếm gió (Tempest Barrage): mỗi nhát (1–3) có nhát chém gần và kiếm gió dùng
    /// chung một khóa — Ninja chỉ mất máu một lần cho mỗi nhát, dù trúng cả lưỡi kiếm lẫn gió. Lần trúng bị i-frames từ
    /// chối không được ghi. Mỗi lần ra chiêu mới gọi <see cref="Begin"/>. Thuần C# — test EditMode.
    /// </summary>
    public sealed class KagemushaTempestLedger
    {
        // 1. Constants
        public const int StrikeCount = 3;

        /// <summary>Id <c>HitboxOpen</c> của nhát 1 — nhát k là <c>FirstAttackId + k − 1</c>.</summary>
        public const int FirstAttackId = 301;

        // 3. Private fields
        private readonly bool[] _landed = new bool[StrikeCount];

        // 4. Properties
        /// <summary>Số lần ra chiêu (tăng mỗi <see cref="Begin"/>) — kiếm gió cũ còn bay của lần trước bị bỏ qua.</summary>
        public int CastId { get; private set; }

        // 7. Public methods
        public void Begin()
        {
            CastId++;
            System.Array.Clear(_landed, 0, _landed.Length);
        }

        /// <summary>Nhát 1–3 của lần <paramref name="castId"/> còn được gây sát thương không.</summary>
        public bool CanHit(int castId, int strike) =>
            castId == CastId && IsValidStrike(strike) && !_landed[strike - 1];

        /// <summary>Health đã nhận sát thương của nhát này — chém gần / kiếm gió còn lại của nhát đó bỏ qua.</summary>
        public void MarkLanded(int castId, int strike)
        {
            if (castId == CastId && IsValidStrike(strike))
            {
                _landed[strike - 1] = true;
            }
        }

        /// <summary>Id đòn 301–303 → nhát 1–3; id khác → 0.</summary>
        public static int StrikeFromAttackId(int attackId)
        {
            int strike = attackId - FirstAttackId + 1;
            return IsValidStrike(strike) ? strike : 0;
        }

        public static bool IsValidStrike(int strike) => strike >= 1 && strike <= StrikeCount;
    }
}
