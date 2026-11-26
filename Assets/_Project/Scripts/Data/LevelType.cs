namespace SecretMission.Data
{
    /// <summary>Điều kiện thắng của màn (CLAUDE.md mục 1.3).</summary>
    public enum LevelType
    {
        /// <summary>Đi từ điểm xuất phát A tới cổng thoát B (Torii, mật đạo).</summary>
        Journey,

        /// <summary>Tiêu diệt toàn bộ kẻ địch → cổng mở khóa.</summary>
        Purge,

        /// <summary>Hạ boss của màn (Kagemusha) → bùa niêm phong trên cổng ra cháy, bước qua cổng là qua màn.</summary>
        Boss,
    }
}
