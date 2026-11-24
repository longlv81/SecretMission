namespace SecretMission.Gameplay.Combat
{
    /// <summary>
    /// Thế thủ của mục tiêu tại thời điểm trúng đòn (Phase 3.3) — <see cref="Health"/> hỏi chủ thể qua hàm kiểm tra
    /// đặt bằng <see cref="Health.SetGuard"/>, rồi chuyển cho <see cref="CombatVitals.TakeDamage(in DamageInfo, bool, GuardModifier)"/>.
    /// </summary>
    public readonly struct GuardModifier
    {
        public static readonly GuardModifier None = default;

        public GuardModifier(float damageMultiplier, float poiseMultiplier)
        {
            IsGuarding = true;
            DamageMultiplier = damageMultiplier;
            PoiseMultiplier = poiseMultiplier;
        }

        public bool IsGuarding { get; }

        /// <summary>Tỉ lệ sát thương lọt qua (0 = đỡ trọn).</summary>
        public float DamageMultiplier { get; }

        /// <summary>Tỉ lệ poise bị trừ khi đỡ.</summary>
        public float PoiseMultiplier { get; }

        /// <summary>
        /// Đòn từ <paramref name="sourceX"/> có đánh vào mặt trước của đối tượng đứng ở <paramref name="selfX"/>, quay mặt
        /// <paramref name="facing"/> không. Đứng trùng vị trí (Ninja lướt xuyên) coi là mặt trước — đỡ được.
        /// </summary>
        public static bool IsFrontal(float selfX, int facing, float sourceX) => (sourceX - selfX) * facing >= 0f;
    }
}
