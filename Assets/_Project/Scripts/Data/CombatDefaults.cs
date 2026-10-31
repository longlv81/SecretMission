namespace SecretMission.Data
{
    /// <summary>
    /// Giá trị gốc của hệ thống combat (Phase 2.1). Chỉ dùng làm giá trị khởi tạo cho field trong
    /// <see cref="CombatStats"/> / <see cref="AttackData"/> — số liệu thật designer chỉnh trên asset SO
    /// (<c>PlayerStats_Ninja</c>, <c>EnemyData_*</c>), không đọc trực tiếp các hằng này trong code gameplay.
    /// </summary>
    public static class CombatDefaults
    {
        // ── Ninja tóc trắng ──
        public const int PlayerBaseHealth = 100;

        /// <summary>
        /// Thanh "tỉnh táo" (poise) gốc của Ninja = 0: trúng đòn nào cũng bị ngắt động tác (Hurt).
        /// Ninja bù lại bằng i-frames sau khi bị đánh để không bị khóa liên hoàn.
        /// </summary>
        public const float PlayerBasePoise = 0f;

        public const float PlayerHurtInvulnerabilityTime = 0.8f;

        // ── Kẻ địch thường (giá trị chung cho EnemyDataSO mới) ──
        public const int EnemyBaseHealth = 60;

        /// <summary>
        /// Thanh "tỉnh táo" gốc của kẻ địch: đòn đánh vẫn trừ máu nhưng không ngắt động tác cho tới khi thanh này cạn.
        /// Cạn → Hurt (hoặc ngã khuỵu nếu đòn nặng), thanh hồi đầy ngay.
        /// </summary>
        public const float EnemyBasePoise = 30f;

        public const float EnemyPoiseRegenDelay = 1.5f;
        public const float EnemyPoiseRegenRate = 20f;
    }
}
